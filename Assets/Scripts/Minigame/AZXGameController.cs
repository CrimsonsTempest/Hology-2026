// ============================================================================
//  AZXGameController
//  -----------------
//  The "game controller" part of the AZX minigame: owns the round lifecycle
//  (timer / start / game over), coordinates the other two parts, and drives
//  the HUD elements that sit outside the grid.
//
//  Responsibilities:
//    * Round lifecycle: timeLimit countdown, StartGame / EndGame, ResetGrid.
//    * Coordination: tells NumberGrid the target so it can generate tiles, and
//      passes winning selections to ScoreController (which owns the goals).
//    * Drag visuals: subscribes to NumberGrid.SelectionChanged / SelectionResolved
//      to move the SelectionBox, colour the SumPreview and resolve match/miss.
//    * Feedback: popup text (NICE! / MISS / RESET!) and the game-over panel.
//
//  Ending the round: EndGame() fires either when the timer expires OR when the
//  ScoreController signals that every goal has been satisfied (victory).
//
//  This class deliberately owns NO pointer input (NumberGrid handles the drag
//  and notifies us) and NO score state (ScoreController owns that), so this
//  GameObject needs no raycast-target Graphic.
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// Round controller for the AZX minigame. Coordinates the grid and the score
/// controller, runs the timer and drives the out-of-grid HUD.
/// </summary>
public class AZXGameController : MonoBehaviour
{
    public static AZXGameController Instance { get; private set; }





    // ---------------------------------------------------------------------
    //  The other two parts
    // ---------------------------------------------------------------------

    [Header("Components")]
    [Tooltip("The grid object (NumberGrid on GridContainer).")]
    public NumberGrid grid;

    [Tooltip("The score object (ScoreController).")]
    public ScoreController score;

    public RectTransform canvasRectTransform; // Reference to the Canvas RectTransform for scaling purposes


    // ---------------------------------------------------------------------
    //  Gameplay tuning
    // ---------------------------------------------------------------------

    [Header("Gameplay Settings")]
    [Tooltip("Seconds available each round. Editable here in the Inspector.")]
    public float timeLimit = 95f;

    [Header("Lifecycle")]
    [Tooltip("When false, Start() skips StartGame() so an external flow controller " +
             "(e.g. LifeController) decides when the round actually begins.")]
    public bool autoStartOnStart = true;

    [Header("Miss Animation")]
    [Tooltip("How far wrongly-selected tiles fall DOWN and stay (the -x^3 + 2x drop). They become unusable for the rest of the round.")]
    public float missJumpHeight = 40f;

    [Tooltip("Duration in seconds of the wrong-selection fall animation.")]
    public float missJumpDuration = 0.5f;

    // ---------------------------------------------------------------------
    //  Scene references (out-of-grid HUD)
    // ---------------------------------------------------------------------

    [Header("References")]
    [Tooltip("Rectangle highlight shown while dragging.")]
    public RectTransform selectionBox;

    [Tooltip("Running sum preview shown next to the selection box.")]
    public TextMeshProUGUI sumPreviewText;

    [Tooltip("Floating feedback text (NICE! / MISS / RESET!).")]
    public TextMeshProUGUI popupText;

    [Tooltip("Live timer label (only rewritten when the shown second changes).")]
    public TextMeshProUGUI timerText;

    [Tooltip("Panel shown when time runs out.")]
    public GameObject gameOverPanel;

    [Tooltip("Final-score label on the game-over panel.")]
    public TextMeshProUGUI finalScoreText;

    [Tooltip("Optional max-combo label on the game-over panel. Leave empty to skip.")]
    public TextMeshProUGUI finalComboText;

    /// <summary>
    /// Raised at the very end of EndGame(), AFTER the game-over panel has been
    /// activated and its labels written. Lets an external flow controller
    /// (LifeController) play the panel's entrance animation.
    /// </summary>
    public event System.Action GameOver;

    // ---------------------------------------------------------------------
    //  Runtime state
    // ---------------------------------------------------------------------

    private bool isGameActive = false;      // Frozen while the round is over.
    private float timeLeft;                 // Seconds remaining (initialised from timeLimit).

    private int lastRenderedSeconds = int.MinValue;

    // =====================================================================
    //  Unity lifecycle
    // =====================================================================

    private void Start()
    {
        if (grid != null)
        {
            grid.SelectionChanged += OnSelectionChanged;
            grid.SelectionResolved += OnSelectionResolved;
        }
        if (autoStartOnStart) StartGame();
    }

    
        void Awake()
    {
        DOTween.SetTweensCapacity(1000, 100);
        Instance = this;
    }

    private void OnDisable()
    {
        if (grid != null)
        {
            grid.SelectionChanged -= OnSelectionChanged;
            grid.SelectionResolved -= OnSelectionResolved;
        }
    }

    private void Update()
    {
        if (!isGameActive) return;

        // When ignoreTimeLimit is enabled (ScoreController) time never expires;
        // the round can only end by satisfying every goal (victory).
        if (score == null || !score.ignoreTimeLimit)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                EndGame();
            }
            UpdateTimerUI(); // Cheap no-op unless the displayed second changed.
        }
    }

    // =====================================================================
    //  Round lifecycle  (safe to call from UI buttons)
    // =====================================================================

    /// <summary>
    /// Starts / fully restarts a round: resets the score via the score
    /// controller, restarts the timer and regenerates the board.
    /// </summary>
    public void StartGame()
    {
        if (grid == null || score == null)
        {
            Debug.LogWarning("AZXGameController: assign the grid and score controllers before starting.", this);
            return;
        }

        // A previous round may have left popup / tile animations running and the
        // grid in a stale drag state; cancel them so this round starts clean.
        StopAllCoroutines();
        lastRenderedSeconds = int.MinValue; // force the timer label to repaint

        score.Reset();
        timeLeft = timeLimit;
        isGameActive = true;

        if (grid != null)
        {
            grid.InteractionEnabled = true;
            grid.CancelSelection(); // drop a drag left over from the previous round
        }

        SetActive(gameOverPanel, false);
        SetActive(selectionBox, false);
        SetActive(sumPreviewText, false);
        SetActive(popupText, false);

        UpdateTimerUI(true);

        EnsureAvailableMoves();
    }

    /// <summary>
    /// "Give up" / shuffle: keeps the accumulated score but rolls a completely
    /// new board so the round can continue. The current combo resets (new board
    /// = new run) while maxCombo is preserved for the session.
    /// Wire this to a Reset button in the scene.
    /// </summary>
    public void ResetGrid()
    {
        if (!isGameActive || grid == null || score == null) return;

        score.ResetCombo();
        grid.Generate();
    }

    /// <summary>
    /// Stops the round without revealing the game-over panel. Freezes input,
    /// cancels any in-flight popup / drag state and hides the interactive HUD.
    /// Called from outside (e.g. a life/level controller) when the level ends so
    /// the minigame goes quiet; StartGame() always restarts cleanly from here.
    /// </summary>
    public void StopGame()
    {
        isGameActive = false;
        StopAllCoroutines(); // kill any popup coroutine still running from the old round

        if (grid != null)
        {
            grid.InteractionEnabled = false;
            grid.CancelSelection(); // abort a drag that was in flight at level end
        }

        SetActive(selectionBox, false);
        SetActive(sumPreviewText, false);
        SetActive(popupText, false);
        SetActive(gameOverPanel, false);
    }

    /// <summary>
    /// Ends the round: freezes input, reveals the game-over panel and writes the
    /// results. Called with <paramref name="victory"/>=true when all goals are
    /// satisfied, otherwise when the timer expires.
    /// </summary>
    [ContextMenu("End Game")]
    void EndGameContextMenu() => EndGame(true);
    private void EndGame(bool victory = false)
    {
        AudioManager.Instance.playWinSoundEffect();
        StopGame(); // freeze the round, cancel animations and clear the drag HUD

        // Now reveal the panel so the player can review the results.
        SetActive(gameOverPanel, true);
        if (finalScoreText != null)
        {
            finalScoreText.text =  score.Score.ToString();
            
            /* victory
                ? $"ALL GOALS COMPLETE!\nYOU WIN\nFinal score: {score.Score}"
                : $"TIME'S UP\nFINAL SCORE\n{score.Score}"; */
        }
        if (finalComboText != null) finalComboText.text = $"MAX COMBO\n{score.MaxCombo}";
        // Let the flow controller (LifeController) drive the panel entrance animation.
        if (PlayerStatsDataManager.instance != null) PlayerStatsDataManager.instance.SaveData();
        GameOver?.Invoke();
    }

    // =====================================================================
    //  NumberGrid event handlers  (drag visuals + match/miss resolution)
    // =====================================================================

    /// <summary>
    /// Fired on every drag frame: draw the selection box around the box
    /// rectangle and colour the sum preview against the current target.
    /// </summary>
    private void OnSelectionChanged(IReadOnlyList<NumberTile> tiles, int sum, Vector2 min, Vector2 max)
    {
        if (selectionBox != null)
        {
            selectionBox.gameObject.SetActive(true);
            
            // 1. Calculate the exact center of the drag in the Grid's local space
            Vector2 localCenter = min + (max - min) / 2f;
            
            // 2. Convert that local center into absolute World Space and assign it.
            // This bypasses the hierarchy difference completely, placing it exactly under your mouse!
            selectionBox.position = grid.Container.TransformPoint(localCenter);
            
            // 3. Apply the positive size
            selectionBox.sizeDelta = max - min;
        }

        if (sumPreviewText != null)
        {
            sumPreviewText.gameObject.SetActive(true);
            sumPreviewText.text = sum.ToString();

            bool matchesGoal = score != null && score.IsAnyGoalValue(sum);
            bool impossible  = !matchesGoal && score != null && sum > score.MaxOpenGoalValue;
            sumPreviewText.color = matchesGoal ? Color.green
                                 : impossible  ? Color.red
                                 : Color.white;

            if (selectionBox != null) sumPreviewText.rectTransform.position = selectionBox.position;
        }
    }

    /// <summary>Fired once at drag release: hide the drag visuals and resolve.</summary>
    private void OnSelectionResolved(IReadOnlyList<NumberTile> tiles, int sum)
    {
        SetActive(selectionBox, false);
        SetActive(sumPreviewText, false);

        if (!isGameActive || tiles.Count == 0) return;

        // A selection wins when the ScoreController can register it against one
        // of the still-open goals (sum == that goal's value).
        ScoreGoal matched = score != null ? score.RegisterMatch(sum, tiles.Count) : null;

        if (matched != null)
            ResolveMatch(tiles);
        else
            ResolveMiss(tiles, sum);

        // After tiles were cleared or fell away, make sure at least one valid
        // selection still exists; otherwise regenerate the board automatically.
        EnsureAvailableMoves();
    }

    // =====================================================================
    //  Match resolution
    // =====================================================================

    /// <summary>
    /// A successful match: the score, combo and goal progress for this selection
    /// were already registered by ScoreController (see score.RegisterMatch) before
    /// this runs, so here we only clear the tiles, show feedback and check whether
    /// this was the final goal needed (victory).
    /// </summary>
    private void ResolveMatch(IReadOnlyList<NumberTile> tiles)
    {
        if (grid != null) grid.ClearTiles(tiles);

        AudioManager.Instance.playMatchSoundEffect();


        // If satisfying this goal was the last one needed, the player has won.
        if (score != null && score.IsRoundComplete)
            EndGame(true);
    }

    /// <summary>An invalid selection: drop the highlight and break the combo.</summary>
    private void ResolveMiss(IReadOnlyList<NumberTile> tiles, int sum)
    {
        AudioManager.Instance.playRejectSoundEffect();

        if (grid != null) grid.ClearSelection();

        if (sum > 0) // dragging over empty space shouldn't break the combo
        {
            if (score != null) score.ResetCombo();

            // The wrongly-selected tiles drop down (y = -x^3 + 2x) and STAY down,
            // becoming unusable for the rest of the round. The animation and the
            // "fallen" state live in NumberTile.
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null)
                    tiles[i].StartMissFall(missJumpHeight, missJumpDuration);

        }
    }

    // =====================================================================
    //  UI helpers
    // =====================================================================

    /// <summary>Rewrites the timer label only when the shown whole second changes.</summary>
    private void UpdateTimerUI(bool force = false)
    {
        if (timerText == null) return;
        int seconds = Mathf.CeilToInt(timeLeft);
        if (force || seconds != lastRenderedSeconds)
        {
            lastRenderedSeconds = seconds;
            timerText.text = seconds.ToString();
        }
    }

    /// <summary>Safely toggles a Component/GameObject without null-checking at each call site.</summary>
    private static void SetActive(Component target, bool active)
    {
        if (target != null) target.gameObject.SetActive(active);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    /// <summary>Flashes a short-lived message in the popup label.</summary>
    public  IEnumerator ShowPopup(string text, Color color)
    { 
        Vector2 originalPos = popupText.rectTransform.anchoredPosition;
        if (popupText == null) yield break;
        popupText.text = text;
        popupText.color = color;
        popupText.gameObject.SetActive(true);
        popupText.rectTransform.DOAnchorPos(popupText.rectTransform.anchoredPosition + Vector2.up * popupText.rectTransform.rect.height * 2f, 3f)
        .onComplete = () => {
            SetActive(popupText, false);
            popupText.rectTransform.anchoredPosition = originalPos;
            };
    }


    /// <summary>
    /// True when at least one still-open goal can still be made with the tiles
    /// currently on the board. When no goal config is assigned it falls back to
    /// the classic "10 amounts of 10" goal (value 10).
    /// </summary>
    private bool HasAnyAvailableMoves()
    {
        if (grid == null || score == null) return false;

        List <GoalRuntime> activeGoals = ScoreController.Instance.activeGoals;
        if (activeGoals == null || activeGoals.Count==0)
            return grid.HasAvailableMoves(ScoreController.DefaultGoalValue);

        foreach (GoalRuntime goal in activeGoals)
        {
            if (goal == null || goal.template.itemValue <= 0) continue;
            if (goal.progress>= goal.template.PercentageNeedAmount) continue;
            if (grid.HasAvailableMoves(goal.template.itemValue)) return true;
        }

        return false;
    }

    /// <summary>
    /// Regenerates the board whenever no selection can be made any more. Unlike a
    /// full round reset this does NOT touch the score or the combo streak -- the
    /// round simply continues on a freshly generated board.
    /// </summary>
    private void EnsureAvailableMoves()
    {
        if (!isGameActive) return;

        const int maxRegenAttempts = 10; // safety valve against infinite regeneration
        bool showedPopup = false;
        bool regenerated = false;
        for (int attempt = 0; attempt < maxRegenAttempts && !HasAnyAvailableMoves(); attempt++)
        {
            Debug.Log("NO AVAILABLE MOVES: regenerating the board (attempt " + (attempt + 1) + ")");
            //if (score != null) score.ResetForGridRegen();
            if (grid != null) grid.Generate();

            
        }
        if (regenerated)
        {
            AudioManager.Instance.playShuffleSoundEffect();
            StartCoroutine(NumberGrid.Instance.AnimateTilesToPosition(0.5f));
        }
    }
}