using UnityEngine;
using UnityEngine.UI;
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

    // --- Visual references ------------------------------------------------

    [Header("Visual References")]
    [SerializeField] private TextMeshProUGUI numberText;   // Label displaying 'value'.
    [SerializeField] private Image bgImage;                 // Coloured tile background.

    [Header("Colours")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color clearedColor = new Color(0f, 0f, 0f, 0f); // fully transparent

    /// <summary>
    /// (Re)initialises the tile with a fresh position, value and visual state.
    /// Called both at board generation and when a tile must be re-rolled.
    /// </summary>
    public void Setup(int x, int y, int val)
    {
        this.x = x;
        this.y = y;
        this.value = val;
        this.isCleared = false;

        if (numberText != null)
        {
            numberText.text = val.ToString();
            numberText.gameObject.SetActive(true);
        }
        if (bgImage != null) bgImage.color = defaultColor;
    }

    /// <summary>Highlights (or un-highlights) the tile. Cleared tiles are ignored.</summary>
    public void SetSelected(bool selected)
    {
        if (isCleared) return; // dead tiles must never be re-highlighted
        if (bgImage != null) bgImage.color = selected ? selectedColor : defaultColor;
    }

    /// <summary>Removes the tile from play: hides its number and background.</summary>
    public void ClearTile()
    {
        isCleared = true;
        if (numberText != null) numberText.gameObject.SetActive(false);
        if (bgImage != null) bgImage.color = clearedColor;
    }

    /// <summary>
    /// Auto-wires the visual references by searching this tile's own hierarchy,
    /// so the prefab needs no manual Inspector assignments. References already
    /// assigned in the Inspector are left untouched.
    /// </summary>
    public void AutoBind()
    {
        if (numberText == null) numberText = GetComponentInChildren<TextMeshProUGUI>();
        if (bgImage == null) bgImage = GetComponent<Image>();
    }
}