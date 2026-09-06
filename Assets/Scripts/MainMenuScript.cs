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
    [SerializeField] private string mainSceneName = "Main";
    [SerializeField] private string prologueSceneName = "Prologue";

    /// <summary>
    /// Dipanggil saat tombol Play ditekan.
    /// Akan memuat scene selanjutnya berdasarkan nama.
    /// </summary>
    public void PlayGameNarative()
    {

        AudioManager.Instance.playUIClickSoundEffect();
        // Bisa juga pakai index: SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        GameModeManager.Instance.SetStoryMode();
        if (!string.IsNullOrEmpty(prologueSceneName))
        {
            SceneManager.LoadScene(prologueSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }

    public void PlayGameInfinite()
    {
        AudioManager.Instance.playUIClickSoundEffect();
        // Bisa juga pakai index: SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        GameModeManager.Instance.SetInfiniteMode();
        if (!string.IsNullOrEmpty(mainSceneName))
        {
            SceneManager.LoadScene(mainSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }

    public void PlayOptionsPanel()
    {
        AudioManager.Instance.playUIClickSoundEffect();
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
        AudioManager.Instance.playUIClickSoundEffect();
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
    {AudioManager.Instance.playUIClickSoundEffect();
        Debug.Log("Keluar dari game...");
        Application.Quit();
    }

    /// <summary>
    /// Dipanggil saat tombol Delete Data ditekan.
    /// </summary>
    public void DeleteData()
    {
        AudioManager.Instance.playUIClickSoundEffect();
        SaveSystem.FlushAll();
        UpdateDeleteDataButtonState();
        Debug.Log("Semua save data telah dihapus dari Main Menu.");
    }

    public void playHoverSoundEffect()
    {
        AudioManager.Instance.playUIHoverSoundEffect();
    }
    public void playClickSoundEffect()
    {
        AudioManager.Instance.playUIClickSoundEffect();
    }
}
