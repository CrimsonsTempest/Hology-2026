// ============================================================================
//  ScoreController
//  ---------------
//  The "score controller" part of the AZX minigame. Owns the running score, the
//  old-osu style combo multiplier, and -- crucially -- the WIN CONDITION: a list
//  of goals the player must fully satisfy to end the round as a victory.
//
//  Goals come from an AZXGoalConfig ScriptableObject. Each goal is
//  "make a selection whose sum == itemValue, needAmount times". A selection only
//  counts toward a goal when its sum exactly equals that goal's value, a single
//  selection satisfies at most one goal, and when EVERY goal is complete the
//  round is complete (IsRoundComplete) so the game controller can end the game.
//
//  When no ScriptableObject is assigned (or its list is empty) a default goal of
//  "10 amounts of 10" is used: successfully make sum 10 exactly ten times.
//
//  Goal progress is shown in a left-corner HUD (goalListRoot) with one row per
//  goal reading e.g. "5 of 10 Pupuk (20)".
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

/// <summary>
/// Owns the score, combo and the goal-based win condition for the AZX minigame.
/// </summary>
public class ScoreController : MonoBehaviour
{

    //  Singleton

    public static ScoreController Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }




    // ---------------------------------------------------------------------
    //  Scoring & combo tuning  (Inspector)
    // ---------------------------------------------------------------------

    [Header("Scoring")]
    [Tooltip("Base points per cleared tile, before the combo multiplier.")]
    public int basePointsPerTile = 100;

    [Tooltip("Combo step for the old-osu style multiplier: multiplier = 1 + combo / comboStep.")]
    public int comboStep = 3;

    // ---------------------------------------------------------------------
    //  Win-condition goals
    // ---------------------------------------------------------------------

    [Header("Goals")]
    [Tooltip("ScriptableObject holding the goal list (name / value / amount / sprite). " +
             "When null or empty the classic '10 amounts of 10' goal is used.")]
    public AZXGoalConfig goalConfig;
    public List<AZXGoalConfig> goalConfigs;
    public List<AZXGoalConfig> goalConfigsInfinite;

    public int day;

    /// <summary>Fallback goal used when no ScriptableObject is configured.</summary>
    public const string DefaultGoalName = "Target";
    public const int DefaultGoalValue = 10;
    public const int DefaultGoalAmount = 10;
    [SerializeField] public int DefaultLimitWidth = 10;

    // ---------------------------------------------------------------------
    //  Goal HUD (left corner)
    // ---------------------------------------------------------------------

    [Header("Goal HUD")]
    [Tooltip("Vertical list of goal rows shown in the left corner. Optional; rows are rebuilt on Reset().")]
    public RectTransform goalListRoot;

    [Tooltip("Optional prefab for a goal row (must contain a TextMeshProUGUI; add an " +
             "Image child to show the item sprite). When empty a simple Icon + text row is built at runtime.")]
    public GameObject goalRowPrefab;

    // ---------------------------------------------------------------------
    //  Game Options
    // ---------------------------------------------------------------------

    [Header("Game Options")]
    [Tooltip("If true, the game will not be limited by time.")]
    public bool ignoreTimeLimit = false;


    // ---------------------------------------------------------------------
    //  UI references
    // ---------------------------------------------------------------------

    [Header("HUD References")]
    [Tooltip("Live score label (only rewritten when the score changes).")]
    public TextMeshProUGUI scoreText;

    [Tooltip("Optional live combo label. Leave empty to keep the HUD unchanged.")]
    public TextMeshProUGUI comboText;
    public NumberGrid grid;


    // ---------------------------------------------------------------------
    //  Runtime state
    // ---------------------------------------------------------------------

    /// <summary>A goal plus its live "how many matched out of the total" counter.</summary>
   

    /// <summary>One generated HUD row (icon + label) driven by a GoalRuntime.</summary>
    private sealed class GoalRow
    {
        public readonly GameObject root;
        public readonly Image icon; // may be null (no sprite / row without an Image)
        public readonly TextMeshProUGUI label;
        public readonly Slider progressBar; //  progress bar 
        public readonly RectTransform progresslimit; // progress bar transform


        public GoalRow(GameObject root, Image icon, TextMeshProUGUI label, Slider progressBar, RectTransform progresslimit)
        {
            this.root = root;
            this.icon = icon;
            this.label = label;
            this.progressBar = progressBar;
            this.progresslimit = progresslimit;
        }

        private RectTransform fillRect;
        public void SetProgress(int progress, ScoreGoal goal)
        {
            if (label == null) return;
            bool complete = progress >= goal.TotalAmount;
            label.color = complete ? new Color(0.4f, 1f, 0.4f) : Color.black;
            label.text = complete
                ?  goal.itemName + " Cukup!":  
                 string.Format("{0}({1}) {2}% dari {3}% yang dibutuhkan ", goal.itemName , goal.itemValue, progress, goal.TotalAmount);
                
            if (icon != null)
            {
                icon.color = complete ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            }
            if (progressBar != null)
            {
                progressBar.value = Mathf.Clamp01((float)progress /100f);
            }
            if (progresslimit != null)
            {
                if (fillRect == null)
                    fillRect = progressBar.transform.Find("Fill Area/Fill").GetComponent<RectTransform>();
                float xPos = (-fillRect.rect.width / 2f) + (fillRect.rect.width * (goal.PercentageNeedAmount * 0.01f));
                progresslimit.anchoredPosition = new Vector2(xPos, fillRect.anchoredPosition.y);
                progresslimit.sizeDelta = new Vector2(ScoreController.Instance.DefaultLimitWidth, fillRect.rect.height);
            }
        }
    }

    public readonly List<GoalRuntime> activeGoals = new List<GoalRuntime>();
    private readonly List<GoalRow> goalRows = new List<GoalRow>();

    private int score = 0;                  // Total round score (NOT reset by a grid reset).
    private int currentCombo = 0;           // Consecutive successfully-cleared matches.
    private int maxCombo = 0;               // Best combo this session.

    private int lastRenderedScore = int.MinValue;
    private int lastRenderedCombo = int.MinValue;

    // ---------------------------------------------------------------------
    //  Public API
    // ---------------------------------------------------------------------

    public int Score => score;
    public int CurrentCombo => currentCombo;
    public int MaxCombo => maxCombo;
    public int GoalCount => activeGoals.Count;

    /// <summary>True once every goal has been satisfied (the victory condition).</summary>
    public bool IsRoundComplete { get; private set; }

    /// <summary>
    /// True when a selection summing to <paramref name="sum"/> can still count
    /// towards an incomplete goal (used to colour the live sum preview).
    /// </summary>
    public bool IsAnyGoalValue(int sum)
    {
        foreach (GoalRuntime goal in activeGoals)
            if (goal.IsOpen && goal.template.itemValue == sum) return true;
        return false;
    }

    /// <summary>
    /// Highest value among the still-open goals, or -1 when every goal is done.
    /// A selection above this can never match anything and may be shown red.
    /// </summary>
    public int MaxOpenGoalValue
    {
        get
        {
            int max = -1;
            foreach (GoalRuntime goal in activeGoals)
                if (goal.IsOpen && goal.template.itemValue > max)
                    max = goal.template.itemValue;
            return max;
        }
    }

    /// <summary>
    /// Resets score, combo and goals for a brand-new round. Also rebuilds the
    /// goal HUD rows from the current configuration.
    /// </summary>
    public void Reset()
    {
        BuildGoals();
        score = 0;
        currentCombo = 0;
        maxCombo = 0;
        IsRoundComplete = false;
        UpdateScoreUI(true);
        UpdateComboUI(true);
        RebuildGoalHUD();
    }

    /// <summary>
    /// Resets the goals and HUD for grid regeneration (e.g., when no moves left)
    /// without affecting the current score or combo streak.
    /// </summary>
    [ContextMenu("Reset Goals for Grid Regen")]
    public void ResetForGridRegen()
    {
        BuildGoals();
        IsRoundComplete = false;
        RebuildGoalHUD();
        // Note: score and combo are intentionally left unchanged to preserve streak
    }

    public void ResetGridPunishment()
    {//check if game is started and reset the grid if the game is started
        if (grid == null || grid.isActiveAndEnabled == false) return;
        //ResetForGridRegen();
        ResetCombo();
        grid.Generate();
        StartCoroutine(grid.AnimateTilesToPosition(0.5f));
        AudioManager.Instance.playShuffleSoundEffect();
    }

    // ---------------------------------------------------------------------
    //  Internals: goal setup
    // ---------------------------------------------------------------------


    /// <summary>
    /// Tries to apply a selection to the goals. When the selection's sum equals
    /// an incomplete goal's value it is registered: that goal gains one progress
    /// count, combo grows and score is awarded. Returns the matched goal when
    /// the selection was a winning match, otherwise null.
    /// </summary>
    public ScoreGoal RegisterMatch(int sum, int clearedTiles)
    {
        GoalRuntime goal = FindOpenGoalForSum(sum);
        if (goal == null) return null;

        goal.progress = Mathf.Min(goal.Total, goal.progress + goal.template.RegisterValue); // increment progress, but never exceed the total

        // Each goal can define its own points per tile; 0 (or unset) falls back to
        // the controller-wide basePointsPerTile, which defaults to 100.
        int goalPoints = goal.template.pointsPerTile > 0 ? goal.template.pointsPerTile : basePointsPerTile;
        float comboMultiplier = 1 + currentCombo /(float)Mathf.Max(1, comboStep);
        AddScore((int)(goalPoints * comboMultiplier));
        AddCombo(1);

        // Refresh just this goal's HUD row.
        int index = activeGoals.IndexOf(goal);
        if (index >= 0 && index < goalRows.Count)
            goalRows[index].SetProgress(goal.progress, goal.template);

        //if this goal is complete, show pupup this goal is complete
        if (goal.progress >= goal.Total)
        {
            StartCoroutine(AZXGameController.Instance.ShowPopup(goal.template.itemName + " Cukup!", Color.green));
            AudioManager.Instance.playCrossoutSoundEffect();
        }

        IsRoundComplete = true;
        foreach (GoalRuntime g in activeGoals)
            if (g.IsOpen) { IsRoundComplete = false; break; }

        return goal.template;
    }

    /// <summary>Breaks the combo (a miss). Keeps the accumulated score.</summary>
    public void ResetCombo()
    {
        currentCombo = 0;
        UpdateComboUI();
    }

    // ---------------------------------------------------------------------
    //  Internals: goal setup
    // ---------------------------------------------------------------------
[ContextMenu("Build Goals")]
    private void BuildGoals()
    {
        activeGoals.Clear();
        if (PlayerStatsDataManager.instance != null && GameModeManager.Instance.IsStoryMode())
        {
            int day = PlayerStatsDataManager.instance.Playerdata.DayStory;
        Debug.Log("Day: "+day+" GoalConfig: "+goalConfig.name);
        goalConfig= goalConfigs[day-1];
        }
        else if (PlayerStatsDataManager.instance != null && GameModeManager.Instance.IsInfiniteMode())
        {
            int day = PlayerStatsDataManager.instance.Playerdata.DayInfinite;
            goalConfig = goalConfigsInfinite[Random.Range(0, goalConfigsInfinite.Count)];

            Debug.Log("Day: " + day + " GoalConfig: " + goalConfig.name);
        }
        else
        {
            goalConfig = goalConfigs[Random.Range(0, goalConfigs.Count)];
        }

        if (goalConfig != null && !goalConfig.IsEmpty)
        {
            foreach (ScoreGoal configGoal in goalConfig.goals)
            {
                if (configGoal == null || configGoal.itemValue <= 0 || configGoal.PercentageNeedAmount <= 0) continue;
                activeGoals.Add(new GoalRuntime(configGoal));
            }
        }

        // Fallback: classic "10 amounts of 10".
        if (activeGoals.Count == 0)
        {
            activeGoals.Add(new GoalRuntime(new ScoreGoal
            {
                itemName = DefaultGoalName,
                itemValue = DefaultGoalValue,
                PercentageNeedAmount = DefaultGoalAmount,
            }));
        }
    }

    private GoalRuntime FindOpenGoalForSum(int sum)
    {
        foreach (GoalRuntime goal in activeGoals)
            if (goal.IsOpen && goal.template.itemValue == sum) return goal;
        return null;
    }

    // ---------------------------------------------------------------------
    //  Internals: goal HUD rows
    // ---------------------------------------------------------------------

    private void RebuildGoalHUD()
    {
        foreach (Transform child in goalListRoot )
{
    Destroy(child.gameObject);
}

        for (int i = goalRows.Count - 1; i >= 0; i--) DestroyRow(goalRows[i]);
        goalRows.Clear();

        if (goalListRoot == null) return; // HUD is optional

        for (int i = 0; i < activeGoals.Count; i++)
        {
            GoalRuntime goal = activeGoals[i];
            GoalRow row = CreateGoalRow(goal.template);
            if (row == null) continue;
            row.SetProgress(goal.progress, goal.template);
            goalRows.Add(row);
        }
    }

    private void DestroyRow(GoalRow row)
    {
        if (row == null || row.root == null) return;
#if UNITY_EDITOR
        if (!Application.isPlaying) DestroyImmediate(row.root);
        else
#endif
            Destroy(row.root);
    }

    private GoalRow CreateGoalRow(ScoreGoal goal)
    {
        GameObject rowGO;

        if (goalRowPrefab != null)
        {
            rowGO = Instantiate(goalRowPrefab, goalListRoot);
        }
        else
        {
            rowGO = new GameObject("GoalRow", typeof(RectTransform));
            rowGO.transform.SetParent(goalListRoot, false);

            var layout = rowGO.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.spacing = 6f;

            var fitter = rowGO.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        Image icon = goal.itemSprite != null ? ExtractIcon(rowGO, goal.itemSprite) : null;

        TextMeshProUGUI label = rowGO.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null)
        {
            var labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(rowGO.transform, false);

            label = labelGO.AddComponent<TextMeshProUGUI>();
            label.fontSize = 24;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            if (scoreText != null)
            {
                label.font = scoreText.font;
                label.fontSharedMaterial = scoreText.fontSharedMaterial;
            }
        }

        Slider progressBar = rowGO.GetComponentInChildren<Slider>(true);
        RectTransform progresslimit = progressBar.transform.Find("ProgressLimit").GetComponent<RectTransform>();
        

        return new GoalRow(rowGO, icon, label, progressBar,progresslimit);
    }

    /// <summary>
    /// Finds the row's icon Image (first one found) and assigns the sprite; when
    /// no Image exists one is created with a fixed 32x32 layout slot.
    /// </summary>
    private static Image ExtractIcon(GameObject row, Sprite sprite)
    {
        Image image = row.GetComponentInChildren<Image>(true);
        if (image == null)
        {
            var iconGO = new GameObject("Icon", typeof(RectTransform));
            iconGO.transform.SetParent(row.transform, false);

            image = iconGO.AddComponent<Image>();
            var layoutElement = iconGO.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 32f;
            layoutElement.preferredHeight = 32f;
        }

        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // ---------------------------------------------------------------------
    //  Internals: score / combo
    // ---------------------------------------------------------------------

    private void AddScore(int amount)
    {
        score += amount;
        UpdateScoreUI(); // event-driven: the label is rewritten only if the value changed
    }

    private void AddCombo(int amount)
    {
        currentCombo += amount;
        if (currentCombo > maxCombo) maxCombo = currentCombo; // background tracking
        UpdateComboUI();
    }

    /// <summary>Rewrites the score label only when the score has actually changed.</summary>
    private void UpdateScoreUI(bool force = false)
    {
        if (scoreText == null) return;
        if (force || score != lastRenderedScore)
        {
            lastRenderedScore = score;
            scoreText.text = score.ToString()+" pts";
        }
    }

    /// <summary>Rewrites the (optional) combo label only when the combo changes.</summary>
    private void UpdateComboUI(bool force = false)
    {
        if (comboText == null) return;
        if (force || currentCombo != lastRenderedCombo)
        {
            lastRenderedCombo = currentCombo;
            comboText.text = currentCombo.ToString() + " X";
        }
    }
}

 public class GoalRuntime
    {
        public readonly ScoreGoal template;
        public int progress;

        public GoalRuntime(ScoreGoal template)
        {
            this.template = template;
            progress = 0;
        }

        /// <summary>Total number of matches required to complete this goal.</summary>
        public int Total => Mathf.Max(0, template.TotalAmount);

        /// <summary>True while the goal still has matches left to complete.</summary>
        public bool IsOpen => progress < Total;
    }