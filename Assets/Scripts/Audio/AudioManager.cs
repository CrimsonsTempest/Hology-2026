using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public AudioSource musicSource;
    public AudioSource SoundEffectSource;

    // public AudioClip menuMusic;
    public AudioClip gameMusic;
    public AudioClip rejectSoundEffect;
    public AudioClip matchSoundEffect;
    public AudioClip dragSoundEffect;
    public AudioClip shuffleSoundEffect;
    public AudioClip crossoutSoundEffect;
    [Min(0f)] public float matchSoundCooldown = 0.12f;

    private float lastMatchSoundTime = float.NegativeInfinity;

    public static AudioManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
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
        float savedSoundEffect = PlayerPrefs.GetFloat("SoundEffect", 1f);

        AudioListener.volume = savedMaster;
        if (musicSource != null) musicSource.volume = savedMusic;
        if (SoundEffectSource != null) SoundEffectSource.volume = savedSoundEffect;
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
          //  PlayGameMusic();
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

    public void PlaySoundEffect(AudioClip clip)
    {
        if (clip != null)
        {
            SoundEffectSource.PlayOneShot(clip);
        }
    }

    public void toggleMute()
    {
        musicSource.mute = !musicSource.mute;
        SoundEffectSource.mute = !SoundEffectSource.mute;
    }


    public void playRejectSoundEffect()
    {
        PlaySoundEffect(rejectSoundEffect);
    }

    public void playMatchSoundEffect()
    {
        if (Time.unscaledTime - lastMatchSoundTime < matchSoundCooldown)
            return;

        lastMatchSoundTime = Time.unscaledTime;
        PlaySoundEffect(matchSoundEffect);
    }

    public void playDragSoundEffect()
    {
        PlaySoundEffect(dragSoundEffect);
    }

    public void playShuffleSoundEffect()
    {
        PlaySoundEffect(shuffleSoundEffect);
    }

    public void playCrossoutSoundEffect()
    {
        PlaySoundEffect(crossoutSoundEffect);
    }
    }