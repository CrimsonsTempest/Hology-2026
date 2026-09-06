using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialScript : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Image tutorialImage;

    [SerializeField] private Image targetImage;
    [SerializeField] private TextMeshProUGUI targetText;
    [SerializeField] Image backgroundImage;


    [Header("Tutorial Data")]
    [SerializeField] private Sprite[] tutorialSprites;
    [SerializeField] private string[] tutorialTexts;


    private int currentIndex = 0;

    /// <summary>
    /// Dipanggil saat tombol atau panel ditekan (OnClick).
    /// Jika panel belum aktif, akan diaktifkan dan menampilkan gambar pertama.
    /// Jika sudah aktif, akan mengganti ke gambar berikutnya.
    /// Jika gambar sudah habis, panel akan dinonaktifkan kembali.
    /// </summary>
    public void OnTutorialClicked()
    {
        // Pastikan ada sprite yang bisa ditampilkan
        if (tutorialSprites == null || tutorialSprites.Length == 0)
        {
            Debug.LogWarning("Tutorial sprites belum diisi di Inspector!");
            return;
        }

        if (!tutorialPanel.activeSelf)
        {
            // Buka panel dan mulai dari awal
            currentIndex = 0;
            if (tutorialImage == null)
            {
                tutorialImage = tutorialPanel.GetComponent<Image>();
                Debug.LogWarning("Tutorial panel belum di-assign di Inspector!");
                return;
            }
            tutorialImage.sprite = backgroundImage.sprite;
            tutorialPanel.SetActive(true);
            UpdateTutorialImage();
        }
        else
        {
            // Lanjut ke index berikutnya
            currentIndex++;

            if (currentIndex < tutorialSprites.Length)
            {
                UpdateTutorialImage();
            }
            else
            {
                // Gambar sudah habis, matikan panel
                tutorialPanel.SetActive(false);
            }
        }
    }

    private void UpdateTutorialImage()
    {
        if (targetImage != null)
        {
            targetImage.sprite = tutorialSprites[currentIndex];
            targetText.text = tutorialTexts[currentIndex];

        }
        else
        {
            Debug.LogWarning("Target Image belum di-assign di Inspector!");
        }
    }
}
