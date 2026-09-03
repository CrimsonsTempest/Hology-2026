using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuScript : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Save Data UI")]
    [SerializeField] private Button deleteDataButton;


    [Header("Play Option panel")]
    public RectTransform playPanel;

    private void Start()
    {
        UpdateDeleteDataButtonState();
    }

    private void UpdateDeleteDataButtonState()
    {
        if (deleteDataButton != null)
        {
            bool hasSaveData = SaveSystem.PlayerStatsSaveExists() ;
            deleteDataButton.interactable = hasSaveData;
        }
    }

    [Header("Scene Settings")]
    [Tooltip("Nama scene yang akan diload saat tombol Play ditekan")]
    [SerializeField] private string nextSceneName = "Main";

    /// <summary>
    /// Dipanggil saat tombol Play ditekan.
    /// Akan memuat scene selanjutnya berdasarkan nama.
    /// </summary>
    public void PlayGameNarative()
    {
        // Bisa juga pakai index: SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }

    public void PlayGameInfinite()
    {
        // Bisa juga pakai index: SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }

    public void PlayOptionsPanel()
    {
        if (playPanel != null)
        {
            playPanel.gameObject.SetActive(true);
        }
    }


    /// <summary>
    /// Dipanggil saat tombol Settings ditekan.
    /// Menyalakan/mematikan panel Settings tanpa mempedulikan input keyboard.
    /// </summary>
    public void ToggleSettingsMenu()
    {
        if (settingsPanel != null)
        {
            bool isActive = settingsPanel.activeSelf;
            settingsPanel.SetActive(!isActive);
        }
        else
        {
            Debug.LogWarning("Settings Panel belum di-assign di MainMenuScript!");
        }
    }

    /// <summary>
    /// Dipanggil saat tombol Exit/Quit ditekan.
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("Keluar dari game...");
        Application.Quit();
    }

    /// <summary>
    /// Dipanggil saat tombol Delete Data ditekan.
    /// </summary>
    public void DeleteData()
    {
        SaveSystem.FlushAll();
        UpdateDeleteDataButtonState();
        Debug.Log("Semua save data telah dihapus dari Main Menu.");
    }
}
