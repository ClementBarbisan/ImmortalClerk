using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public partial class Civilisation : MonoBehaviour
{
    public JsonParser.Data data;

    /// <summary>
    /// The name players see. The object's own name (0, 1, 2...) stays the key of its save and its images.
    /// </summary>
    public string DisplayName => string.IsNullOrEmpty(data.civName) ? gameObject.name : data.civName;
    [SerializeField ]private GameObject _resultPanel;
    [SerializeField] private Slider _religion;
    [SerializeField] private Slider _social;
    [SerializeField] private Slider _science;
    [SerializeField] private Slider _conquest;
    [SerializeField] private Slider _trustIndice;
    private Vector4 _currentValues;
    public Vector4 tmpSubject;
    public Vector4 tmpVerb;
    public Vector4 tmpObject;
    private GameObject _notifPanel;
    [FormerlySerializedAs("normalColors")] [SerializeField] private ColorBlock _normalColors;
    [FormerlySerializedAs("aboveColors")] [SerializeField] private ColorBlock _aboveColors;
    [FormerlySerializedAs("beneathColors")] [SerializeField] private ColorBlock _beneathColors;
    [FormerlySerializedAs("_exit")] [SerializeField] private GameObject _open;
    [SerializeField] private TextMeshProUGUI _autoTechText;
    [SerializeField]private GameObject _panelAbstract;
    [FormerlySerializedAs("_openButton")] public GameObject OpenButton;
    private Word[] _words;
    [SerializeField] private GameObject _content;
    [SerializeField]private GameObject _prefab;
    private Subjects _subjects;
    private Verbs _verbs;
    private Objects _objects;
    private bool _techFound = false;
    [FormerlySerializedAs("_done")] public bool done = false;
    [SerializeField] private TechImageGenerator _imageGenerator = new TechImageGenerator();
    [SerializeField] private StoryInterpreter _storyInterpreter = new StoryInterpreter();
    /// <summary>This civilisation's technologies that have a story, in the order the stories were written.</summary>
    private readonly List<JsonParser.Technos> _chronicle = new List<JsonParser.Technos>();
    /// <summary>This civilisation's journal: its story and discoveries, year by year.</summary>
    private CivilisationJournal _journal;
    [Tooltip("How much a sentence moves the gauges: its words' values times the trust, times this.")]
    [SerializeField, Range(0.5f, 10f)] private float _valueImpact = 2.5f;
    [Header("Ages")]
    [Tooltip("Years between two of the chronicler's age stories, which tell how life changed with the sliders.")]
    [SerializeField] private int _yearsPerAge = 60;
    [Tooltip("A slider moving this much since the latest age story brings the next one earlier.")]
    [SerializeField] private float _ageShift = 15f;
    [Tooltip("The fewest years between two age stories, even when the sliders move a lot.")]
    [SerializeField] private int _minYearsPerAge = 20;
    private bool _writingAge;
    /// <summary>The colours and ornaments this civilisation's window takes from the sentences that taught it words.</summary>
    private SentenceLook _look;
    private readonly Dictionary<string, Sprite> _techSprites = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, Sprite> _wordSprites = new Dictionary<string, Sprite>();
    private const string WordFolder = "_words";
    private bool _freshStart;
    private RectTransform _researchPanel;
    private RectTransform _researchList;
    private TextMeshProUGUI _researchHint;

    // The civilisation window's layout, in fractions of the screen (min, max), clear of the screen frame:
    // the value gauges on top, the three word lists in the middle, the journal, the sentence and the
    // research at the bottom.
    private static readonly Vector2 LeftColumn = new Vector2(0.04f, 0.295f);
    private static readonly Vector2 MiddleColumn = new Vector2(0.31f, 0.69f);
    private static readonly Vector2 RightColumn = new Vector2(0.705f, 0.96f);
    private static readonly Vector2 MiddleRow = new Vector2(0.42f, 0.765f);
    private static readonly Vector2 BottomRow = new Vector2(0.05f, 0.40f);
    // Bottom and top of the text over the Submit button, from the bottom of the sentence panel.
    private static readonly Vector2 TechTextRow = new Vector2(66f, 114f);
    private const float SlotScale = 0.88f;
    private const float SlotRise = 9f;
    /// <summary>Height of the gauges' centres: their buds stay under the frame, their labels above the lists.</summary>
    private const float GaugeRow = 0.9f;
    private readonly Dictionary<string, ResearchItem> _researchItems = new Dictionary<string, ResearchItem>();

    // Start is called before the first frame update

    public void CloseCivilisation()
    {
        OpenButton.SetActive(true);
        Player.Instance.Close();
    }

    public void OpenCivilisation()
    {
        if (ClosesDoor)
        {
            Notifications.Instance.gameObject.SetActive(true);
            Notifications.Instance.AddText(DisplayName + " don't want to deal with you anymore!");
        }
        else
        {
            OpenButton.SetActive(false);
            Player.Instance.Open(this.gameObject);
            _open.SetActive(true);
        }
    }

    void Awake()
    {
        if (GameSave.Next == null)
        {
            _freshStart = true;
            _religion.value = Random.Range(30f, 50f);
            _social.value = Random.Range(30f, 50f);
            _science.value = Random.Range(30f, 50f);
            _conquest.value = Random.Range(30f, 50f);
            data = JsonParser.Instance.GetData();
            for (int i = 0; i < data.TechnologyTree.Count; i++)
            {
                if (data.TechnologyTree[i].dependances.Count == 0)
                {
                    JsonParser.Technos tmpStruct = data.TechnologyTree[i];
                    tmpStruct.useable = true;
                    tmpStruct.learned = true;
                    for (int j = 0; j < tmpStruct.words.objects.Count; j++)
                    {
                        JsonParser.Word tmpStructDescends = tmpStruct.words.objects[j];
                
                        tmpStructDescends.useable = true;
                        tmpStruct.words.objects[j] = tmpStructDescends;
                    }
                    for (int j = 0; j < tmpStruct.words.subjects.Count; j++)
                    {
                        JsonParser.Word tmpStructDescends = tmpStruct.words.subjects[j];
                   
                        tmpStructDescends.useable = true;
                        tmpStruct.words.subjects[j] = tmpStructDescends;
                    }
                    for (int j = 0; j < tmpStruct.words.verbs.Count; j++)
                    {
                        JsonParser.Word tmpStructDescends = tmpStruct.words.verbs[j];
                   
                        tmpStructDescends.useable = true;
                        tmpStruct.words.verbs[j] = tmpStructDescends;
                    }
                    data.TechnologyTree[i] = tmpStruct;
                }
            }
        }
        else
        {
            Vector4 values = GameSave.Next.values;
            _religion.value = values.x;
            _social.value = values.y;
            _science.value = values.z;
            _conquest.value = values.w;
            // Brought up to the current tree, so techs and words added since the save are there.
            data = JsonParser.Instance.UpdateToCurrentTree(GameSave.Next.data);
        }
        _currentValues = new Vector4(_religion.value, _social.value, _science.value, _conquest.value);
        _trustIndice.value = ComputeNextTrustIndice();

        _subjects = GetComponentInChildren<Subjects>();
        _objects = GetComponentInChildren<Objects>();
        _verbs = GetComponentInChildren<Verbs>();
        _notifPanel = GameObject.FindWithTag("Notifications");
        _panelAbstract.SetActive(false);
        _open.SetActive(false);

    }

    void Start()
    {
        // A loaded civilisation keeps its name; a new one is named now.
        if (string.IsNullOrEmpty(data.civName))
            data.civName = CivilisationNames.Generate();
        else
            CivilisationNames.Reserve(data.civName);
        // The map button shows the name.
        TMP_Text buttonLabel = OpenButton != null ? OpenButton.GetComponentInChildren<TMP_Text>(true) : null;
        if (buttonLabel != null)
            buttonLabel.text = data.civName;
        Debug.Log("[Map] Civilisation " + gameObject.name + " is called " + data.civName + ".");

        // The spawner names the civilisation after Awake, so its image folder is only known here.
        // A new game starts from the shared images again.
        string folder = TechImageGenerator.ImageFolder(gameObject.name);
        if (_freshStart && Directory.Exists(folder))
            Directory.Delete(folder, true);
        if (_freshStart)
            RelicPictures.Forget(gameObject.name);

        TechImageLibrary.Changed += OnTechImagesChanged;
        if (!TechImageLibrary.StartImagesRequested)
        {
            // The starting techs' and words' images are the same for every civilisation,
            // so only the first one asks for them.
            TechImageLibrary.StartImagesRequested = true;
            // Only the words known now: the others are painted when they are discovered.
            Player.Instance.StartCoroutine(
                _imageGenerator.GenerateSharedImages(JsonParser.Instance.GetData().TechnologyTree, AllUsableWords()));
        }

        _look = gameObject.AddComponent<SentenceLook>();
        if (data.wordStyle == Vector4.zero)
            RecallStyle();
        _look.Show(data.wordStyle);
        ArrangeWindow();
        BuildResearchPanel();
        AddTreeButton();
        // A civilisation that had turned away in a saved game is still ruins.
        if (data.fallenYear > 0)
        {
            done = true;
            MarkRuins();
        }
        // Stories from a loaded game, in tech tree order.
        _chronicle.AddRange(data.TechnologyTree.FindAll(x => !string.IsNullOrEmpty(x.story)));
        _journal = gameObject.AddComponent<CivilisationJournal>();
        RepaintSelf();
        _journal.Init(this, (RectTransform)_open.transform, new Vector2(LeftColumn.x, BottomRow.x),
            new Vector2(LeftColumn.y, BottomRow.y),
            _autoTechText.font);
        UpdateResearchPanel();
        if (!_freshStart)
            Player.Instance.StartCoroutine(PaintMissingTechs());
    }

    void OnDestroy()
    {
        TechImageLibrary.Changed -= OnTechImagesChanged;
    }

    private void OnTechImagesChanged()
    {
        RefreshWordLists();
        UpdateResearchPanel();
        UpdateChroniclePanel();
    }

    /// <summary>
    /// This civilisation's own image for a technology, or the shared starting one if it has none yet.
    /// </summary>
    public Sprite GetTechSprite(string techName)
    {
        return TryGetOwnTechSprite(techName, out Sprite sprite) ? sprite : StartTech(techName);
    }

    /// <summary>
    /// This civilisation's own image for a word, painted when a sentence created it, else the shared one
    /// every civilisation starts with.
    /// </summary>
    public Sprite GetWordSprite(string wordName)
    {
        return TryGetOwnWordSprite(wordName, out Sprite sprite) ? sprite : StartWord(wordName);
    }

    /// <summary>The picture of a first word or technology in this people's art, else the shared one.</summary>
    private Sprite StartWord(string wordName)
    {
        Sprite sprite = ArtCultures.Word(data.artCulture, wordName);
        return sprite != null ? sprite : TechImageLibrary.GetWordSprite(wordName);
    }

    private Sprite StartTech(string techName)
    {
        Sprite sprite = ArtCultures.Tech(data.artCulture, techName);
        return sprite != null ? sprite : TechImageLibrary.GetStartSprite(techName);
    }

    /// <summary>Shows a technology's picture in a card, with a loading icon until it is made.</summary>
    public void ShowTech(Image image, string techName)
    {
        PictureSlot.Show(image,
            () => GetTechSprite(techName), null,
            TechImageGenerator.ImagePath(gameObject.name, techName), PendingPictures.StartKey(techName));
    }

    /// <summary>Shows a word's picture in a card, with a loading icon until it is made.</summary>
    public void ShowWord(Image image, string wordName)
    {
        PictureSlot.Show(image,
            () => GetWordSprite(wordName), null,
            WordImagePath(wordName), PendingPictures.WordKey(wordName));
    }

    private bool TryGetOwnWordSprite(string wordName, out Sprite sprite)
    {
        if (_wordSprites.TryGetValue(wordName, out sprite) && sprite != null)
            return true;
        string path = WordImagePath(wordName);
        if (File.Exists(path))
        {
            Texture2D texture = new Texture2D(2, 2);
            if (texture.LoadImage(File.ReadAllBytes(path)))
            {
                sprite = TechImageLibrary.ToSprite(texture);
                _wordSprites[wordName] = sprite;
                return true;
            }
            Destroy(texture);
        }
        sprite = null;
        return false;
    }

    private string WordImagePath(string wordName)
    {
        return TechImageGenerator.ImagePath(gameObject.name, Path.Combine(WordFolder, wordName));
    }

    private bool TryGetOwnTechSprite(string techName, out Sprite sprite)
    {
        if (_techSprites.TryGetValue(techName, out sprite) && sprite != null)
            return true;
        string path = TechImageGenerator.ImagePath(gameObject.name, techName);
        if (File.Exists(path))
        {
            Texture2D texture = new Texture2D(2, 2);
            if (texture.LoadImage(File.ReadAllBytes(path)))
            {
                sprite = TechImageLibrary.ToSprite(texture);
                _techSprites[techName] = sprite;
                return true;
            }
        }
        sprite = null;
        return false;
    }

    private void RefreshWordLists()
    {
        _subjects.OnEnable();
        _objects.OnEnable();
        _verbs.OnEnable();
    }

    /// <summary>
    /// Row in the lower left of the civilisation panel showing the techs being researched,
    /// with their image as soon as it's generated.
    /// </summary>
    private void BuildResearchPanel()
    {
        GameObject panel = new GameObject("Research", typeof(RectTransform), typeof(Image));
        _researchPanel = panel.GetComponent<RectTransform>();
        _researchPanel.SetParent(_open.transform, false);
        _researchPanel.anchorMin = new Vector2(RightColumn.x, BottomRow.x);
        _researchPanel.anchorMax = new Vector2(RightColumn.y, BottomRow.y);
        _researchPanel.offsetMin = Vector2.zero;
        _researchPanel.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = Color.white;
        BuildResearchList();

        TextMeshProUGUI heading = AddPanelText(_researchPanel, "Heading", "<b>Research</b>", 20f);
        RectTransform headingRect = heading.rectTransform;
        headingRect.anchorMin = new Vector2(0f, 1f);
        headingRect.anchorMax = Vector2.one;
        headingRect.offsetMin = new Vector2(30f, -52f);
        headingRect.offsetMax = new Vector2(-30f, -20f);
        _researchHint = AddPanelText(_researchPanel, "Hint", "<i>Nothing is being researched.</i>", 14f);
        RectTransform hintRect = _researchHint.rectTransform;
        hintRect.anchorMin = Vector2.zero;
        hintRect.anchorMax = Vector2.one;
        hintRect.offsetMin = new Vector2(30f, 30f);
        hintRect.offsetMax = new Vector2(-30f, -52f);
    }

    /// <summary>The technologies being researched: rows of pictures under the heading, which scroll when they don't fit.</summary>
    private void BuildResearchList()
    {
        GameObject view = new GameObject("Research list", typeof(RectTransform), typeof(Image), typeof(RectMask2D),
            typeof(ScrollRect));
        RectTransform viewRect = (RectTransform)view.transform;
        viewRect.SetParent(_researchPanel, false);
        UiKit.Stretch(viewRect, Vector2.zero, Vector2.one, new Vector2(20f, 20f), new Vector2(-20f, -50f));
        // Invisible, but it catches the wheel and the drags between the pictures.
        view.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

        GameObject list = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        _researchList = (RectTransform)list.transform;
        _researchList.SetParent(viewRect, false);
        _researchList.anchorMin = new Vector2(0f, 1f);
        _researchList.anchorMax = Vector2.one;
        _researchList.pivot = new Vector2(0.5f, 1f);
        _researchList.sizeDelta = Vector2.zero;
        GridLayoutGroup layout = list.GetComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(84f, 118f);
        layout.spacing = new Vector2(8f, 8f);
        layout.childAlignment = TextAnchor.UpperCenter;
        // Room for the pictures' frames, and for the bar on the right.
        layout.padding = new RectOffset(10, 10, 5, 5);
        list.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // A thin gold bar, only there when the list is longer than the panel. (Named for the theme to leave alone.)
        GameObject bar = new GameObject("Art Nouveau scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        RectTransform barRect = (RectTransform)bar.transform;
        barRect.SetParent(viewRect, false);
        UiKit.Stretch(barRect, new Vector2(1f, 0f), Vector2.one, new Vector2(-6f, 4f), new Vector2(0f, -4f));
        Color track = ArtNouveauPainter.Gold;
        bar.GetComponent<Image>().color = new Color(track.r, track.g, track.b, 0.2f);
        GameObject handle = new GameObject("Art Nouveau handle", typeof(RectTransform), typeof(Image));
        RectTransform handleRect = (RectTransform)handle.transform;
        handleRect.SetParent(barRect, false);
        UiKit.Stretch(handleRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        handle.GetComponent<Image>().color = ArtNouveauPainter.Gold;
        Scrollbar scrollbar = bar.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        ScrollRect scroll = view.GetComponent<ScrollRect>();
        scroll.viewport = viewRect;
        scroll.content = _researchList;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    /// <summary>The journal shows the latest stories and pictures.</summary>
    private void UpdateChroniclePanel()
    {
        if (_journal != null)
            _journal.Refresh();
    }

    /// <summary>A text placed by hand in a panel, outside its layout.</summary>
    private TextMeshProUGUI AddPanelText(RectTransform parent, string name, string text, float size)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);
        textObject.GetComponent<LayoutElement>().ignoreLayout = true;
        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        label.font = _autoTechText.font;
        label.color = _autoTechText.color;
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    /// <summary>
    /// Gives each part of the civilisation's window its own place: the value gauges in a row along the top,
    /// the subjects, verbs and objects in the middle, and the journal, the sentence being built and the
    /// research along the bottom. The popups (the word picker) come over the rest when they open, and the
    /// panels are opaque.
    /// </summary>
    private void ArrangeWindow()
    {
        Transform open = _open.transform;
        // Room under each picture of the word lists for its name.
        Word.MakeRoomForCaptions(open);
        // The word lists and pickers scroll when there are more pictures than fit.
        Word.MakeScrollable(transform);
        PlaceIn(open.Find("Subjects"), LeftColumn, MiddleRow);
        PlaceIn(open.Find("Verbs"), MiddleColumn, MiddleRow);
        PlaceIn(open.Find("Objects"), RightColumn, MiddleRow);
        PlaceIn(_resultPanel != null ? _resultPanel.transform : null, MiddleColumn, BottomRow);

        Slider[] gauges = { _religion, _social, _science, _conquest, _trustIndice };
        for (int i = 0; i < gauges.Length; i++)
        {
            if (gauges[i] == null)
                continue;
            RectTransform gauge = (RectTransform)gauges[i].transform;
            // From 0.26: the year and the Exit button sit left of the first gauge.
            float x = 0.26f + i * 0.15f;
            gauge.anchorMin = gauge.anchorMax = new Vector2(x, GaugeRow);
            gauge.anchoredPosition = Vector2.zero;
            // All labels at the same height (the trust one sat lower), on one line, shrinking to fit
            // between their neighbours rather than wrapping. The theme may have dressed the gauge already.
            foreach (TMP_Text label in gauge.GetComponentsInChildren<TMP_Text>(true))
            {
                label.rectTransform.anchoredPosition = new Vector2(0f, -45f - ArtNouveauTheme.LabelDrop(gauges[i]));
                label.rectTransform.sizeDelta = new Vector2(136f, 50f);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = 20f;
                TextPlate.Behind(label);
            }
        }

        Transform exit = open.Find("Exit");
        if (exit != null)
        {
            RectTransform exitRect = (RectTransform)exit;
            exitRect.anchorMin = exitRect.anchorMax = new Vector2(0f, 1f);
            exitRect.anchoredPosition = new Vector2(64f, -64f);
        }

        // The sentence's three word slots fit inside the sentence panel, clear of its border.
        if (_resultPanel != null)
        {
            Transform slots = _resultPanel.transform.Find("WordPosition");
            if (slots != null)
            {
                Canvas.ForceUpdateCanvases();
                float room = ((RectTransform)_resultPanel.transform).rect.width - 2f * 40f;
                float width = ((RectTransform)slots).rect.width;
                // A little smaller and higher than in the prefab: the words' names and the technology text go under them.
                float scale = width > room && room > 0f ? Mathf.Min(SlotScale, room / width) : SlotScale;
                slots.localScale = Vector3.one * scale;
                ((RectTransform)slots).anchoredPosition += new Vector2(0f, SlotRise);
            }
            PlaceTechText();
        }

        foreach (string popup in new[] { "Panel" })
            BringToFront.Attach(open.Find(popup) != null ? open.Find(popup).gameObject : null);
        Transform abstractPanel = transform.Find("Close/AbstractPanel");
        if (abstractPanel != null)
            BringToFront.Attach(abstractPanel.gameObject);

        // Opaque panels: nothing shows through them, with or without the Art Nouveau theme.
        foreach (string name in new[] { "Subjects", "Verbs", "Objects", "Panel" })
            MakeOpaque(open.Find(name));
        MakeOpaque(_resultPanel != null ? _resultPanel.transform : null);
        MakeOpaque(abstractPanel);
    }

    /// <summary>
    /// The technology the sentence leads to: on the width of the sentence panel, between its words' names and the Submit
    /// button, clear of both.
    /// </summary>
    private void PlaceTechText()
    {
        RectTransform rect = _autoTechText.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.offsetMin = new Vector2(34f, TechTextRow.x);
        rect.offsetMax = new Vector2(-34f, TechTextRow.y);
        _autoTechText.margin = Vector4.zero;
        _autoTechText.fontSizeMin = 14f;
        _autoTechText.fontSizeMax = 22f;
        _autoTechText.alignment = TextAlignmentOptions.Center;
    }

    private static void PlaceIn(Transform target, Vector2 columns, Vector2 rows)
    {
        if (target == null)
            return;
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = new Vector2(columns.x, rows.x);
        rect.anchorMax = new Vector2(columns.y, rows.y);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void MakeOpaque(Transform target)
    {
        Image image = target != null ? target.GetComponent<Image>() : null;
        if (image != null && image.color.a > 0.01f)
            image.color = new Color(image.color.r, image.color.g, image.color.b, 1f);
    }

    private ResearchItem CreateResearchItem(string techName)
    {
        GameObject root = new GameObject(techName, typeof(RectTransform));
        root.transform.SetParent(_researchList, false);
        VerticalLayoutGroup layout = root.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.LowerCenter;
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // Turns while the picture is being made (ShowTech).
        Image image = UiKit.Picture(root.transform, null, 80f);
        ShowTech(image, techName);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(root.transform, false);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = _autoTechText.font;
        label.color = _autoTechText.color;
        label.fontSize = 14f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        LayoutElement labelSize = labelObject.AddComponent<LayoutElement>();
        labelSize.preferredWidth = 90f;
        labelSize.preferredHeight = 36f;

        return new ResearchItem { root = root, label = label };
    }

    private void UpdateResearchPanel()
    {
        if (_researchPanel == null)
            return;
        HashSet<string> researching = new HashSet<string>();
        if (_researchHint != null)
            _researchHint.gameObject.SetActive(!data.TechnologyTree.Exists(x => x.useable && !x.learned));
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.useable || tech.learned)
                continue;
            researching.Add(tech.name);
            if (!_researchItems.TryGetValue(tech.name, out ResearchItem item))
            {
                item = CreateResearchItem(tech.name);
                _researchItems[tech.name] = item;
            }
            item.label.text = tech.name + "\n" + Mathf.Max(0, Mathf.CeilToInt(tech.time)) + " years";
        }

        List<string> finished = new List<string>();
        foreach (KeyValuePair<string, ResearchItem> pair in _researchItems)
        {
            if (!researching.Contains(pair.Key))
                finished.Add(pair.Key);
        }
        foreach (string techName in finished)
        {
            Destroy(_researchItems[techName].root);
            _researchItems.Remove(techName);
        }
    }

    private class ResearchItem
    {
        public GameObject root;
        public TextMeshProUGUI label;
    }

    /// <summary>
    /// Starts generating this civilisation's image for a technology it begins to research:
    /// the chronicler first writes how it came to it, then its image is painted from that story,
    /// over this civilisation's images of the words of the sentence that led to it.
    /// </summary>
    private void RequestTechImage(JsonParser.Technos tech, List<string> parentTechs, string phrase,
        List<string> sentence)
    {
        tech.imagePhrase = phrase;
        if (!_imageGenerator.enabled)
            return;

        List<string> parentPhrases = new List<string>();
        List<Sprite> parentImages = new List<Sprite>();
        StoryInterpreter.Context context = BuildStoryContext(tech.name, phrase);
        foreach (string parentName in new HashSet<string>(parentTechs))
        {
            JsonParser.Technos parent = data.TechnologyTree.Find(x => x.name == parentName);
            if (parent != null && !string.IsNullOrEmpty(parent.imagePhrase))
                parentPhrases.Add(parent.imagePhrase);
            if (parent != null && !string.IsNullOrEmpty(parent.story))
                context.history.Add(parent.name + ": " + parent.story);
        }
        parentImages.AddRange(SentenceImages(sentence));
        // Plus the latest entry of this civilisation's chronicle, if it isn't already there.
        if (_chronicle.Count > 0)
        {
            JsonParser.Technos latest = _chronicle[_chronicle.Count - 1];
            string entry = latest.name + ": " + latest.story;
            if (!context.history.Contains(entry))
                context.history.Add(entry);
        }

        // Taken now: the values just changed by these words are part of how the tech was learned.
        // The style too: it already holds the words of the sentence that taught this technology.
        string style = CurrentStyle;
        string subjectPrompt = _imageGenerator.BuildTechPrompt(tech.name, _currentValues, style, sentence);
        string fallbackPrompt = subjectPrompt ?? _imageGenerator.BuildPrompt(tech.name, phrase, parentPhrases,
            _currentValues, parentImages.Count > 0, style);
        PendingPictures.Begin(TechImageGenerator.ImagePath(gameObject.name, tech.name));
        // Run on the Player: civilisations get deactivated while another one is open, which would stop the coroutine.
        Player.Instance.StartCoroutine(ChronicleAndPaint(tech, context, fallbackPrompt, parentImages, style,
            _currentValues, subjectPrompt != null));
    }

    private IEnumerator ChronicleAndPaint(JsonParser.Technos tech, StoryInterpreter.Context context,
        string fallbackPrompt, List<Sprite> parentImages, string style, Vector4 values, bool hasSubject)
    {
        string techName = tech.name;
        string prompt = fallbackPrompt;
        // Already told when only the picture was missing from a loaded game.
        if (string.IsNullOrEmpty(tech.story))
            yield return _storyInterpreter.Interpret(context, story =>
        {
            if (story == null)
                return;
            tech.story = story.story;
            if (this != null)
            {
                _chronicle.Remove(tech);
                _chronicle.Add(tech);
                UpdateChroniclePanel();
            }
            // One clear subject, in the style of the sentence's images, shows better than the story's whole scene. Without one, the sentence that taught the
            // technology is always in the prompt, even if the story strays from it.
            if (!hasSubject)
                prompt = _imageGenerator.BuildScenePrompt(story.image, style, context.words,
                _imageGenerator.VisualLeanings(values));
            Debug.Log("[Chronicle] " + context.civilisation + " — " + techName + ": " + story.story +
                      "\nImage: " + prompt);
        });

        string path = TechImageGenerator.ImagePath(context.folder, techName);
        yield return _imageGenerator.Generate(techName, ArtCultures.Dress(data.artCulture, prompt), parentImages, path, texture =>
        {
            Sprite sprite = TechImageLibrary.ToSprite(texture);
            if (this != null)
                _techSprites[techName] = sprite;
            // Refreshes every civilisation's lists and research row, and the word keeper's next popup.
            TechImageLibrary.SetLatestSprite(techName, sprite);
        }, _imageGenerator.LeaningTint(values), hasSubject ? _imageGenerator.techDenoisingStrength : -1f, hasSubject);
        PendingPictures.End(path);
    }

    /// <summary>
    /// The game was left while the pictures of some technologies were being made: asks for them again (their
    /// story too, if it wasn't told yet).
    /// </summary>
    private IEnumerator PaintMissingTechs()
    {
        // Once every people has its name and place, which the story tells.
        yield return new WaitForSecondsRealtime(2f);
        if (this == null)
            yield break;
        foreach (JsonParser.Technos tech in data.TechnologyTree)
            if (tech.useable && tech.dependances.Count > 0 && !string.IsNullOrEmpty(tech.imagePhrase) &&
                !TryGetOwnTechSprite(tech.name, out _))
                RequestTechImage(tech, tech.dependances, tech.imagePhrase, new List<string>(tech.imagePhrase.Split(' ')));
    }

    /// <summary>
    /// What the chronicler knows about this civilisation: where it is on the map, its neighbours and its values.
    /// </summary>
    private StoryInterpreter.Context BuildStoryContext(string technology, string words)
    {
        Vector2 position = MapPosition(this);
        List<KeyValuePair<string, Vector2>> others = new List<KeyValuePair<string, Vector2>>();
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (civ != this)
                others.Add(new KeyValuePair<string, Vector2>(civ.DisplayName, MapPosition(civ)));
        }
        return new StoryInterpreter.Context
        {
            folder = gameObject.name,
            civilisation = DisplayName,
            land = StoryInterpreter.DescribeLand(position) +
                   (Territory.Instance != null && Territory.Instance.LivableOf(this) < Territory.Instance.tired
                       ? " Their land is worn out and feeds them badly." : ""),
            neighbours = StoryInterpreter.DescribeNeighbours(position, others),
            values = (_imageGenerator.DescribeLeanings(_currentValues) + " " +
                      Concepts.Describe(Concepts.Of(data)) + " " + DescribeLaws() + " " + DescribeLegends() + " " + DescribeMind()).Trim(),
            technology = technology,
            words = words,
            year = Player.Instance != null ? Player.Instance.turn : -1
        };
    }

    /// <summary>Where a civilisation's city stands on the map, from 0,0 (bottom left) to 1,1 (top right).</summary>
    private static Vector2 MapPosition(Civilisation civ) => Planet.PlaceOf(civ);

    public void AddTurn()
    {
        LifeTurn();
        if (done)
            return;
        float research = Nature.research;
        for (int i = 0; i < data.TechnologyTree.Count; i++)
        {
            if (data.TechnologyTree[i].useable && !data.TechnologyTree[i].learned)
            {
                JsonParser.Technos tech = data.TechnologyTree[i];
                tech.time -= research;
                if (tech.time <= 0)
                {
                    JsonParser.Technos tmpStructPlayer = Player.Instance.data.TechnologyTree[i];
                    Sfx.Play(Sfx.Kind.Discovery);
                    tech.learned = true;
                    tmpStructPlayer.learned = true;
                    Player.Instance.data.TechnologyTree[i] = tmpStructPlayer;
                    data.TechnologyTree[i] = tech;
                    Achievements.Add(Achievements.FirstLight);
                    Achievements.Reach(Achievements.Scholars, DiscoveryCount());
                    // The word the research brings comes now, with the technology.
                    List<string> newWords = LearnDiscoveryWords(tech);
                    Notify("New Technology " + DisplayName + " : " + tech.name + (newWords.Count == 0 ? ""
                        : (newWords.Count == 1 ? ". New word: " : ". New words: ") + string.Join(", ", newWords) + "."));
                    RefreshWordLists();
                    int since = _journal != null ? _journal.ResearchYear(tech.name) : -1;
                    string took = since >= 0
                        ? "It took them " + (Player.Instance.turn - since) + " years, since year " + since + ". "
                        : "";
                    _journal?.Add("discovery", "Discovered " + tech.name, took + DiscoveryWords(tech), tech.name);
                    foreach (string newWord in newWords)
                        _journal?.Add("word", "Learned the word \"" + newWord + "\"",
                            "It came with the discovery of " + tech.name +
                            (string.IsNullOrEmpty(tech.imagePhrase)
                                ? "."
                                : ". Of its words, it is among the closest to the sentence that taught them, \"" + tech.imagePhrase + "\"."), null, newWord);
                    _mind = null;
                    SeeThemselves();
                    TakeConcept(tech.name);
                    DiscoveredForRelics(tech.name);
                    if (tech.name == "aerospatial")
                    {
                        // Their strongest leaning decides how the story ends.
                        GameSummary.Finish(this);
                        Player.Instance.Done("end");
                        return;
                    }
                }
                else
                {
                    data.TechnologyTree[i] = tech;
                }
            }
        }
        UpdateResearchPanel();
    }

    /// <summary>
    /// For a discovery's journal entry: the words that taught the technology, and its words this
    /// civilisation can now use in its category.
    /// </summary>
    private static string DiscoveryWords(JsonParser.Technos tech)
    {
        StringBuilder text = new StringBuilder();
        if (!string.IsNullOrEmpty(tech.imagePhrase))
            text.Append("They were taught it with the words <b>").Append(tech.imagePhrase).Append("</b>. ");
        List<string> known = new List<string>();
        foreach (List<JsonParser.Word> words in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
            foreach (JsonParser.Word word in words)
                if (word.useable)
                    known.Add(word.name);
        if (known.Count > 0)
            text.Append("Its words they can now use: <b>").Append(CivilisationJournal.JoinAnd(known)).Append("</b>.");
        return text.ToString().Trim();
    }

    public void ExecuteResult()
    {
        _words = _resultPanel.GetComponentsInChildren<Word>();
        if (_words.Length != 3)
            return;

        // They may hear a word wrong: from here on, the sentence is what they heard.
        List<string> said = GetSentenceWords();
        ClerkMirror.Remember(this, said, VoiceOf(said));
        // Or take a word too far from what they know for the nearest thing they do know.
        Reading reading = Understand();
        bool misheard = reading == null && Mishear();
        // The words are always heard by the civilisation, whether or not they lead to a new technology.
        List<string> wordTechs = GetWordTechs();
        int techIndex = FindNewTech(wordTechs, out string knownTech);
        _techFound = techIndex >= 0;
        if (Notifications.Instance)
        {
            Notifications.Instance.gameObject.SetActive(true);
            if (_techFound)
                Notifications.Instance.AddText(DisplayName + " start to research : " + data.TechnologyTree[techIndex].name);
            else if (knownTech != null)
                Notifications.Instance.AddText(knownTech + " already known!");
            else
                Notifications.Instance.AddText(DisplayName + " : no new technology.");
        }
        
        JsonParser.Technos tmpStruct = default;
        if (_techFound)
        {
            tmpStruct = data.TechnologyTree[techIndex];
            tmpStruct.useable = true;
            tmpStruct.time = ComputeTurnTech(tmpStruct);
        }

        Vector4 valuesBefore = _currentValues;
        List<string> sentence = GetSentenceWords();
        List<string> sentenceTechs = new List<string>();
        foreach (Word word in _words)
            if (word.technos != null)
                sentenceTechs.Add(word.technos.name);
        if (misheard)
        {
            string mistake = "You said \"" + string.Join(" ", said) + "\", but they heard \"" +
                             string.Join(" ", sentence) + "\".";
            Notify(DisplayName + " : " + mistake);
            _journal?.Add("misheard", "A misunderstanding", mistake + " The more they trust you, the better they listen.");
        }
        if (reading != null)
        {
            string word = said[(int)reading.card.type];
            Notify(DisplayName + " : they took \"" + word + "\" for \"" + reading.word.name + "\". They know " +
                   Mind.Name(reading.because) + " better.");
            _journal?.Add("understood", "Understood in their own way", "You said \"" + string.Join(" ", said) +
                "\", and they understood \"" + string.Join(" ", sentence) + "\". \"" + word +
                "\" was too far from what they know, and they know " + Mind.Name(reading.because) +
                ". You explained it since: they will understand it next time.", null, reading.word.name);
        }
        // Words heard too often lately move them less.
        float freshness = SentenceFreshness(sentence);
        _currentValues += Vector4.Scale((tmpObject + tmpVerb),
            tmpSubject * (_trustIndice.value / 100f * _valueImpact * freshness));
        _religion.value = _currentValues.x;
        _social.value = _currentValues.y;
        _science.value = _currentValues.z;
        _conquest.value = _currentValues.w;
        EndSilence();
        _trustIndice.value = ComputeNextTrustIndice();
        tmpObject = Vector4.zero;
        tmpSubject = Vector4.zero;
        tmpVerb = Vector4.zero;

        RememberStyleWords(sentence);
        RememberHeard(sentence);
        Achievements.Add(Achievements.Orator);
        float clashBefore = data.clash;
        CheckClash(valuesBefore);
        bool troubled = data.clash > clashBefore;
        bool wished = CurrentWish != null;
        CheckWish(sentenceTechs, valuesBefore);
        bool answered = wished && CurrentWish == null;
        if (_techFound)
        {
            // The word it brings is learned when the research ends (AddTurn), not now: only whether they
            // trust the player enough to learn one is decided here.
            tmpStruct.earnsWord = _trustIndice.value > 50f;
            data.TechnologyTree[techIndex] = tmpStruct;
            // Uses the values just updated by these words, so the image reflects how the tech was learned.
            RequestTechImage(tmpStruct, wordTechs, GetWordPhrase(), sentence);
            UpdateResearchPanel();
        }
        WriteSentenceInJournal(sentence, wordTechs, _techFound ? data.TechnologyTree[techIndex] : null, knownTech,
            valuesBefore);
        bool law = CheckLaw(sentence);
        bool secret = CheckSecret(sentence);
        CheckLegend(said);
        RememberSaying(said, sentence, secret || _techFound ? 3 : law ? 2 : 1);
        UpdateValueEvents();
        CheckCollapse();
        // The card of a secret sentence speaks for them.
        if (!secret && !done)
            Answer(reading != null ? Replies.Mood.Foreign
                : misheard ? Replies.Mood.Misheard
                : answered ? Replies.Mood.Answered
                : troubled ? Replies.Mood.Troubled
                : _techFound ? Replies.Mood.Idea
                : freshness < 0.75f ? Replies.Mood.Stale
                : _trustIndice.value < 35f ? Replies.Mood.Distrust
                : Replies.Mood.Plain, sentence, !_techFound);

        for (int i = 0; i < _words.Length; i++)
        {
            Destroy(_words[i].gameObject);
        }
    }

    /// <summary>
    /// A sentence taught this civilisation a new word: its window takes the style of it.
    /// </summary>
    private void ChangeStyle(List<string> sentence)
    {
        data.wordStyle = SentenceLook.Add(data.wordStyle, VoiceOf(sentence));
        if (_look != null)
            _look.Show(data.wordStyle);
    }

    /// <summary>The style of a game saved before there were any: from the sentences that led to what they know.</summary>
    private void RecallStyle()
    {
        foreach (JsonParser.Technos tech in data.TechnologyTree)
            if (tech.learned && !string.IsNullOrEmpty(tech.imagePhrase))
                data.wordStyle = SentenceLook.Add(data.wordStyle, VoiceOf(new List<string>(tech.imagePhrase.Split(' '))));
    }

    /// <summary>What a sentence (subject, verb, object) speaks for, from its words' values.</summary>
    private Vector4 VoiceOf(List<string> sentence)
    {
        if (sentence.Count != 3)
            return Vector4.zero;
        Vector4 subject = Vector4.zero, verb = Vector4.zero, obj = Vector4.zero;
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            subject += tech.words.subjects.Find(x => x.name == sentence[0])?.value ?? Vector4.zero;
            verb += tech.words.verbs.Find(x => x.name == sentence[1])?.value ?? Vector4.zero;
            obj += tech.words.objects.Find(x => x.name == sentence[2])?.value ?? Vector4.zero;
        }
        return SentenceLook.Voice(subject, verb, obj);
    }

    /// <summary>
    /// Every sentence told to this civilisation changes how it paints: its words go first in the style words
    /// (saved with the game), pushing out the oldest ones.
    /// </summary>
    private void RememberStyleWords(List<string> sentence)
    {
        if (data.styleWords == null)
            data.styleWords = new List<string>();
        for (int i = sentence.Count - 1; i >= 0; i--)
        {
            data.styleWords.Remove(sentence[i]);
            data.styleWords.Insert(0, sentence[i]);
        }
        int keep = Mathf.Max(1, _imageGenerator.styleWordCount) * 2;
        if (data.styleWords.Count > keep)
            data.styleWords.RemoveRange(keep, data.styleWords.Count - keep);
    }

    /// <summary>This civilisation's painting style now, from the sentences it was told.</summary>
    private string CurrentStyle => _imageGenerator.BuildCivStyle(data.styleWords);

    /// <summary>The words in the result panel, subject, verb then object.</summary>
    private List<string> GetSentenceWords()
    {
        List<string> sentence = new List<string>();
        foreach (Word.wordType type in new[] { Word.wordType.subject, Word.wordType.verb, Word.wordType.obj })
        {
            foreach (Word word in _words)
            {
                if (word.type == type)
                    sentence.Add(word.word.name);
            }
        }
        return sentence;
    }

    /// <summary>The event that forbids this word now (Dogma, Age of Reason...), or null if it may be used.</summary>
    public ValueEvents.ValueEvent ForbiddenBy(JsonParser.Word word)
    {
        if (data.activeEvents == null || word == null)
            return null;
        foreach (string id in data.activeEvents)
        {
            ValueEvents.ValueEvent e = ValueEvents.Find(id);
            if (e != null && e.Forbids(word))
                return e;
        }
        return null;
    }

    /// <summary>
    /// Starts the events whose value climbed past their level, and ends those whose value fell back under
    /// theirs; each start and end is announced and written in the journal. A people that obeys no one
    /// (anarchism) has none.
    /// </summary>
    private void UpdateValueEvents()
    {
        if (data.activeEvents == null)
            data.activeEvents = new List<string>();
        bool unruly = Nature.unruly;
        foreach (ValueEvents.ValueEvent e in ValueEvents.All)
        {
            float value = _currentValues[e.GaugeIndex];
            bool active = data.activeEvents.Contains(e.id);
            if (!active && !unruly && value >= e.startAbove)
            {
                data.activeEvents.Add(e.id);
                // What it silences withers.
                string moved = Sway(GaugeShift(e.ForbidsIndex, -_eventShift));
                Notifications.Instance.AddText(DisplayName + " : " + e.title + "! " + ForbiddenSummary(e) + Moved(moved));
                _journal.Add("event", e.title, e.startText + MovedSentence(moved));
                Debug.Log("[Events] " + DisplayName + " enters " + e.title + " (" + e.gauge + " " + value.ToString("0") + ").");
            }
            else if (active && (unruly || value < e.endBelow))
            {
                data.activeEvents.Remove(e.id);
                string moved = Sway(GaugeShift(e.ForbidsIndex, _eventShift));
                Notifications.Instance.AddText(DisplayName + " : the " + e.title + " is over." + Moved(moved));
                _journal.Add("event", "End of the " + e.title, e.endText + MovedSentence(moved));
                Debug.Log("[Events] " + DisplayName + " leaves " + e.title + " (" + e.gauge + " " + value.ToString("0") + ").");
            }
        }
    }

    /// <summary>
    /// Starts the chronicler's next age story once enough years have passed since the latest one, or fewer
    /// years if the sliders moved a lot.
    /// </summary>
    private void CheckAge()
    {
        if (done || _writingAge || _journal == null || Player.Instance == null)
            return;
        int year = Player.Instance.turn;
        if (data.lastEraYear == 0 && data.eraValues == Vector4.zero)
        {
            // The first check (or a save from before ages): the chronicle starts from now.
            data.lastEraYear = Mathf.Max(1, year);
            data.eraValues = _currentValues;
            return;
        }
        int years = year - data.lastEraYear;
        if (years < 0)
        {
            data.lastEraYear = Mathf.Max(1, year);
            return;
        }
        float moved = 0f;
        for (int i = 0; i < 4; i++)
            moved = Mathf.Max(moved, Mathf.Abs(_currentValues[i] - data.eraValues[i]));
        if (years >= _yearsPerAge || (years >= _minYearsPerAge && moved >= _ageShift))
        {
            _writingAge = true;
            // On the Player: this civilisation is inactive while another one's window is open.
            Player.Instance.StartCoroutine(WriteAge(year, years));
        }
    }

    /// <summary>
    /// Has the chronicler tell how this civilisation's life changed over the past years, following its sliders
    /// now and how they moved, its events and discoveries, and writes it in the journal.
    /// </summary>
    private IEnumerator WriteAge(int year, int years)
    {
        _writingAge = true;
        Vector4 before = data.eraValues;
        int since = data.lastEraYear;
        data.lastEraYear = year;
        data.eraValues = _currentValues;

        StoryInterpreter.Context context = BuildStoryContext("", "");
        context.values += " Out of 100: religion " + Mathf.RoundToInt(_currentValues.x) +
                          ", social life " + Mathf.RoundToInt(_currentValues.y) +
                          ", science " + Mathf.RoundToInt(_currentValues.z) +
                          ", conquest " + Mathf.RoundToInt(_currentValues.w) + ".";
        List<string> discoveries = new List<string>();
        List<string> ages = new List<string>();
        foreach (JsonParser.JournalEntry entry in data.journal ?? new List<JsonParser.JournalEntry>())
        {
            if (entry.kind == "discovery" && entry.year >= since && !string.IsNullOrEmpty(entry.tech))
                discoveries.Add(entry.tech);
            else if (entry.kind == "era" && !string.IsNullOrEmpty(entry.text))
                ages.Add(entry.title + ": " + entry.text);
        }
        // The chronicle so far: the latest ages, then the latest discoveries' stories.
        for (int i = Mathf.Max(0, ages.Count - 2); i < ages.Count; i++)
            context.history.Add(ages[i]);
        for (int i = Mathf.Max(0, _chronicle.Count - 2); i < _chronicle.Count; i++)
            context.history.Add(_chronicle[i].name + ": " + _chronicle[i].story);
        List<string> events = new List<string>();
        foreach (string id in data.activeEvents ?? new List<string>())
        {
            ValueEvents.ValueEvent e = ValueEvents.Find(id);
            if (e != null)
                events.Add(e.title);
        }
        // The disasters and wonders of these years.
        if (data.recentDisasters != null)
        {
            events.AddRange(data.recentDisasters);
            data.recentDisasters.Clear();
        }
        string shift = CivilisationJournal.DescribeShift(before, _currentValues);

        StoryInterpreter.Era era = null;
        yield return _storyInterpreter.DescribeEra(context, years, shift, events, discoveries, DescribeLands(),
            written => era = written);
        _writingAge = false;
        if (this == null || done)
            yield break;
        PaintSelf(year, era != null ? era.title : null);
        if (era == null)
            yield break;
        string title = string.IsNullOrWhiteSpace(era.title) ? "A new age" : era.title.Trim();
        _journal.Add("era", title, era.story.Trim());
        Notifications.Instance.AddText(DisplayName + " : " + title + ".");
        // A chapter card: the age's title, story and how their leanings moved.
        EraSummary.Show(DisplayName, year, title, era.story.Trim(), shift, LatestDiscoverySprite(),
            () => SelfPortraits.Get(gameObject.name, year));
        Debug.Log("[Chronicle] " + DisplayName + ", year " + year + " — " + title + ": " + era.story +
                  "\nValues: " + context.values + (shift != null ? " (" + shift + ")" : ""));
    }

    /// <summary>"The words of science are forbidden (measure, doubt...)", with words this civilisation knows.</summary>
    private string ForbiddenSummary(ValueEvents.ValueEvent e)
    {
        List<string> known = new List<string>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            foreach (List<JsonParser.Word> list in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in list)
                    if (word.useable && e.Forbids(word) && !known.Contains(word.name))
                        known.Add(word.name);
        }
        string summary = "The words of " + e.forbidsGauge + " are forbidden";
        if (known.Count > 0)
            summary += " (" + string.Join(", ", known.GetRange(0, Mathf.Min(3, known.Count))) +
                       (known.Count > 3 ? "..." : "") + ")";
        return summary + ".";
    }

    /// <summary>The words this civilisation knows (each civilisation has its own vocabulary).</summary>
    public HashSet<string> UsableWords()
    {
        HashSet<string> usable = new HashSet<string>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            foreach (JsonParser.Word word in tech.words.subjects) if (word.useable) usable.Add(word.name);
            foreach (JsonParser.Word word in tech.words.verbs) if (word.useable) usable.Add(word.name);
            foreach (JsonParser.Word word in tech.words.objects) if (word.useable) usable.Add(word.name);
        }
        return usable;
    }

    /// <summary>Every word known by at least one civilisation.</summary>
    private static HashSet<string> AllUsableWords()
    {
        HashSet<string> usable = new HashSet<string>();
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
            usable.UnionWith(civ.UsableWords());
        return usable;
    }

    /// <summary>This civilisation's images of a sentence's words.</summary>
    private List<Sprite> SentenceImages(List<string> sentence)
    {
        List<Sprite> images = new List<Sprite>();
        foreach (string word in sentence)
        {
            Sprite sprite = GetWordSprite(word);
            if (sprite != null)
                images.Add(sprite);
        }
        return images;
    }

    /// <summary>
    /// This civilisation learned a word from a sentence (its own, or a word keeper's): it paints its own image
    /// of it, over its images of the sentence's words. The shared image, shown where a civilisation has none
    /// yet, is painted only the first time any civilisation learns the word.
    /// </summary>
    public void PaintLearnedWord(string wordName, string techName, List<string> sentence)
    {
        if (!_imageGenerator.enabled)
            return;
        Debug.Log("[Chronicle] " + DisplayName + " learns \"" + wordName + "\" from \"" +
                  string.Join(" ", sentence) + "\".");
        Player.Instance.StartCoroutine(PaintNewWord(wordName, techName, sentence));
        if (TechImageLibrary.GetWordSprite(wordName) == null)
            Player.Instance.StartCoroutine(PaintSharedNewWord(wordName, techName, sentence));
    }

    /// <summary>
    /// A word found at a word keeper spreads to every civilisation still dealing with the player; each
    /// paints its own image of it. Returns how many learned it.
    /// </summary>
    public static int SpreadWord(string wordName, string techName, List<string> sentence, Civilisation taughtTo)
    {
        int learned = 0;
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (civ.done && civ != taughtTo)
                continue;
            if (civ.LearnWord(wordName, techName, sentence, taughtTo))
                learned++;
        }
        return learned;
    }

    /// <summary>
    /// This civilisation learns a word a word keeper taught it with a sentence, and paints it:
    /// true if it didn't know it yet.
    /// </summary>
    public bool LearnWord(string wordName, string techName, List<string> sentence, Civilisation taughtTo = null)
    {
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            foreach (List<JsonParser.Word> words in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
            {
                JsonParser.Word word = words.Find(x => x.name == wordName);
                if (word == null)
                    continue;
                if (word.useable)
                    return false;
                word.useable = true;
                RefreshWordLists();
                PaintLearnedWord(wordName, techName, sentence);
                // The sentence was told to one civilisation: the word travels to the others, not its style.
                if (taughtTo == null || taughtTo == this)
                    ChangeStyle(sentence);
                string how = taughtTo == null || taughtTo == this
                    ? "A word keeper taught it to them with the sentence \"" + string.Join(" ", sentence) + "\"."
                    : "A word keeper taught it to the " + taughtTo.DisplayName + " people with the sentence \"" +
                      string.Join(" ", sentence) + "\", and the word travelled to them.";
                _journal?.Add("word", "Learned the word \"" + wordName + "\"",
                    how + " It belongs to " + tech.name + ".", null, wordName);
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Paints this civilisation's image of a new word: one simple subject showing what it means, with a hint
    /// of the sentence that created it, in the style and colours of this people's images of the sentence's words.
    /// </summary>
    private IEnumerator PaintNewWord(string wordName, string techName, List<string> sentence)
    {
        List<Sprite> images = SentenceImages(sentence);
        StoryInterpreter.Context context = BuildStoryContext(techName, wordName);
        context.history.Add("the word \"" + wordName + "\" was born from the sentence \"" +
                            string.Join(" ", sentence) + "\"");
        string style = CurrentStyle, path = WordImagePath(wordName);
        PendingPictures.Begin(path);
        // One clear subject shows a word best; the chronicler only describes the words that have none.
        string prompt = _imageGenerator.BuildWordSubjectPrompt(wordName, style, sentence);
        float strength = prompt != null ? _imageGenerator.techDenoisingStrength : -1f;
        if (prompt == null)
        {
            Dictionary<string, string> scenes = null;
            yield return _storyInterpreter.DescribeWords(context, new List<string> { wordName }, written => scenes = written);
            if (this == null)
            {
                PendingPictures.End(path);
                yield break;
            }
            prompt = scenes.TryGetValue(wordName, out string scene)
                ? _imageGenerator.BuildScenePrompt(scene, style)
                : _imageGenerator.BuildCivWordPrompt(wordName, techName, style);
        }
        yield return _imageGenerator.Generate(wordName + " of " + context.civilisation,
            ArtCultures.Dress(data.artCulture, prompt), images,
            path, texture =>
            {
                if (this != null)
                    _wordSprites[wordName] = TechImageLibrary.ToSprite(texture);
            }, default, strength, strength >= 0f);
        PendingPictures.End(path);
    }

    /// <summary>The word keeper's image of a new word, over the shared images of the sentence's words.</summary>
    private IEnumerator PaintSharedNewWord(string wordName, string techName, List<string> sentence)
    {
        List<Sprite> images = new List<Sprite>();
        foreach (string word in sentence)
        {
            Sprite sprite = TechImageLibrary.GetWordSprite(word);
            if (sprite != null)
                images.Add(sprite);
        }
        string path = Path.Combine(TechImageGenerator.ImageFolder("_sentences"), wordName + ".png");
        PendingPictures.Begin(PendingPictures.WordKey(wordName));
        string prompt = _imageGenerator.BuildWordSubjectPrompt(wordName, null, sentence);
        yield return _imageGenerator.Generate(wordName + " (shared)",
            prompt ?? _imageGenerator.BuildCivWordPrompt(wordName, techName, null), images, path,
            texture => TechImageLibrary.SetWordSprite(wordName, TechImageLibrary.ToSprite(texture, true)), default,
            prompt != null ? _imageGenerator.techDenoisingStrength : -1f, prompt != null);
        PendingPictures.End(PendingPictures.WordKey(wordName));
    }

    /// <summary>
    /// The words in the result panel as "subject verb object".
    /// </summary>
    private string GetWordPhrase()
    {
        string subject = "", verb = "", obj = "";
        foreach (Word word in _words)
        {
            if (word.type == Word.wordType.subject)
                subject = word.word.name;
            else if (word.type == Word.wordType.verb)
                verb = word.word.name;
            else
                obj = word.word.name;
        }
        return (subject + " " + verb + " " + obj).Trim();
    }

    /// <summary>
    /// Technologies of the verb and object words currently in the result panel.
    /// </summary>
    private List<string> GetWordTechs()
    {
        List<string> techs = new List<string>();
        for (int i = 0; i < _words.Length; i++)
        {
            if (_words[i].type != Word.wordType.subject)
                techs.Add(_words[i].technos.name);
        }
        return techs;
    }

    /// <summary>
    /// Index of the first technology not yet researched whose dependencies contain all the given techs, or -1.
    /// knownTech receives the name of a matching technology the civilisation already has, if any.
    /// </summary>
    private int FindNewTech(List<string> techs, out string knownTech)
    {
        knownTech = null;
        if (techs.Count == 0)
            return -1;
        for (int i = 0; i < data.TechnologyTree.Count; i++)
        {
            List<string> dependances = data.TechnologyTree[i].dependances;
            if (!techs.TrueForAll(dependances.Contains))
                continue;
            if (!data.TechnologyTree[i].useable)
                return i;
            if (knownTech == null)
                knownTech = data.TechnologyTree[i].name;
        }
        return -1;
    }

    private float ComputeNextTrustIndice()
    {
        return AfterNeglect(TrustBeforeSilence());
    }

    /// <summary>The trust they would have if the player had never stopped speaking to them.</summary>
    private float TrustBeforeSilence()
    {
        float balance = 100f - (Mathf.Max(Mathf.Max(_currentValues.x, _currentValues.y),
                                    Mathf.Max(_currentValues.z, _currentValues.w)) -
                                Mathf.Min(Mathf.Min(_currentValues.x, _currentValues.y),
                                    Mathf.Min(_currentValues.z, _currentValues.w)));
        return Mathf.Clamp(balance + data.trustBonus - data.clash, 0f, 100f);
    }

    // ---------------------------------------------------------------- Lands

    /// <summary>The leanings: religion, social life, science, conquest (0 to 100).</summary>
    public Vector4 Values => _currentValues;

    /// <summary>Lands taken and lost since the latest age story, for the chronicler.</summary>
    private int _landsConquered, _landsConverted, _landsLost;

    /// <summary>Adds trust from a high social life (or takes some back), the bonus kept between 0 and max.</summary>
    public void AddTrustBonus(float delta, float max)
    {
        float bonus = Mathf.Clamp(data.trustBonus + delta, 0f, max);
        if (Mathf.Approximately(bonus, data.trustBonus))
            return;
        data.trustBonus = bonus;
        _trustIndice.value = ComputeNextTrustIndice();
    }

    /// <summary>Writes an entry in this civilisation's journal (for Diplomacy and Territory).</summary>
    public void Chronicle(string kind, string title, string text)
    {
        _journal?.Add(kind, title, text);
    }

    /// <summary>Called by Territory when this civilisation takes a land, from holder (null: a free land).</summary>
    public void GainedLand(Civilisation holder, bool conquest)
    {
        if (conquest)
            _landsConquered++;
        else
            _landsConverted++;
        if (holder == null)
            return;
        TakePeopleOf(holder);
        Sway(conquest ? _landConqueredShift : _landConvertedShift);
        if (conquest && Random.value < _conquestWordChance)
            BorrowWord(holder, "They took it from the " + holder.DisplayName + " people, with one of their lands.");
        string how = conquest ? " conquers a land of " : " converts a land of ";
        Notifications.Instance.AddText(DisplayName + how + holder.DisplayName + ".");
        if (_journal != null)
            _journal.Add(conquest ? "conquest" : "conversion",
                conquest ? "A land conquered" : "A land converted",
                conquest
                    ? "Their armies took a land from " + holder.DisplayName + "."
                    : "Their faith won over a land of " + holder.DisplayName + ", which joined them.");
        Debug.Log("[Lands] " + DisplayName + how + holder.DisplayName + " (" + LandCount() + " lands).");
    }

    /// <summary>Called by Territory when another civilisation takes one of this civilisation's lands.</summary>
    public void LostLand(Civilisation taker, bool conquest)
    {
        _landsLost++;
        Sway(conquest ? _landConqueredLossShift : _landConvertedLossShift);
        if (_journal != null)
            _journal.Add("loss", "A land lost",
                conquest
                    ? "The armies of " + taker.DisplayName + " took one of their lands."
                    : "One of their lands turned to the faith of " + taker.DisplayName + " and left them.");
    }

    private int LandCount()
    {
        return Territory.Instance != null ? Territory.Instance.LandsOf(this) : 0;
    }

    /// <summary>The lands for the chronicler: how many they hold and what changed since the latest age.</summary>
    private string DescribeLands()
    {
        if (Territory.Instance == null)
            return null;
        List<string> changes = new List<string>();
        if (_landsConquered > 0) changes.Add(_landsConquered + " conquered");
        if (_landsConverted > 0) changes.Add(_landsConverted + " won by their faith");
        if (_landsLost > 0) changes.Add(_landsLost + " lost to neighbours");
        _landsConquered = _landsConverted = _landsLost = 0;
        string relations = Diplomacy.Describe(this);
        return "They are about " + CountPeople(People) + " people. They hold " + LandCount() + " lands" +
               (changes.Count > 0 ? " (" + string.Join(", ", changes) + ")." : ", as before.") +
               (relations != null ? " " + relations : "");
    }

    // ---------------------------------------------------------------- Journal

    /// <summary>
    /// Writes in the journal what a sentence did: the technology it started (and why it follows from what
    /// they knew), or why nothing came of it, how their leanings moved, and the word it taught them.
    /// </summary>
    private void WriteSentenceInJournal(List<string> sentence, List<string> wordTechs, JsonParser.Technos tech,
        string knownTech, Vector4 valuesBefore)
    {
        if (_journal == null)
            return;
        string said = "\"" + string.Join(" ", sentence) + "\"";
        StringBuilder text = new StringBuilder("You told them ").Append(said).Append(". ");
        List<string> origins = new List<string>();
        foreach (Word word in _words)
            if (word.type != Word.wordType.subject && word.technos != null)
                origins.Add("\"" + word.word.name + "\" belongs to " + word.technos.name);
        if (origins.Count > 0)
            text.Append(CivilisationJournal.JoinAnd(origins)).Append(". ");

        List<string> roots = new List<string>();
        foreach (string name in wordTechs)
            if (!roots.Contains(name))
                roots.Add(name);
        string title;
        string kind = "sentence";
        if (tech != null)
        {
            kind = "research";
            title = "Began researching " + tech.name;
            text.Append("Together they lead to ").Append(tech.name).Append(", which grows out of ")
                .Append(CivilisationJournal.JoinAnd(tech.dependances)).Append(". Its research should take about ")
                .Append(Mathf.Max(1, Mathf.CeilToInt(tech.time))).Append(" years.");
        }
        else if (knownTech != null)
        {
            title = "Heard " + said;
            text.Append("These words point to ").Append(knownTech).Append(", which they already know.");
        }
        else
        {
            title = "Heard " + said;
            text.Append("No technology they don't know yet grows out of ").Append(CivilisationJournal.JoinAnd(roots))
                .Append(", so nothing new came of it.");
        }
        string shift = CivilisationJournal.DescribeShift(valuesBefore, _currentValues);
        if (shift != null)
            text.Append(" Their leanings moved: ").Append(shift).Append('.');
        if (tech != null && !tech.earnsWord)
            text.Append(" Once they master it, they will learn the word of it that fits your sentence best; they didn't trust you enough " +
                        "to take a second (trust ").Append(Mathf.RoundToInt(_trustIndice.value)).Append("%).");
        else if (tech != null)
            text.Append(" Once they master it, they will learn the two words of it that fit your sentence best.");
        _journal.Add(kind, title, text.ToString(), tech != null ? tech.name : null);
    }

    /// <summary>
    /// When a research ends, the civilisation learns the technology's word that fits the
    /// sentence that taught it best (WordSense), among those it doesn't know, so the
    /// new category always shows in its lists; if they trusted the player enough when the research began,
    /// they learn a second one. Each is painted over this civilisation's images of the sentence that taught
    /// the technology. Returns the words learned.
    /// </summary>
    private List<string> LearnDiscoveryWords(JsonParser.Technos tech)
    {
        List<string> learned = new List<string>();
        int count = (tech.earnsWord ? 2 : 1) + data.extraWords;
        tech.earnsWord = false;
        data.extraWords = 0;
        List<JsonParser.Word> words = tech.words.subjects.Count > 0 ? tech.words.subjects
            : tech.words.verbs.Count > 0 ? tech.words.verbs : tech.words.objects;
        List<string> sentence = string.IsNullOrEmpty(tech.imagePhrase)
            ? new List<string>()
            : new List<string>(tech.imagePhrase.Split(' '));
        foreach (JsonParser.Word next in WordSense.Closest(words, sentence, tech, data.TechnologyTree, Knowledge))
        {
            if (learned.Count >= count)
                break;
            next.useable = true;
            learned.Add(next.name);
        }
        if (learned.Count > 0)
            ChangeStyle(sentence);
        // Only this civilisation knows the new words: it paints them over its own images of this sentence.
        foreach (string word in learned)
            PaintLearnedWord(word, tech.name, sentence);
        return learned;
    }

    private string WhyTheyLeft(string reason)
    {
        if (reason == "conquered")
            return "Their last city fell to the " + PeopleName(data.conqueredBy) + " people, and they are no more.";
        if (reason == "epidemic")
            return "An epidemic took about " + CountPeople(data.epidemicDead) + " people, down to the last. They had no graveyard, and nobody was left to dig one.";
        if (reason == "trust")
            return "They no longer trusted your words: their leanings had grown too far apart.";
        Slider value = reason == "religion" ? _religion : reason == "social" ? _social
            : reason == "science" ? _science : reason == "conquest" ? _conquest : null;
        string name = reason == "social" ? "social life" : reason;
        if (value == null)
            return "They stopped listening to you.";
        return value.value >= 100f
            ? "Their " + name + " grew all-consuming, and they stopped listening to you."
            : "Their " + name + " withered away, and they stopped listening to you.";
    }

    void CloseCiv(string reason)
    {
        bool conquered = reason == "conquered", epidemic = reason == "epidemic";
        if (!done && _journal != null)
            _journal.Add("end", conquered ? "Conquered" : epidemic ? "Nobody left" : "Turned away from you", WhyTheyLeft(reason));
        done = true;
        data.fallenYear = Mathf.Max(1, Player.Instance.turn);
        if (epidemic)
        {
            Notifications.Instance.AddText("The " + DisplayName + " are no more. " + WhyTheyLeft(reason));
            Sfx.Play(Sfx.Kind.Rumble);
        }
        else if (!conquered)
        {
            Notifications.Instance.AddText(DisplayName + " turns away from you. " + WhyTheyLeft(reason));
            Achievements.Add(Achievements.Mourner);
        }
        MarkRuins();
        // Only its own window closes: a disaster can end it while another civilisation's window is open.
        bool wasOpen = _open.activeSelf;
        Player.Instance.Done(reason);
        if (wasOpen)
            Player.Instance.Close();
        _open.SetActive(false);
        OpenButton.SetActive(true);
    }

    
    
    float ComputeTurnTech(JsonParser.Technos tmpStruct)
    {
        float time = tmpStruct.time;
        time *= Vector4.Distance(tmpStruct.limits,
            new Vector4(_religion.value, _social.value, _science.value, _conquest.value)) / 25f;
                    
        if (tmpStruct.type == "religion")
            time *= 1 - (_religion.value / 100f);
        else if (tmpStruct.type == "social") 
            time *= 1 - (_social.value / 100f);
        else if (tmpStruct.type == "science") 
            time *= 1 - (_science.value / 100f);
        else if (tmpStruct.type == "conquest")
            time *= 1 - (_conquest.value / 100f);
        return (time);
    }


    // Update is called once per frame
    void Update()
    {
        CheckAge();

        _words = _resultPanel.GetComponentsInChildren<Word>();
        PreviewReading();

        // RaycastHit2D hit = Physics2D.Raycast(Input.mousePosition, Vector2.zero);
        // if (hit && hit.collider.CompareTag("Civilisation") && (hit.collider.gameObject == _openButton || hit.collider.gameObject == _panelAbstract))
        // {
        //     Debug.Log(hit.collider.tag);
        //     if (!_hitting)
        //     {
        //         for (int i = 0; i < data.TechnologyTree.Count; i++)
        //         {
        //             if (data.TechnologyTree[i].useable)
        //             {
        //                 for (int j = 0; j < data.TechnologyTree[i].autoTechs.Count; j++)
        //                 {
        //                     if (data.TechnologyTree[i].autoTechs[j].useable)
        //                     {
        //                         GameObject go = Instantiate<GameObject>(_prefab, Vector3.zero, Quaternion.identity, _content.transform);
        //                         go.GetComponentInChildren<TextMeshProUGUI>().text =
        //                             data.TechnologyTree[i].autoTechs[j].name;
        //                         if (Resources.Load<Sprite>(data.TechnologyTree[i].autoTechs[j].name))
        //                             go.GetComponentInChildren<Image>().sprite =
        //                                 Resources.Load<Sprite>(data.TechnologyTree[i].autoTechs[j].name);
        //                     }
        //                     _hitting = true;
        //                     _panelAbstract.SetActive(true);
        //                 }
        //             }
        //         }
        //         
        //     }
        // }
        // else
        // {
        //     foreach (Transform child in _content.transform)
        //         Destroy(child.gameObject);
        //     _panelAbstract.SetActive(false);
        //     _hitting = false;
        // }

        if (tmpObject != Vector4.zero || tmpVerb != Vector4.zero || tmpSubject != Vector4.zero)
        {
            float tmpValue = _trustIndice.value * PreviewFreshness();
            // The gauges show what they will understand.
            Vector4 meaning = tmpObject + tmpVerb;
            if (_preview != null)
                meaning = _preview.word.value + (_preview.card.type == Word.wordType.verb ? tmpObject : tmpVerb);
            _religion.value = _currentValues.x + meaning.x * (tmpSubject.x * (tmpValue / 100f * _valueImpact));
            _social.value = _currentValues.y + meaning.y * (tmpSubject.y * (tmpValue / 100f * _valueImpact));
            _science.value = _currentValues.z + meaning.z * (tmpSubject.z * (tmpValue / 100f * _valueImpact));
            _conquest.value = _currentValues.w + meaning.w * (tmpSubject.w * (tmpValue / 100f * _valueImpact));
            float tmpIndice = ComputeNextTrustIndice();
            if (tmpIndice > _trustIndice.value)
                _trustIndice.colors = _aboveColors;
            else if (tmpIndice < _trustIndice.value)
                _trustIndice.colors = _beneathColors;
            if (_religion.value > _currentValues.x)
                _religion.colors = _aboveColors;
            if (_religion.value < _currentValues.x)
                _religion.colors = _beneathColors;
            if (_social.value > _currentValues.y)
                _social.colors = _aboveColors;
            if (_social.value < _currentValues.y)
                _social.colors = _beneathColors;
            if (_science.value > _currentValues.z)
                _science.colors = _aboveColors;
            if (_science.value < _currentValues.z)
                _science.colors = _beneathColors;
            if (_conquest.value > _currentValues.w)
                _conquest.colors = _aboveColors;
            if (_conquest.value < _currentValues.w)
                _conquest.colors = _beneathColors;
        }
        else if (_swayed)
        {
            GlideSliders();
        }
        else
        {
            _religion.value = _currentValues.x;
            _social.value = _currentValues.y;
            _science.value = _currentValues.z;
            _conquest.value = _currentValues.w;
            _religion.colors = _normalColors;
            _social.colors = _normalColors;
            _science.colors = _normalColors;
            _conquest.colors = _normalColors;
            _trustIndice.colors = _normalColors;
        }
        UpdateReply();
        if (_words.Length != 3)
        {
            _autoTechText.text = "";
            return;
        }

        int techIndex = FindNewTech(UnderstoodTechs(), out _);
        if (techIndex >= 0)
        {
            int turns = Mathf.FloorToInt(ComputeTurnTech(data.TechnologyTree[techIndex]));
            // With what they will understand under it, both stand on one line.
            _autoTechText.text = "New Tech : " + data.TechnologyTree[techIndex].name +
                                 (_preview != null ? ", " + turns + (turns == 1 ? " year" : " years")
                                     : Environment.NewLine + "Years : " + turns);
        }
        else
        {
            _autoTechText.text = "No new technology.";
        }
        if (_preview != null)
            _autoTechText.text += Environment.NewLine + "<size=62%><i>" + DescribeReading(_preview) + "</i></size>";
    }
}
