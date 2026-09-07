using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public AudioSource musicSource;
    public AudioSource SoundEffectSource;

    // public AudioClip menuMusic;
     [Header("BGM")]
    public AudioClip gameMusic;
    public AudioClip mainMenuMusic;
    public AudioClip prologueMusic;


     [Header("Scene Names")]
    public string mainMenuSceneName = "MainMenuScene";
    public string prologueSceneName = "Prologue";
    public string epilogueSceneName = "Epilogue";
    public string mainSceneName = "Main";


     [Header("Sound Effect")]
    public AudioClip rejectSoundEffect;
    public AudioClip matchSoundEffect;
    public AudioClip dragSoundEffect;
    public AudioClip shuffleSoundEffect;
    public AudioClip crossoutSoundEffect;
    public AudioClip winSoundEffect;


    [Header("Sound Effect - UI")]
    public AudioClip uiHoverSoundEffect;
    public AudioClip uiClickSoundEffect;
    public AudioClip uiLoadingSunSoundEffect;
    public AudioClip uiLoadingMoonSoundEffect;

    

    [Min(0f)] public float matchSoundCooldown = 0.12f;

    private float lastMatchSoundTime = float.NegativeInfinity;

    public static AudioManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
   Instance = this;
            DontDestroyOnLoad(gameObject);        }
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
        switch (currentScene)
        {
            case "MainMenuScene":
                musicSource.clip = mainMenuMusic;
                musicSource.Play();
                break;
            case "Prologue":
                musicSource.clip = prologueMusic;
                musicSource.Play();
                break;
            case "Main":
                PlayGameMusic();
                break;
            case "Epilogue":
                musicSource.clip = prologueMusic;
                musicSource.Play();
                break;
            default:
                musicSource.Stop();
                break;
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
   
        PlaySoundEffect(matchSoundEffect);
    }

    public void playDragSoundEffect()
    {
             if (Time.unscaledTime - lastMatchSoundTime < matchSoundCooldown)
            return;

        lastMatchSoundTime = Time.unscaledTime;
        PlaySoundEffect(dragSoundEffect);
    }

    public void playShuffleSoundEffect()
    {
        PlaySoundEffect(shuffleSoundEffect);
    }

    public void playCrossoutSoundEffect()
    {
        PlaySoundEffect(crossoutSoundEffect);
        cutSoundEffect(2);
    }
    
    public void playWinSoundEffect()
    {
        PlaySoundEffect(winSoundEffect);
    }

    public void playUIHoverSoundEffect()
    {
        PlaySoundEffect(uiHoverSoundEffect);
    }

    public void playUIClickSoundEffect()
    {
        PlaySoundEffect(uiClickSoundEffect);
    }

    public void playUILoadingSunSoundEffect()
    {
        if (SoundEffectSource.isPlaying)
        {
            SoundEffectSource.Stop(); // Stop the current sound effect if it's playing
        }
        PlaySoundEffect(uiLoadingSunSoundEffect);
    }
    
    public void playUILoadingMoonSoundEffect()
    {
               if (SoundEffectSource.isPlaying)
        {
            SoundEffectSource.Stop(); // Stop the current sound effect if it's playing
        }
        PlaySoundEffect(uiLoadingMoonSoundEffect);
    }

    public void stopUILoadingSoundEffect()
    {
        if (SoundEffectSource.isPlaying)
        {
            SoundEffectSource.Stop(); // Stop the current sound effect if it's playing
        }
    }

    public IEnumerator cutSoundEffect(float secs)
    {
        yield return new WaitForSeconds(secs);
        SoundEffectSource.Stop();
    }






}