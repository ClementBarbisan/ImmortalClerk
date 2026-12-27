using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the game's windows and their parts in code: a parchment window with a title, a Close button and a
/// scrolling column, texts and buttons. Plain white images and buttons are dressed by the Art Nouveau theme.
/// </summary>
public static class UiKit
{
    public class Window
    {
        public GameObject root, close;
        public TextMeshProUGUI title;
        public RectTransform content;
    }

    /// <summary>The font the game uses, from any text already on screen.</summary>
    public static TMP_FontAsset Font
    {
        get
        {
            if (_font == null)
            {
                TMP_Text any = Object.FindAnyObjectByType<TMP_Text>();
                _font = any != null ? any.font : TMP_Settings.defaultFontAsset;
            }
            return _font;
        }
    }

    private static TMP_FontAsset _font;

    /// <summary>The canvas over everything, for windows that don't belong to one civilisation.</summary>
    public static Transform RootCanvas()
    {
        Canvas best = null;
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (canvas.isRootCanvas && (best == null || canvas.sortingOrder > best.sortingOrder))
                best = canvas;
        return best != null ? best.transform : null;
    }

    /// <summary>
    /// A parchment window between the given anchors, with a title, an X button and a column of rows that
    /// scrolls. It closes when the player clicks outside it unless closeOutside is false.
    /// </summary>
    public static Window MakeWindow(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        bool closeOutside = true)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)root.transform;
        rect.SetParent(parent, false);
        Stretch(rect, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        root.GetComponent<Image>().color = Color.white;
        if (closeOutside)
            CloseOnClickOutside.Attach(root);

        Window window = new Window { root = root };
        window.title = Text(rect, "Title", "", 30f, TextAlignmentOptions.Center);
        Stretch(window.title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(140f, -78f),
            new Vector2(-140f, -30f));

        Button close = MakeButton(rect, "X", 20f, () => root.SetActive(false));
        window.close = close.gameObject;
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(38f, 38f);
        closeRect.anchoredPosition = new Vector2(-66f, -54f);

        GameObject scroll = new GameObject("Rows", typeof(RectTransform), typeof(ScrollRect));
        RectTransform scrollRect = (RectTransform)scroll.transform;
        scrollRect.SetParent(rect, false);
        Stretch(scrollRect, Vector2.zero, Vector2.one, new Vector2(48f, 44f), new Vector2(-48f, -92f));

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        RectTransform viewportRect = (RectTransform)viewport.transform;
        viewportRect.SetParent(scrollRect, false);
        Stretch(viewportRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        window.content = (RectTransform)content.transform;
        window.content.SetParent(viewportRect, false);
        window.content.anchorMin = new Vector2(0f, 1f);
        window.content.anchorMax = new Vector2(1f, 1f);
        window.content.pivot = new Vector2(0.5f, 1f);
        window.content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(4, 12, 4, 4);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scrollView = scroll.GetComponent<ScrollRect>();
        scrollView.content = window.content;
        scrollView.viewport = viewportRect;
        scrollView.horizontal = false;
        scrollView.movementType = ScrollRect.MovementType.Clamped;
        scrollView.scrollSensitivity = 30f;
        return window;
    }

    /// <summary>Where the mouse, the pen or the last finger is, in pixels; far off the screen without any of them.</summary>
    public static Vector2 PointerPosition =>
        UnityEngine.InputSystem.Pointer.current != null
            ? UnityEngine.InputSystem.Pointer.current.position.ReadValue()
            : new Vector2(-10000f, -10000f);

    /// <summary>
    /// Draws an object above the rest of the screen and gives it the clicks there first: other objects added to
    /// the canvas later (word keepers, windows) would otherwise cover it, even where they are transparent.
    /// </summary>
    public static void OnTop(GameObject go, int order)
    {
        Canvas canvas = go.GetComponent<Canvas>();
        if (canvas == null)
            canvas = go.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = order;
        if (go.GetComponent<GraphicRaycaster>() == null)
            go.AddComponent<GraphicRaycaster>();
    }

    /// <summary>Removes every row of a window's column.</summary>
    public static void Clear(RectTransform content)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
            Object.Destroy(content.GetChild(i).gameObject);
        content.anchoredPosition = Vector2.zero;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size,
        TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        if (Font != null)
            label.font = Font;
        label.text = text;
        label.fontSize = size;
        label.color = ArtNouveauPainter.Ink;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    /// <summary>A button with a label; place it yourself, or let a layout do it.</summary>
    public static Button MakeButton(Transform parent, string label, float size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Button button = go.GetComponent<Button>();
        // Until its layout gives it a size: a square (Unity's default) would be styled as a picture card.
        ((RectTransform)go.transform).sizeDelta = new Vector2(200f, 40f);
        if (onClick != null)
            button.onClick.AddListener(onClick);
        TextMeshProUGUI text = Text(go.transform, "Label", label, size, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f));
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = size;
        return button;
    }

    /// <summary>Allows or forbids a button, at once for one just made: it would first show allowed, then fade.</summary>
    public static void Allow(Button button, bool allowed)
    {
        if (button.interactable == allowed)
            return;
        button.interactable = allowed;
        button.enabled = false;
        button.enabled = true;
    }

    /// <summary>A button with a logo instead of a label; returns the logo's image, to tint it.</summary>
    public static Image MakeIconButton(Transform parent, string name, Sprite icon, UnityEngine.Events.UnityAction onClick)
    {
        Button button = MakeButton(parent, "", 14f, onClick);
        button.name = name;
        Object.Destroy(button.GetComponentInChildren<TextMeshProUGUI>().gameObject);
        GameObject go = new GameObject("Art Nouveau icon", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(button.transform, false);
        Stretch((RectTransform)go.transform, Vector2.zero, Vector2.one, new Vector2(2f, 5f), new Vector2(-2f, -5f));
        Image image = go.GetComponent<Image>();
        image.sprite = icon;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>How much smaller the gilded frame is drawn around a small picture, so its corners don't touch.</summary>
    public static float FrameScale(float size)
    {
        return Mathf.Max(1f, ArtNouveauPainter.Frame.border.x * 2.8f / size);
    }

    /// <summary>A picture in a gilded frame, sized for a layout.</summary>
    public static Image Picture(Transform parent, Sprite sprite, float size)
    {
        GameObject go = new GameObject("Art Nouveau picture", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        LayoutElement element = go.GetComponent<LayoutElement>();
        element.minWidth = element.preferredWidth = size;
        element.minHeight = element.preferredHeight = size;
        if (ArtNouveauTheme.AutoApply)
        {
            GameObject frame = new GameObject("Art Nouveau frame", typeof(RectTransform), typeof(Image));
            RectTransform frameRect = (RectTransform)frame.transform;
            frameRect.SetParent(go.transform, false);
            Stretch(frameRect, Vector2.zero, Vector2.one, new Vector2(-4f, -4f), new Vector2(4f, 4f));
            Image frameImage = frame.GetComponent<Image>();
            frameImage.sprite = ArtNouveauPainter.Frame;
            frameImage.type = Image.Type.Sliced; // Its corners must leave room between them.
            frameImage.pixelsPerUnitMultiplier = FrameScale(size + 8f);
            frameImage.raycastTarget = false;
        }
        return image;
    }

    /// <summary>A row laid out left to right, inside a column.</summary>
    public static RectTransform Row(Transform parent, float spacing = 16f)
    {
        GameObject row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return (RectTransform)row.transform;
    }

    /// <summary>A column that takes the rest of a row's width.</summary>
    public static RectTransform Column(Transform parent, float spacing = 4f)
    {
        GameObject column = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        column.transform.SetParent(parent, false);
        column.GetComponent<LayoutElement>().flexibleWidth = 1f;
        VerticalLayoutGroup layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return (RectTransform)column.transform;
    }

    /// <summary>A thin gold line between two rows.</summary>
    public static void Rule(Transform parent)
    {
        GameObject rule = new GameObject("Art Nouveau rule", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        rule.transform.SetParent(parent, false);
        Image line = rule.GetComponent<Image>();
        Color gold = ArtNouveauPainter.Gold;
        line.color = new Color(gold.r, gold.g, gold.b, 0.5f);
        line.raycastTarget = false;
        LayoutElement size = rule.GetComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 1.5f;
    }

    public static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    /// <summary>Loads a picture saved on disk, or null.</summary>
    public static Sprite LoadSprite(string path)
    {
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
            return null;
        Texture2D texture = new Texture2D(2, 2);
        if (!texture.LoadImage(System.IO.File.ReadAllBytes(path)))
            return null;
        return TechImageLibrary.ToSprite(texture);
    }
}
