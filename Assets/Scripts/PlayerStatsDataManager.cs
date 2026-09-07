using UnityEngine;

public class PlayerStatsDataManager : MonoBehaviour
{
    [SerializeField]
    public PlayerStatsData Playerdata;

    //singleton
    public static PlayerStatsDataManager instance{ get; private set; }

    private GameModes gameModes = GameModes.Null;

    void Awake()
    {
        if ( instance != null && instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
             instance = this;

            DontDestroyOnLoad(gameObject);
        }

        gameModes = GameModeManager.Instance.GetGameMode();
    }
    

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void LoadData()
    {
        if (!SaveSystem.PlayerStatsSaveExists())
        {
            Playerdata = new PlayerStatsData();
            SaveData();
        }
        else
        {
            Playerdata = JsonUtility.FromJson<PlayerStatsData>(SaveSystem.LoadPlayerStats());
            if (Playerdata == null)
            {
            Playerdata = new PlayerStatsData();
            SaveData();
            }
            if (Playerdata.DayInfinite == 0) Playerdata.DayInfinite=1;
            
            if (Playerdata.DayStory == 0) Playerdata.DayStory=1;
        }

    }
    public void SaveData()
    {
        string datajson = JsonUtility.ToJson(Playerdata);
        SaveSystem.SavePlayerStats(datajson);
    }
}
