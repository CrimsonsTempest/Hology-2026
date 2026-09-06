using UnityEngine;

public class GameModeManager : MonoBehaviour
{
    //singhleton
    public static GameModeManager Instance { get; private set; }
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    public GameModes gameModes  = GameModes.Null;
 

 public void SetStoryMode()
    {
        gameModes = GameModes.Story;
    }

    public void SetInfiniteMode()
    {
        gameModes = GameModes.Infinite;
    }

    public GameModes GetGameMode()
    {
        return gameModes;
    }

    public bool IsStoryMode()
    {
        return gameModes == GameModes.Story;
    }

    public bool IsInfiniteMode()
    {
        return gameModes == GameModes.Infinite;
    }

}


public enum GameModes
{
    Story,
    Infinite,
    Null
}