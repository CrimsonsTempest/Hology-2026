using UnityEngine;
using UnityEngine.UI;

public class SettingsMenuUI : MonoBehaviour
{
    [Header("UI Sliders")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider SoundEffectVolumeSlider;

    // Keys for saving data in PlayerPrefs
    private const string masterParam = "Master";
    private const string musicParam = "Music";
    private const string SoundEffectParam = "SoundEffect";

    private void Start()
    {
        // Load saved settings or default to 1 (max volume)
        float savedMaster = PlayerPrefs.GetFloat(masterParam, 1f);
        float savedMusic = PlayerPrefs.GetFloat(musicParam, 1f);
        float savedSoundEffect = PlayerPrefs.GetFloat(SoundEffectParam, 1f);

        // Apply saved values to sliders
        if (masterVolumeSlider != null) masterVolumeSlider.value = savedMaster;
        if (musicVolumeSlider != null) musicVolumeSlider.value = savedMusic;
        if (SoundEffectVolumeSlider != null) SoundEffectVolumeSlider.value = savedSoundEffect;

        // Apply saved values to audio sources
        SetMasterVolume(savedMaster);
        SetMusicVolume(savedMusic);
        SetSoundEffectVolume(savedSoundEffect);

        // Add listeners to sliders to handle value changes
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        if (SoundEffectVolumeSlider != null) SoundEffectVolumeSlider.onValueChanged.AddListener(SetSoundEffectVolume);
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
        if (AudioManager.Instance != null && AudioManager.Instance.musicSource != null)
        {
            AudioManager.Instance.musicSource.volume = sliderValue;
        }

        PlayerPrefs.SetFloat(musicParam, sliderValue);
    }

    public void SetSoundEffectVolume(float sliderValue)
    {
        // Control AudioManager SoundEffect source directly
        if (AudioManager.Instance != null && AudioManager.Instance.SoundEffectSource != null)
        {
            AudioManager.Instance.SoundEffectSource.volume = sliderValue;
        }

        PlayerPrefs.SetFloat(SoundEffectParam, sliderValue);
    }
}
