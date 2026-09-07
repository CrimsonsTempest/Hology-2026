using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Serialization;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif




public class PrologueManager : MonoBehaviour
{
    private enum KakekExpression
    {
        Default,
        Lelah,
        Khawatir,
        Bingung,
        Kecewa
    }

    public static PrologueManager instance;

    [Header("Scene Transition")]
    [Tooltip("Nama scene yang dimuat setelah prolog selesai (Hari Pertama - The Soil Code).")]
    public string nextSceneName = "Main";

    [Header("UI Components - Text")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dialogueText;

    [Header("UI Components - Images")]
    public Image backgroundImage;
    public Image portraitLeft;
    public Image portraitRight;
    public Image portraitCenter;
    public Image portraitBottom;

    [Header("Character Animators")]
    [FormerlySerializedAs("shrimpAnimator")]
    public PortraitAnimator leftAnimator;    // Animator portrait kiri
    [FormerlySerializedAs("waifuAnimator")]
    public PortraitAnimator rightAnimator;   // Animator portrait kanan
    public PortraitAnimator centerAnimator;  // Animator portrait tengah (Kakek)

    [Header("Dialogue Layout")]
    public GameObject dialogueGroup;
    public Image bubbleImage;
    public RectTransform textContainer;

    [Header("Typing Settings")]
    public float typingSpeed = 0.04f;

    [Header("Audio Settings")]
    public AudioSource audioSource;
    public AudioClip typingSfx;

    [Header("Audio Settings - BGM")]
    [Tooltip("AudioSource untuk BGM_Prolog_VisualNovel (volume fade-in otomatis).")]
    public AudioSource bgmAudioSource;
    public AudioClip bgmClip;
    [Range(0f, 1f)]
    public float bgmTargetVolume = 0.6f;
    public float bgmFadeInDuration = 2f;
    public float bgmFadeOutDuration = 0.8f;

    [Header("Transitions")]
    [Tooltip("Image layar penuh berwarna hitam untuk fade-in awal & fade-out akhir.")]
    public Image fadeImage;
    public float fadeInDuration = 1.5f;
    public float fadeOutDuration = 1f;

    [Header("Story Assets - SFX")]
    [Tooltip("DG_012 - tawa ringan Rian (SFX_Button_Hover)")]
    public AudioClip sfxLaugh;
    [Tooltip("DG_014 - denting perangkat elektronik menyala (SFX_RSC_Boot_Up)")]
    public AudioClip sfxRSCBoot;
    [Tooltip("DG_018 - deru mekanis berat (SFX_RSC_Zoom_In)")]
    public AudioClip sfxRSCZoom;

    [Header("Story Assets - Backgrounds")]
    [Tooltip("BG_Gersang_Siang - ladang cabai gersang siang hari")]
    public Sprite gersangSiangBg;
    [Tooltip("BG_Meja_Rakit - meja perakitan sensor")]
    public Sprite mejaRakitBg;

    [Header("Story Assets - Kakek Expressions")]
    [Tooltip("Sprite default / fallback Kakek")]
    public Sprite kakekSprite;
    [Tooltip("Char_Kakek_Lelah (DG_003-004)")]
    public Sprite kakekLelahSprite;
    [Tooltip("Char_Kakek_Khawatir (DG_005-006, DG_017-018)")]
    public Sprite kakekKhawatirSprite;
    [Tooltip("Char_Kakek_Bingung (DG_007-008, DG_011-012, DG_015-016)")]
    public Sprite kakekBingungSprite;
    [Tooltip("Char_Kakek_Kecewa (DG_013-014)")]
    public Sprite kakekKecewaSprite;

    [Header("Story Assets - IoT Components")]
    [Tooltip("Sprite_NodeMCU")]
    public Sprite nodeMCUSprite;
    [Tooltip("Sprite_SoilMoisture")]
    public Sprite soilMoistureSprite;
    [Tooltip("Sprite_DHT11")]
    public Sprite dht11Sprite;
    [Tooltip("Sprite_RSC_Assembled")]
    public Sprite RSCAssembledSprite;
    [Tooltip("Sprite_RSC_Physical_Hand")]
    public Sprite RSCHandSprite;

    [Header("Story Assets - Bubbles")]
    public Sprite normalBubbleSprite;

    private List<DialogueLine> lines = new List<DialogueLine>();
    private int index;
    private bool isTyping;
    private bool isEnd = false;
    private Coroutine typingRoutine;

    [Header("Input Settings")]
    [Tooltip("Jeda minimum (detik) antar input. Mencegah satu klik fisik terhitung dua kali (press via Update + release via Button onClick).")]
    [SerializeField] private float inputDebounce = 0.15f;
    private float lastInputTime = -999f;

    [Tooltip("True setelah dialog prolog benar-benar dimulai (fade-in awal selesai). Mencegah klik selama fade-in memajukan dialog lalu di-reset dari 0 oleh Start().")]
    [SerializeField] private bool dialogueStarted = false;

    void Awake()
    {
        instance = this;
    }

    IEnumerator Start()
    {
        if (bubbleImage != null && normalBubbleSprite == null)
            normalBubbleSprite = bubbleImage.sprite;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        BuildDialogue();

        if (dialogueGroup != null)
            dialogueGroup.SetActive(true);
        else
            Debug.LogWarning("DialogueGroup is not assigned! Right-click the component and choose 'Generate UI Structure' to build it.");

        // DG_001: layar terbuka dari hitam (fade-in)
        yield return Fade(1f, 0f, fadeInDuration, true);

        // DG_001: BGM_Prolog_VisualNovel dengan volume fade-in otomatis
        StartBgm();

        if (dialogueGroup != null)
        {
            StartDialogue();
        }
    }

    void Update()
    {
        bool nextClicked = false;

        // 1. Cek Input menggunakan New Input System (jika aktif)
#if ENABLE_INPUT_SYSTEM
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            nextClicked = true;
        }
        else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            nextClicked = true;
        }
#endif

        // 2. Fallback untuk Hybrid Mode / Legacy Input (hanya dikompilasi saat aktif)
#if ENABLE_LEGACY_INPUT_MANAGER
        if (!nextClicked && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)))
        {
            nextClicked = true;
        }
#endif

        if (nextClicked)
        {
            OnInputReceived();
        }
    }

    public void OnInputReceived()
    {
        if (isEnd || !dialogueStarted)
            return;

        // Debounce: satu klik fisik bisa memicu OnInputReceived dua kali
        // (pointer press dari Update + Button onClick saat release). Abaikan yang kedua.
        if (Time.unscaledTime - lastInputTime < inputDebounce)
            return;
        lastInputTime = Time.unscaledTime;

        if (isTyping)
        {
            if (typingRoutine != null)
            {
                StopCoroutine(typingRoutine);
                typingRoutine = null;
            }
            dialogueText.text = lines[index].dialogue;
            isTyping = false;
            StopCharacterAnimation();
        }
        else
        {
            NextLine();
        }
    }

    public void SkipPrologue()
    {
        if (isEnd)
            return;

        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }

        isTyping = false;
        isEnd = true;
        StopCharacterAnimation();

        if (dialogueGroup != null)
            dialogueGroup.SetActive(false);

        Debug.Log("Prolog di-skip! Menuju Hari Pertama (The Soil Code)...");
        StartCoroutine(LoadNextSceneRoutine());
    }


    void StartDialogue()
    {
        index = 0;
        UpdateUI();
        StartTypingLine();
        dialogueStarted = true;
    }

    /// <summary>
    /// Mulai mengetik baris baru dengan aman: hentikan dulu coroutine pengetikan
    /// yang masih berjalan agar tidak ada dua coroutine yang menulis ke teks yang
    /// sama secara bersamaan (menyebabkan teks tampil acak/tercampur).
    /// </summary>
    void StartTypingLine()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
        typingRoutine = StartCoroutine(TypeLine());
    }

    IEnumerator TypeLine()
    {
        isTyping = true;
        dialogueText.text = "";

        PlayCharacterAnimation();

        foreach (char c in lines[index].dialogue.ToCharArray())
        {
            dialogueText.text += c;

            if (audioSource != null && typingSfx != null)
            {
                audioSource.pitch = Random.Range(0.9f, 1.1f);
                audioSource.PlayOneShot(typingSfx);
            }

            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
        StopCharacterAnimation();
        typingRoutine = null;
    }

    void PlayCharacterAnimation()
    {
        // Hanya animasikan portrait tengah saat Kakek yang berbicara
        if (lines[index].characterName == "Kakek" && centerAnimator != null &&
            portraitCenter != null && portraitCenter.gameObject.activeSelf)
        {
            centerAnimator.Play();
        }
    }

    void StopCharacterAnimation()
    {
        if (centerAnimator != null) centerAnimator.Stop();
        if (leftAnimator != null) leftAnimator.Stop();
        if (rightAnimator != null) rightAnimator.Stop();
    }

    void NextLine()
    {
        if (index < lines.Count - 1)
        {
            index++;
            UpdateUI();
            StartTypingLine();
        }
        else
        {
            isEnd = true;
            if (dialogueGroup != null)
                dialogueGroup.SetActive(false);
            Debug.Log("Prolog Gentia selesai! Menuju Hari Pertama (The Soil Code)...");
            StartCoroutine(LoadNextSceneRoutine());
        }
    }

    IEnumerator LoadNextSceneRoutine()
    {
        // Fade-out BGM
        if (bgmAudioSource != null && bgmAudioSource.isPlaying)
            StartCoroutine(FadeBgm(0f, bgmFadeOutDuration));

        // Fade-out ke hitam sebelum berpindah ke scene Hari Pertama
        yield return Fade(0f, 1f, fadeOutDuration);

        yield return new WaitForSeconds(0.2f);

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogWarning("Next Scene Name is empty! Cannot load next scene.");
        }
    }

    void UpdateUI()
    {
        DialogueLine currentLine = lines[index];

        if (currentLine.soundEffect != null && audioSource != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(currentLine.soundEffect);
        }

        if (nameText != null)
        {
            nameText.text = currentLine.characterName;
            if (currentLine.characterName == "Rian")
                nameText.color = new Color(45/255f, 31/255f, 18/255f); 
            else if (currentLine.characterName == "Kakek")
                nameText.color = new Color(45/255f, 31/255f, 18/255f);    
            else
                nameText.color = Color.cyan;                    // Sistem / Narator
        }

        if (currentLine.backgroundSprite != null && backgroundImage != null)
            backgroundImage.sprite = currentLine.backgroundSprite;

        if (bubbleImage != null)
        {
            if (currentLine.bubbleSprite != null)
                bubbleImage.sprite = currentLine.bubbleSprite;
            else
                bubbleImage.sprite = normalBubbleSprite;
        }

        ApplyPortraits(currentLine);
    }

    void ApplyPortraits(DialogueLine line)
    {
        // Visibilitas mengikuti sprite yang tersedia pada baris dialog
        SetPortrait(portraitLeft, line.leftSprite);
        SetPortrait(portraitRight, line.rightSprite);
        SetPortrait(portraitCenter, line.centerSprite);

        if (portraitBottom != null)
        {
            bool showBottom = line.bottomSprite != null;
            portraitBottom.gameObject.SetActive(showBottom);
            if (showBottom)
                portraitBottom.sprite = line.bottomSprite;
        }
    }

    void SetPortrait(Image portrait, Sprite sprite)
    {
        if (portrait == null)
            return;

        bool show = sprite != null;
        portrait.gameObject.SetActive(show);
        if (show)
            portrait.sprite = sprite;
    }

    void StartBgm()
    {
        if (bgmAudioSource == null)
            return;

        if (bgmClip != null)
            bgmAudioSource.clip = bgmClip;

        if (bgmAudioSource.clip == null)
            return;

        bgmAudioSource.loop = true;
        bgmAudioSource.volume = 0f;
        bgmAudioSource.Play();
        StartCoroutine(FadeBgm(bgmTargetVolume, bgmFadeInDuration));
    }

    IEnumerator FadeBgm(float targetVolume, float duration)
    {
        if (bgmAudioSource == null)
            yield break;

        float startVolume = bgmAudioSource.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            bgmAudioSource.volume = Mathf.Lerp(startVolume, targetVolume, duration <= 0f ? 1f : t / duration);
            yield return null;
        }
        bgmAudioSource.volume = targetVolume;

        if (targetVolume <= 0f)
            bgmAudioSource.Stop();
    }

    IEnumerator Fade(float fromAlpha, float toAlpha, float duration, bool unlockRaycast = false)
    {
        if (fadeImage == null)
            yield break;

        Color c = fadeImage.color;
        fadeImage.raycastTarget = true;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(fromAlpha, toAlpha, duration <= 0f ? 1f : t / duration);
            fadeImage.color = new Color(c.r, c.g, c.b, a);
            yield return null;
        }
        fadeImage.color = new Color(c.r, c.g, c.b, toAlpha);

        if (unlockRaycast)
            fadeImage.raycastTarget = false;
    }

    Sprite GetKakekSprite(KakekExpression expression)
    {
        switch (expression)
        {
            case KakekExpression.Lelah:    return kakekLelahSprite != null ? kakekLelahSprite : kakekSprite;
            case KakekExpression.Khawatir: return kakekKhawatirSprite != null ? kakekKhawatirSprite : kakekSprite;
            case KakekExpression.Bingung:  return kakekBingungSprite != null ? kakekBingungSprite : kakekSprite;
            case KakekExpression.Kecewa:   return kakekKecewaSprite != null ? kakekKecewaSprite : kakekSprite;
            default:                       return kakekSprite;
        }
    }

    void BuildDialogue()
    {
        // BG_Gersang_Siang: ladang cabai gersang siang hari
        Sprite bgKebun = gersangSiangBg;
        // BG_Meja_Rakit: meja perakitan sensor (fallback ke kebun jika belum ada asetnya)
        Sprite bgMeja = mejaRakitBg != null ? mejaRakitBg : gersangSiangBg;

        // ============ BG_Gersang_Siang - Kedatangan Rian ============

        // DG_001 - Layar terbuka dari hitam (fade-in), kamera POV first-person Rian
        AddLine("Rian", "Hah... akhirnya sampai juga di kampung halaman Kakek setelah perjalanan jauh dari kampus. Udara pedesaan memang paling terbaik!", bgKebun);

        // DG_002 - Camera pan menyorot tanaman cabai yang layu
        AddLine("Rian", "Tapi... lho? Kok ladang cabai Kakek kelihatan gersang sekali? Daun-daunnya sampai menguning lemas begini...", bgKebun);

        // DG_003 - Trigger: Kakek (Lelah) berjalan masuk ke tengah layar, menatap ke arah kamera
        AddLine("Kakek", "Aduh... pinggang Kakek rasanya mau patah, Rian... Cuaca sekarang makin tidak menentu. Lebih dari 444.000 hektar lahan pertanian di Indonesia rusak akibat banjir dan kemarau ekstrem beberapa tahun terakhir ini. Lahan cabai kita juga terkena dampaknya...",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Lelah));

        // DG_004
        AddLine("Rian", "Kakek! Rian pulang, Kek! Kakek jangan dipaksakan kalau memang fisik sudah kelelahan. Istirahat dulu di saung, biar Rian yang bantu urus!",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Lelah));

        // DG_005 - Kakek (Khawatir)
        AddLine("Kakek", "Eh, Rian? Kamu sudah pulang, Cu? Tapi merawat lahan cabai di era krisis iklim ini sulit. Selama ini Kakek cuma bertani pakai intuisi, perasaan, dan tebakan saja. Memangnya ilmu komputermu bisa dipakai mencangkul?",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Khawatir));

        // DG_006 - Data ilmiah: kenaikan suhu 1 derajat Celsius = produktivitas turun hingga 3,85%
        AddLine("Rian", "Justru itu, Kek! Bertani dengan intuisi tradisional kini menghadapi ancaman besar. Berdasarkan data ilmiah, kenaikan suhu udara hanya sebesar 1 derajat Celsius saja dapat menurunkan produktivitas padi dan hortikultura di Indonesia hingga 3,85%! Kita butuh pendekatan berbasis data!",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Khawatir));

        // DG_007 - Kakek (Bingung)
        AddLine("Kakek", "Turun sampai hampir empat persen hanya karena beda satu derajat saja? Astaga... Lalu bagaimana caramu membaca suhu dan tanah sekecil itu?",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Bingung));

        // DG_008 - Cross-fade ke scene perakitan sensor terjadi pada baris berikutnya
        AddLine("Rian", "Rian sudah membawa perangkat Internet of Things (IoT). Dengan sistem ini, kita bisa mengumpulkan data parameter lingkungan secara real-time agar pengambilan keputusan untuk menyiram atau memupuk menjadi sangat presisi!",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Bingung));

        // ============ BG_Meja_Rakit - Fase DIY perakitan sensor ============

        // DG_009 - Sprite_NodeMCU (tengah), Sprite_SoilMoisture (kiri), Sprite_DHT11 (kanan)
        // Catatan: mini-game rakit drag-and-drop terpisah dari prolog ini
        AddLine("Rian", "Kita rakit dulu, Kek. Ini NodeMCU ESP32 sebagai mikroprosesor pengirim data. Lalu kita pasang sensor Soil Moisture untuk membaca kadar air tanah, dan DHT11 untuk mendeteksi kelembapan udara mikro. Ini adalah fondasi utama Precision Agriculture (Pertanian Presisi)!",
            bgMeja, PortraitSlot.Center, nodeMCUSprite, soilMoistureSprite, dht11Sprite);

        // DG_010 - Sprite_RSC_Assembled (tengah), pembicara: Sistem (Narator)
        AddLine("Sistem", "Sip! Seluruh komponen Sensor IoT berhasil terpasang utuh dan siap ditancapkan ke tanah!",
            bgMeja, PortraitSlot.Center, RSCAssembledSprite);

        // ============ BG_Gersang_Siang - Diskusi biaya & perkenalan RSC ============

        // DG_011
        AddLine("Kakek", "Tapi Rian, Kakek dengar biaya awal untuk membeli teknologi pertanian pintar itu sangat mahal dan sulit dijangkau petani kecil seperti kita yang lahannya terbatas. Apa alat kecil ini bisa menyiram dan memupuk sawah sendiri?",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Bingung));

        // DG_012 - Plot twist + tawa ringan Rian (SFX_Button_Hover)
        AddLine("Rian", "Hahaha! Tentu saja alat ini tidak bisa mengeksekusi sendiri, Kek! Sekitar 70% petani kita memang mengalami kendala biaya teknologi, makanya Rian merancang ini sebagai perangkat mandiri berbiaya rendah dengan memanfaatkan suku cadang lokal yang ramah lingkungan!",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Bingung));

        // DG_013 - Kakek (Kecewa / menghela napas berat)
        AddLine("Kakek", "Lho... lalu bagaimana cara kita memberikan air dan pupuk tanpa perlu memikul ember lagi?",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Kecewa));

        // DG_014 - Sprite_RSC_Physical_Hand (bawah) + SFX_RSC_Boot_Up
        AddLine("Rian", "Rian sudah memasang katup solenoid otomatis di pipa air dan dispenser pupuk cair lahan kita. Pengendali utamanya adalah alat fisik di tangan Rian ini: RSC (Rapid Soil Controller)! Alat ini menerapkan asas Climate Smart Agriculture (CSA) untuk memulihkan nutrisi tanah Kakek secara instan.",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Kecewa), right:RSCHandSprite, sfx:sfxRSCBoot);

        // DG_015
        AddLine("Kakek", "R-RSC? Alat kotak abu-abu yang ada layar menyalanya ini, Cu? Bagaimana cara pakainya?",
            bgKebun, PortraitSlot.Left, left:GetKakekSprite(KakekExpression.Bingung), right:RSCHandSprite);

        // DG_016 - Data: hemat air & pupuk 40%, panen +35%, tema HOLOGY 9.0 "Bloom Beyond"
        AddLine("Rian", "Dengan algoritma presisi alat ini, kita bisa menghemat pemborosan air dan pupuk hingga 40%, sekaligus meningkatkan produktivitas hasil panen hingga 35%! Ini saatnya pertanian Kakek berkembang melampaui batas tradisional - Bloom Beyond: Where Ideas Take Root and Reach Further!",
            bgKebun, PortraitSlot.Center, left:GetKakekSprite(KakekExpression.Bingung), right:RSCHandSprite);

        // DG_017 - Panel grid RSC berkedip: "Awaiting Calibration / Input Code..."
        AddLine("Rian", "Namun karena alat ini masih prototipe ilmiah, Rian harus menyelaraskan frekuensi sinyal sensor dengan memecahkan kode matematika tanah (The Soil Code) pada panel grid RSC ini agar katup air dan pupuknya terbuka dengan dosis yang sangat presisi!",
            bgKebun, PortraitSlot.Center, left:GetKakekSprite(KakekExpression.Khawatir), right:RSCHandSprite);

        // DG_018 - SFX_RSC_Zoom_In, lalu pindah ke scene Hari Pertama (The Soil Code)
        AddLine("Rian", "Kakek tenang saja, biar Rian yang kalibrasi langsung dari alat RSC ini! Kita mulai dari Hari Pertama (Day 1) ya!",
            bgKebun, PortraitSlot.Center, left:GetKakekSprite(KakekExpression.Khawatir), right:RSCHandSprite, sfx:sfxRSCZoom);
    }

    void AddLine(string name, string text, Sprite bg = null, PortraitSlot slot = PortraitSlot.None,
                 Sprite center = null, Sprite left = null, Sprite right = null, Sprite bottom = null,
                 Sprite bubble = null, AudioClip sfx = null)
    {
        DialogueLine newLine = new DialogueLine();
        newLine.characterName = name;
        newLine.dialogue = text;
        newLine.backgroundSprite = bg;
        newLine.portraitSlot = slot;
        newLine.centerSprite = center;
        newLine.leftSprite = left;
        newLine.rightSprite = right;
        newLine.bottomSprite = bottom;
        newLine.bubbleSprite = bubble;
        newLine.soundEffect = sfx;
        lines.Add(newLine);
    }

    public bool IsFinished()
    {
        return isEnd;
    }

// #if UNITY_EDITOR
//     [ContextMenu("Generate UI Structure")]
//     public void GenerateUI()
//     {
//         // 1. Canvas (pakai canvas dengan children terbanyak supaya tidak membuat duplikat)
//         Canvas canvas = null;
//         int bestChildren = -1;
//         foreach (Canvas c in FindObjectsOfType<Canvas>())
//         {
//             if (c.transform.childCount > bestChildren)
//             {
//                 bestChildren = c.transform.childCount;
//                 canvas = c;
//             }
//         }
//         if (canvas == null)
//         {
//             GameObject canvasGo = new GameObject("Canvas");
//             canvas = canvasGo.AddComponent<Canvas>();
//             canvas.renderMode = RenderMode.ScreenSpaceOverlay;
//             CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
//             scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
//             scaler.referenceResolution = new Vector2(1920, 1080);
//             canvasGo.AddComponent<GraphicRaycaster>();
//             UnityEditor.Undo.RegisterCreatedObjectUndo(canvasGo, "Create Canvas");
//         }

//         // 2. EventSystem
//         if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
//         {
//             GameObject esGo = new GameObject("EventSystem");
//             esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
//             esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
//             UnityEditor.Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
//         }

//         // 3. Background
//         GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
//         bgGo.transform.SetParent(canvas.transform, false);
//         RectTransform bgRt = bgGo.GetComponent<RectTransform>();
//         bgRt.anchorMin = Vector2.zero;
//         bgRt.anchorMax = Vector2.one;
//         bgRt.sizeDelta = Vector2.zero;
//         backgroundImage = bgGo.GetComponent<Image>();
//         backgroundImage.color = Color.black;

//         Sprite fallbackBg = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Background/background_final.png");
//         if (fallbackBg != null) backgroundImage.sprite = fallbackBg;

//         // 4. Dialogue Group
//         GameObject groupGo = new GameObject("Dialogue Group", typeof(RectTransform));
//         groupGo.transform.SetParent(canvas.transform, false);
//         RectTransform groupRt = groupGo.GetComponent<RectTransform>();
//         groupRt.anchorMin = new Vector2(0f, 0f);
//         groupRt.anchorMax = new Vector2(1f, 0f);
//         groupRt.pivot = new Vector2(0.5f, 0f);
//         groupRt.anchoredPosition = new Vector2(0, 50);
//         groupRt.sizeDelta = new Vector2(-200, 250);
//         dialogueGroup = groupGo;

//         // 5. Bubble Image (klik untuk lanjut dialog)
//         GameObject bubbleGo = new GameObject("Bubble Image", typeof(RectTransform), typeof(Image));
//         bubbleGo.transform.SetParent(groupRt, false);
//         RectTransform bubbleRt = bubbleGo.GetComponent<RectTransform>();
//         bubbleRt.anchorMin = Vector2.zero;
//         bubbleRt.anchorMax = Vector2.one;
//         bubbleRt.sizeDelta = Vector2.zero;
//         bubbleImage = bubbleGo.GetComponent<Image>();
//         bubbleImage.color = new Color(0f, 0f, 0f, 0.8f);

//         Button bubbleBtn = bubbleGo.AddComponent<Button>();
//         UnityEditor.Events.UnityEventTools.AddPersistentListener(bubbleBtn.onClick, OnInputReceived);

//         // 6. Portrait Left
//         GameObject leftGo = new GameObject("Portrait Left", typeof(RectTransform), typeof(Image), typeof(PortraitAnimator));
//         leftGo.transform.SetParent(groupRt, false);
//         RectTransform leftRt = leftGo.GetComponent<RectTransform>();
//         leftRt.anchorMin = new Vector2(0, 0);
//         leftRt.anchorMax = new Vector2(0, 0);
//         leftRt.pivot = new Vector2(0.5f, 0);
//         leftRt.anchoredPosition = new Vector2(100, 250);
//         leftRt.sizeDelta = new Vector2(250, 250);
//         portraitLeft = leftGo.GetComponent<Image>();
//         leftAnimator = leftGo.GetComponent<PortraitAnimator>();

//         // 7. Portrait Right
//         GameObject rightGo = new GameObject("Portrait Right", typeof(RectTransform), typeof(Image), typeof(PortraitAnimator));
//         rightGo.transform.SetParent(groupRt, false);
//         RectTransform rightRt = rightGo.GetComponent<RectTransform>();
//         rightRt.anchorMin = new Vector2(1, 0);
//         rightRt.anchorMax = new Vector2(1, 0);
//         rightRt.pivot = new Vector2(0.5f, 0);
//         rightRt.anchoredPosition = new Vector2(-100, 250);
//         rightRt.sizeDelta = new Vector2(250, 250);
//         portraitRight = rightGo.GetComponent<Image>();
//         rightAnimator = rightGo.GetComponent<PortraitAnimator>();

//         // 8. Portrait Center (Kakek)
//         GameObject centerGo = new GameObject("Portrait Center (Kakek)", typeof(RectTransform), typeof(Image), typeof(PortraitAnimator));
//         centerGo.transform.SetParent(groupRt, false);
//         RectTransform centerRt = centerGo.GetComponent<RectTransform>();
//         centerRt.anchorMin = new Vector2(0.5f, 0f);
//         centerRt.anchorMax = new Vector2(0.5f, 0f);
//         centerRt.pivot = new Vector2(0.5f, 0f);
//         centerRt.anchoredPosition = new Vector2(0f, 270f);
//         centerRt.sizeDelta = new Vector2(500f, 500f);
//         portraitCenter = centerGo.GetComponent<Image>();
//         centerAnimator = centerGo.GetComponent<PortraitAnimator>();

//         // 9. Portrait Bottom (RSC di tangan Rian)
//         GameObject bottomGo = new GameObject("Portrait Bottom (RSC)", typeof(RectTransform), typeof(Image));
//         bottomGo.transform.SetParent(groupRt, false);
//         RectTransform bottomRt = bottomGo.GetComponent<RectTransform>();
//         bottomRt.anchorMin = new Vector2(1f, 0f);
//         bottomRt.anchorMax = new Vector2(1f, 0f);
//         bottomRt.pivot = new Vector2(0.5f, 0f);
//         bottomRt.anchoredPosition = new Vector2(-160f, 210f);
//         bottomRt.sizeDelta = new Vector2(280f, 280f);
//         portraitBottom = bottomGo.GetComponent<Image>();

//         // 10. Text Container
//         GameObject containerGo = new GameObject("Text Container", typeof(RectTransform));
//         containerGo.transform.SetParent(groupRt, false);
//         RectTransform containerRt = containerGo.GetComponent<RectTransform>();
//         containerRt.anchorMin = Vector2.zero;
//         containerRt.anchorMax = Vector2.one;
//         containerRt.sizeDelta = new Vector2(-100, -60);
//         textContainer = containerRt;

//         // 11. Name Text
//         GameObject nameGo = new GameObject("Name Text", typeof(RectTransform), typeof(TextMeshProUGUI));
//         nameGo.transform.SetParent(containerRt, false);
//         RectTransform nameRt = nameGo.GetComponent<RectTransform>();
//         nameRt.anchorMin = new Vector2(0, 1);
//         nameRt.anchorMax = new Vector2(0, 1);
//         nameRt.pivot = new Vector2(0, 1);
//         nameRt.anchoredPosition = new Vector2(20, -10);
//         nameRt.sizeDelta = new Vector2(300, 50);
//         nameText = nameGo.GetComponent<TextMeshProUGUI>();
//         nameText.fontSize = 32;
//         nameText.fontStyle = FontStyles.Bold;
//         nameText.text = "Rian";

//         // 12. Dialogue Text
//         GameObject dialGo = new GameObject("Dialogue Text", typeof(RectTransform), typeof(TextMeshProUGUI));
//         dialGo.transform.SetParent(containerRt, false);
//         RectTransform dialRt = dialGo.GetComponent<RectTransform>();
//         dialRt.anchorMin = Vector2.zero;
//         dialRt.anchorMax = Vector2.one;
//         dialRt.pivot = new Vector2(0.5f, 0.5f);
//         dialRt.offsetMin = new Vector2(20, 20);
//         dialRt.offsetMax = new Vector2(-20, -60);
//         dialogueText = dialGo.GetComponent<TextMeshProUGUI>();
//         dialogueText.fontSize = 24;
//         dialogueText.text = "Halo...";

//         // 13. Fade Overlay (layer paling atas, hitam penuh)
//         GameObject fadeGo = new GameObject("Fade Overlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
//         fadeGo.transform.SetParent(canvas.transform, false);
//         RectTransform fadeRt = fadeGo.GetComponent<RectTransform>();
//         fadeRt.anchorMin = Vector2.zero;
//         fadeRt.anchorMax = Vector2.one;
//         fadeRt.sizeDelta = Vector2.zero;
//         Canvas fadeCanvas = fadeGo.GetComponent<Canvas>();
//         fadeCanvas.overrideSorting = true;
//         fadeCanvas.sortingOrder = 100;
//         fadeImage = fadeGo.GetComponent<Image>();
//         fadeImage.color = Color.black;
//         fadeImage.raycastTarget = true;

//         // 14. BGM AudioSource
//         if (bgmAudioSource == null)
//         {
//             GameObject bgmGo = new GameObject("Prologue BGM", typeof(AudioSource));
//             bgmAudioSource = bgmGo.GetComponent<AudioSource>();
//             bgmAudioSource.playOnAwake = false;
//             bgmAudioSource.loop = true;
//             bgmAudioSource.spatialBlend = 0f;
//             UnityEditor.Undo.RegisterCreatedObjectUndo(bgmGo, "Create BGM");
//         }

//         // 15. Auto-assign aset yang tersedia di project
//         kakekSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Arts/Kakek/Kakek.png");
//         if (kakekSprite != null && portraitCenter != null)
//             portraitCenter.sprite = kakekSprite;

//         normalBubbleSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Arts/Chat box/Chat box.png");
//         RSCHandSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Arts/RSC/RSC.png");

//         // Font TMP default
//         TMP_FontAsset fontAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
//         if (fontAsset != null)
//         {
//             nameText.font = fontAsset;
//             dialogueText.font = fontAsset;
//         }

//         // Register Undos
//         UnityEditor.Undo.RegisterCreatedObjectUndo(bgGo, "Create BG");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(groupGo, "Create Group");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(leftGo, "Create Left");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(rightGo, "Create Right");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(centerGo, "Create Center");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(bottomGo, "Create Bottom");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(containerGo, "Create Container");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(nameGo, "Create Name");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(dialGo, "Create Dial");
//         UnityEditor.Undo.RegisterCreatedObjectUndo(fadeGo, "Create Fade");

//         UnityEditor.EditorUtility.SetDirty(this);
//         Debug.Log("UI Structure successfully generated! Save your scene.");
//     }
// #endif
}
