using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Little helpers that make buttons, texts and boxes for the screens.
public static class Ui
{
    public static readonly Color Dark = new Color(0.03f, 0.07f, 0.12f, 0.86f), Line = new Color(0.30f, 0.82f, 1f), Gold = new Color(1f, 0.78f, 0.25f), Soft = new Color(0.68f, 0.80f, 0.90f), Fire = new Color(1f, 0.45f, 0.10f);

    static TMP_FontAsset font;
    static TMP_FontAsset Font { get { if (font == null) font = Resources.Load<TMP_FontAsset>("Race Font"); return font; } }

    public static RectTransform Screen(string name, int order = 0)
    {
        GameObject thing = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = thing.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = thing.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.6f;
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("Event System", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        return (RectTransform)thing.transform;
    }

    static Sprite round;
    public static Sprite Round // a white circle
    {
        get
        {
            if (round != null) return round;
            const int S = 128;
            Texture2D picture = new Texture2D(S, S, TextureFormat.RGBA32, true);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(S * 0.5f - 1f - new Vector2(x - S * 0.5f + 0.5f, y - S * 0.5f + 0.5f).magnitude)));
            picture.Apply();
            return round = Sprite.Create(picture, new Rect(0f, 0f, S, S), Vector2.one * 0.5f);
        }
    }

    static Sprite arrow;
    public static Sprite Arrow // a white arrow that points to the right
    {
        get
        {
            if (arrow != null) return arrow;
            const int S = 128;
            Texture2D picture = new Texture2D(S, S, TextureFormat.RGBA32, true);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float up = Mathf.Abs(y - S * 0.5f + 0.5f);
                float stick = Mathf.Min(Mathf.Min(x - 10f, 72f - x), 13f - up), head = Mathf.Min(x - 60f, (118f - x) * 0.70f - up * 0.80f);
                picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(stick, head) + 0.5f)));
            }
            picture.Apply();
            return arrow = Sprite.Create(picture, new Rect(0f, 0f, S, S), Vector2.one * 0.5f);
        }
    }

    // corner: (0,0) = left under, (1,1) = right above, (0.5,0.5) = the middle
    public static RectTransform Put(RectTransform rect, Transform parent, Vector2 corner, Vector2 place, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = place;
        rect.sizeDelta = size;
        return rect;
    }

    public static Image Box(Transform parent, Vector2 corner, Vector2 place, Vector2 size, Color colour, string name = "Box")
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Put(image.rectTransform, parent, corner, place, size);
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    public static Image Full(Transform parent, Color colour, string name = "Full")
    {
        Image image = Box(parent, Vector2.zero, Vector2.zero, Vector2.zero, colour, name);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.sizeDelta = Vector2.zero;
        return image;
    }

    public static TMP_Text Text(Transform parent, Vector2 corner, Vector2 place, Vector2 size, string words, float big, Color colour, TextAlignmentOptions side = TextAlignmentOptions.Center, bool fat = true)
    {
        TextMeshProUGUI text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        Put(text.rectTransform, parent, corner, place, size);
        if (Font != null) text.font = Font;
        text.text = words;
        text.fontSize = text.fontSizeMax = big;
        text.fontSizeMin = big * 0.45f;
        text.enableAutoSizing = true;
        text.color = colour;
        text.alignment = side;
        text.fontStyle = fat ? FontStyles.Bold | FontStyles.Italic : FontStyles.Normal;
        text.raycastTarget = false;
        return text;
    }

    public static Button Button(Transform parent, Vector2 corner, Vector2 place, Vector2 size, string words, float big, Color colour, Color letters, UnityAction action)
    {
        Image box = Box(parent, corner, place, size, colour, "Button " + words);
        box.raycastTarget = true;
        Button button = box.gameObject.AddComponent<Button>();
        box.gameObject.AddComponent<ButtonSound>();
        ColorBlock colours = button.colors;
        colours.highlightedColor = new Color(0.86f, 0.95f, 1f);
        colours.pressedColor = new Color(0.65f, 0.75f, 0.85f);
        colours.selectedColor = Color.white;
        colours.disabledColor = new Color(0.4f, 0.45f, 0.5f, 0.7f);
        button.colors = colours;
        button.onClick.AddListener(action);
        TMP_Text text = Text(box.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(24f, 10f), words, big, letters);
        text.name = "Words";
        return button;
    }

    public static string Clock(float seconds) { return $"{(int)(seconds / 60f)}:{(int)(seconds % 60f):00}.{(int)(seconds * 100f % 100f):00}"; }
    public static string PlaceWord(int place) { return place == 1 ? "1ST" : place == 2 ? "2ND" : place == 3 ? "3RD" : place + "TH"; }
}
