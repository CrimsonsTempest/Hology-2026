using System.Collections;
using UnityEngine;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    public static UIController instance { get; private set; }

    public RectTransform MoonObject;
    public RectTransform SunObject;
    public Image BackgroundObject;

    [Header("Linear Slide Animation")]
    [Tooltip("Duration in seconds for the sun and moon to slide.")]
    [SerializeField]  float slideDuration = 3f;

    [Tooltip("Extra padding in pixels to ensure objects go completely off-screen.")]
    [SerializeField] private float offScreenPadding = 100f;

    private Coroutine dayNightRoutine;
    [SerializeField] 
    RectTransform canvasRect;

    public GameObject PauseMenu;
    public GameObject SettingsMenu;




    void Awake()
    {
        if (FindObjectsOfType<UIController>().Length > 1)
        {
            Destroy(gameObject);
        }
        else
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // Fetch the root Canvas RectTransform to calculate screen edges dynamically
        
    }


    void Update()
    {
        
        if (KeyboardController.Instance!=null && KeyboardController.Instance.IsKeyPressed("Escape"))
        {
            PauseMenu.SetActive(!PauseMenu.activeSelf);
        }
    }

    [ContextMenu("Change Day")]
    public Coroutine  ChangeDay()
    {
        if (dayNightRoutine != null)
        {
            StopCoroutine(dayNightRoutine);
        }

        dayNightRoutine = StartCoroutine(AnimateDayNightLinear());
        return dayNightRoutine;
    }




    public float WaitSun;
    public float WaitMoon;
    public float WaitEnd;
    public float BounceModifier;
    [SerializeField]
    public Ease ease;
    public Color sunBGColor = Color.wheat;
    public Color moonBGColor = Color.midnightBlue;



    IEnumerator AnimateDayNightLinear()
    {
        if (canvasRect == null)
        {
            Debug.LogError("No Canvas found! The UIController must be a child of a Canvas for dynamic scaling.");
            yield break;
        }


        if (SunObject != null) SunObject.gameObject.SetActive(true);
        if (MoonObject != null) MoonObject.gameObject.SetActive(true);
        if (BackgroundObject != null) BackgroundObject.gameObject.SetActive(true);

        // Dynamically calculate exact screen boundaries based on current resolution
        float OneThreeQuartersScreenWidth = canvasRect.rect.width *7/4f;
        
        // Assuming your objects are anchored to the Center
        Vector2 Middle =canvasRect.rect.center;
        Vector2 FirstQueue=Middle + new Vector2(0, OneThreeQuartersScreenWidth);
        Vector2 OffScreen = Middle + new Vector2(0, -OneThreeQuartersScreenWidth);

        // Preserve current Y and Z positions so they don't snap vertically

        // 1. Spawn Sun in middle, Moon on FirstQueue, wait $WaitSun secs
        BackgroundObject.color = sunBGColor;
       SunObject.anchoredPosition = Middle;
       MoonObject.anchoredPosition = FirstQueue;
       yield return new WaitForSeconds(WaitSun);


        // 2. Animate Sun to Offscreen, Moon to Middle

        BackgroundObject.DOColor(moonBGColor,slideDuration).SetEase(Ease.InOutSine);
        SunObject.DOAnchorPos( OffScreen, slideDuration).SetEase(ease,BounceModifier);
        MoonObject.DOAnchorPos( Middle, slideDuration).SetEase(ease,BounceModifier);
        yield return new WaitForSeconds(slideDuration + WaitMoon);

        // 3. Animate Moon to Offscreen, Sun from FirstQueue to Middle
        BackgroundObject.DOColor(sunBGColor,slideDuration).SetEase(Ease.InOutSine);
        SunObject.anchoredPosition = FirstQueue;
        MoonObject.DOAnchorPos( OffScreen, slideDuration).SetEase(ease,BounceModifier);
        SunObject.DOAnchorPos( Middle, slideDuration).SetEase(ease,BounceModifier);
        yield return new WaitForSeconds(slideDuration + WaitEnd);




       

       

        Debug.Log("Optional pause at the end of the animation");
        yield return new WaitForSeconds(1f); // Optional pause at the end of the animation

        if (MoonObject != null) MoonObject.gameObject.SetActive(false);
        if (SunObject != null) SunObject.gameObject.SetActive(false);
        if (BackgroundObject != null) BackgroundObject.gameObject.SetActive(false);

        dayNightRoutine = null;
    }

    void SetObjectPosition(GameObject go, Vector3 position)
    {
        if (go == null) return;

        RectTransform rect = go.transform as RectTransform;
        if (rect != null)
        {
            rect.anchoredPosition = position;
        }
        else
        {
            go.transform.localPosition = position;
        }
    }


   public void TogglePauseMenu()
    {
        if (PauseMenu != null)
        {
            PauseMenu.SetActive(!PauseMenu.activeSelf);
        }
    }

   public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

  public  void ToggleSettings()
    {
        if (SettingsMenu != null)
        {
            SettingsMenu.SetActive(!SettingsMenu.activeSelf);
        }
    }


  
}