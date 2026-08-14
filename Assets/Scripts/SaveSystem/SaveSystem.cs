using UnityEngine;
using System.IO;

public static class SaveSystem
{
    private const string PLAYER_STATS_SAVE_KEY = "player_stats_data";

    // ==========================================
    // HYBRID I/O LAYER
    // ==========================================
    // Windows/Editor → persistentDataPath (file JSON, mudah dibuka & diedit)
    // WebGL          → PlayerPrefs (reliable, tidak perlu FS.syncfs)

    private static void WriteData(string key, string json)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
        Debug.Log($"[SaveSystem] Saved data to PlayerPrefs. Key: {key}");
#else
        string path = GetFilePath(key);
        File.WriteAllText(path, json);
        Debug.Log($"[SaveSystem] Saved key : {key} to file. Path: {path}");
#endif
    }

    private static string ReadData(string key)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
#else
        string path = GetFilePath(key);
        if (File.Exists(path))
        {
            return File.ReadAllText(path);
        }
        return null;
#endif
    }

    private static bool DataExists(string key)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.HasKey(key);
#else
        return File.Exists(GetFilePath(key));
#endif
    }

    private static void DeleteData(string key)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Debug.Log($"[SaveSystem] Deleted data from PlayerPrefs. Key: {key}");
#else
        string path = GetFilePath(key);
        if (File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"[SaveSystem] Deleted data file. Path: {path}");
        }
        else
        {
            Debug.Log($"[SaveSystem] No data file found to delete. Path: {path}");
        }
#endif
    }

    private static string GetFilePath(string key)
    {
        return Path.Combine(Application.persistentDataPath, key + ".json");
    }

    // ==========================================
    // PLAYER STATS SAVE SYSTEM
    // ==========================================

    public static bool PlayerStatsSaveExists()
    {
        return DataExists(PLAYER_STATS_SAVE_KEY);
    }

    public static void FlushPlayerStats()
    {
        DeleteData(PLAYER_STATS_SAVE_KEY);
        Debug.Log("[SaveSystem] Flushed PlayerStatsSaveData.");
    }

    // Example methods you can use to actually Save and Load the string/JSON
    // You can pass your serialized PlayerStats JSON string here
     public static void SavePlayerStats(string json)
    {
        WriteData(PLAYER_STATS_SAVE_KEY, json);
    }

    public static string LoadPlayerStats()
    {
        return ReadData(PLAYER_STATS_SAVE_KEY);
    }

    // ==========================================
    // GLOBAL FLUSH
    // ==========================================

    public static void FlushAll()
    {
        FlushPlayerStats();
        // Removed FlushFish();
        Debug.Log("[SaveSystem] Flushed all save data.");
    }

    // ==========================================
    // DEBUG HELPER
    // ==========================================

    /// <summary>
    /// Log lokasi penyimpanan save file ke Console. Berguna untuk debugging.
    /// </summary>
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void LogSaveLocation()
    {
        Debug.Log($"[SaveSystem] Save location: {Application.persistentDataPath}");
    }
}