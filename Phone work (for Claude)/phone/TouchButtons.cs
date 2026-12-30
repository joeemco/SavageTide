using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Steering on a phone. There are two ways: TILT the phone like a steering wheel, or press BUTTONS.
// Steering is on one side, BOOST is on the other side. Your ride goes by itself.
public class TouchButtons : MonoBehaviour
{
    public static bool Use { get { return Application.isMobilePlatform || forceTouch; } }
    public static bool forceTouch; // tests can switch it on

    const string Key = "yeti tilt";
    const float Quiet = 0.04f; // so little tilt does nothing
    const float Full = 0.34f;  // so much tilt is full steering. Smaller number = it steers more!

    public static bool Chosen { get { return PlayerPrefs.HasKey(Key); } }
    public static bool Tilt
    {
        get { return PlayerPrefs.GetInt(Key, 0) == 1 && Accelerometer.current != null; } // no tilt sensor in this phone? Then buttons
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [HideInInspector] public TouchButton left, right, boost, brake, trick;
    bool tilt;
    float steer;

    static readonly Vector2 LeftSide = new Vector2(0f, 0f), RightSide = new Vector2(1f, 0f);

    public static TouchButtons Make(RectTransform screen)
    {
        TouchButtons all = new GameObject("Touch Buttons", typeof(RectTransform)).AddComponent<TouchButtons>();
        RectTransform rect = (RectTransform)all.transform;
        rect.SetParent(screen, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
        all.tilt = Tilt;
        all.boost = One(rect, RightSide, new Vector2(-60f, 60f), new Vector2(260f, 260f), "BOOST");
        if (all.tilt)
        {
            if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current); // wake the tilt sensor up
            all.brake = One(rect, LeftSide, new Vector2(60f, 60f), new Vector2(230f, 200f), "SLOW");
            all.trick = One(rect, LeftSide, new Vector2(60f, 290f), new Vector2(230f, 160f), "TRICK");
        }
        else
        {
            all.left = One(rect, LeftSide, new Vector2(60f, 60f), new Vector2(220f, 220f), "<");
            all.right = One(rect, LeftSide, new Vector2(310f, 60f), new Vector2(220f, 220f), ">");
            all.brake = One(rect, RightSide, new Vector2(-350f, 60f), new Vector2(180f, 160f), "SLOW");
            all.trick = One(rect, RightSide, new Vector2(-60f, 350f), new Vector2(200f, 150f), "TRICK");
        }
        return all;
    }

    // -1 = left, 0 = straight on, 1 = right
    public float Steer(float dt)
    {
        if (!tilt) return (right.Held ? 1f : 0f) - (left.Held ? 1f : 0f);
        Accelerometer sensor = Accelerometer.current;
        if (sensor == null) return 0f;
        float lean = sensor.acceleration.ReadValue().x; // how far is the phone turned?
        float want = Mathf.Sign(lean) * Mathf.Clamp01((Mathf.Abs(lean) - Quiet) / (Full - Quiet));
        return steer = Mathf.Lerp(steer, want, 1f - Mathf.Exp(-14f * dt)); // a shaking hand does not matter
    }

    static TouchButton One(Transform parent, Vector2 corner, Vector2 place, Vector2 size, string words)
    {
        Image box = Ui.Box(parent, corner, place, size, new Color(0.7f, 0.9f, 1f, 0.16f), words);
        box.raycastTarget = true;
        Ui.Text(box.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.85f, words, words.Length < 2 ? 130f : 50f, new Color(1f, 1f, 1f, 0.8f));
        return box.gameObject.AddComponent<TouchButton>();
    }
}
