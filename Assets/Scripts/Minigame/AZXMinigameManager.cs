// ============================================================================
//  AZX Minigame Manager
//  --------------------
//  A "make-10" board game:
//    * The board is an (columns x rows) grid of NumberTiles, each holding a
//      random value from 1 to (targetSum - 1) -- i.e. no single tile can ever
//      reach the target on its own.
//    * Drag a box: every non-cleared tile overlapping the box is highlighted
//      and its value feeds the running total shown in the sum preview.
//    * Release the pointer:
//        - total == targetSum -> tiles are cleared, score is gained (with an
//                                 old-osu style combo multiplier), combo grows.
//        - otherwise          -> "MISS", the selection is dropped and the
//                                 combo resets.
//    * The "Reset" button lets the player give up on the current layout and
//      rolls a brand new grid (score is kept, combo is reset).
//
//  Pointer input arrives via Unity's EventSystem because this class implements
//  IPointerDownHandler / IDragHandler / IPointerUpHandler, so the attached
//  GameObject needs a raycast-target Graphic (an Image) covering the play area.
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Controller for the AZX "make-10" minigame: owns the grid, timer, score,
/// combo counter, drag selection and round lifecycle.
/// </summary>
public class AZXMinigameManager : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    // ---------------------------------------------------------------------
    //  Grid configuration  (tuned in the Inspector)
    // ---------------------------------------------------------------------

    [Header("Grid Settings")]
    [Tooltip("Number of tiles per row (x axis).")]
    public int columns = 10;

    [Tooltip("Number of tiles per column (y axis).")]
    public int rows = 17;

    [Tooltip("Gap (in pixels) between neighbouring tiles.")]
    public float spacing = 5f;

    [Tooltip("Pixel size of a single tile.")]
    public Vector2 tileSize = new Vector2(40, 40);

    // ---------------------------------------------------------------------
    //  Gameplay tuning
    // ---------------------------------------------------------------------

    [Header("Gameplay Settings")]
    [Tooltip("Sum the player must reach to clear a selection (10 = classic 'make 10').")]
    public int targetSum = 10;

    [Tooltip("Seconds available each round. Editable here in the Inspector.")]
    public float timeLimit = 95f;

    [Tooltip("Base points per cleared tile, before the combo multiplier.")]
    public int basePointsPerTile = 100;

    [Tooltip("Combo step for the old-osu style multiplier: multiplier = 1 + combo / comboStep.")]
    public int comboStep = 3;

    // ---------------------------------------------------------------------
    //  Scene references
    // ---------------------------------------------------------------------

    [Header("References")]
    [Tooltip("RectTransform that owns all generated tiles.")]
    public RectTransform gridContainer;

    [Tooltip("Prefab carrying a NumberTile component (one per grid cell).")]
    public GameObject tilePrefab;

    [Tooltip("Rectangle highlight shown while dragging.")]
    public RectTransform selectionBox;

    [Tooltip("Live score label (only rewritten when the score changes).")]
    public TextMeshProUGUI scoreText;

    [Tooltip("Live timer label (only rewritten when the shown second changes).")]
    public TextMeshProUGUI timerText;

    [Tooltip("Optional live combo label. Leave empty to keep the HUD unchanged.")]
    public TextMeshProUGUI comboText;

    [Tooltip("Floating feedback text (NICE! / MISS / RESET!).")]
    public TextMeshProUGUI popupText;

    [Tooltip("Running sum preview shown next to the selection box.")]
    public TextMeshProUGUI sumPreviewText;

    [Tooltip("Panel shown when time runs out.")]
    public GameObject gameOverPanel;

    [Tooltip("Final-score label on the game-over panel.")]
    public TextMeshProUGUI finalScoreText;

    [Tooltip("Optional max-combo label on the game-over panel. Leave empty to skip.")]
    public TextMeshProUGUI finalComboText;

    // ---------------------------------------------------------------------
    //  Runtime state
    // ---------------------------------------------------------------------

    private NumberTile[,] grid;             // [x, y] lookup of every tile on the board.
    private bool isGameActive = false;      // Frozen while the round is over.
    private float timeLeft;                 // Seconds remaining (initialised from timeLimit).

    // Scoring / combo
    private int score = 0;                  // Total round score (NOT reset by ResetGrid).
    private int currentCombo = 0;           // Consecutive successfully-cleared tiles.
    private int maxCombo = 0;               // Best combo this session, tracked for future use.

    // Drag-selection state
    private Vector2 startDragPosition;      // Pointer start position in grid-local space.
    private bool isDragging = false;
    private readonly List<NumberTile> currentlySelectedTiles = new List<NumberTile>();

    // Cached last-rendered values: the UI text is only rewritten on change.
    private int lastRenderedScore = int.MinValue;
    private int lastRenderedSeconds = int.MinValue;
    private int lastRenderedCombo = int.MinValue;

    // =====================================================================
    //  Public API  (safe to call from UI buttons)
    // =====================================================================

    public int Score => score;
    public int CurrentCombo => currentCombo;
    public int MaxCombo => maxCombo;        // Background tracking for future features.

    /// <summary>Called automatically on scene load -- starts the first round.</summary>
    private void Start() => StartGame();

    /// <summary>
    /// Starts / fully restarts a round: resets score, timer, combo and grid.
    /// </summary>
    public void StartGame()
    {
        score = 0;
        currentCombo = 0;
        timeLeft = timeLimit;               // Single source of truth -- editable in the Inspector.
        isGameActive = true;

        SetActive(gameOverPanel, false);
        SetActive(selectionBox, false);
        SetActive(popupText, false);
        SetActive(sumPreviewText, false);

        UpdateScoreUI(true);
        UpdateComboUI(true);

        GenerateGrid();
    }

    [ContextMenu("Regenerate Grid")]
    private void RegenerateGridContextMenu()
    {
        GenerateGrid();
    }

    [ContextMenu("Clear Grid")]
    private void ClearGridContextMenu()
    {
        DestroyAllGridChildren();
        grid = null;
#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    /// <summary>
    /// "Give up" / shuffle: keeps the accumulated score but rolls a completely
    /// new board so the round can continue. The current combo resets (new board
    /// = new run) while maxCombo is preserved for the session.
    /// Wire this to a Reset button in the scene.
    /// </summary>
    public void ResetGrid()
    {
        if (!isGameActive) return;
        currentCombo = 0;
        UpdateComboUI(true);

        GenerateGrid();
        if (popupText != null) StartCoroutine(ShowPopup("RESET!", new Color(0.2f, 0.8f, 1f)));
    }

    // =====================================================================
    //  Unity lifecycle
    // =====================================================================

    private void Update()
    {
        if (!isGameActive) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            EndGame();
        }
        UpdateTimerUI(); // Cheap no-op unless the displayed second changed.
    }

    // =====================================================================
    //  Board generation & layout maths
    // =====================================================================

    /// <summary>
    /// Builds a fresh board: destroys any existing tiles, then instantiates one
    /// NumberTile per cell and stores them in the grid array.
    /// </summary>
    private void GenerateGrid()
    {
        if (gridContainer == null || tilePrefab == null)
        {
            Debug.LogWarning("AZXMinigameManager: assign gridContainer and tilePrefab before starting.", this);
            return;
        }

        // Discard the previous board entirely.
        DestroyAllGridChildren();

        grid = new NumberTile[columns, rows];
        GridMetrics metrics = ComputeGridMetrics();

        // Highest value a tile may hold. We use targetSum - 1 so no single tile
        // can equal the target -- you always need a combination of tiles.
        int highestValue = Mathf.Max(1, targetSum - 1);

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                GameObject tileObj = Instantiate(tilePrefab, gridContainer);
                RectTransform rt = tileObj.GetComponent<RectTransform>();

                // Centre every tile at its computed grid slot (grid-local coords).
                rt.anchoredPosition = metrics.GetTilePosition(x, y);
                rt.sizeDelta = tileSize;

                NumberTile tile = tileObj.GetComponent<NumberTile>();
                tile.AutoBind();                                    // Wire up number/bg references.
                tile.Setup(x, y, Random.Range(1, highestValue + 1)); // 1..highestValue inclusive.
                grid[x, y] = tile;
            }
        }
    }

    private void DestroyAllGridChildren()
    {
        if (gridContainer == null) return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            for (int i = gridContainer.childCount - 1; i >= 0; i--)
                DestroyImmediate(gridContainer.GetChild(i).gameObject);
            return;
        }
#endif

        foreach (Transform child in gridContainer)
            Destroy(child.gameObject);
    }

    /// <summary>Pre-computes the layout constants for the current grid settings.</summary>
    private GridMetrics ComputeGridMetrics() => new GridMetrics(columns, rows, tileSize, spacing);

    /// <summary>
    /// Pure-layout helper describing how a (columns x rows) grid of uniform
    /// tiles is packed inside a RectTransform whose pivot sits at its centre.
    ///
    /// Columns advance +X from the left edge, rows advance -Y from the top edge
    /// (Y grows UPWARD in UI space), so cell (0,0) lands in the top-left corner.
    ///
    /// NOTE: this is a static layout -- it does NOT scale the board to fit the
    /// container. If the container is smaller than the computed board size the
    /// tiles simply overflow it (and are clipped if a parent applies a mask).
    /// </summary>
    private readonly struct GridMetrics
    {
        public readonly float TotalWidth;   // full footprint, x axis
        public readonly float TotalHeight;  // full footprint, y axis

        public readonly float stepX;        // centre-to-centre distance, x axis (tileSize.x + spacing)
        public readonly float stepY;        // centre-to-centre distance, y axis (tileSize.y + spacing)

        private readonly Vector2 startPos;  // centre of tile (0,0)

        public GridMetrics(int columns, int rows, Vector2 tileSize, float spacing)
        {
            TotalWidth  = columns * tileSize.x + (columns - 1) * spacing;
            TotalHeight = rows    * tileSize.y + (rows    - 1) * spacing;

            stepX = tileSize.x + spacing;
            stepY = tileSize.y + spacing;

            // Offset half a tile from the container centre so the whole board
            // is symmetric around the container origin.
            startPos = new Vector2(-TotalWidth / 2f + tileSize.x / 2f,
                                    TotalHeight / 2f - tileSize.y / 2f);
        }

        /// <summary>Returns the anchored position (grid-local) of cell (x, y).</summary>
        public Vector2 GetTilePosition(int x, int y) =>
            new Vector2(startPos.x + x * stepX, startPos.y - y * stepY);
    }

    // =====================================================================
    //  Pointer input & drag selection
    // =====================================================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isGameActive || gridContainer == null) return;

        isDragging = true;

        // Record where the drag began, converted into grid-container space so
        // later positions are comparable regardless of the canvas set-up.
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridContainer, eventData.position, eventData.pressEventCamera, out startDragPosition))
        {
            SetActive(selectionBox, true);
            SetActive(sumPreviewText, true);
            UpdateSelectionBox(eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !isGameActive || gridContainer == null) return;
        UpdateSelectionBox(eventData);
    }

    /// <summary>
    /// Re-positions/sizes the selection box around the drag rectangle and
    /// re-runs tile highlighting.
    /// </summary>
    private void UpdateSelectionBox(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridContainer, eventData.position, eventData.pressEventCamera, out Vector2 currentDragPosition))
            return;

        // Normalise the drag into a stable min/max rectangle (works for any
        // drag direction -- this is what keeps sizeDelta positive).
        Vector2 min = Vector2.Min(startDragPosition, currentDragPosition);
        Vector2 max = Vector2.Max(startDragPosition, currentDragPosition);

        if (selectionBox != null)
        {
            // The box is centred at the rectangle midpoint and sized to span it.
            selectionBox.anchoredPosition = min + (max - min) / 2f;
            selectionBox.sizeDelta = max - min;
        }

        HighlightTilesInBounds(min, max);
    }

    /// <summary>
    /// Highlights every non-cleared tile whose rect overlaps the drag rectangle
    /// and feeds the live sum preview.
    ///
    /// A drag box always selects exactly one axis-aligned rectangle of grid
    /// positions (see HasAvailableMoves for the reasoning), which is what keeps
    /// the move-checker consistent with the real mechanic.
    /// </summary>
    private void HighlightTilesInBounds(Vector2 min, Vector2 max)
    {
        if (grid == null) return;

        currentlySelectedTiles.Clear();
        int sum = 0;

        int width  = grid.GetLength(0);
        int height = grid.GetLength(1);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                NumberTile tile = grid[x, y];
                if (tile.isCleared) continue;               // cleared tiles are inert

                RectTransform rt = tile.GetComponent<RectTransform>();
                Vector2 halfSize = rt.sizeDelta * 0.5f;

                // Classic AABB overlap test (both shapes are axis-aligned).
                bool overlaps = AABBRectsOverlap(min, max, rt.anchoredPosition, halfSize);

                if (overlaps)
                {
                    currentlySelectedTiles.Add(tile);
                    sum += tile.value;
                    tile.SetSelected(true);
                }
                else
                {
                    tile.SetSelected(false);
                }
            }
        }

        UpdateSumPreview(sum);
    }

    /// <summary>
    /// AABB overlap between the drag box [boxMin..boxMax] and a tile centred at
    /// tileCenter with half-extents halfSize. Strict comparisons mean a zero-area
    /// box selects nothing.
    /// </summary>
    private static bool AABBRectsOverlap(Vector2 boxMin, Vector2 boxMax, Vector2 tileCenter, Vector2 halfSize)
    {
        return (tileCenter.x + halfSize.x > boxMin.x) && (tileCenter.x - halfSize.x < boxMax.x)
            && (tileCenter.y + halfSize.y > boxMin.y) && (tileCenter.y - halfSize.y < boxMax.y);
    }

    /// <summary>
    /// Updates the live sum label and its colour:
    /// green = exactly at target, red = overshot, white = still below.
    /// </summary>
    private void UpdateSumPreview(int sum)
    {
        if (sumPreviewText == null) return;

        sumPreviewText.text = sum.ToString();
        sumPreviewText.color = sum == targetSum ? Color.green
                             : sum >  targetSum ? Color.red
                             : Color.white;

        // Keep the preview glued to the selection box.
        if (selectionBox != null) sumPreviewText.rectTransform.position = selectionBox.position;
    }

    // =====================================================================
    //  Match resolution, scoring & combo
    // =====================================================================

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging || !isGameActive) return;
        isDragging = false;

        SetActive(selectionBox, false);
        SetActive(sumPreviewText, false);

        int sum = TotalValue(currentlySelectedTiles);

        if (currentlySelectedTiles.Count > 0 && sum == targetSum)
            ResolveMatch();
        else if (currentlySelectedTiles.Count > 0)
            ResolveMiss(sum);

        currentlySelectedTiles.Clear();
    }

    /// <summary>
    /// A successful match. Old-osu style combo handling:
    ///   * combo counts completed MATCHES, +1 per match (NOT per tile);
    ///   * the multiplier (1 + combo / comboStep) is derived from the UPDATED
    ///     combo, so each comboStep consecutive matches raises the multiplier.
    /// </summary>
    private void ResolveMatch()
    {
        int cleared = currentlySelectedTiles.Count;

        foreach (NumberTile tile in currentlySelectedTiles)
            tile.ClearTile();

        // Combo grows by 1 per completed match.
        AddCombo(1);

        // Old-osu style multiplier based on the current combo.
        int comboMultiplier = 1 + currentCombo / Mathf.Max(1, comboStep);
        AddScore(basePointsPerTile * cleared * comboMultiplier);

        if (popupText != null) StartCoroutine(ShowPopup("NICE!", Color.green));
    }

    /// <summary>An invalid selection: drop the highlight and break the combo.</summary>
    private void ResolveMiss(int sum)
    {
        foreach (NumberTile tile in currentlySelectedTiles)
            tile.SetSelected(false);

        if (sum > 0) // dragging over empty space shouldn't break the combo
        {
            ResetCombo();
            if (popupText != null) StartCoroutine(ShowPopup("MISS", Color.red));
        }
    }

    private static int TotalValue(List<NumberTile> tiles)
    {
        int sum = 0;
        foreach (NumberTile t in tiles) sum += t.value;
        return sum;
    }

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

    private void ResetCombo()
    {
        currentCombo = 0;
        UpdateComboUI();
    }

    // =====================================================================
    //  Move analysis  (NOT called from gameplay; kept for future use)
    // =====================================================================

    /// <summary>
    /// Returns true when the board still contains at least one winning box-move.
    ///
    /// NOTE: currently unused by gameplay -- the player handles a stale board by
    /// pressing ResetGrid. It is kept as a ready-made utility (e.g. to detect a
    /// stalemate or auto-highlight a hint later on).
    ///
    /// Why rectangles are ALL possible moves: a drag box selects every tile
    /// whose rect overlaps the box. Tile 'columns' occupy disjoint, ordered
    /// intervals on the x axis, so if a box overlaps columns c1 and c3
    /// (c1 &lt; c2 &lt; c3) it must also overlap c2 -- by interval order. The selected
    /// set is therefore always [rowStart..rowEnd] x [colStart..colEnd]:
    /// a contiguous position rectangle. Enumerating every such rectangle covers
    /// every reachable move.
    ///
    /// Complexity: O(rows^2 * cols) for the vertical band accumulation plus
    /// O(rows^2 * cols^2) for the horizontal sweeps, with an early-out whenever
    /// a running total overshoots the (non-negative) target.
    /// </summary>
    private bool HasAvailableMoves()
    {
        if (grid == null) return false;

        int width  = grid.GetLength(0);
        int height = grid.GetLength(1);
        int[] columnSums = new int[width]; // per-column totals for the current row band

        for (int rowStart = 0; rowStart < height; rowStart++)
        {
            for (int c = 0; c < width; c++) columnSums[c] = 0; // start a fresh band

            for (int rowEnd = rowStart; rowEnd < height; rowEnd++)
            {
                // Extend the band one row downwards (cleared tiles add nothing).
                for (int c = 0; c < width; c++)
                    if (!grid[c, rowEnd].isCleared)
                        columnSums[c] += grid[c, rowEnd].value;

                // Sweep the horizontal axis: any contiguous column range whose
                // total equals targetSum is a valid move.
                for (int colStart = 0; colStart < width; colStart++)
                {
                    int sum = 0;
                    for (int colEnd = colStart; colEnd < width; colEnd++)
                    {
                        sum += columnSums[colEnd];
                        if (sum == targetSum) return true;
                        if (sum >  targetSum) break; // values are >= 0 -> the sum only grows
                    }
                }
            }
        }

        return false;
    }

    // =====================================================================
    //  UI helpers & round lifecycle
    // =====================================================================

    /// <summary>Rewrites the score label only when the score has actually changed.</summary>
    private void UpdateScoreUI(bool force = false)
    {
        if (scoreText == null) return;
        if (force || score != lastRenderedScore)
        {
            lastRenderedScore = score;
            scoreText.text = score.ToString();
        }
    }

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

    /// <summary>Rewrites the (optional) combo label only when the combo changes.</summary>
    private void UpdateComboUI(bool force = false)
    {
        if (comboText == null) return;
        if (force || currentCombo != lastRenderedCombo)
        {
            lastRenderedCombo = currentCombo;
            comboText.text = currentCombo.ToString()+" X";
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
    private IEnumerator ShowPopup(string text, Color color)
    {
        popupText.text = text;
        popupText.color = color;
        popupText.gameObject.SetActive(true);
        yield return new WaitForSeconds(0.5f);
        popupText.gameObject.SetActive(false);
    }

    /// <summary>Time is up: freeze input, reveal the game-over panel and write the results.</summary>
    private void EndGame()
    {
        isGameActive = false;
        isDragging = false;
        SetActive(selectionBox, false);
        SetActive(sumPreviewText, false);

        SetActive(gameOverPanel, true);
        if (finalScoreText != null) finalScoreText.text = $"FINAL SCORE\n{score}";
        if (finalComboText != null) finalComboText.text = $"MAX COMBO\n{maxCombo}";
    }
}