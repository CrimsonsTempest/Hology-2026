using UnityEngine;
using UnityEngine.EventSystems;

public class UIAudioTrigger : MonoBehaviour, IPointerEnterHandler
{

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Safely check if the Singleton exists to prevent null errors
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.playUIHoverSoundEffect();
        }
        else
        {
            Debug.LogWarning("AudioManager is missing; skipping UI hover sound.");
        }
    }
}