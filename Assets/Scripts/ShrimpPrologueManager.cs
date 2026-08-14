using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[System.Serializable]
public class DialogueLine
{
    public string characterName;
    [TextArea(3, 10)]
    public string dialogue;
    public Sprite backgroundSprite;
    public Sprite characterSprite;
    public Sprite bubbleSprite;
    public AudioClip soundEffect;
}

public class ShrimpPrologueManager : MonoBehaviour
{
    public static ShrimpPrologueManager instance;

    [Header("Scene Transition")]
    [Tooltip("The name of the scene to load after the prologue finishes.")]
    public string nextSceneName = "Main";

    [Header("UI Components - Text")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dialogueText;

    [Header("UI Components - Images")]
    public Image backgroundImage;
    public Image portraitLeft;
    public Image portraitRight;

    [Header("Character Animators")]
    public PortraitAnimator shrimpAnimator; // Animator for the Shrimp (left side)
    public PortraitAnimator waifuAnimator;  // Animator for the Waifu (right side)

    [Header("Dialogue Layout & Animation")]
    public GameObject dialogueGroup;
    public Image bubbleImage;
    public RectTransform textContainer;

    [Header("Position Settings")]
    public float shrimpPositionX = 0f;
    public float waifuPositionX = 0f;
    public float centerPositionX = 0f;

    [Header("Fine Tuning")]
    [Tooltip("Offset text specifically when speaker is on the right side. Use negative (-) to slide left.")]
    public float textFlipOffset = 0f;

    private float defaultTextX;

    [Header("Typing Settings")]
    public float typingSpeed = 0.04f;

    [Header("Audio Settings")]
    public AudioSource audioSource;
    public AudioClip typingSfx;

    [Header("Story Assets - SFX")]
    public AudioClip splashSfx;
    public AudioClip biteSfx;
    public AudioClip windSfx;

    [Header("Story Assets - Backgrounds")]
    public Sprite blackBg;
    public Sprite deepSeaBg;
    public Sprite seaSurfaceBg;
    public Sprite boatBg;

    [Header("Story Assets - Characters")]
    public Sprite shrimpSprite;
    public Sprite waifuSprite;

    [Header("Story Assets - Bubbles")]
    public Sprite normalBubbleSprite;
    public Sprite noiseBubbleSprite;

    private List<DialogueLine> lines = new List<DialogueLine>();
    private int index;
    private bool isTyping;
    private bool isEnd = false;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (textContainer != null)
        {
            defaultTextX = textContainer.anchoredPosition.x;
        }

        if (normalBubbleSprite == null && bubbleImage != null)
            normalBubbleSprite = bubbleImage.sprite;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // --- DATA DIALOG: English Translation ---
        AddLine("-", "*In a simple house on land...*", blackBg, null, noiseBubbleSprite);
        AddLine("UDANG", "Sigh... this house is so quiet. Not a single warm body around. This is truly depressing...", blackBg, shrimpSprite);
        AddLine("UDANG", "Every day it's just lying around, scrolling through social media, watching two red ants being all lovey-dovey. And me? A rusty old single guy.", blackBg, shrimpSprite);
        AddLine("UDANG", "Crazy, right? Getting older but still no wife. I'm so bored of being alone all the time.", blackBg, shrimpSprite);

        AddLine("UDANG", "But wait... Grandpa mentioned yesterday that if you want a beautiful mermaid wife, you gotta fish in the sea.", blackBg, shrimpSprite);
        AddLine("UDANG", "Fishing for a waifu? Sounds kinda weird and completely nonsensical.", blackBg, shrimpSprite);
        AddLine("UDANG", "Ah, whatever! Better than being single for life on land, might as well try my luck.", blackBg, shrimpSprite);
        AddLine("UDANG", "Alright, let's prep the fishing gear! We're heading to the harbor right now.", blackBg, shrimpSprite, null, windSfx);

        AddLine("-", "*A few moments later, at the ship dock...*", boatBg, null, noiseBubbleSprite);

        AddLine("UDANG", "Wow, the sea breeze is so refreshing. Finally made it to the dock where the ship is parked.", boatBg, shrimpSprite);
        AddLine("UDANG", "Look at the open sea... Down there, there must be lots of mermaid waifus waiting for me.", boatBg, shrimpSprite);
        AddLine("UDANG", "I'm not returning to land until I get a solid mermaid wife!", boatBg, shrimpSprite);
        AddLine("UDANG", "Let's go, time to fish for a waifu! Haaah...", boatBg, shrimpSprite, null, splashSfx);

        if (dialogueGroup != null)
        {
            dialogueGroup.SetActive(true);
            StartDialogue();
        }
        else
        {
            Debug.LogWarning("DialogueGroup is not assigned! Right-click the component and choose 'Generate UI Structure' to build it.");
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
        if (isTyping)
        {
            StopAllCoroutines();
            dialogueText.text = lines[index].dialogue;
            isTyping = false;
            StopCharacterAnimation();
        }
        else
        {
            NextLine();
        }
    }

    void StartDialogue()
    {
        index = 0;
        UpdateUI();
        StartCoroutine(TypeLine());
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
    }

    void PlayCharacterAnimation()
    {
        string currentChar = lines[index].characterName;

        if (currentChar == "UDANG" && shrimpAnimator != null)
        {
            shrimpAnimator.Play();
        }
        else if ((currentChar == "?" || currentChar == "WAIFU") && waifuAnimator != null)
        {
            waifuAnimator.Play();
        }
    }

    void StopCharacterAnimation()
    {
        if (shrimpAnimator != null)
        {
            shrimpAnimator.Stop();
        }
        if (waifuAnimator != null)
        {
            waifuAnimator.Stop();
        }
    }

    void NextLine()
    {
        if (index < lines.Count - 1)
        {
            index++;
            UpdateUI();
            StartCoroutine(TypeLine());
        }
        else
        {
            if (dialogueGroup != null)
                dialogueGroup.SetActive(false);
            isEnd = true;
            Debug.Log("Prologue Udang Selesai! Pindah Scene.");
            StartCoroutine(LoadNextSceneRoutine());
        }
    }

    IEnumerator LoadNextSceneRoutine()
    {
        yield return new WaitForSeconds(1f);
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogWarning("Next Scene Name is empty! Cannot load next scene.");
        }
    }

    void UpdateUI()
    {
        DialogueLine currentLine = lines[index];
        RectTransform groupRect = dialogueGroup != null ? dialogueGroup.GetComponent<RectTransform>() : null;
        RectTransform bubbleRect = bubbleImage != null ? bubbleImage.GetComponent<RectTransform>() : null;

        if (currentLine.soundEffect != null && audioSource != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(currentLine.soundEffect);
        }

        if (nameText != null)
        {
            nameText.text = currentLine.characterName;
            if (currentLine.characterName == "UDANG")
                nameText.color = new Color(1f, 0.4f, 0.3f); // Orange/Red for Shrimp
            else if (currentLine.characterName == "WAIFU" || currentLine.characterName == "?")
                nameText.color = Color.magenta;
            else
                nameText.color = Color.cyan;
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

        if (currentLine.characterSprite != null)
        {
            // Position characters on left (Shrimp) or right (Waifu)
            if (currentLine.characterName == "WAIFU" || currentLine.characterName == "?")
            {
                SetRightSide(currentLine, groupRect, bubbleRect);
            }
            else
            {
                SetLeftSide(currentLine, groupRect, bubbleRect);
            }
        }
        else
        {
            if (portraitLeft != null) portraitLeft.gameObject.SetActive(false);
            if (portraitRight != null) portraitRight.gameObject.SetActive(false);

            if (bubbleRect != null) bubbleRect.localScale = new Vector3(1, 1, 1);
            if (groupRect != null) groupRect.anchoredPosition = new Vector2(centerPositionX, groupRect.anchoredPosition.y);
            if (textContainer != null) textContainer.anchoredPosition = new Vector2(defaultTextX, textContainer.anchoredPosition.y);
        }
    }

    void SetRightSide(DialogueLine line, RectTransform group, RectTransform bubble)
    {
        if (portraitLeft != null) portraitLeft.gameObject.SetActive(false);
        if (portraitRight != null)
        {
            portraitRight.gameObject.SetActive(true);
            portraitRight.sprite = line.characterSprite;
        }

        if (bubble != null) bubble.localScale = new Vector3(-1, 1, 1);
        if (group != null) group.anchoredPosition = new Vector2(centerPositionX, group.anchoredPosition.y);

        if (textContainer != null)
        {
            float newX = -defaultTextX + textFlipOffset;
            textContainer.anchoredPosition = new Vector2(newX, textContainer.anchoredPosition.y);
        }
    }

    void SetLeftSide(DialogueLine line, RectTransform group, RectTransform bubble)
    {
        if (portraitLeft != null)
        {
            portraitLeft.gameObject.SetActive(true);
            portraitLeft.sprite = line.characterSprite;
        }
        if (portraitRight != null) portraitRight.gameObject.SetActive(false);

        if (bubble != null) bubble.localScale = new Vector3(1, 1, 1);
        if (group != null) group.anchoredPosition = new Vector2(centerPositionX, group.anchoredPosition.y);
        if (textContainer != null) textContainer.anchoredPosition = new Vector2(defaultTextX, textContainer.anchoredPosition.y);
    }

    void AddLine(string name, string text, Sprite bg, Sprite portrait, Sprite bubble = null, AudioClip sfx = null)
    {
        DialogueLine newLine = new DialogueLine();
        newLine.characterName = name;
        newLine.dialogue = text;
        newLine.backgroundSprite = bg;
        newLine.characterSprite = portrait;
        newLine.bubbleSprite = bubble;
        newLine.soundEffect = sfx;
        lines.Add(newLine);
    }

    public bool IsFinished()
    {
        return isEnd;
    }

#if UNITY_EDITOR
    [ContextMenu("Generate UI Structure")]
    public void GenerateUI()
    {
        // 1. Create Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("Canvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();
            UnityEditor.Undo.RegisterCreatedObjectUndo(canvasGo, "Create Canvas");
        }

        // 2. Create EventSystem
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            UnityEditor.Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        // 3. Background Image
        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(canvas.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;
        backgroundImage = bgGo.GetComponent<Image>();
        backgroundImage.color = Color.black;

        // Load default background if exists
        Sprite bgSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Background/background_final.png");
        if (bgSprite != null) backgroundImage.sprite = bgSprite;

        // 4. Dialogue Group
        GameObject groupGo = new GameObject("Dialogue Group", typeof(RectTransform));
        groupGo.transform.SetParent(canvas.transform, false);
        RectTransform groupRt = groupGo.GetComponent<RectTransform>();
        groupRt.anchorMin = new Vector2(0f, 0f);
        groupRt.anchorMax = new Vector2(1f, 0f);
        groupRt.pivot = new Vector2(0.5f, 0f);
        groupRt.anchoredPosition = new Vector2(0, 50);
        groupRt.sizeDelta = new Vector2(-200, 250);
        dialogueGroup = groupGo;

        // 5. Bubble Image
        GameObject bubbleGo = new GameObject("Bubble Image", typeof(RectTransform), typeof(Image));
        bubbleGo.transform.SetParent(groupRt, false);
        RectTransform bubbleRt = bubbleGo.GetComponent<RectTransform>();
        bubbleRt.anchorMin = Vector2.zero;
        bubbleRt.anchorMax = Vector2.one;
        bubbleRt.sizeDelta = Vector2.zero;
        bubbleImage = bubbleGo.GetComponent<Image>();
        bubbleImage.color = new Color(0f, 0f, 0f, 0.8f);

        // Add a Button component to make the entire Bubble Image clickable
        Button bubbleBtn = bubbleGo.AddComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(bubbleBtn.onClick, OnInputReceived);

        // 6. Left Portrait (Shrimp)
        GameObject leftGo = new GameObject("Portrait Left (Shrimp)", typeof(RectTransform), typeof(Image), typeof(PortraitAnimator));
        leftGo.transform.SetParent(groupRt, false);
        RectTransform leftRt = leftGo.GetComponent<RectTransform>();
        leftRt.anchorMin = new Vector2(0, 0);
        leftRt.anchorMax = new Vector2(0, 0);
        leftRt.pivot = new Vector2(0.5f, 0);
        leftRt.anchoredPosition = new Vector2(100, 250);
        leftRt.sizeDelta = new Vector2(250, 250);
        portraitLeft = leftGo.GetComponent<Image>();
        shrimpAnimator = leftGo.GetComponent<PortraitAnimator>();

        Sprite sSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Udang/Srimp no animation.png");
        if (sSprite != null) portraitLeft.sprite = sSprite;

        // 7. Right Portrait (Waifu)
        GameObject rightGo = new GameObject("Portrait Right (Waifu)", typeof(RectTransform), typeof(Image), typeof(PortraitAnimator));
        rightGo.transform.SetParent(groupRt, false);
        RectTransform rightRt = rightGo.GetComponent<RectTransform>();
        rightRt.anchorMin = new Vector2(1, 0);
        rightRt.anchorMax = new Vector2(1, 0);
        rightRt.pivot = new Vector2(0.5f, 0);
        rightRt.anchoredPosition = new Vector2(-100, 250);
        rightRt.sizeDelta = new Vector2(250, 250);
        portraitRight = rightGo.GetComponent<Image>();
        waifuAnimator = rightGo.GetComponent<PortraitAnimator>();

        Sprite wSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Duyung/Berenang_/DuyungBerenang_0000.png");
        if (wSprite != null) portraitRight.sprite = wSprite;

        // 8. Text Container
        GameObject containerGo = new GameObject("Text Container", typeof(RectTransform));
        containerGo.transform.SetParent(groupRt, false);
        RectTransform containerRt = containerGo.GetComponent<RectTransform>();
        containerRt.anchorMin = Vector2.zero;
        containerRt.anchorMax = Vector2.one;
        containerRt.sizeDelta = new Vector2(-100, -60);
        textContainer = containerRt;

        // 9. Name Text
        GameObject nameGo = new GameObject("Name Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameGo.transform.SetParent(containerRt, false);
        RectTransform nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0, 1);
        nameRt.anchorMax = new Vector2(0, 1);
        nameRt.pivot = new Vector2(0, 1);
        nameRt.anchoredPosition = new Vector2(20, -10);
        nameRt.sizeDelta = new Vector2(300, 50);
        nameText = nameGo.GetComponent<TextMeshProUGUI>();
        nameText.fontSize = 32;
        nameText.fontStyle = FontStyles.Bold;
        nameText.text = "UDANG";

        // 10. Dialogue Text
        GameObject dialGo = new GameObject("Dialogue Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        dialGo.transform.SetParent(containerRt, false);
        RectTransform dialRt = dialGo.GetComponent<RectTransform>();
        dialRt.anchorMin = Vector2.zero;
        dialRt.anchorMax = Vector2.one;
        dialRt.pivot = new Vector2(0.5f, 0.5f);
        dialRt.offsetMin = new Vector2(20, 20);
        dialRt.offsetMax = new Vector2(-20, -60);
        dialogueText = dialGo.GetComponent<TextMeshProUGUI>();
        dialogueText.fontSize = 24;
        dialogueText.text = "Hello...";

        // Set references for Dialogue Line asset paths
        shrimpSprite = sSprite;
        waifuSprite = wSprite;
        deepSeaBg = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Background/Surface Sea/layer 5.png");
        boatBg = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Background/background_final.png");
        blackBg = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Main/Arts/Background/background test.png");

        // Try to assign LiberationSans SDF font
        TMP_FontAsset fontAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fontAsset != null)
        {
            nameText.font = fontAsset;
            dialogueText.font = fontAsset;
        }

        // Register Undos
        UnityEditor.Undo.RegisterCreatedObjectUndo(bgGo, "Create BG");
        UnityEditor.Undo.RegisterCreatedObjectUndo(groupGo, "Create Group");
        UnityEditor.Undo.RegisterCreatedObjectUndo(leftGo, "Create Left");
        UnityEditor.Undo.RegisterCreatedObjectUndo(rightGo, "Create Right");
        UnityEditor.Undo.RegisterCreatedObjectUndo(containerGo, "Create Container");
        UnityEditor.Undo.RegisterCreatedObjectUndo(nameGo, "Create Name");
        UnityEditor.Undo.RegisterCreatedObjectUndo(dialGo, "Create Dial");

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log("UI Structure successfully generated! Save your scene.");
    }
#endif
}
