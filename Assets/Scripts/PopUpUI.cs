using System;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// Modular UI popup with DOTween animations and game pause support.
/// Mirrors the PopUpUI pattern: OnEnable triggers show, OnDisable triggers cleanup.
///
/// USAGE:
///   popup.Show();   // SetActive(true) → OnEnable → pause + scale 0→1
///   popup.Hide();   // Scale 1→0 → SetActive(false) → OnDisable → unpause
/// </summary>
public class PopUpUI : MonoBehaviour
{
    [Header("Animation Settings")]
    [Tooltip("Duration of the Show animation (seconds).")]
    [SerializeField] private float showDuration = 0.35f;

    [Tooltip("Duration of the Hide animation (seconds).")]
    [SerializeField] private float hideDuration = 0.25f;

    [Header("Game Pause")]
    [Tooltip("If true, pauses the game (Time.timeScale = 0) while the popup is open.")]
    [SerializeField] private bool pauseGameWhileOpen = true;

    /// <summary>Static flag any script can check to know if a popup is currently open.</summary>
    public static bool IsPopupOpen { get; private set; }

    /// <summary>True while the popup is visible or animating to visible.</summary>
    public bool IsVisible { get; private set; }

    private Tween _activeTween;
    private Action _pendingOnComplete;
    private bool _isHiding;

    // ─── Lifecycle (mirrors PopUpUI) ────────────────────────────────────

    void OnEnable()
    {
        IsPopupOpen = true;
        IsVisible = true;

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }

        // Animate in: scale 0 → 1
        KillTween();
        transform.localScale = Vector3.zero;

        _activeTween = transform
            .DOScale(Vector3.one, showDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true) // Unscaled time — works even when timeScale = 0
            .SetLink(gameObject)
            .OnComplete(() => _pendingOnComplete?.Invoke());
    }

    void OnDisable()
    {
        IsPopupOpen = false;
        IsVisible = false;
        _isHiding = false;

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 1f;
        }

        KillTween();
    }

    void OnDestroy()
    {
        KillTween();
    }

    // ─── Public API ─────────────────────────────────────────────────────

    /// <summary>
    /// Shows the popup. Activates the GameObject which triggers OnEnable → animation + pause.
    /// </summary>
    /// <param name="onComplete">Optional callback invoked when the show animation finishes.</param>
    public void Show(Action onComplete = null)
    {
        _pendingOnComplete = onComplete;

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true); // → triggers OnEnable
        }
    }

    /// <summary>
    /// Hides the popup with animation. Scales 1 → 0, then deactivates → triggers OnDisable → unpause.
    /// </summary>
    /// <param name="onComplete">Optional callback invoked after the GameObject is deactivated.</param>
    public void Hide(Action onComplete = null)
    {
        if (!gameObject.activeSelf || _isHiding) return;

        _isHiding = true;
        KillTween();

        _activeTween = transform
            .DOScale(Vector3.zero, hideDuration)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                gameObject.SetActive(false); // → triggers OnDisable
                onComplete?.Invoke();
            });
    }

    public void HideSelf()
    {
        Hide();
    }

    /// <summary>
    /// Instantly hides the popup without animation.
    /// </summary>
    public void HideImmediate()
    {
        KillTween();
        transform.localScale = Vector3.zero;
        gameObject.SetActive(false); // → triggers OnDisable
    }

    // ─── Internal ───────────────────────────────────────────────────────

    private void KillTween()
    {
        if (_activeTween != null && _activeTween.IsActive())
        {
            _activeTween.Kill();
        }
        _activeTween = null;
        _pendingOnComplete = null;
    }
}
