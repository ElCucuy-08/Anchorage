using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Небольшой набор помощников для сборки интерфейса из кода.
/// Используется меню, судом и титрами приговора, чтобы не плодить копии.
/// </summary>
public static class UiFactory
{
    public static Canvas CreateCanvas(string name, int sortingOrder, bool withRaycaster = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        if (withRaycaster) go.AddComponent<GraphicRaycaster>();

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    public static RectTransform Rect(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;
        return rt;
    }

    public static Image Panel(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta, bool raycastTarget = false)
    {
        var rt = Rect(parent, name, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
        var image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    public static Image FullScreenPanel(Transform parent, string name, Color color)
    {
        var image = Panel(parent, name, color, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        image.rectTransform.offsetMin = Vector2.zero;
        image.rectTransform.offsetMax = Vector2.zero;
        return image;
    }

    public static TextMeshProUGUI Label(Transform parent, string name, string text, float fontSize,
        Color color, TextAlignmentOptions alignment, bool bold = false, float letterSpacing = 0f)
    {
        var rt = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 100f));
        var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.richText = true;
        if (bold) label.fontStyle = FontStyles.Bold;
        if (!Mathf.Approximately(letterSpacing, 0f))
        {
            label.characterSpacing = letterSpacing;
        }
        label.enableAutoSizing = false;
        TmpFontFix.ApplyTo(label);
        return label;
    }

    public static Button TextButton(Transform parent, string name, string labelText,
        Vector2 anchoredPosition, Vector2 size, UnityAction onClick,
        Color normalColor, Color highlightedColor, Color textColor, float fontSize)
    {
        var rt = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), anchoredPosition, size);

        var image = rt.gameObject.AddComponent<Image>();
        image.color = normalColor;
        image.raycastTarget = true;

        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = new Color(0.75f, 0.72f, 0.65f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        var label = Label(rt, "Label", labelText, fontSize, textColor, TextAlignmentOptions.Center);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.offsetMin = new Vector2(24f, 0f);
        lrt.offsetMax = new Vector2(-24f, 0f);

        return button;
    }

    public static void AddOutline(TMP_Text label, Color color, Vector2 distance)
    {
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = distance;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    static Sprite _softCircle;

    public static Sprite SoftCircle()
    {
        if (_softCircle != null) return _softCircle;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "SoftCircle";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / center;
                float dy = (y - center) / center;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        _softCircle = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _softCircle;
    }

    static Sprite _gradientSprite;

    public static Sprite VerticalGradient(Color top, Color bottom)
    {
        if (_gradientSprite != null) return _gradientSprite;

        const int height = 256;
        var tex = new Texture2D(4, height, TextureFormat.RGBA32, false);
        tex.name = "VerticalGradient";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < height; y++)
        {
            Color c = Color.Lerp(bottom, top, y / (float)(height - 1));
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply(false, true);
        _gradientSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, height), new Vector2(0.5f, 0.5f), 100f);
        return _gradientSprite;
    }
}
