using UnityEditor;
using UnityEngine;

// TEMPORARY verification for the miss-FALL behavior: tile drops down, stays down,
// and becomes unusable (isCleared == true).
public static class MissFallTest
{
    private static RectTransform tileRt;
    private static NumberTile tile;
    private static Vector2 target;
    private static float startTime;
    private const float Duration = 1.0f;

    [MenuItem("Tools/Test Miss Fall")]
    public static void Run()
    {
        GameObject gridGo = GameObject.Find("GridContainer");
        if (gridGo == null) { Debug.LogError("MISSFALLTEST GridContainer not found"); return; }

        tile = gridGo.GetComponentInChildren<NumberTile>();
        if (tile == null) { Debug.LogError("MISSFALLTEST no tile found"); return; }

        tileRt = (RectTransform)tile.transform;
        target = tile.gridPosition;
        startTime = (float)EditorApplication.timeSinceStartup;
        Debug.Log($"MISSFALLTEST tile={tile.name} gridPos=({target.x:F1},{target.y:F1}) y0={tileRt.anchoredPosition.y:F1} isCleared={tile.isCleared}");

        tile.StartMissFall(60f, Duration);

        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (tileRt == null) { EditorApplication.update -= Tick; return; }

        float t = (float)EditorApplication.timeSinceStartup - startTime;
        if (t > Duration + 0.4f)
        {
            EditorApplication.update -= Tick;
            float dy = tileRt.anchoredPosition.y - target.y;
            Debug.Log($"MISSFALLTEST FINAL y={tileRt.anchoredPosition.y:F2} target={target.y:F2} dy={dy:F2} stayedDown={dy < -1f} isCleared={tile.isCleared}");
            return;
        }
        Debug.Log($"MISSFALLTEST t={t:0.00} dy={(tileRt.anchoredPosition.y - target.y):0.00} isCleared={tile.isCleared}");
    }
}