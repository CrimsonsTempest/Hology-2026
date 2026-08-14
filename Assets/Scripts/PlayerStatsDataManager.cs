using UnityEngine;

public class PlayerStatsDataManager : MonoBehaviour
{
    [SerializeField]
    public PlayerStatsData Playerdata;

    //singleton
    public static PlayerStatsDataManager instance{ get; private set; }

    void Awake()
    {
        if (FindObjectsOfType<PlayerStatsDataManager>().Length > 1)
        {
            Destroy(gameObject);
        }
        else
        {
             instance = this;

            DontDestroyOnLoad(gameObject);
        }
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
        }

    }
    public void SaveData()
    {
        string datajson = JsonUtility.ToJson(Playerdata);
        SaveSystem.SavePlayerStats(datajson);
    }
}
