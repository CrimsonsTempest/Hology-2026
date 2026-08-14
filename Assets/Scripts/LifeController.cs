using UnityEngine;
using TMPro;
public class LifeController : MonoBehaviour
{
    
public PlayerStatsData Data;
[SerializeField]
TextMeshProUGUI DayText;
[SerializeField]
AZXGameController minigameController;

    void Start()
    {
        minigameController.StartGame();
    }

    // Update is called once per frame
    void Update()
    {
        PlayerStatsDataManager.instance.LoadData();
        Data = PlayerStatsDataManager.instance.Playerdata;
    }

    void LoadDayUI()
    {
        DayText.text = "Day: " + Data.Day.ToString();
    }

    void ChangeDay()
    {
        Data.Day++;
        PlayerStatsDataManager.instance.SaveData();
        UIController.instance.ChangeDay();
    }
}
