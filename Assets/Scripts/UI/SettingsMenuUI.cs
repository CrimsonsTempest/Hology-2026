using UnityEngine;
using UnityEngine.UI;

public class SettingsMenuUI : MonoBehaviour
{
    [Header("UI Sliders")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    // Keys for saving data in PlayerPrefs
    private const string masterParam = "Master";
    private const string musicParam = "Music";
    private const string sfxParam = "SFX";

    private void Start()
    {
        // Load saved settings or default to 1 (max volume)
        float savedMaster = PlayerPrefs.GetFloat(masterParam, 1f);
        float savedMusic = PlayerPrefs.GetFloat(musicParam, 1f);
        float savedSfx = PlayerPrefs.GetFloat(sfxParam, 1f);

        // Apply saved values to sliders
        if (masterVolumeSlider != null) masterVolumeSlider.value = savedMaster;
        if (musicVolumeSlider != null) musicVolumeSlider.value = savedMusic;
        if (sfxVolumeSlider != null) sfxVolumeSlider.value = savedSfx;

        // Apply saved values to audio sources
        SetMasterVolume(savedMaster);
        SetMusicVolume(savedMusic);
        SetSFXVolume(savedSfx);

        // Add listeners to sliders to handle value changes
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
    }

    public void SetMasterVolume(float sliderValue)
    {
        // Control global AudioListener volume
        AudioListener.volume = sliderValue;
        
        // Save the setting
        PlayerPrefs.SetFloat(masterParam, sliderValue);
    }

    public void SetMusicVolume(float sliderValue)
    {
        // Control AudioManager music source directly
        if (AudioManager.instance != null && AudioManager.instance.musicSource != null)
        {
            AudioManager.instance.musicSource.volume = sliderValue;
        }

        PlayerPrefs.SetFloat(musicParam, sliderValue);
    }

    public void SetSFXVolume(float sliderValue)
    {
        // Control AudioManager sfx source directly
        if (AudioManager.instance != null && AudioManager.instance.sfxSource != null)
        {
            AudioManager.instance.sfxSource.volume = sliderValue;
        }

        PlayerPrefs.SetFloat(sfxParam, sliderValue);
    }
}
