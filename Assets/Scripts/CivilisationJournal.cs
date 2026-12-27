using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A civilisation's journal: year by year, its founding, the sentences it was told and what they did, the
/// technologies it researched and why they followed from what it knew, its discoveries with the chronicler's
/// stories, the words it learned, and why it turned away. The entries are kept in the civilisation's data,
/// so they are saved with it. In its window, a small box shows the latest entry and opens the journal, or the
/// people's relations (RelationsWindow) or laws (LawsWindow).
/// </summary>
public class CivilisationJournal : MonoBehaviour
{
    private Civilisation _civ;
    private TMP_FontAsset _font;
    private TextMeshProUGUI _latestText;
    private GameObject _window;
    private RectTransform _content;
    private TextMeshProUGUI _title;
    private GameObject _relics;
    private Image _self;

    private List<JsonParser.JournalEntry> Entries
    {
        get
        {
            if (_civ.data.journal == null)
                _civ.data.journal = new List<JsonParser.JournalEntry>();
            return _civ.data.journal;
        }
    }

    /// <summary>Sets the journal up, with its box in the civilisation's window at the given anchors.</summary>
    public void Init(Civilisation civ, RectTransform window, Vector2 anchorMin, Vector2 anchorMax, TMP_FontAsset font)
    {
        _civ = civ;
        _font = font;
        BuildSummary(window, anchorMin, anchorMax);
        if (Entries.Count == 0)
            Add("founding", "The founding", "", null, null);
        Refresh();
    }

    /// <summary>Writes an entry, dated this year.</summary>
    public void Add(string kind, string title, string text, string tech = null, string word = null, string relic = null)
    {
        Entries.Add(new JsonParser.JournalEntry
        {
            year = Player.Instance != null ? Player.Instance.turn : 0,
            kind = kind,
            title = title,
            text = text,
            tech = tech,
            word = word,
            relic = relic
        });
        Refresh();
    }

    /// <summary>The year the civilisation started researching a technology, or -1.</summary>
    public int ResearchYear(string tech)
    {
        for (int i = Entries.Count - 1; i >= 0; i--)
            if (Entries[i].kind == "research" && Entries[i].tech == tech)
                return Entries[i].year;
        return -1;
    }

    /// <summary>Shows the latest entry in the box, and every entry if the journal is open.</summary>
    public void Refresh()
    {
        if (_civ == null)
            return;
        ShowLatest();
        if (_self != null)
            _civ.ShowSelf(_self);
        if (_relics != null)
            _relics.SetActive(_civ.data.relics != null && _civ.data.relics.Count > 0);
        if (_window != null && _window.activeSelf)
            BuildEntries();
    }

    /// <summary>The box in their window: how many they are, and the latest entry.</summary>
    public void ShowLatest()
    {
        if (_latestText == null)
            return;
        JsonParser.JournalEntry latest = Entries.Count > 0 ? Entries[Entries.Count - 1] : null;
        string text = (_civ.done ? "" : _civ.DescribePeople() + "\n") +
                      (latest == null ? "<i>Nothing written yet.</i>" : "<b>Year " + latest.year + "</b>  " + latest.title);
        if (_latestText.text != text)
            _latestText.text = text;
    }

    public void Open()
    {
        if (_window == null)
            BuildWindow();
        _window.SetActive(true);
        _window.transform.SetAsLastSibling();
        // Over the log's messages, under the chapter cards.
        UiKit.OnTop(_window, 40);
        _title.text = "Journal of " + _civ.DisplayName;
        BuildEntries();
    }

    public void Close()
    {
        if (_window != null)
            _window.SetActive(false);
    }

    // ---------------------------------------------------------------- What an entry says

    /// <summary>The founding is described once the map is there (the civilisation is placed after it starts).</summary>
    private string FoundingText()
    {
        Vector2 point = Planet.PlaceOf(_civ);
        List<string> roots = new List<string>();
        foreach (JsonParser.Technos tech in _civ.data.TechnologyTree)
            if (tech.dependances.Count == 0)
                roots.Add(tech.name);
        return StoryInterpreter.DescribeLand(point) + " They began knowing " + JoinAnd(roots) +
               ", and every other technology grows out of two they already know.";
    }

    /// <summary>Writes the founding now, while they still live where it happened.</summary>
    public void WriteFounding()
    {
        JsonParser.JournalEntry founding = Entries.Find(x => x.kind == "founding");
        if (founding != null)
            Body(founding);
    }

    private string Body(JsonParser.JournalEntry entry)
    {
        if (entry.kind == "founding" && string.IsNullOrEmpty(entry.text) && BiomeMap.Instance != null &&
            BiomeMap.Instance.Ready)
            entry.text = FoundingText();
        if (entry.kind != "discovery" || string.IsNullOrEmpty(entry.tech))
            return entry.text;
        // A discovery shows the chronicler's story of it, written when its research began.
        JsonParser.Technos tech = _civ.data.TechnologyTree.Find(x => x.name == entry.tech);
        string story = tech != null && !string.IsNullOrEmpty(tech.story)
            ? "<i>" + HighlightWords(tech.story, tech.imagePhrase) + "</i>"
            : "<i>The chronicler is still writing how it happened...</i>";
        return story + "\n" + entry.text;
    }

    /// <summary>The story with the words that taught the technology in bold (as whole words, any case).</summary>
    private static string HighlightWords(string story, string phrase)
    {
        if (string.IsNullOrEmpty(phrase))
            return story;
        foreach (string word in phrase.Split(' '))
        {
            if (word.Length == 0)
                continue;
            story = System.Text.RegularExpressions.Regex.Replace(story,
                "\\b" + System.Text.RegularExpressions.Regex.Escape(word) + "\\w*",
                "<b>$0</b>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        return story;
    }

    private Sprite Picture(JsonParser.JournalEntry entry)
    {
        if (!string.IsNullOrEmpty(entry.word))
            return _civ.GetWordSprite(entry.word);
        if (!string.IsNullOrEmpty(entry.tech) && entry.kind != "sentence")
            return _civ.GetTechSprite(entry.tech);
        return null;
    }

    public static string JoinAnd(List<string> items)
    {
        if (items.Count == 0)
            return "nothing";
        if (items.Count == 1)
            return items[0];
        return string.Join(", ", items.GetRange(0, items.Count - 1)) + " and " + items[items.Count - 1];
    }

    // ---------------------------------------------------------------- UI

    private void BuildSummary(RectTransform window, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject box = new GameObject("Journal", typeof(RectTransform), typeof(Image));
        RectTransform boxRect = (RectTransform)box.transform;
        boxRect.SetParent(window, false);
        boxRect.anchorMin = anchorMin;
        boxRect.anchorMax = anchorMax;
        boxRect.offsetMin = Vector2.zero;
        boxRect.offsetMax = Vector2.zero;
        // Plain white: the Art Nouveau theme turns it into parchment; without it, a light box.
        box.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);

        TextMeshProUGUI heading = AddText(boxRect, "Heading", "<b>Journal</b>", 22f, TextAlignmentOptions.Top);
        Stretch(heading.rectTransform, new Vector2(0f, 0.62f), Vector2.one, new Vector2(100f, 0f), new Vector2(-30f, -22f));
        // Who they are now, in the corner: a click shows who they were.
        _self = UiKit.Picture(boxRect, null, 62f);
        RectTransform selfRect = (RectTransform)_self.transform;
        selfRect.anchorMin = selfRect.anchorMax = selfRect.pivot = new Vector2(0f, 1f);
        selfRect.sizeDelta = new Vector2(62f, 62f);
        selfRect.anchoredPosition = new Vector2(32f, -24f);
        _self.raycastTarget = true;
        Button self = _self.gameObject.AddComponent<Button>();
        self.transition = Selectable.Transition.None;
        self.onClick.AddListener(_civ.OpenSelf);
        _latestText = AddText(boxRect, "Latest", "", 14f, TextAlignmentOptions.Center);
        Stretch(_latestText.rectTransform, new Vector2(0f, 0.36f), new Vector2(1f, 0.64f), new Vector2(32f, 0f),
            new Vector2(-32f, 0f));

        // Side by side, sharing the box's width.
        Button read = UiKit.MakeButton(boxRect, "Read", 15f, Open);
        Stretch((RectTransform)read.transform, new Vector2(0f, 0f), new Vector2(0.31f, 0f), new Vector2(30f, 20f),
            new Vector2(-3f, 52f));
        Button relations = UiKit.MakeButton(boxRect, "Relations", 15f, _civ.OpenRelations);
        Stretch((RectTransform)relations.transform, new Vector2(0.31f, 0f), new Vector2(0.69f, 0f), new Vector2(3f, 20f),
            new Vector2(-3f, 52f));
        Button laws = UiKit.MakeButton(boxRect, "Laws", 15f, _civ.OpenLaws);
        Stretch((RectTransform)laws.transform, new Vector2(0.69f, 0f), new Vector2(1f, 0f), new Vector2(3f, 20f),
            new Vector2(-30f, 52f));
        // Above them, once they found something in old ruins.
        Button relics = UiKit.MakeButton(boxRect, "Relics", 15f, _civ.OpenRelics);
        Stretch((RectTransform)relics.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(30f, 58f),
            new Vector2(-30f, 87f));
        _relics = relics.gameObject;
        _relics.SetActive(false);
    }

    private void BuildWindow()
    {
        Transform parent = _latestText.transform.parent.parent;
        _window = new GameObject("Journal window", typeof(RectTransform), typeof(Image));
        RectTransform windowRect = (RectTransform)_window.transform;
        windowRect.SetParent(parent, false);
        Stretch(windowRect, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f), Vector2.zero, Vector2.zero);
        _window.GetComponent<Image>().color = Color.white;
        CloseOnClickOutside.Attach(_window);

        _title = AddText(windowRect, "Title", "", 30f, TextAlignmentOptions.Center);
        Stretch(_title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(140f, -78f), new Vector2(-140f, -30f));

        GameObject close = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.SetParent(windowRect, false);
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(38f, 38f);
        closeRect.anchoredPosition = new Vector2(-66f, -54f);
        close.GetComponent<Button>().onClick.AddListener(Close);
        TextMeshProUGUI closeLabel = AddText(closeRect, "Label", "X", 20f, TextAlignmentOptions.Center);
        Stretch(closeLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // The entries scroll inside the parchment, clear of its gold border.
        GameObject scroll = new GameObject("Entries", typeof(RectTransform), typeof(ScrollRect));
        RectTransform scrollRect = (RectTransform)scroll.transform;
        scrollRect.SetParent(windowRect, false);
        Stretch(scrollRect, Vector2.zero, Vector2.one, new Vector2(48f, 44f), new Vector2(-48f, -92f));

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        RectTransform viewportRect = (RectTransform)viewport.transform;
        viewportRect.SetParent(scrollRect, false);
        Stretch(viewportRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        // Invisible, but catches the wheel and drags between entries.
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        _content = (RectTransform)content.transform;
        _content.SetParent(viewportRect, false);
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = new Vector2(1f, 1f);
        _content.pivot = new Vector2(0.5f, 1f);
        _content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(4, 12, 4, 4);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scrollView = scroll.GetComponent<ScrollRect>();
        scrollView.content = _content;
        scrollView.viewport = viewportRect;
        scrollView.horizontal = false;
        scrollView.vertical = true;
        scrollView.movementType = ScrollRect.MovementType.Clamped;
        scrollView.scrollSensitivity = 30f;
        _window.SetActive(false);
    }

    /// <summary>Writes every entry, the newest first.</summary>
    private void BuildEntries()
    {
        for (int i = _content.childCount - 1; i >= 0; i--)
            Destroy(_content.GetChild(i).gameObject);
        string home = Territory.Instance != null ? Territory.Instance.DescribeHome(_civ) : "";
        if (home.Length > 0)
        {
            AddText(_content, "Home", "<i>" + home + "</i>", 15f, TextAlignmentOptions.TopLeft);
            BuildRule();
        }
        for (int i = Entries.Count - 1; i >= 0; i--)
        {
            BuildEntry(Entries[i]);
            if (i > 0)
                BuildRule();
        }
        _content.anchoredPosition = Vector2.zero;
    }

    private void BuildEntry(JsonParser.JournalEntry entry)
    {
        GameObject row = new GameObject("Entry", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform rowRect = (RectTransform)row.transform;
        rowRect.SetParent(_content, false);
        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        bool relic = !string.IsNullOrEmpty(entry.relic);
        Sprite picture = relic ? ArtNouveauPainter.BlankPicture : Picture(entry);
        if (picture != null)
        {
            // Named for the theme to leave alone: it gets its own gilded frame here.
            GameObject pictureObject = new GameObject("Art Nouveau picture", typeof(RectTransform), typeof(Image),
                typeof(LayoutElement));
            RectTransform pictureRect = (RectTransform)pictureObject.transform;
            pictureRect.SetParent(rowRect, false);
            Image image = pictureObject.GetComponent<Image>();
            image.sprite = picture;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (relic)
                RelicPictures.Show(image, _civ.name, entry.relic);
            LayoutElement size = pictureObject.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 80f;
            size.minHeight = size.preferredHeight = 80f;
            if (ArtNouveauTheme.AutoApply)
            {
                GameObject frame = new GameObject("Art Nouveau frame", typeof(RectTransform), typeof(Image));
                RectTransform frameRect = (RectTransform)frame.transform;
                frameRect.SetParent(pictureRect, false);
                Stretch(frameRect, Vector2.zero, Vector2.one, new Vector2(-4f, -4f), new Vector2(4f, 4f));
                Image frameImage = frame.GetComponent<Image>();
                frameImage.sprite = ArtNouveauPainter.Frame;
                frameImage.type = Image.Type.Sliced;
                frameImage.pixelsPerUnitMultiplier = UiKit.FrameScale(80f);
                frameImage.raycastTarget = false;
            }
        }

        GameObject column = new GameObject("Text", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        RectTransform columnRect = (RectTransform)column.transform;
        columnRect.SetParent(rowRect, false);
        column.GetComponent<LayoutElement>().flexibleWidth = 1f;
        VerticalLayoutGroup columnLayout = column.GetComponent<VerticalLayoutGroup>();
        columnLayout.spacing = 4f;
        columnLayout.childControlWidth = true;
        columnLayout.childControlHeight = true;
        columnLayout.childForceExpandWidth = true;
        columnLayout.childForceExpandHeight = false;

        AddText(columnRect, "Heading", "<b>Year " + entry.year + "</b>  <smallcaps>" + entry.title + "</smallcaps>",
            18f, TextAlignmentOptions.TopLeft);
        string body = Body(entry);
        if (!string.IsNullOrEmpty(body))
            AddText(columnRect, "Body", body, 15f, TextAlignmentOptions.TopLeft);
    }

    /// <summary>A thin gold line between two entries.</summary>
    private void BuildRule()
    {
        GameObject rule = new GameObject("Art Nouveau rule", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        rule.transform.SetParent(_content, false);
        Image line = rule.GetComponent<Image>();
        Color gold = ArtNouveauPainter.Gold;
        line.color = new Color(gold.r, gold.g, gold.b, 0.5f);
        line.raycastTarget = false;
        LayoutElement size = rule.GetComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 1.5f;
    }

    private TextMeshProUGUI AddText(RectTransform parent, string name, string text, float size,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        if (_font != null)
            label.font = _font;
        label.text = text;
        label.fontSize = size;
        label.color = ArtNouveauPainter.Ink;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    /// <summary>How the civilisation's leanings moved, as "religion +3, science −2", or null if they didn't.</summary>
    public static string DescribeShift(Vector4 before, Vector4 after)
    {
        string[] names = { "religion", "social life", "science", "conquest" };
        StringBuilder text = new StringBuilder();
        for (int i = 0; i < 4; i++)
        {
            int delta = Mathf.RoundToInt(after[i] - before[i]);
            if (delta == 0)
                continue;
            if (text.Length > 0)
                text.Append(", ");
            text.Append(names[i]).Append(delta > 0 ? " +" : " \u2212").Append(Mathf.Abs(delta));
        }
        return text.Length > 0 ? text.ToString() : null;
    }
}
