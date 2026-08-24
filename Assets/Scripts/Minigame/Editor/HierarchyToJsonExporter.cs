using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HierarchyToJsonExporter : EditorWindow
{
    // Serializable class structure that captures the GameObject details
    [Serializable]
    public class GameObjectNode
    {
        public string name;
        public string tag;
        public bool activeSelf;
        public Vector3 localPosition;
        public Vector3 localScale;
        public Quaternion localRotation;
        public List<GameObjectNode> children = new List<GameObjectNode>();
    }

    [MenuItem("Tools/Export Hierarchy to JSON")]
    public static void ExportHierarchy()
    {
        // Get the currently active scene
        Scene activeScene = SceneManager.GetActiveScene();
        GameObject[] rootObjects = activeScene.GetRootGameObjects();

        // Wrap root elements under a master scene list node
        List<GameObjectNode> sceneHierarchy = new List<GameObjectNode>();

        foreach (GameObject rootObj in rootObjects)
        {
            sceneHierarchy.Add(BuildNodeRecursively(rootObj));
        }

        // Convert the list into a helper wrapper so JsonUtility can handle the top-level array
        Wrapper wrapper = new Wrapper { sceneObjects = sceneHierarchy };
        string jsonOutput = JsonUtility.ToJson(wrapper, true);

        // Open a save panel to let user select the directory and filename
        string savePath = EditorUtility.SaveFilePanel(
            "Export Scene Hierarchy to JSON",
            Application.dataPath,
            activeScene.name + "_Hierarchy",
            "json"
        );

        if (!string.IsNullOrEmpty(savePath))
        {
            File.WriteAllText(savePath, jsonOutput);
            Debug.Log($"<color=green>Success!</color> Scene hierarchy exported to: {savePath}");
        }
    }

    // Helper method to recursively build the tree layout data
    private static GameObjectNode BuildNodeRecursively(GameObject obj)
    {
        Transform trans = obj.transform;
        
        GameObjectNode node = new GameObjectNode
        {
            name = obj.name,
            tag = obj.tag,
            activeSelf = obj.activeSelf,
            localPosition = trans.localPosition,
            localScale = trans.localScale,
            localRotation = trans.localRotation
        };

        // Standard tree traversal: visit every child in the current transform
        foreach (Transform child in trans)
        {
            node.children.Add(BuildNodeRecursively(child.gameObject));
        }

        return node;
    }

    [Serializable]
    private class Wrapper
    {
        public List<GameObjectNode> sceneObjects;
    }
}
