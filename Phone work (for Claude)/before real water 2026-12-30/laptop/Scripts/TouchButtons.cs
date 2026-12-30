using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Buttons on the screen of a phone. You see them only when there is a touch screen.
public class TouchButtons : MonoBehaviour
{
    public static bool Use { get { return Application.isMobilePlatform || forceTouch; } }
    public static bool forceTouch; // tests can switch it on

    [HideInInspector] public TouchButton left, right, boost, brake, trick;

    public static TouchButtons Make(RectTransform screen)
    {
        TouchButtons all = new GameObject("Touch Buttons", typeof(RectTransform)).AddComponent<TouchButtons>();
        RectTransform rect = (RectTransform)all.transform;
        rect.SetParent(screen, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
        all.left = One(rect, new Vector2(0f, 0f), new Vector2(50f, 60f), new Vector2(210f, 210f), "<");
        all.right = One(rect, new Vector2(0f, 0f), new Vector2(290f, 60f), new Vector2(210f, 210f), ">");
        all.boost = One(rect, new Vector2(1f, 0f), new Vector2(-50f, 60f), new Vector2(230f, 230f), "BOOST");
        all.trick = One(rect, new Vector2(1f, 0f), new Vector2(-50f, 320f), new Vector2(180f, 150f), "TRICK");
        all.brake = One(rect, new Vector2(1f, 0f), new Vector2(-310f, 60f), new Vector2(170f, 150f), "SLOW");
        return all;
    }

    static TouchButton One(Transform parent, Vector2 corner, Vector2 place, Vector2 size, string words)
    {
        Image box = Ui.Box(parent, corner, place, size, new Color(0.7f, 0.9f, 1f, 0.16f), words);
        box.raycastTarget = true;
        Ui.Text(box.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.85f, words, words.Length < 2 ? 130f : 46f, new Color(1f, 1f, 1f, 0.8f));
        return box.gameObject.AddComponent<TouchButton>();
    }
}
