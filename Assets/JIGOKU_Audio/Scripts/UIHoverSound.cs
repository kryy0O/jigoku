using UnityEngine;

// Hover tick on every button (added automatically by SoundManager).
public class UIHoverSound : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler
{
    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e)
    {
        var sm = SoundManager.Instance;
        if (sm != null) sm.PlayClip(sm.uiHover, 0.8f);
    }
}
