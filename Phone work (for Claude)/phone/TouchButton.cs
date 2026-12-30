using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One button on the screen of a phone. It knows if a finger is on it.
public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public bool Held { get; private set; }
    public void OnPointerDown(PointerEventData finger) { Set(true); }
    public void OnPointerEnter(PointerEventData finger) { if (finger.pointerPress != null || Application.isMobilePlatform) Set(true); }
    public void OnPointerUp(PointerEventData finger) { Set(false); }
    public void OnPointerExit(PointerEventData finger) { Set(false); }
    void OnDisable() { Held = false; }
    void Set(bool held) { Held = held; GetComponent<Image>().color = new Color(0.7f, 0.9f, 1f, held ? 0.42f : 0.16f); }
}
