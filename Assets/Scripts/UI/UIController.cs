using System.Collections;
using System.Security.Cryptography.X509Certificates;
using UnityEngine;

public class UIController : MonoBehaviour
{

    //singleton
    public static UIController instance{ get; private set; }

    public GameObject MoonObject;
    public GameObject SunObject;

    [Header("Day/Night Curve Animation")]
    [Tooltip("Duration in seconds the moon and sun take to follow the curve.")]
    [SerializeField] private float curveDuration = 3f;

    [Tooltip("Starting x position on the curve y = 0.1 * x * x.")]
    [SerializeField] private int curveStartX = -10;

    [Tooltip("x position where the Sun is 'in the middle' - the animation stops here.")]
    [SerializeField] private int curveMiddleX = 0;

    [Tooltip("Z coordinate used when placing the moon and sun.")]
    [SerializeField] private float moveZ = 0f;

    private Coroutine dayNightRoutine;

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
    }





    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    float CalculateCurve(int x)
    {
        return 0.1f * x * x;
    }

    public void ChangeDay()
    {
        // Implementation for changing the day.
        // Make the moon and sun follow the curve y = 0.1 * x * x (see CalculateCurve)
        // for curveDuration seconds, stopping when the Sun reaches the middle.
        if (dayNightRoutine != null)
        {
            StopCoroutine(dayNightRoutine);
        }

        dayNightRoutine = StartCoroutine(AnimateDayNight());
    }

    IEnumerator AnimateDayNight()
    {
        float elapsed = 0f;

        // Move the moon and sun along the curve until the time has elapsed, at which
        // point the Sun has arrived in the middle.
        while (elapsed < curveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / curveDuration);

            // Drive x from the start to the middle over the duration; y follows 0.1 * x * x.
            int x = Mathf.RoundToInt(Mathf.Lerp(curveStartX, curveMiddleX, t));
            float y = CalculateCurve(x);

            // The Sun follows the curve; the Moon mirrors it on the opposite side.
            SetObjectPosition(SunObject,  new Vector3(x,  y, moveZ));
            SetObjectPosition(MoonObject, new Vector3(-x, y, moveZ));

            yield return null;
        }

        // Finish exactly with the Sun in the middle.
        float endY = CalculateCurve(curveMiddleX);
        SetObjectPosition(SunObject,  new Vector3(curveMiddleX, endY, moveZ));
        SetObjectPosition(MoonObject, new Vector3(-curveMiddleX, endY, moveZ));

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
            go.transform.position = position;
        }
    }
}
