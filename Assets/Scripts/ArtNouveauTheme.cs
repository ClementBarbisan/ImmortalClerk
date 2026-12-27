using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dresses every UI canvas in Art Nouveau: parchment panels with gold whiplash corners, teal buttons edged
/// in gold, gilded frames around pictures, jewel-coloured bars, calligraphic and book fonts, and an ornate
/// frame around the screen. It starts by itself in every scene and also styles UI made later (lists, popups,
/// word keepers), so no prefab needs editing. Turn AutoApply off to keep Unity's default look.
/// </summary>
public class ArtNouveauTheme : MonoBehaviour
{
    /// <summary>Set to false (before the first scene loads) to keep the default UI.</summary>
    public static bool AutoApply = true;

    [Tooltip("Display font (buttons, large titles), from the fonts installed on the computer, first found wins.")]
    public string[] displayFonts = { "Gabriola", "Palatino Linotype", "Book Antiqua", "Georgia" };
    [Tooltip("Body font (everything else), from the fonts installed on the computer, first found wins.")]
    public string[] bodyFonts = { "Palatino Linotype", "Book Antiqua", "Georgia", "Cambria" };
    [Tooltip("Draws an ornate gilded frame around the whole screen.")]
    public bool screenFrame = true;
    [Tooltip("Moves elements that sit on the screen frame or on a panel's ornate border inwards.")]
    public bool keepOffBorders = true;
    [Tooltip("Width of the screen frame elements keep away from, in canvas units.")]
    public float screenInset = 28f;
    [Tooltip("Part of a panel's ornate border (its gold lines and corner curls) elements keep away from.")]
    [Range(0f, 0.6f)] public float panelInset = 0.3f;
    [Tooltip("Panels and buttons drawn fully opaque, so nothing shows through them. Invisible ones stay invisible.")]
    public bool opaque = true;

    private static readonly HashSet<string> DefaultSprites = new HashSet<string>
        { "UISprite", "Background", "InputFieldBackground", "UIMask", "Knob" };

    private readonly HashSet<int> _done = new HashSet<int>();
    /// <summary>The graphics already seen enabled.</summary>
    private readonly HashSet<int> _known = new HashSet<int>();
    private readonly HashSet<Canvas> _toDress = new HashSet<Canvas>();
    private bool _dressing;
    private readonly HashSet<int> _framedCanvases = new HashSet<int>();
    private readonly HashSet<int> _placed = new HashSet<int>();
    private TMP_FontAsset _displayFont;
    private TMP_FontAsset _bodyFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (!AutoApply || FindAnyObjectByType<ArtNouveauTheme>() != null)
            return;
        GameObject go = new GameObject("Art Nouveau theme");
        DontDestroyOnLoad(go);
        go.AddComponent<ArtNouveauTheme>();
    }

    private void Awake()
    {
        LoadFonts();
        if (keepOffBorders && screenFrame)
        {
            // Civilisations and word keepers placed on the map also keep clear of the screen frame.
            KeepOnScreen.ScreenInset = screenInset;
            foreach (KeepOnScreen keep in FindObjectsByType<KeepOnScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                keep.Refresh();
        }
    }

    private void OnEnable()
    {
        Canvas.preWillRenderCanvases += DressNew;
    }

    private void OnDisable()
    {
        Canvas.preWillRenderCanvases -= DressNew;
    }

    /// <summary>
    /// Just before the UI is drawn: if something was enabled for the first time during this frame, it is dressed
    /// now, so it is never seen plain. Otherwise nothing is touched.
    /// </summary>
    private void DressNew()
    {
        // Laying out the new elements comes back here.
        if (_dressing)
            return;
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        _toDress.Clear();
        foreach (Canvas canvas in canvases)
        {
            // It would write in ivory on its parchment.
            if (canvas.gameObject.layer == WorldHistory.PageLayer)
                continue;
            // The enabled graphics of this canvas; those of the canvases inside it are in their own lists.
            IList<Graphic> graphics = GraphicRegistry.GetGraphicsForCanvas(canvas);
            bool any = false;
            for (int i = 0; i < graphics.Count; i++)
                any |= _known.Add(graphics[i].GetInstanceID());
            if (any)
                _toDress.Add(canvas.rootCanvas);
        }
        if (_toDress.Count == 0)
            return;
        _dressing = true;
        try
        {
            // The new elements get their sizes first: how they are dressed depends on them.
            Canvas.ForceUpdateCanvases();
            foreach (Canvas canvas in _toDress)
                Dress(canvas);
            if (keepOffBorders)
            {
                // Their new fonts may have changed their sizes.
                Canvas.ForceUpdateCanvases();
                foreach (Canvas canvas in _toDress)
                    KeepOffBorders(canvas);
                // Columns of texts wrap again in the width that is left: settled now, or their rows would jump.
                Canvas.ForceUpdateCanvases();
                foreach (Canvas canvas in _toDress)
                    foreach (ContentSizeFitter column in canvas.GetComponentsInChildren<ContentSizeFitter>(false))
                        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)column.transform);
            }
        }
        finally
        {
            _dressing = false;
        }
    }

    private void Dress(Canvas canvas)
    {
        if (screenFrame)
            AddScreenFrame(canvas);
        // Gauges first: their frames and emblems must not be styled as ordinary images.
        foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
            if (_done.Add(slider.GetInstanceID()))
                StyleGauge(slider);
        // Images first, so texts know whether they sit on a button or a panel.
        foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            if (_done.Add(image.GetInstanceID()))
                StyleImage(image);
        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!_done.Add(text.GetInstanceID()))
                continue;
            StyleText(text);
            if (text.CompareTag("Turn"))
            {
                // It is written on the sky.
                text.color = ArtNouveauPainter.Ivory;
                text.fontSize = 36;
            }
            else if (text.CompareTag("Notifications") && Notifications.Instance != null)
            {
                text.color = Notifications.Instance.textColor;
                text.fontSize = Notifications.Instance.fontSize;
            }
        }
    }

    // ---------------------------------------------------------------- Keeping off the borders

    /// <summary>
    /// Moves each visible element inside the safe area of what it sits on: the screen inside its gold frame,
    /// or a parchment panel inside its gold lines and corner curls. Stretched elements are inset instead.
    /// Each element is placed once, when it first appears, and keeps its children with it.
    /// </summary>
    private void KeepOffBorders(Canvas canvas)
    {
        foreach (RectTransform rect in canvas.GetComponentsInChildren<RectTransform>(false))
            if (rect != canvas.transform && _placed.Add(rect.GetInstanceID()) && TryGetSafeArea(rect, canvas, out Rect safe))
                Fit(rect, safe);
    }

    /// <summary>
    /// The safe area for an element, if it should be kept in one: it draws something (or can be clicked),
    /// and sits directly on the screen or on a panel, with nothing visible in between to carry it.
    /// </summary>
    private bool TryGetSafeArea(RectTransform rect, Canvas canvas, out Rect safe)
    {
        safe = default;
        if (rect.name.StartsWith("Art Nouveau") || rect.GetComponent<BiomeMap>() != null ||
            rect.GetComponent<KeepOnScreen>() != null)
            return false;
        Graphic graphic = rect.GetComponent<Graphic>();
        if (graphic == null && rect.GetComponent<Selectable>() == null)
            return false;
        // An invisible graphic (one that only catches clicks) keeps covering what it covers.
        if (graphic != null && graphic.color.a < 0.01f && rect.GetComponent<Selectable>() == null)
            return false;
        Transform parent = rect.parent;
        // Positions set by a layout or scrolled in a view aren't ours to move.
        if (parent == null || parent.GetComponent<LayoutGroup>() != null ||
            parent.GetComponentInParent<Mask>() != null || parent.GetComponentInParent<RectMask2D>() != null)
            return false;

        for (Transform t = parent; t != null && t != canvas.transform; t = t.parent)
        {
            if (t.GetComponent<KeepOnScreen>() != null)
                return false;
            Image image = t.GetComponent<Image>();
            if (image != null && ArtNouveauPainter.IsPanel(image.sprite))
            {
                LayoutGroup group = t.GetComponent<LayoutGroup>();
                float inset = PanelInset(image);
                if (group != null)
                {
                    Pad(group, inset);
                    return false;
                }
                safe = Inset(WorldRect((RectTransform)t), inset * t.lossyScale.x);
                return true;
            }
            // Something visible in between carries this element: it's placed with it.
            if (t.GetComponent<Graphic>() != null || t.GetComponent<Selectable>() != null)
                return false;
        }
        if (!screenFrame)
            return false;
        safe = Inset(WorldRect((RectTransform)canvas.transform), screenInset * canvas.transform.lossyScale.x);
        return true;
    }

    /// <summary>How far a panel's ornate border reaches in, in its own units.</summary>
    private float PanelInset(Image panel)
    {
        Sprite sprite = panel.sprite;
        float border = Mathf.Max(sprite.border.x, sprite.border.w) * 100f / sprite.pixelsPerUnit;
        return panelInset * border / Mathf.Max(1f, panel.pixelsPerUnitMultiplier);
    }

    private readonly HashSet<int> _padded = new HashSet<int>();

    private void Pad(LayoutGroup group, float inset)
    {
        if (!_padded.Add(group.GetInstanceID()))
            return;
        int pad = Mathf.CeilToInt(inset);
        RectOffset padding = group.padding;
        group.padding = new RectOffset(Mathf.Max(padding.left, pad), Mathf.Max(padding.right, pad),
            Mathf.Max(padding.top, pad), Mathf.Max(padding.bottom, pad));
    }

    private static void Fit(RectTransform rect, Rect safe)
    {
        Vector3 parentScale = rect.parent.lossyScale;
        bool stretchX = !Mathf.Approximately(rect.anchorMin.x, rect.anchorMax.x);
        bool stretchY = !Mathf.Approximately(rect.anchorMin.y, rect.anchorMax.y);
        Rect own = WorldRect(rect);
        if (stretchX || stretchY)
        {
            // Stretched with its parent: pull its edges in.
            Vector2 min = rect.offsetMin, max = rect.offsetMax;
            if (stretchX)
            {
                min.x += Mathf.Max(0f, safe.xMin - own.xMin) / parentScale.x;
                max.x -= Mathf.Max(0f, own.xMax - safe.xMax) / parentScale.x;
            }
            if (stretchY)
            {
                min.y += Mathf.Max(0f, safe.yMin - own.yMin) / parentScale.y;
                max.y -= Mathf.Max(0f, own.yMax - safe.yMax) / parentScale.y;
            }
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        // Then move what it draws (with its children, like a gauge's bud and label) inside.
        Rect bounds = KeepOnScreen.WorldBounds(rect);
        Vector3 shift = Vector3.zero;
        if (!stretchX)
            shift.x = ShiftInside(bounds.xMin, bounds.xMax, safe.xMin, safe.xMax);
        if (!stretchY)
            shift.y = ShiftInside(bounds.yMin, bounds.yMax, safe.yMin, safe.yMax);
        if (shift != Vector3.zero)
            rect.position += shift;
    }

    private static float ShiftInside(float min, float max, float safeMin, float safeMax)
    {
        if (max - min >= safeMax - safeMin)
            return (safeMin + safeMax) * 0.5f - (min + max) * 0.5f;
        if (min < safeMin)
            return safeMin - min;
        if (max > safeMax)
            return safeMax - max;
        return 0f;
    }

    private static readonly Vector3[] Corners = new Vector3[4];

    private static Rect WorldRect(RectTransform rect)
    {
        rect.GetWorldCorners(Corners);
        return Rect.MinMaxRect(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
    }

    private static Rect Inset(Rect rect, float inset)
    {
        inset = Mathf.Min(inset, rect.width * 0.25f, rect.height * 0.25f);
        return Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);
    }

    // ---------------------------------------------------------------- Images

    private static bool IsPlainSprite(Sprite sprite)
    {
        return sprite == null || DefaultSprites.Contains(sprite.name) || ArtNouveauPainter.IsOwnSprite(sprite);
    }

    private void StyleImage(Image image)
    {
        if (image.name.StartsWith("Art Nouveau") || image.GetComponent<Mask>() != null ||
            image.GetComponentInParent<BiomeMap>() != null)
            return;

        Slider slider = image.GetComponentInParent<Slider>();
        if (slider != null && StyleSliderPart(slider, image))
            return;
        Scrollbar scrollbar = image.GetComponentInParent<Scrollbar>();
        if (scrollbar != null)
        {
            bool handle = scrollbar.handleRect != null && image.rectTransform == scrollbar.handleRect;
            SetSliced(image, ArtNouveauPainter.Bar, handle ? 1f : 0.45f);
            image.color = handle ? ArtNouveauPainter.Gold
                : new Color(ArtNouveauPainter.DeepTeal.r, ArtNouveauPainter.DeepTeal.g, ArtNouveauPainter.DeepTeal.b, 0.45f);
            return;
        }

        Button button = image.GetComponent<Button>();
        RectTransform rect = image.rectTransform;
        Vector2 size = rect.rect.size;
        // A picture still being painted shows a plain parchment or a flower meanwhile.
        bool picture = !IsPlainSprite(image.sprite) || image.GetComponent<PictureSlot>() != null;
        bool squareCard = size.x >= 60f && size.y >= 60f && Mathf.Abs(size.x - size.y) < size.x * 0.25f;

        if (picture || (button != null && squareCard))
        {
            // A word or technology picture: keep it, add a gilded frame on top.
            if (Mathf.Min(size.x, size.y) >= 40f || button != null)
                AddFrame(rect);
            return;
        }
        float alpha = image.color.a;
        if (button != null || image.GetComponentInParent<Button>() != null)
        {
            SetSliced(image, SentenceLook.ButtonFor(image), alpha);
            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 0.95f, 0.82f);
                colors.pressedColor = new Color(0.8f, 0.72f, 0.55f);
                colors.selectedColor = Color.white;
                button.colors = colors;
            }
            return;
        }
        SetSliced(image, SentenceLook.PanelFor(image), alpha);
    }

    private bool StyleSliderPart(Slider slider, Image image)
    {
        RectTransform rect = image.rectTransform;
        bool gauge = IsVertical(slider);
        if (slider.fillRect != null && rect == slider.fillRect)
        {
            SetSliced(image, gauge ? ArtNouveauPainter.Liquid : ArtNouveauPainter.Bar, 1f);
            image.color = BarColor(slider.name);
            return true;
        }
        if (slider.handleRect != null && rect == slider.handleRect)
        {
            image.sprite = ArtNouveauPainter.Bar;
            image.type = Image.Type.Simple;
            image.color = ArtNouveauPainter.LightGold;
            return true;
        }
        if (rect.parent == slider.transform || image.gameObject == slider.gameObject)
        {
            // The glass of the gauge, or the groove of a horizontal bar.
            SetSliced(image, gauge ? ArtNouveauPainter.Tube : ArtNouveauPainter.Bar, 1f);
            Color glass = ArtNouveauPainter.DeepTeal;
            image.color = gauge ? new Color(glass.r, glass.g, glass.b, 0.65f) : glass;
            return true;
        }
        return false;
    }

    private static bool IsVertical(Slider slider)
    {
        return slider.direction == Slider.Direction.BottomToTop || slider.direction == Slider.Direction.TopToBottom;
    }

    private static string GaugeKind(string sliderName)
    {
        string name = sliderName.ToLowerInvariant();
        foreach (string kind in new[] { "religion", "social", "science", "conquest", "trust" })
            if (name.Contains(kind))
                return kind;
        return "other";
    }

    /// <summary>
    /// How much lower a gauge's label sits to clear its medallion: 0 while the slider isn't dressed. Whoever places
    /// the label after that has to count it.
    /// </summary>
    public static float LabelDrop(Slider slider)
    {
        return slider.transform.Find("Art Nouveau gauge") != null ? ArtNouveauPainter.GaugeBottom - 8f : 0f;
    }

    /// <summary>
    /// A vertical slider becomes a gauge: its gold frame (a bud on top, a medallion with the value's emblem
    /// below) is drawn over the glass and the liquid, and its label moves down under the medallion.
    /// </summary>
    private void StyleGauge(Slider slider)
    {
        if (!IsVertical(slider) || LabelDrop(slider) > 0f)
            return;
        RectTransform sliderRect = (RectTransform)slider.transform;

        GameObject frameObject = new GameObject("Art Nouveau gauge", typeof(RectTransform), typeof(Image));
        RectTransform frameRect = (RectTransform)frameObject.transform;
        frameRect.SetParent(sliderRect, false);
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.offsetMin = new Vector2(-ArtNouveauPainter.GaugeSide, -ArtNouveauPainter.GaugeBottom);
        frameRect.offsetMax = new Vector2(ArtNouveauPainter.GaugeSide, ArtNouveauPainter.GaugeTop);
        // Over the glass and the liquid, under the label.
        Transform fillArea = slider.fillRect != null ? slider.fillRect.parent : null;
        int index = fillArea != null && fillArea.parent == sliderRect ? fillArea.GetSiblingIndex() + 1 : sliderRect.childCount - 1;
        frameRect.SetSiblingIndex(index);
        Image frame = frameObject.GetComponent<Image>();
        frame.sprite = ArtNouveauPainter.GaugeFrame;
        frame.type = Image.Type.Sliced;
        frame.raycastTarget = false;
        _done.Add(frame.GetInstanceID());

        GameObject emblemObject = new GameObject("Art Nouveau emblem", typeof(RectTransform), typeof(Image));
        RectTransform emblemRect = (RectTransform)emblemObject.transform;
        emblemRect.SetParent(frameRect, false);
        emblemRect.anchorMin = emblemRect.anchorMax = new Vector2(0.5f, 0f);
        emblemRect.sizeDelta = new Vector2(ArtNouveauPainter.MedallionSize, ArtNouveauPainter.MedallionSize);
        emblemRect.anchoredPosition = new Vector2(0f, ArtNouveauPainter.MedallionCentre);
        Image emblem = emblemObject.GetComponent<Image>();
        emblem.sprite = ArtNouveauPainter.Emblem(GaugeKind(slider.name));
        emblem.raycastTarget = false;
        _done.Add(emblem.GetInstanceID());

        // The label goes under the medallion, in small capitals.
        foreach (TMP_Text label in slider.GetComponentsInChildren<TMP_Text>(true))
        {
            RectTransform labelRect = label.rectTransform;
            labelRect.anchoredPosition -= new Vector2(0f, LabelDrop(slider));
            label.fontStyle |= FontStyles.SmallCaps;
        }
    }

    private static Color BarColor(string sliderName)
    {
        string name = sliderName.ToLowerInvariant();
        if (name.Contains("religion")) return ArtNouveauPainter.LightGold;
        if (name.Contains("social")) return ArtNouveauPainter.Terracotta;
        if (name.Contains("science")) return new Color(0.38f, 0.62f, 0.66f);
        if (name.Contains("conquest")) return ArtNouveauPainter.Wine;
        return ArtNouveauPainter.Sage;
    }

    private void SetSliced(Image image, Sprite sprite, float alpha)
    {
        // Invisible images (only catching clicks) and placeholders keep their alpha; the rest is solid.
        if (opaque && alpha >= 0.3f)
            alpha = 1f;
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.fillCenter = true;
        image.color = new Color(1f, 1f, 1f, alpha);
        ArtNouveauBorder.Attach(image);
    }

    private void AddFrame(RectTransform target)
    {
        if (target.Find("Art Nouveau frame") != null)
            return;
        GameObject go = new GameObject("Art Nouveau frame", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(target, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-4f, -4f);
        rect.offsetMax = new Vector2(4f, 4f);
        // Under the label, if any, but over the picture.
        rect.SetAsFirstSibling();
        Image frame = go.GetComponent<Image>();
        frame.sprite = ArtNouveauPainter.Frame;
        frame.type = Image.Type.Sliced;
        frame.raycastTarget = false;
        _done.Add(frame.GetInstanceID());
        ArtNouveauBorder.Attach(frame);
    }

    private void AddScreenFrame(Canvas canvas)
    {
        if (!_framedCanvases.Add(canvas.GetInstanceID()))
            return;
        GameObject go = new GameObject("Art Nouveau frame", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        // Just above the map (the first child, when there is one), under every window.
        BiomeMap map = canvas.GetComponentInChildren<BiomeMap>(true);
        rect.SetSiblingIndex(map != null && map.transform.parent == canvas.transform
            ? map.transform.GetSiblingIndex() + 1 : 0);
        Image frame = go.GetComponent<Image>();
        frame.sprite = ArtNouveauPainter.ScreenFrame;
        frame.type = Image.Type.Sliced;
        frame.raycastTarget = false;
        _done.Add(frame.GetInstanceID());
    }

    // ---------------------------------------------------------------- Texts

    private void StyleText(TMP_Text text)
    {
        // The log keeps its own white lines, in the body font.
        if (text.GetComponentInParent<Notifications>(true) != null)
        {
            if (_bodyFont != null)
            {
                AddFallback(_bodyFont, text.font);
                text.font = _bodyFont;
            }
            return;
        }
        // The tooltip writes in ink on its own ivory box.
        bool tooltip = text.transform.parent != null && text.transform.parent.name == "Art Nouveau tooltip";
        // A picture card's name sits under it, on whatever is behind the card: only text on a teal button is ivory.
        Button button = text.GetComponentInParent<Button>();
        bool pictureCard = button != null && button.transform.Find("Art Nouveau frame") != null;
        bool onButton = (button != null && !pictureCard) || OnSprite(text, ArtNouveauPainter.IsButton);
        // The small ivory paper of a civilisation's answer needs ink too.
        bool onPanel = !onButton && (OnSprite(text, ArtNouveauPainter.IsPanel) ||
            OnSprite(text, sprite => sprite == ArtNouveauPainter.PaperToast));
        TMP_FontAsset font = onButton || text.fontSize >= 30f ? _displayFont : _bodyFont;
        if (font != null)
        {
            AddFallback(font, text.font);
            text.font = font;
        }
        if (tooltip)
        {
            text.color = ArtNouveauPainter.Ink;
        }
        else if (onButton)
        {
            text.color = ArtNouveauPainter.Ivory;
        }
        else if (onPanel)
        {
            text.color = ArtNouveauPainter.Ink;
        }
        else
        {
            // Over the map: ivory with a dark teal outline, readable on sea and land.
            text.color = ArtNouveauPainter.Ivory;
            text.outlineColor = ArtNouveauPainter.DeepTeal;
            text.outlineWidth = 0.2f;
        }
    }

    private static bool OnSprite(Component component, System.Predicate<Sprite> match)
    {
        Transform t = component.transform;
        while (t != null)
        {
            Image image = t.GetComponent<Image>();
            if (image != null && match(image.sprite))
                return true;
            t = t.parent;
        }
        return false;
    }

    private static void AddFallback(TMP_FontAsset font, TMP_FontAsset original)
    {
        if (original == null || original == font)
            return;
        if (font.fallbackFontAssetTable == null)
            font.fallbackFontAssetTable = new List<TMP_FontAsset>();
        if (!font.fallbackFontAssetTable.Contains(original))
            font.fallbackFontAssetTable.Add(original);
    }

    [Tooltip("Fonts shipped with the game (Resources/Fonts, SIL Open Font License), used before the system ones.")]
    public string displayFontResource = "Fonts/Federant-Regular";
    public string bodyFontResource = "Fonts/SortsMillGoudy-Regular";
    public string bodyItalicResource = "Fonts/SortsMillGoudy-Italic";

    private static TMP_FontAsset LoadBundledFont(string path)
    {
        Font font = string.IsNullOrEmpty(path) ? null : Resources.Load<Font>(path);
        if (font == null)
            return null;
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            1024, 1024);
        if (asset != null)
            asset.name = font.name;
        return asset;
    }

    /// <summary>The font of running text, or null before the theme has loaded it.</summary>
    public static TMP_FontAsset BodyFont { get; private set; }

    private void LoadFonts()
    {
        _displayFont = LoadBundledFont(displayFontResource) ?? LoadFont(displayFonts);
        _bodyFont = LoadBundledFont(bodyFontResource) ?? LoadFont(bodyFonts);
        // <i> uses the real italic of the body font.
        TMP_FontAsset italic = LoadBundledFont(bodyItalicResource);
        if (_bodyFont != null && italic != null && _bodyFont.fontWeightTable != null && _bodyFont.fontWeightTable.Length > 4)
            _bodyFont.fontWeightTable[4].italicTypeface = italic;
        // Characters a font lacks come from the other one.
        if (_displayFont != null && _bodyFont != null && _displayFont != _bodyFont)
            AddFallback(_displayFont, _bodyFont);
        if (_displayFont == null)
            _displayFont = _bodyFont;
        BodyFont = _bodyFont;
    }

    private static TMP_FontAsset LoadFont(string[] families)
    {
        foreach (string family in families)
        {
            try
            {
                TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(family, "Regular");
                if (font != null)
                {
                    font.name = family + " (Art Nouveau)";
                    return font;
                }
            }
            catch (System.Exception)
            {
                // Not installed here: try the next one.
            }
        }
        Debug.Log("[ArtNouveauTheme] None of these fonts is installed: " + string.Join(", ", families) +
                  ". Keeping the default font.");
        return null;
    }
}
