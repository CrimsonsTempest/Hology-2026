using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public AudioSource musicSource;
    public AudioSource sfxSource;

    // public AudioClip menuMusic;
    public AudioClip gameMusic;

    public AudioClip splashSFX;
    public AudioClip bubbleSFX;
    public AudioClip ReelSFX;

    public static AudioManager instance;
    
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Apply saved volume settings directly on startup
        float savedMaster = PlayerPrefs.GetFloat("Master", 1f);
        float savedMusic = PlayerPrefs.GetFloat("Music", 1f);
        float savedSfx = PlayerPrefs.GetFloat("SFX", 1f);

        AudioListener.volume = savedMaster;
        if (musicSource != null) musicSource.volume = savedMusic;
        if (sfxSource != null) sfxSource.volume = savedSfx;
    }
    
    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string currentScene = scene.name;
        if(currentScene == "Main Menu")
        {
            PlayGameMusic();
        }
        else if (currentScene == "Main")
        {
            PlayGameMusic();
        }
        else{
            musicSource.Stop();
        }
    }

    // public void PlayMenuMusic()
    // {
    //     musicSource.clip = menuMusic;
    //     musicSource.Play();
    // }

    public void PlayGameMusic()
    {
        musicSource.clip = gameMusic;
        musicSource.Play();
    }

    public void StopMusic(){
        musicSource.Stop();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void toggleMute()
    {
        musicSource.mute = !musicSource.mute;
        sfxSource.mute = !sfxSource.mute;
    }
}