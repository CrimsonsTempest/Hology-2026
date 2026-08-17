using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Listens for keyboard input using the new Input System and invokes events for system actions.
/// For now, only handles UI/Escape (Escape key).
/// Attach this to a GameObject in your scene (e.g., a persistent input manager).
/// </summary>
public class KeyboardController : MonoBehaviour
{
    /// <summary>
    /// Event invoked when the Escape key is pressed (UI/Escape action).
    /// </summary>
     public InputActionReference escapeAction;
    public InputActionReference SpaceAction;

    public static KeyboardController Instance { get; private set;}
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        if (escapeAction != null && escapeAction.action != null)
        {
            escapeAction.action.Enable();
        }

        if (SpaceAction != null && SpaceAction.action != null)
        {
            SpaceAction.action.Enable();
        }
       
    }

    private void OnDisable()
    {
        if (escapeAction != null && escapeAction.action != null)
        {
            escapeAction.action.Disable();
        }

        if (SpaceAction != null && SpaceAction.action != null)
        {
            SpaceAction.action.Disable();
        }
    }

    
          
        
    

    public bool IsKeyPressed(string action)
    {
        switch (action)
        {
            case "Space":
                return !PopUpUI.IsPopupOpen && SpaceAction != null && SpaceAction.action != null && SpaceAction.action.WasPressedThisFrame();
            
            case "Escape":
                return escapeAction != null && escapeAction.action != null && escapeAction.action.WasPressedThisFrame();
          
            default:
                return false;
        }
    }

    // public Vector2 GetReelInput()
    // {
    //     if (PopUpUI.IsPopupOpen)
    //     {
    //         return Vector2.zero;
    //     }

    //     if (reelAction != null && reelAction.action != null)
    //     {
    //         return reelAction.action.ReadValue<Vector2>();
    //     }
    //     return Vector2.zero;
    // }
}