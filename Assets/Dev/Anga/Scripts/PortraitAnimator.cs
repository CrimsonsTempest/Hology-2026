using UnityEngine;

public class PortraitAnimator : MonoBehaviour
{
    private Vector3 originalScale;
    private Vector3 originalPosition;
    private bool isAnimating = false;
    private float timer = 0f;

    [Header("Bounce Settings")]
    public float bounceSpeed = 15f;
    public float bounceHeight = 10f;

    [Header("Pulse Settings")]
    public float pulseSpeed = 10f;
    public float pulseAmount = 0.05f;

    void Awake()
    {
        originalScale = transform.localScale;
        originalPosition = transform.localPosition;
    }

    void Update()
    {
        if (isAnimating)
        {
            timer += Time.deltaTime;
            
            // Procedural talking bounce + pulse animation
            float bounceY = Mathf.PingPong(timer * bounceSpeed, bounceHeight);
            transform.localPosition = originalPosition + new Vector3(0, bounceY, 0);

            float pulse = 1f + Mathf.PingPong(timer * pulseSpeed, pulseAmount);
            transform.localScale = originalScale * pulse;
        }
    }

    public void Play()
    {
        isAnimating = true;
        timer = 0f;
    }

    public void Stop()
    {
        isAnimating = false;
        transform.localScale = originalScale;
        transform.localPosition = originalPosition;
    }
}
