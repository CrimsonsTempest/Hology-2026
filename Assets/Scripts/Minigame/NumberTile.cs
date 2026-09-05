    using System.Collections;
    using UnityEngine;
    using UnityEngine.UI;
    using DG.Tweening;

    using TMPro;

    /// <summary>
    /// A single tile of the "make-10" board: stores its grid position and number
    /// and manages its three visual states (default / selected / cleared).
    ///
    /// This component lives on the tile prefab. Its visual references are wired
    /// either in the Inspector or automatically via <see cref="AutoBind"/> when the
    /// board is generated.
    /// </summary>
    public class NumberTile : MonoBehaviour
    {
        // --- Logical state (managed by AZXMinigameManager) -------------------

        [Tooltip("Column index on the board (x axis).")]
        public int x;

        [Tooltip("Row index on the board (y axis).")]
        public int y;

        [Tooltip("The number shown on this tile (1..9 in the default setup).")]
        public int value;

        [Tooltip("True once this tile has been matched and removed from play.")]
        public bool isCleared = false;

        [Tooltip("The anchored position of this tile's slot on the board. Fallen tiles " +
                "offset DOWN from this point and stay there.")]
        public Vector2 gridPosition;

        [Tooltip("The time for the anim for hiding tile when succesfull")]
        public float hideDuration = 0.25f;


        public static Vector2 tileSpawnPoint;

        // --- Visual references ------------------------------------------------

        [Header("Visual References")]

        [SerializeField] private Image bgImage;                 // Coloured tile background.

        [Header("Colours")]
        [SerializeField] private Color defaultColor = Color.white;
        [SerializeField] private Color selectedColor = Color.yellow;
        [SerializeField] private Color clearedColor = new Color(0f, 0f, 0f, 0f); // fully transparent
        [SerializeField] private Color fallenColor = new Color(0.55f, 0.55f, 0.55f, 0.55f); // inert (missed) tile

        /// <summary>
        /// (Re)initialises the tile with a fresh position, value and visual state.
        /// Called both at board generation and when a tile must be re-rolled.
        /// </summary>
        


    void OnDisable()
    {
transform.DOKill();    
}

    void OnDestroy()
    {
transform.DOKill();    
}


    public static RectTransform container;    
        public static void setSpawnPoint()
    {
        float x= container.rect.width*1.5f;
        float y= container.rect.height/2f;

        tileSpawnPoint=new Vector2(x,y);
        
    }
        
        public void Setup(int x, int y, int val, Sprite numberSprite)
        {
            this.x = x;
            this.y = y;
            this.value = val;
            this.isCleared = false;

            //SpawnTileAnimated();
            if (bgImage != null)
            {
                bgImage.sprite = numberSprite;
            }
        }

        /// <summary>Highlights (or un-highlights) the tile. Cleared tiles are ignored.</summary>
        
        bool selectToggle=false;
        public void SetSelected(bool selected)
        {
            if (isCleared) return; // dead tiles must never be re-highlighted

            if (bgImage != null) bgImage.color = selected ? selectedColor : defaultColor;

            if (selected && !selectToggle){ 
                selectToggle=true;
                AudioManager.Instance.playDragSoundEffect();
                }

            else if (!selected && selectToggle){
                selectToggle=false;
            }
    
        }

        /// <summary>Removes the tile from play: hides its number and background.</summary>
        public void ClearTile(bool UseDeprecated)
        {
            if(!UseDeprecated){
            ClearTile();
            return;
            }

            isCleared = true;
            if (bgImage != null) bgImage.color = clearedColor;
        }

        public void ClearTile()
    {
        if (!gameObject.activeSelf) return;

       

          transform.DOScale(Vector3.zero, hideDuration)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
            isCleared = true;
            if (bgImage != null) bgImage.color = clearedColor; 

                     });
    }


    void toggleTransparency(bool transparent)
    {
        if (bgImage != null)
        {
            Color color = bgImage.color;
            color.a = transparent ? 0f : 1f;
            bgImage.color = color;
        }
    }



    public void SpawnTileAnimated(float duration=0.5f)
    {
        // turn transparent and move to spawn point, then animate to grid position with rotation
        toggleTransparency(true);

        RectTransform rt = gameObject.GetComponent<RectTransform>();
            rt.anchoredPosition = tileSpawnPoint;
            rt.rotation = Quaternion.Euler(0, 0, -90f);

toggleTransparency(false);
    rt.DOAnchorPos(gridPosition, duration)
        .SetEase(Ease.OutBack)
        .SetUpdate(true)
        .SetLink(gameObject);
   
    rt.DORotate(new Vector3(0, 0, 0f), duration)
        .SetEase(Ease.OutBack)
        .SetUpdate(true)
        .SetLink(gameObject);
        




    }



        /// <summary>
        /// Auto-wires the visual references by searching this tile's own hierarchy,
        /// so the prefab needs no manual Inspector assignments. References already
        /// assigned in the Inspector are left untouched.
        /// </summary>
        public void AutoBind()
        {
            if (bgImage == null) bgImage = GetComponent<Image>();
        }

        // =====================================================================
        //  Miss fall (lives on the tile so it always falls AWAY from its slot)
        // =====================================================================

        private Coroutine missRoutine;

        /// <summary>
        /// A wrong selection makes this tile unusable for the rest of the round
        /// (<see cref="Fall"/> is applied immediately) and drops it DOWN following
        /// the curve y = -x^3 + 2x. The tile STAYS where it lands -- it never
        /// returns to its slot.
        /// </summary>
        public void StartMissFall(float height, float duration)
        {
            if (missRoutine != null) StopCoroutine(missRoutine);
            Fall(); // inert from the instant of the miss, even mid-animation
            missRoutine = StartCoroutine(PlayMissFall(height, duration));
        }

        /// <summary>
        /// The downward offset follows the rising half of y = -x^3 + 2x over
        /// x in [0, sqrt(2/3)]: a quick accelerating drop that eases to a stop at
        /// its deepest point (max |offset|), where the tile remains. The base is
        /// this tile's <see cref="gridPosition"/>, never its displaced position.
        /// After reaching the lowest point, the tile continues falling an additional
        /// distance beyond the camera view before settling.
        /// </summary>
        /// <summary>
    /// The downward offset follows the curve y = -x^3 + 2x. 
    /// We map the animation duration to an x-domain of [0, 2.5] to ensure it jumps 
    /// and then falls well below the starting point.
    /// </summary>
    public IEnumerator PlayMissFall(float height, float duration)
    {
        RectTransform rt = (RectTransform)transform;
        if (rt == null) yield break;

        Vector2 basePos = gridPosition;
        float t = 0f;

        // This dictates how far along the graph's x-axis we travel. 
        // At x = 2.5, the curve is deeply negative, simulating a fall off-screen.
        float fallOffX = 4f; 
        float horizontalWidth = 50f;

        while (t < duration)
        {
            t += Time.deltaTime;
            
            // 1. Get a 0 to 1 percentage of how far along the duration we are
            float normalizedTime = t / duration;
            
            // 2. Map that percentage to our graph's x-axis
            float x = normalizedTime * fallOffX;
            
            // 3. Apply your formula: -(x^3) + 2x
            float framePosition = -(x * x * x) + (2f * x);          
            
            rt.anchoredPosition = basePos + new Vector2(x * horizontalWidth, framePosition * height);
            yield return null;
        }
    }

        /// <summary>
        /// Marks the tile as unusable for the rest of the round (it is skipped by
        /// selection, sums and the move-checker) and restyles it as a fallen tile.
        /// </summary>
        public void Fall()
        {
            isCleared = true;
            if (bgImage != null) bgImage.color = fallenColor;
        }
    }