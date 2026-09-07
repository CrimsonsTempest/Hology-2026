using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Orchestrates the whole "day in the game" flow around the AZX minigame.
///
///   1. Scene start: a background image + "Press Space to Continue".
///   2. SPACE -> AZX_Minigame_Canvas activates and slides UP from the bottom (DOTween).
///   3. After a delay the grid activates too and slides up from the bottom.
///   4. A Plants-vs-Zombies style countdown plays (default "3, 2, 1, GO!").
///   5. The round is really started (AZXGameController.StartGame).
///   6. Game over -> the game-over panel slides in from the top.
///   7. Continue -> a DIFFERENT full-screen background shows for several seconds,
///      then the day advances (saved) and the ChangeDay (sun/moon) animation runs.
///   8. Back to step 1 for the new day.
/// </summary>
public class LifeController : MonoBehaviour
{


    public static LifeController Instance {get; private set;}


    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            return;
        }
        else
        {
            Destroy(this);
        }
    }
    // =====================================================================
    //  Save data (kept from the original controller)
    // =====================================================================

    public PlayerStatsData Data;

    [SerializeField]
    private TextMeshProUGUI DayText;

    [SerializeField]
    private AZXGameController minigameController;

    // =====================================================================
    //  Intro screen (background + "Press Space to Continue")
    // =====================================================================

    [Header("Intro Screen")]
    [Tooltip("Full-screen overlay: background + prompt. A minimal one is auto-built if left empty.")]
    public CanvasGroup introCanvas;

    [Tooltip("The 'Press Space to Continue' label (gets a soft blinking pulse).")]
    public TextMeshProUGUI pressSpaceText;

    public RectTransform slideGroup1;
    public RectTransform setactivegroup;

    public GameObject RCSimage;
    public GameObject RCSimage2;



    // =====================================================================
    //  Dynamic Background Plot
    // =====================================================================



    [Header("Dynamic Background Plot")]
    public Image backgroundImage;
    public List<Sprite> backgroundImages;
    public float afterRcsWait = 3f;
    public float fadeDuration = 0.5f;





    // =====================================================================
    //  Minigame canvas / grid
    // =====================================================================

    [Header("Minigame UI")]
    [Tooltip("AZX_Minigame_Canvas root. Slid in from below when the player presses Space.")]
    public RectTransform minigameCanvasRoot;

    [Tooltip("GridContainer. Hidden until gridDelay seconds after the canvas arrives, then slides in.")]
    public RectTransform gridContainerRoot;

    [Tooltip("Big centre label used by the 3, 2, 1, GO! countdown.")]
    public TextMeshProUGUI countdownText;

    public RectTransform TasksToThrow;

    // =====================================================================
    //  Next day
    // =====================================================================

    [Header("Next Day")]
    [Tooltip("'Continue' button on the game-over panel. Auto-created if left empty.")]
    public Button continueButton;

    [Tooltip("Full-screen day transition shown after the round ends.")]
    public GameObject changeDayBackground;

    [Tooltip("Optional Sun visual shown during the ChangeDay animation.")]
    public GameObject sunObject;

    [Tooltip("Optional Moon visual shown during the ChangeDay animation.")]
    public GameObject moonObject;

    // =====================================================================
    //  Timing / tuning
    // =====================================================================

    [Header("Timing (seconds)")]
    public float introFadeDuration = 0.4f;
    public float canvasSlideDuration = 2;
    public float gridDelay = 3f;
    public float gridSlideDuration = 0.6f;
    public float panelSlideDuration = 0.5f;
    public float countdownStepDuration = 1f;
    public float slideDuration = 1f;
    public float CanvasOffsetMultiplier = 2f;
    
    [Tooltip("Wait Seconds After Animation done before going to next day")]
    public float changeDayAnimationWait = 3f;

    [Header("Countdown")]
    [Tooltip("Phrases shown one after another, Plants-vs-Zombies style.")]
    public string[] countdownSteps = { "3", "2", "1", "GO!" };


    // =====================================================================
    //  Refrences to other scripts
    // =====================================================================

    ScoreController scoreController;



    // =====================================================================
    //  Runtime state
    // =====================================================================

    public enum FlowState
    {
        Intro,           // intro background + "Press Space" prompt
        CanvasSlidingIn, // minigame canvas sliding up from below
        GridDelayed,     // paused before the grid appears
        GridSlidingIn,   // grid sliding up from below
        Countdown,       // 3, 2, 1, GO!
        Playing,         // round is live
        GameOver,        // waits for Continue
        DayTransition,   // different background before the next day
        Changing         // ChangeDay (sun/moon) animation running
    }

    public FlowState State { get; private set; } = FlowState.Intro;

    private Coroutine flowRoutine;
    private Tween promptPulseTween;
    // =====================================================================
    //  Unity lifecycle
    // =====================================================================

    private void Start()
    {
        if (PlayerStatsDataManager.instance != null)
        {
            PlayerStatsDataManager.instance.LoadData();
            Data = PlayerStatsDataManager.instance.Playerdata;
        }
        LoadDayUI();

        //check if story mode and day is 4, go to epilogue scene

        if (GameModeManager.Instance.IsStoryMode() && Data.DayStory >= 4)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Epilogue");
        }
        
        updateBackground();

        EnsureReferences();
        BuildIntroCanvasFallback();
        BuildDayChangeBackgroundFallback();
        BuildContinueButtonFallback();

        if (minigameController != null)
        {
            minigameController.autoStartOnStart = false; // the flow below starts the round
            minigameController.GameOver += OnMinigameOver;
        }

        // Default UI state: intro on, everything else hidden.
        if (minigameCanvasRoot != null) minigameCanvasRoot.gameObject.SetActive(false);
        if (gridContainerRoot != null) gridContainerRoot.gameObject.SetActive(false);
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(false);
            //continueButton.onClick.AddListener(OnContinuePressed);
        }
        if (changeDayBackground != null) changeDayBackground.SetActive(false);
        if (sunObject != null) sunObject.SetActive(false);
        if (moonObject != null) moonObject.SetActive(false);

        if (introCanvas != null)
        {
            introCanvas.alpha = 1f;
            introCanvas.gameObject.SetActive(true);
            StartPromptPulse();
        }

        State = FlowState.Intro;
        YButtonStartingPoint = buttonPointer.anchoredPosition.y;
    }

    private void Update()
    {
        if (State == FlowState.Intro)
        {
#if ENABLE_INPUT_SYSTEM
            if (KeyboardController.Instance != null &&
                KeyboardController.Instance.IsKeyPressed("Space"))
                StartFlow();
#else
            if (Input.GetKeyDown(KeyCode.Space)) StartFlow();
#endif
        }


        

    }

    private void OnDisable()
    {
        if (minigameController != null) minigameController.GameOver -= OnMinigameOver;
        StopPromptPulse();
    }

    // =====================================================================
    //  Reference helpers (graceful when the scene is not fully wired yet)
    // =====================================================================

    private void EnsureReferences()
    {
        if (minigameCanvasRoot == null && minigameController != null && minigameController.gameOverPanel != null)
        {
            Canvas canvas = minigameController.gameOverPanel.transform.root.GetComponent<Canvas>();
            if (canvas != null) minigameCanvasRoot = canvas.transform as RectTransform;
        }

        if (gridContainerRoot == null && minigameCanvasRoot != null)
            gridContainerRoot = minigameCanvasRoot.Find("GridContainer") as RectTransform;

        if (countdownText == null && minigameCanvasRoot != null)
        {
            TextMeshProUGUI found = minigameCanvasRoot.Find("CountdownText")?.GetComponent<TextMeshProUGUI>();
            if (found != null) countdownText = found;
        }

        if (introCanvas == null)
        {
            foreach (CanvasGroup cg in FindObjectsOfType<CanvasGroup>(true))
            {
                if (cg.name == "IntroScreen_Overlay") { introCanvas = cg; break; }
            }
        }

        if (pressSpaceText == null && introCanvas != null)
        {
            TextMeshProUGUI found = introCanvas.GetComponentInChildren<TextMeshProUGUI>(true);
            if (found != null) pressSpaceText = found;
        }
    }

    /// <summary>Creates a minimal intro overlay when the scene doesn't provide one yet.</summary>
    private void BuildIntroCanvasFallback()
    {
        if (introCanvas != null) return;

        GameObject overlay = new GameObject("IntroScreen_Overlay");
        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.sortingOrder = 100;
        CanvasScaler scaler = overlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        CanvasGroup group = overlay.AddComponent<CanvasGroup>();

        // Background image (replace with art in the Inspector if desired).
        CreateFullScreenImage(overlay.transform, "IntroBackground", new Color(0.04f, 0.08f, 0.12f, 1f));

        // "Press Space to Continue" prompt.
        RectTransform promptRt = new GameObject("PressSpaceText", typeof(RectTransform)).GetComponent<RectTransform>();
        promptRt.SetParent(overlay.transform, false);
        promptRt.anchorMin = new Vector2(0.5f, 0f);
        promptRt.anchorMax = new Vector2(0.5f, 0f);
        promptRt.pivot = new Vector2(0.5f, 0f);
        promptRt.anchoredPosition = new Vector2(0f, 160f);
        promptRt.sizeDelta = new Vector2(1200f, 110f);
        TextMeshProUGUI label = promptRt.gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
        label.text = "Press Space to Continue";
        label.fontSize = 52;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;

        introCanvas = group;
        pressSpaceText = label;
    }

    /// <summary>Creates the separate full-screen "next day" background when missing.</summary>
    private void BuildDayChangeBackgroundFallback()
    {
        if (changeDayBackground != null) return;

        GameObject overlay = new GameObject("DayChange_Overlay");
        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.sortingOrder = 90;
        CanvasScaler scaler = overlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        CreateFullScreenImage(overlay.transform, "DayChangeBackground", new Color(0.20f, 0.10f, 0.06f, 1f));
        changeDayBackground = overlay;
        changeDayBackground.SetActive(false);
    }

    /// <summary>Creates a default Continue button under the game-over panel when missing.</summary>
    private void BuildContinueButtonFallback()
    {
        if (continueButton != null) return;
        if (minigameController == null || minigameController.gameOverPanel == null) return;

        Transform existing = minigameController.gameOverPanel.transform.Find("ContinueButton");
        if (existing != null) { continueButton = existing.GetComponent<Button>(); return; }

        GameObject go = new GameObject("ContinueButton", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(minigameController.gameOverPanel.transform, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 80f);
        rt.sizeDelta = new Vector2(340f, 90f);

        Image image = go.AddComponent<Image>();
        image.color = new Color(0.16f, 0.50f, 0.20f, 1f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;

        GameObject labelGo = new GameObject("Text", typeof(RectTransform));
        labelGo.transform.SetParent(rt, false);
        RectTransform lrt = (RectTransform)labelGo.transform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        TextMeshProUGUI label = labelGo.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
        label.text = "Continue to Next Day";
        label.fontSize = 34;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;

        continueButton = button;
        continueButton.gameObject.SetActive(false);
    }

    private GameObject CreateFullScreenImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    // =====================================================================
    //  Intro, canvas, grid, countdown flow
    // =====================================================================

    /// <summary>Starts the intro -> canvas -> grid -> countdown -> play sequence.</summary>
    public void StartFlow()
    {
        if (flowRoutine != null) return;
        if (State != FlowState.Intro) return;
        State = FlowState.CanvasSlidingIn;
        flowRoutine = StartCoroutine(RunFlow());
    }

    private int clickCount = 0;
    private bool allowThrow = false;

    int[] buttonpos = { 60, 0, 240 ,120};
    [SerializeField]  RectTransform button;
    
    Tween buttonTween;
     public void PressRSC()
    {
    buttonTween?.Kill();
        clickCount++;

        //show moist, light and ,ph

        switch(clickCount){

            case 1:
            //metricsMoist.fillAmount =ScoreController.Instance.goalConfig.dayPlantStats.moist;
            setRCSMetrics(metricsMoist);
            //show moist
            break;


            case 2:
            //show light

            //metricsLight.fillAmount =ScoreController.Instance.goalConfig.dayPlantStats.light;
            setRCSMetrics(metricsLight);
            break;


            case 3:
            //show ph
            
            //resetRCSMetrics();
            //metricsPH.fillAmount =ScoreController.Instance.goalConfig.dayPlantStats.ph/14;
            //metricsPH.DOFillAmount(ScoreController.Instance.goalConfig.dayPlantStats.ph/14,0.5f);

            setRCSMetrics(metricsPH);

            allowThrow = true;
            stopButtonPointer();
            buttonPointer.gameObject.SetActive(false);
            break;


            default:
            return;
            
        }
        button.localRotation = Quaternion.Euler(0, 0,buttonpos[clickCount-1]);
        buttonTween= button.DOLocalRotate(new Vector3(0, 0, buttonpos[clickCount % 4]), 0.5f);
        // if (clickCount >= 3)
        // {
        //     allowThrow = true;
        //     //button.localRotation = Quaternion.Euler(0, 0, buttonpos[clickCount % 4]);
        // }
        
    }

    private void resetButtonRCS()
    {
        if(button != null )button.localRotation = Quaternion.Euler(0, 0, buttonpos[0]);
        allowThrow=false;
        clickCount=0;
        resetRCSMetrics(instantly: true);
        stopButtonPointer();
    }


    public Image metricsLight;
    public Image metricsMoist;
    public Image metricsPH;
    public void resetRCSMetrics(Image exclude = null, bool instantly = false)
    {
        if(instantly) {
        if (metricsLight != exclude) metricsLight.fillAmount = 0;
        if (metricsMoist != exclude) metricsMoist.fillAmount = 0;
            phSetter.instance.resetPH();
        return;
        }
        else
        {
        if (metricsLight != exclude) metricsLight.DOFillAmount(0f, 0.5f);
        if (metricsMoist != exclude) metricsMoist.DOFillAmount(0f, 0.5f);
            phSetter.instance.resetPH(0.5f);
        }
    }

    public void setRCSMetrics(Image setted )
    {
        if (ReferenceEquals(metricsLight, setted)) {
            metricsLight.DOFillAmount(ScoreController.Instance.goalConfig.dayPlantStats.light, 0.5f);
            metricsMoist.DOFillAmount(0f, 0.5f);
            phSetter.instance.resetPH();


        }
        else if (ReferenceEquals(metricsMoist, setted)) {
            metricsMoist.DOFillAmount(ScoreController.Instance.goalConfig.dayPlantStats.moist, 0.5f);
            metricsLight.DOFillAmount(0f, 0.5f);
            phSetter.instance.resetPH();

        }
        else if (ReferenceEquals(metricsPH, setted)) {

            phSetter.instance.setPH(ScoreController.Instance.goalConfig.dayPlantStats.ph, 0.5f);
            metricsLight.DOFillAmount(0f, 0.5f);
            metricsMoist.DOFillAmount(0f, 0.5f);

        }
    }

    [SerializeField] public RectTransform buttonPointer;
    public float moveDistance = 2f;
    public float duration = 1f; // Time to go UP once
    public float YButtonStartingPoint;
    void moveButtonPointer()
    {
        buttonPointer.DOAnchorPosY(YButtonStartingPoint + moveDistance, duration)
                 .SetLoops(-1, LoopType.Yoyo)
                 .SetEase(Ease.InOutSine)
                 .SetLink(buttonPointer.gameObject);
    }

    void stopButtonPointer()
    {
        buttonPointer.DOKill();
        buttonPointer.gameObject.SetActive(false);
        
    }
      void startButtonPointer()
    {
        buttonPointer.anchoredPosition = new Vector2(buttonPointer.anchoredPosition.x,YButtonStartingPoint);
        buttonPointer.gameObject.SetActive(true);
        moveButtonPointer();
        
    }
    
   


    

    private IEnumerator RunFlow()
    {

        
        ScoreController.Instance.day = GameModeManager.Instance.IsStoryMode() ? PlayerStatsDataManager.instance.Playerdata.DayStory : PlayerStatsDataManager.instance.Playerdata.DayInfinite;


         // --- 0. set everything disabled before starting the flow --------------------------------------
        if (minigameCanvasRoot != null) minigameCanvasRoot.gameObject.SetActive(false);
        if (gridContainerRoot != null) gridContainerRoot.gameObject.SetActive(false);
        if (setactivegroup != null) setactivegroup.gameObject.SetActive(false);
        if (TasksToThrow != null) TasksToThrow.gameObject.SetActive(false);
        if (slideGroup1 != null) slideGroup1.gameObject.SetActive(false);
        resetButtonRCS();
        if (RCSimage != null) RCSimage.SetActive(true);
        if (RCSimage2 != null) RCSimage2.SetActive(true);
        if (phSetter.instance != null) phSetter.instance.resetPH();


if (GameModeManager.Instance.IsStoryMode())
{
         int day =  PlayerStatsDataManager.instance.Playerdata.DayStory;
        if (day>=3) day=3;

        backgroundImage.sprite = backgroundImages[day-1];
        
        }
        else if (GameModeManager.Instance.IsInfiniteMode())
        {
            backgroundImage.sprite = backgroundImages[1];
        }
       
        // ---- 1. Fade the intro out -------------------------------------------------
        StopPromptPulse();
        if (introCanvas != null)
        {
            yield return introCanvas.DOFade(0f, introFadeDuration).WaitForCompletion();
            introCanvas.gameObject.SetActive(false);
            introCanvas.alpha = 1f; // reset for the next day
        }
        else
        {
            yield return new WaitForSeconds(introFadeDuration);
        }

        // ---- 2. Minigame canvas slides in (the grid is NOT visible yet) ------------
        if (minigameCanvasRoot == null)
        {
            Debug.LogWarning("LifeController: minigame canvas is not assigned; round cannot start.", this);
            flowRoutine = null;
            State = FlowState.Intro;
            yield break;
        }
        // if (gridContainerRoot == null)
        //     gridContainerRoot = minigameCanvasRoot.Find("GridContainer") as RectTransform;

        minigameCanvasRoot.gameObject.SetActive(true);
        slideGroup1.gameObject.SetActive(true);
        
 
        if (minigameController != null)
        {
            if (minigameController.grid != null) minigameController.grid.Generate();
            if (minigameController.score != null) minigameController.score.ResetForGridRegen();
        }


  
        if (gridContainerRoot != null) gridContainerRoot.gameObject.SetActive(false);
        if (setactivegroup != null) setactivegroup.gameObject.SetActive(false);

        yield return SlideFromBelow(slideGroup1, canvasSlideDuration,minigameCanvasRoot,CanvasOffsetMultiplier);
        startButtonPointer();

        
        // Regenerate grid and reset goals before sliding in

        State = FlowState.GridDelayed;



        // 2.5 task is thrown from face


        // wait for button to be pressed , tunggu 3 detik before throwing the task
        yield return new WaitUntil(() => allowThrow == true);
        if(button != null )button.localRotation = Quaternion.Euler(0, 0, buttonpos[0]);
        yield return new WaitForSeconds(1.5f);

        yield return ThrowToWallFakedZ(TasksToThrow,Vector2.zero,TasksToThrow.anchoredPosition,0.5f,5).WaitForCompletion();



        // ---- 3. Short pause, then the grid slides in -------------------------------
        yield return new WaitForSeconds(gridDelay);
            RCSimage.SetActive(false);
            RCSimage2.SetActive(false);
        if (gridContainerRoot != null)
        {
            State = FlowState.GridSlidingIn;
            gridContainerRoot.gameObject.SetActive(true);
            yield return  NumberGrid.Instance.AnimateTilesToPosition(0.5f); //SlideFromBelow(gridContainerRoot, gridSlideDuration);

            yield return new WaitForSeconds(0.2f); // a short pause before the countdown
            setactivegroup.gameObject.SetActive(true);
        }


        


      

        // ---- 4. 3 - 2 - 1 - GO! ---------------------------------------------------
        State = FlowState.Countdown;
        yield return PlayCountdown();

        // ---- 5. The real round starts ----------------------------------------------
        if (minigameController == null)
        {
            Debug.LogWarning("LifeController: no minigame controller attached; round not started.", this);
            flowRoutine = null;
            State = FlowState.Intro;
            yield break;
        }

        minigameController.StartGame();
        State = FlowState.Playing;
        flowRoutine = null;
    }

    /// <summary>Moves a RectTransform from fully below the screen up to its home position.</summary>
    private IEnumerator SlideFromBelow(RectTransform target, float duration)
    {
        if (target == null) yield break;
        Vector2 home = target.anchoredPosition;
        Vector2 start = home;
        start.y -= target.rect.height * 1.2f; // clearly below the visible area
        target.anchoredPosition = start;
        yield return target.DOAnchorPos(home, duration).SetEase(Ease.OutBack).WaitForCompletion();
        target.anchoredPosition = home;
    }
    private IEnumerator SlideFromBelow(RectTransform target, float duration,RectTransform offsetReference, float OffsetMultiplier)
    {
        if (target == null) yield break;
        Vector2 home = target.anchoredPosition;
        Vector2 start = home;
        start.y -= offsetReference.rect.height * OffsetMultiplier; // clearly below the visible area
        target.anchoredPosition = start;
        yield return target.DOAnchorPos(home, duration).SetEase(Ease.OutBack).WaitForCompletion();
        target.anchoredPosition = home;
    }

    private IEnumerator PlayCountdown()
    {
        if (countdownText == null) yield break;

        foreach (string step in countdownSteps)
        {
            if (string.IsNullOrEmpty(step)) continue;
            countdownText.text = step;
            countdownText.gameObject.SetActive(true);
            countdownText.transform.localScale = Vector3.one * 2.2f; // pop-in start
            countdownText.transform.DOScale(Vector3.one, 0.28f).SetEase(Ease.OutBack);
            yield return new WaitForSeconds(countdownStepDuration);
        }

        countdownText.gameObject.SetActive(false);
        countdownText.transform.localScale = Vector3.one;
    }

    // =====================================================================
    //  Game over and next day
    // =====================================================================

    private void OnMinigameOver()
    {
        if (State == FlowState.GameOver) return; // already handled
        State = FlowState.GameOver;
        StartCoroutine(RevealGameOverPanel());
    }

    private IEnumerator RevealGameOverPanel()
    {
        // RectTransform panel = null;
        // if (minigameController != null && minigameController.gameOverPanel != null)
        //     panel = minigameController.gameOverPanel.transform as RectTransform;

        // if (panel != null)
        // {
        //     Vector2 home = panel.anchoredPosition;
        //     Vector2 start = home;
        //     start.y += panel.rect.height * 1.2f; // fully above the screen
        //     panel.anchoredPosition = start;
        //     yield return panel.DOAnchorPos(home, panelSlideDuration).SetEase(Ease.OutBack).WaitForCompletion();
        //     panel.anchoredPosition = home;
        // }

        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
            continueButton.interactable = true;
        }

        yield return null;
    }

    /// <summary>Called by the "Continue to Next Day" button on the game-over panel.</summary>
    [ContextMenu("Continue to Next Day")]
    public void OnContinuePressed()
    {
        if (State != FlowState.GameOver) return;

        if (continueButton != null)
        {
            continueButton.interactable = false;
            continueButton.gameObject.SetActive(false);
        }

        State = FlowState.DayTransition;
        StartCoroutine(TransitionToNextDay());
    }


    private IEnumerator TransitionToNextDay()
    {

        // 1. Freeze the minigame for good.
        if (minigameController != null) minigameController.StopGame();

        // 2. Slide the whole minigame UI back out and deactivate it.
        if (minigameCanvasRoot != null)
        {
            Vector2 home = minigameCanvasRoot.anchoredPosition;
            Vector2 below = home;
            below.y -= minigameCanvasRoot.rect.height * 1.2f;
            yield return minigameCanvasRoot.DOAnchorPos(below, canvasSlideDuration * 0.5f)
                .SetEase(Ease.InBack).WaitForCompletion();
            minigameCanvasRoot.gameObject.SetActive(false);
            minigameCanvasRoot.anchoredPosition = home;
        }
        if (gridContainerRoot != null) gridContainerRoot.gameObject.SetActive(false);
        
{
    
        GameObject duplicateObj = Instantiate(backgroundImage.gameObject, backgroundImage.transform.parent);
        duplicateObj.transform.position = backgroundImage.transform.position;
        duplicateObj.transform.rotation = backgroundImage.transform.rotation;
        duplicateObj.transform.localScale = backgroundImage.transform.localScale;

        if (GameModeManager.Instance.IsStoryMode())
            {
                
        int day =  PlayerStatsDataManager.instance.Playerdata.DayStory;
        if (day>=2) day=2;

        backgroundImage.sprite = backgroundImages[day];
        
        }

        
            else if (GameModeManager.Instance.IsInfiniteMode())
            {
        backgroundImage.sprite = backgroundImages[2];
        }


        backgroundImage.transform.SetAsLastSibling();

        Color originalColor = backgroundImage.color;
        originalColor.a = 0f;
        backgroundImage.color = originalColor;

        Tween fadeInTween = backgroundImage.DOFade(1f, fadeDuration);
        yield return fadeInTween.WaitForCompletion();

        Destroy(duplicateObj);

        yield return new WaitForSeconds(afterRcsWait); // a short pause before the next day background appears
}
        // 3. Next day begins.
        State = FlowState.Changing;
        if (GameModeManager.Instance.IsStoryMode())
        {
            Data.DayStory++;
        }
        else if (GameModeManager.Instance.IsInfiniteMode())
        {
            Data.DayInfinite++;
        }
        ScoreController.Instance.day = GameModeManager.Instance.IsStoryMode() ? Data.DayStory : Data.DayInfinite;
        
        if (PlayerStatsDataManager.instance != null) PlayerStatsDataManager.instance.SaveData();

        //3.1 if story mode (check on GameModeManager) and day is 4, go to epliogue scene, else continue till infinite day
        if (ScoreController.Instance != null && GameModeManager.Instance.IsStoryMode() && ScoreController.Instance.day >= 4)
        {
            // Load the epilogue scene
            UnityEngine.SceneManagement.SceneManager.LoadScene("Epilogue");
            yield break; // Exit the coroutine since we're changing scenes
        }


   
        LoadDayUI();

       
        if (UIController.instance != null){ 
            
            yield return UIController.instance.ChangeDay();}

        
        yield return new WaitForSeconds(changeDayAnimationWait);

        updateBackground();
        

        // 5. Back to the intro screen of the new day.
        if (introCanvas != null)
        {
            introCanvas.alpha = 1f;
            introCanvas.gameObject.SetActive(true);
            StartPromptPulse();
        }

        if (PlayerStatsDataManager.instance != null)
        {
            PlayerStatsDataManager.instance.LoadData();
            Data = PlayerStatsDataManager.instance.Playerdata;
        }

        LoadDayUI();
        State = FlowState.Intro;
        flowRoutine = null;
    }

    void LoadDayUI()
    {
        if (DayText != null && Data != null)
            DayText.text =  "Day: " + (GameModeManager.Instance.IsStoryMode() ? Data.DayStory.ToString() : Data.DayInfinite.ToString());
    }

    /// <summary>Legacy one-shot kept in case a scene button still calls it.</summary>
    public void ChangeDay()
    {
        //Data.Day++;

        if (GameModeManager.Instance.IsStoryMode())
        {
            Data.DayStory++;
        }
        else if (GameModeManager.Instance.IsInfiniteMode())
        {
            Data.DayInfinite++;
        }
        updateBackground();
        if (minigameController != null) minigameController.StopGame();
        if (PlayerStatsDataManager.instance != null) PlayerStatsDataManager.instance.SaveData();
        if (UIController.instance != null) UIController.instance.ChangeDay();
        LoadDayUI();
    }

    // =====================================================================
    //  Intro prompt pulse
    // =====================================================================

    private void StartPromptPulse()
    {
        StopPromptPulse();
        if (pressSpaceText == null) return;
        pressSpaceText.alpha = 1f;
        promptPulseTween = pressSpaceText.DOFade(0.3f, 0.85f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(pressSpaceText.gameObject);
    }

    private void StopPromptPulse()
    {
        if (promptPulseTween != null && promptPulseTween.IsActive())
            promptPulseTween.Kill();
        promptPulseTween = null;
        if (pressSpaceText != null) pressSpaceText.alpha = 1f;
    }



    /// <summary>
    /// Fakes Z-depth by animating scale and position to make a UI element look like it's thrown at the wall.
    /// </summary>
    public static Sequence ThrowToWallFakedZ(
        RectTransform uiElement, 
        Vector2 startPos, 
        Vector2 endPos, 
        float duration = 0.5f, 
        float startScale = 5f)
    {
        // 1. Instantly snap to the starting "in your face" state
        uiElement.anchoredPosition = startPos;
        uiElement.localScale = Vector3.one * startScale;
        
        // Optional: Start slightly rotated for extra physical weight
        uiElement.localRotation = Quaternion.Euler(0, 0, 15f);
        uiElement.gameObject.SetActive(true);

        // 2. Create a DOTween Sequence to play animations simultaneously
        Sequence throwSeq = DOTween.Sequence();

        // 3. Animate Position (Moves to the wall)
        // Ease.InExpo makes it accelerate as it gets further away from the camera
        throwSeq.Insert(0, uiElement.DOAnchorPos(endPos, duration).SetEase(Ease.InExpo));

        // 4. Animate Scale (Fakes the depth)
        // Ease.OutBack is the magic here: it shrinks past 1 (e.g., to 0.8) and snaps back to 1, creating the impact
        throwSeq.Insert(0, uiElement.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));

        // 5. Animate Rotation (Snaps perfectly straight on impact)
        throwSeq.Insert(0, uiElement.DORotate(Vector3.zero, duration).SetEase(Ease.OutBack));

        return throwSeq;
    }


    public void updateBackground(){
if (GameModeManager.Instance.IsStoryMode())
{
         int day =  PlayerStatsDataManager.instance.Playerdata.DayStory;
        if (day>=3) day=3;

        backgroundImage.sprite = backgroundImages[day-1];
        
        }
        else if (GameModeManager.Instance.IsInfiniteMode())
        {
            backgroundImage.sprite = backgroundImages[1];
        }
    }
}