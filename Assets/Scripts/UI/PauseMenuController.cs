using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller for the pause menu that uses PopUpUI for animations and game pausing.
/// Listens for Escape key via KeyboardController (new Input System).
/// Attach this to the pause menu prefab's root GameObject.
/// </summary>
[RequireComponent(typeof(PopUpUI))]
public class PauseMenuController : MonoBehaviour
{
  
    public void OnResumeButtonClicked(){}
     

    public void OnSettingsButtonClicked()
    {
        // Hide the menu as requested (Settings functionality to be implemented later)
    }

    public void OnExitButtonClicked()
    {
        // Quit the application (works in editor and builds)
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}