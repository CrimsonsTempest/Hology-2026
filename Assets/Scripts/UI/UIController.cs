using System.Collections;
using UnityEngine;

public class UIController : MonoBehaviour
{
    public static UIController instance { get; private set; }

    public GameObject MoonObject;
    public GameObject SunObject;
    public GameObject BackgroundObject;

    [Header("Linear Slide Animation")]
    [Tooltip("Duration in seconds for the sun and moon to slide.")]
    [SerializeField] private float slideDuration = 3f;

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
        
        if (KeyboardController.Instance.IsKeyPressed("Escape"))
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

    IEnumerator AnimateDayNightLinear()
    {
        if (canvasRect == null)
        {
            Debug.LogError("No Canvas found! The UIController must be a child of a Canvas for dynamic scaling.");
            yield break;
        }

        float elapsed = 0f;

        if (SunObject != null) SunObject.SetActive(true);
        if (MoonObject != null) MoonObject.SetActive(true);
        if (BackgroundObject != null) BackgroundObject.SetActive(true);

        // Dynamically calculate exact screen boundaries based on current resolution
        float halfScreenWidth = canvasRect.rect.width / 2f;
        
        // Assuming your objects are anchored to the Center
        float rightEdgeX = halfScreenWidth + offScreenPadding; // Spot A
        float centerX = 0f;                                    // Spot B
        float leftEdgeX = -halfScreenWidth - offScreenPadding; // Spot C

        // Preserve current Y and Z positions so they don't snap vertically
        float startYSun = SunObject.transform.localPosition.y;
        float startYMoon = MoonObject.transform.localPosition.y;
        float startZ = SunObject.transform.localPosition.z;


        Debug.Log("Starting day-night animation: Sun from right to center, Moon from center to left.");
        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);

            // Pure linear interpolation moving left
            float xSun = Mathf.Lerp(rightEdgeX, centerX, t);
            float xMoon = Mathf.Lerp(centerX, leftEdgeX, t);

            SetObjectPosition(SunObject, new Vector3(xSun, startYSun, startZ));
            SetObjectPosition(MoonObject, new Vector3(xMoon, startYMoon, startZ));

            yield return null;
        }

       

        Debug.Log("Optional pause at the end of the animation");
        yield return new WaitForSeconds(1f); // Optional pause at the end of the animation

        if (MoonObject != null) MoonObject.SetActive(false);
        if (SunObject != null) SunObject.SetActive(false);
        if (BackgroundObject != null) BackgroundObject.SetActive(false);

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