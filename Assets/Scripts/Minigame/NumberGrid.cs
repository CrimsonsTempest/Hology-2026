// ============================================================================
//  NumberGrid
//  ----------
//  The "grid object" part of the AZX minigame. This component lives ON the
//  GridContainer object, which is also the play area (it must carry a
//  raycast-target Graphic -- usually a transparent Image -- so the EventSystem
//  delivers pointer/drag events to it).
//
//  Responsibilities:
//    * Own the board: columns/rows/spacing/tileSize, the tilePrefab, the
//      NumberTile[,] layout and the layout maths (GridMetrics).
//    * Own tile generation / clearing (Generate / DestroyTiles / ClearTiles).
//    * Own the drag box selection: convert pointer positions into grid-local
//      space, AABB-test tiles against the box and highlight / un-highlight them.
//    * Broadcast the selection to interested parties (the game controller) via
//      SelectionChanged / SelectionResolved so the controller can draw the box,
//      colour the sum preview and resolve a match or a miss.
//
//  This class deliberately knows NOTHING about the round, the timer, scoring or
//  the win condition -- those live in AZXGameController / ScoreController.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Owns the AZX tile board: generation, layout and the drag-box selection.
/// Lives on the GridContainer object (the play area). Raise events back to the
/// game controller instead of owning the round lifecycle.
/// </summary>
public class NumberGrid : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{



    public static NumberGrid Instance;

    void Awake()
    {
        Instance = this;
    }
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

    [Tooltip("Prefab carrying a NumberTile component (one per grid cell).")]
    public GameObject tilePrefab;

[Tooltip("Sprites for the numbered tiles")]
    [SerializeField] Sprite[] numberSprites; // Sprites for numbers 0..9


    // ---------------------------------------------------------------------
    //  Events  (consumed by AZXGameController)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Raised every frame while a drag box is being drawn. Carries the tiles
    /// currently under the box, their total value, and the box rectangle in
    /// grid-local space (so the controller can position/resize the selection
    /// box and colour the sum preview).
    /// </summary>
    public event Action<IReadOnlyList<NumberTile>, int, Vector2, Vector2> SelectionChanged;

    /// <summary>
    /// Raised once when the pointer is released. Carries the tiles that were
    /// inside the final selection and their total value, so the controller can
    /// resolve a match or a miss.
    /// </summary>
    public event Action<IReadOnlyList<NumberTile>, int> SelectionResolved;

    // ---------------------------------------------------------------------
    //  Runtime state
    // ---------------------------------------------------------------------

    private NumberTile[,] grid;                 // [x, y] lookup of every tile on the board.
    private int lastTargetSum = 10;             // Remembered so editor re-generate uses the same rule.
    private int _tileval; 

    private Vector2 startDragPosition;          // Drag start in grid-local space.
    private bool isDragging;
    private int activePointerId = NoPointer;    // pointer/button that started the drag (NoPointer = none)
    private const int NoPointer = int.MinValue;
    private readonly List<NumberTile> currentlySelectedTiles = new List<NumberTile>();

    /// <summary>
    /// When false the grid ignores pointer input entirely (set by the game
    /// controller while the round is over).
    /// </summary>
    public bool InteractionEnabled { get; set; } = true;

    // ---------------------------------------------------------------------
    //  Public queries
    // ---------------------------------------------------------------------

    public bool IsEmpty => grid == null;
    public int Width  => grid?.GetLength(0) ?? 0;
    public int Height => grid?.GetLength(1) ?? 0;

    /// <summary>Returns the tile at (x, y) or null when the board is empty.</summary>
    public NumberTile GetTile(int x, int y) => grid != null ? grid[x, y] : null;

    /// <summary>RectTransform that owns the tiles (this component's own transform).</summary>
    public RectTransform Container => (RectTransform)transform;

    // =====================================================================
    //  Board generation & layout maths
    // =====================================================================

    /// <summary>
    /// Builds a fresh board: destroys any existing tiles, then instantiates one
    /// NumberTile per cell. The highest tile value is 9
    /// </summary>
    public void Generate()
    {
        if(NumberTile.container==null){
            NumberTile.container=Container;
            NumberTile.setSpawnPoint();
        }

        if (tilePrefab == null)
        {
            Debug.LogWarning("NumberGrid: assign tilePrefab before generating.", this);
            return;
        }

        DestroyTiles();

        grid = new NumberTile[columns, rows];
        GridMetrics metrics = ComputeGridMetrics();

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                GameObject tileObj = Instantiate(tilePrefab, Container);
                RectTransform rt = tileObj.GetComponent<RectTransform>();

                rt.anchoredPosition = metrics.GetTilePosition(x, y);

                rt.sizeDelta = tileSize;

                NumberTile tile = tileObj.GetComponent<NumberTile>();
                tile.AutoBind();             

                _tileval = UnityEngine.Random.Range(1, 10);


                tile.gridPosition = rt.anchoredPosition;

                tile.Setup(x, y, _tileval, numberSprites[_tileval-1]);
                tile.gridPosition = rt.anchoredPosition;   // remember the slot for the miss-jump settle
                grid[x, y] = tile;
            }
        }
    }

    public IEnumerator AnimateTilesToPosition(float duration = 0.5f)
    {       
         string stackTrace = StackTraceUtility.ExtractStackTrace();

                Debug.Log($"Something happened! \nStack Trace:\n{stackTrace}");
        if (grid == null)
            yield break;

        for (int x = 0; x < grid.GetLength(0); x++)
        {
            for (int y = 0; y < grid.GetLength(1); y++)
            {
                NumberTile tile = grid[x, y];
                if (tile != null && !tile.isCleared)
                {
                    tile.SpawnTileAnimated(duration);
                }
            }
        }
    }

    /// <summary>Removes every generated tile from the container.</summary>
    public void DestroyTiles()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            for (int i = Container.childCount - 1; i >= 0; i--)
                DestroyImmediate(Container.GetChild(i).gameObject);
            return;
        }
#endif
        foreach (Transform child in Container)
            Destroy(child.gameObject);
    }

    /// <summary>Pre-computes the layout constants for the current grid settings.</summary>
    private GridMetrics ComputeGridMetrics() => new GridMetrics(columns, rows, tileSize, spacing);

    // =====================================================================
    //  Selection helpers  (used by the game controller)
    // =====================================================================

    /// <summary>Total value of a set of tiles.</summary>
    public static int GetTotalValue(IReadOnlyList<NumberTile> tiles)
    {
        int sum = 0;
        foreach (NumberTile t in tiles) sum += t.value;
        return sum;
    }

    /// <summary>Hides the given tiles from play (a successful match).</summary>
    public void ClearTiles(IReadOnlyList<NumberTile> tiles)
    {
        foreach (NumberTile tile in tiles) tile.ClearTile();
    }

    /// <summary>Un-highlights and forgets the current selection (a miss).</summary>
    public void ClearSelection()
    {
        foreach (NumberTile tile in currentlySelectedTiles)
            tile.SetSelected(false);
        currentlySelectedTiles.Clear();
    }

    /// <summary>
    /// Aborts any drag in progress: clears the drag flag and un-highlights /
    /// forgets the current selection. Called by the game controller when a round
    /// stops or restarts so stale pointer state from a previous board can never
    /// leak into the next one.
    /// </summary>
    public void CancelSelection()
    {
        isDragging = false;
        activePointerId = NoPointer;   // no stale drag state can survive a round restart
        ClearSelection();
    }

    // =====================================================================
    //  Pointer input & drag selection
    // =====================================================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!InteractionEnabled || grid == null) return;

        // Only the initial LEFT press may start a drag. Extra buttons (right /
        // middle) and extra touch fingers are ignored while a drag is active,
        // so a right click can never reset the drag anchor or "cancel" a bad
        // selection mid-drag. (Mouse buttons and touch fingers each get their
        // own pointerId from the EventSystem, so the id check below blocks
        // them all with one mechanism.)
        if (isDragging) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;

        activePointerId = eventData.pointerId;
        isDragging = true;

        // Record where the drag began in grid-local space so later positions
        // are comparable regardless of the canvas set-up.
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Container, eventData.position, eventData.pressEventCamera, out startDragPosition))
        {
            UpdateSelectionBox(eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Only the pointer that started the drag may update the selection box;
        // right/middle/other-finger drags are ignored entirely. The button
        // check also guards against input modules that reuse the same
        // pointerId for every mouse button.
        if (!isDragging || eventData.pointerId != activePointerId || eventData.button != PointerEventData.InputButton.Left || !InteractionEnabled || grid == null) return;
        UpdateSelectionBox(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Only the release of the pointer that started the drag resolves it;
        // right/middle/other-finger releases are ignored entirely. The button
        // check also guards against input modules that reuse the same
        // pointerId for every mouse button.
        if (!isDragging || eventData.pointerId != activePointerId) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;
        isDragging = false;
        activePointerId = NoPointer;

        // Hand the final selection to the controller, then drop the highlight.
        var resolved = new List<NumberTile>(currentlySelectedTiles);
        int sum = GetTotalValue(resolved);
        ClearSelection();
        SelectionResolved?.Invoke(resolved, sum);
    }

    /// <summary>
    /// Re-runs the AABB selection for the current drag rectangle and broadcasts
    /// the live selection so the controller can draw the box and sum preview.
    /// </summary>
    private void UpdateSelectionBox(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Container, eventData.position, eventData.pressEventCamera, out Vector2 currentDragPosition))
            return;

        // Calculate a safe, positive box from the raw mouse points
        Vector2 min = Vector2.Min(startDragPosition, currentDragPosition);
        Vector2 max = Vector2.Max(startDragPosition, currentDragPosition);

        HighlightTilesInBounds(min, max);
        
        // Pass the raw, positive-sized bounds to the controller
        SelectionChanged?.Invoke(currentlySelectedTiles, GetTotalValue(currentlySelectedTiles), min, max);
    }

    /// <summary>
    /// Highlights every non-cleared tile whose rect overlaps the drag rectangle.
    ///
    /// A drag box always selects exactly one axis-aligned rectangle of grid
    /// positions (see HasAvailableMoves for the reasoning), which keeps the
    /// move-checker consistent with the real mechanic.
    /// </summary>
    private void HighlightTilesInBounds(Vector2 min, Vector2 max)
    {
        if (grid == null) return;

        currentlySelectedTiles.Clear();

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

                bool overlaps = AABBRectsOverlap(min, max, rt.anchoredPosition, halfSize);

                if (overlaps)
                {
                    currentlySelectedTiles.Add(tile);
                    tile.SetSelected(true);
                }
                else
                {
                    tile.SetSelected(false);
                }
            }
        }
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

    // =====================================================================
    //  Move analysis  (NOT called from gameplay; kept for future use)
    // =====================================================================

    /// <summary>
    /// Returns true when the board still contains at least one winning box-move.
    ///
    /// NOTE: currently unused by gameplay -- the player handles a stale board by
    /// pressing Reset. It is kept as a ready-made utility (e.g. to detect a
    /// stalemate or auto-highlight a hint later on).
    ///
    /// Why rectangles are ALL possible moves: a drag box selects every tile
    /// whose rect overlaps the box. Tile columns occupy disjoint, ordered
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
public bool HasAvailableMoves(int targetSum)
{
    if (grid == null) return false;

    int width  = grid.GetLength(0);
    int height = grid.GetLength(1);
    int[] columnSums = new int[width]; 

    for (int rowStart = 0; rowStart < height; rowStart++)
    {
        for (int c = 0; c < width; c++) columnSums[c] = 0; 

        for (int rowEnd = rowStart; rowEnd < height; rowEnd++)
        {
            // Tambahkan nilai ke band baris (tile yang sudah di-clear tidak dihitung)
            for (int c = 0; c < width; c++)
            {
                if (!grid[c, rowEnd].isCleared)
                {
                    columnSums[c] += grid[c, rowEnd].value;
                }
            }

            for (int colStart = 0; colStart < width; colStart++)
            {
                int sum = 0;
                for (int colEnd = colStart; colEnd < width; colEnd++)
                {
                    sum += columnSums[colEnd];
                    
                    if (sum == targetSum) 
                    {
                        // 1. Target ditemukan! Kumpulkan elemen individunya
                        List<string> hintElements = new List<string>();
                        
                        // 2. Loop melalui area kotak yang valid
                        for (int r = rowStart; r <= rowEnd; r++)
                        {
                            for (int c = colStart; c <= colEnd; c++)
                            {
                                // Pastikan hanya mengambil nilai yang belum di-clear
                                if (!grid[c, r].isCleared)
                                {
                                    hintElements.Add(grid[c, r].value.ToString());
                                }
                            }
                        }

                        // 3. Gabungkan elemen menjadi satu string dengan spasi
                        string hintMessage = string.Join(" ", hintElements);
                        Debug.Log($"Hint: Kombinasi ditemukan pada area [{colStart},{rowStart}] ke [{colEnd},{rowEnd}] dengan nilai: {hintMessage}");
                        
                        return true;
                    }
                    
                    if (sum > targetSum) break; 
                }
            }
        }
    }
    return false;
}
    // public bool HasAvailableMoves(int targetSum)
    // {
    //     if (grid == null) return false;

    //     int width  = grid.GetLength(0);
    //     int height = grid.GetLength(1);
    //     int[] columnSums = new int[width]; // per-column totals for the current row band

    //     for (int rowStart = 0; rowStart < height; rowStart++)
    //     {
    //         for (int c = 0; c < width; c++) columnSums[c] = 0; // start a fresh band

    //         for (int rowEnd = rowStart; rowEnd < height; rowEnd++)
    //         {
    //             // Extend the band one row downwards (cleared tiles add nothing).
    //             for (int c = 0; c < width; c++)
    //                 if (!grid[c, rowEnd].isCleared)
    //                     columnSums[c] += grid[c, rowEnd].value;

    //             // Sweep the horizontal axis: any contiguous column range whose
    //             // total equals targetSum is a valid move.
    //             for (int colStart = 0; colStart < width; colStart++)
    //             {
    //                 int sum = 0;
    //                 for (int colEnd = colStart; colEnd < width; colEnd++)
    //                 {
    //                     sum += columnSums[colEnd];
    //                     if (sum == targetSum) return true;
    //                     if (sum >  targetSum) break; // values are >= 0 -> the sum only grows
    //                 }
    //             }
    //         }
    //     }

    //     return false;
    // }

    // =====================================================================
    //  Editor tools
    // =====================================================================

    [ContextMenu("Regenerate Grid")]
    private void RegenerateGridContextMenu()
    {
        Generate();
    }

    [ContextMenu("Clear Grid")]
    private void ClearGridContextMenu()
    {
        DestroyTiles();
        grid = null;
#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    /// <summary>
    /// A pure-layout helper describing how a (columns x rows) grid of uniform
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
}