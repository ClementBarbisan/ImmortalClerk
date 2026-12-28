using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A guided first game: a small card tells one thing at a time, a gold outline shows where, and it goes on when the
/// player has done it. The years wait until the end. Then three tips come when they are first needed: a discovery, a
/// wish and a word keeper. It runs in the very first game, or from the start menu; the game isn't saved before it ends,
/// so a game in progress stays safe until the player chooses to play on.
/// </summary>
public class Tutorial : MonoBehaviour
{
    private const string FileName = "tutorial.json";

    /// <summary>The game about to start is a guided one.</summary>
    public static bool Wanted;

    private static Tutorial _running;

    /// <summary>True while it guides the player: the years wait, and nothing is saved.</summary>
    public static bool Guiding => _running != null && _running._step < Step.Tips;

    /// <summary>True once it was finished or skipped on this computer.</summary>
    public static bool Seen => !string.IsNullOrEmpty(SaveFile.Read(FileName));

    public static void Delete() => SaveFile.Delete(FileName);

    private enum Step { Turn, Visit, Sentence, Gauges, Submit, Answer, Journal, Leave, Years, End, Tips }

    /// <summary>Room between the outline and what it shows.</summary>
    private const float Around = 6f;
    private const float Thickness = 4f;

    private Step _step;
    private Civilisation _civ;
    private int _told;
    private RectTransform _canvas, _card, _outline;
    private TextMeshProUGUI _title, _text;
    private Button _next, _other;
    private TextMeshProUGUI _nextLabel, _otherLabel;
    private readonly Image[] _sides = new Image[4];
    /// <summary>What is outlined; with a second one, everything from the first to it.</summary>
    private RectTransform _target, _upTo;
    /// <summary>The game saved before this one, if there is one.</summary>
    private GameSave.State _saved;
    private bool _discoveryTold, _wishTold, _keeperTold, _tipShown;
    private GameObject _tipOn;

    public static void Begin(GameObject host)
    {
        Wanted = false;
        host.AddComponent<Tutorial>();
    }

    private void Awake() => _running = this;

    private void OnDestroy()
    {
        if (_running == this)
            _running = null;
    }

    private void Start()
    {
        _canvas = (RectTransform)UiKit.RootCanvas();
        _saved = GameSave.Read();
        MakeOutline();
        MakeCard();
    }

    // ---------------------------------------------------------------- What it says

    private void Update()
    {
        if (_card == null)
            return;
        Civilisation open = OpenOne();
        if (open != null)
            _civ = open;
        if (_step < Step.Tips)
            Guide(open);
        else
            Tips(open);
    }

    private void Guide(Civilisation open)
    {
        // These are told in a civilisation's window: without it, back to the map for a moment.
        if (_step >= Step.Sentence && _step <= Step.Journal && open == null)
        {
            Say("Come back", "Click the name of a civilisation to go on.", Facing());
            return;
        }
        switch (_step)
        {
            case Step.Turn:
                Say("Welcome, clerk", "Several civilisations share this planet. You will never rule them, but they listen to you.\n" +
                    "<b>Drag the planet</b> to turn it, or use the wheel to come closer.", null, null, "Skip");
                if (Planet.Instance == null || Planet.Instance.Moved || open != null)
                    Go(Step.Visit);
                break;
            case Step.Visit:
                Say("Visit a civilisation", "<b>Click a name</b> on the planet to go and speak to them.", Facing(), null, "Skip");
                if (open != null)
                    Go(Step.Sentence);
                break;
            case Step.Sentence:
                Sentence(open);
                break;
            case Step.Gauges:
                // They may already click Submit here.
                if (open.SentencesTold > _told)
                    Go(Step.Answer);
                else if (open.MissingWord() != null)
                    Go(Step.Sentence);
                Say("Before you speak", "The first four gauges show what your sentence will change: green rises, red falls. " +
                    "None should ever get close to empty or full.\nThe last one is their <b>trust</b> in you.",
                    open.Spot("Religion"), "Next", "Skip", open.Spot("Trust"));
                break;
            case Step.Submit:
                if (open.MissingWord() != null && open.SentencesTold == _told)
                    Go(Step.Sentence);
                Say("Speak", "The text over Submit tells the <b>discovery</b> your sentence leads to, if it leads to one: the verb and " +
                    "the object decide it.\nClick <b>Submit</b> to say it, or change a word first.", open.Spot("Sentence"));
                if (open.SentencesTold > _told)
                    Go(Step.Answer);
                break;
            case Step.Answer:
                string research = open.ResearchNow();
                Say("They heard you", (research != null
                    ? "They have begun to research <b>" + research + "</b>. When they are done, it will bring them new words, chosen by your sentence."
                    : "Your sentence changed them, but led to no discovery this time. Other words will.") +
                    "\nThe same words again and again would tire them: vary them.", open.Spot("Research"), "Next");
                break;
            case Step.Journal:
                Say("Their story", "Everything they live is written in their <b>journal</b>. <b>Relations</b> shows their friends and enemies, " +
                    "and <b>Laws</b> the words that can become a law today.", open.Spot("Journal"), "Next");
                break;
            case Step.Leave:
                if (open == null)
                {
                    Go(Step.Years);
                    break;
                }
                Say("Back to the planet", "Click the <b>X</b> to leave them. The others are waiting for you too.", open.Spot("Exit"));
                break;
            case Step.Years:
                Say("The years", "Time is waiting for you, and starts again after this. These buttons <b>stop the years</b> or hurry them.\n" +
                    "A civilisation you forget for too long stops trusting you, and turns away.", Player.Instance.SpeedSpot, "Next");
                break;
            case Step.End:
                GameSave.State saved = _saved;
                Say("The world is yours to tell", "There are many endings: peace, the stars, one great library... " +
                    "or ruins. <b>How to play</b>, in the menu, explains the rest." + (saved == null ? ""
                        : "\nYour game of year " + saved.year + " is still saved: playing on here will replace it."),
                    null, "Play on", saved == null ? null : "Menu");
                break;
        }
    }

    /// <summary>Choosing the three words, in the order the player likes.</summary>
    private void Sentence(Civilisation open)
    {
        string missing = open.MissingWord();
        if (missing == null)
        {
            _told = open.SentencesTold;
            Go(Step.Gauges);
            return;
        }
        RectTransform picker = open.Spot("Panel");
        if (picker != null)
        {
            Say("Pick a word", "Each picture is a word. Point at one to see what it will move, and <b>click it</b> to choose it.",
                picker);
            return;
        }
        if (missing == "Subjects")
            Say("Three words", "You speak in sentences of three words: who, what they do, and with what.\n" +
                "Begin with <b>who</b>: click the picture on the left.", open.Spot(missing));
        else if (missing == "Verbs")
            Say("The verb", "Now <b>what they do</b>. Each picture is a family of words: farming, writing, speaking. Click one.", open.Spot(missing));
        else
            Say("The object", "And <b>with what</b>: click the picture on the right.", open.Spot(missing));
    }

    /// <summary>Later, on the map: things explained the first time they happen.</summary>
    private void Tips(Civilisation open)
    {
        bool busy = open != null || Player.Instance.WindowOpen;
        if (_tipShown)
        {
            // What it shows may be gone, or the player is busy elsewhere.
            if (busy || (_tipOn == null && _target != null))
                CloseTip();
            return;
        }
        if (_discoveryTold && _wishTold && _keeperTold)
        {
            Finish();
            return;
        }
        Hide();
        if (busy)
            return;
        foreach (Civilisation civ in Player.Instance.Civilisations)
        {
            if (civ.done)
                continue;
            if (!_discoveryTold && civ.DiscoveryCount() > 0)
            {
                _discoveryTold = true;
                Tip("A first discovery", "<b>" + civ.DisplayName + "</b> has learned something new, with new words to go with it. " +
                    "Go and see: mixed with the old ones, they lead further. The <b>Tree</b> button in their window shows how far.", civ.OpenButton);
                return;
            }
            if (!_wishTold && civ.CurrentWish != null)
            {
                _wishTold = true;
                Tip("They ask for you", "<b>" + civ.DisplayName + "</b> wishes for something: \"" + civ.CurrentWish.plea +
                    "\"\nAnswer with " + civ.CurrentWish.hint + ", and they will trust you more.", civ.OpenButton);
                return;
            }
        }
        GameObject keeper = Player.Instance.FirstKeeper;
        if (!_keeperTold && keeper != null)
        {
            _keeperTold = true;
            Tip("A word keeper", "This traveller tells a sentence in pictures. Visit them, and click the <b>discovery</b> their sentence leads to: " +
                "if you are right, every civilisation learns a new word.", keeper);
        }
    }

    private void Tip(string title, string text, GameObject on)
    {
        _tipShown = true;
        _tipOn = on;
        Say(title, text, on != null ? (RectTransform)on.transform : null, "Got it");
    }

    private void CloseTip()
    {
        _tipShown = false;
        _tipOn = null;
        Hide();
    }

    // ---------------------------------------------------------------- Going on

    private void Go(Step step)
    {
        _step = step;
        if (step == Step.Tips)
        {
            SaveFile.Write(FileName, "{\"seen\":true}");
            Hide();
        }
    }

    private void Next()
    {
        if (_tipShown)
        {
            CloseTip();
            return;
        }
        if (_step < Step.Tips)
            Go(_step + 1);
    }

    /// <summary>The second button: Skip, or Menu on the last card.</summary>
    private void Other()
    {
        if (_step == Step.End)
        {
            SaveFile.Write(FileName, "{\"seen\":true}");
            Player.Instance.BackToMenu();
            return;
        }
        // With another game saved, the last card asks before this one takes its place.
        if (_saved != null)
        {
            Go(Step.End);
            return;
        }
        Go(Step.Tips);
        Finish();
    }

    private void Finish()
    {
        if (_card != null)
            Destroy(_card.gameObject);
        if (_outline != null)
            Destroy(_outline.gameObject);
        Destroy(this);
    }

    private static Civilisation OpenOne()
    {
        foreach (Civilisation civ in Player.Instance.Civilisations)
            if (civ != null && civ.IsOpen)
                return civ;
        return null;
    }

    /// <summary>The name of the civilisation that faces the player most: the one visited, if it is in view.</summary>
    private RectTransform Facing()
    {
        Civilisation best = null;
        float most = 0.25f;
        foreach (Civilisation civ in Player.Instance.Civilisations)
        {
            if (civ == null || civ.done || Planet.Instance == null)
                continue;
            float depth = Planet.Instance.Local(Planet.PlaceOf(civ)).z;
            if (depth > 0.25f && civ == _civ)
                depth = 2f;
            if (depth <= most)
                continue;
            most = depth;
            best = civ;
        }
        return best != null ? (RectTransform)best.OpenButton.transform : null;
    }

    // ---------------------------------------------------------------- The card and the outline

    private void MakeCard()
    {
        GameObject go = new GameObject("Art Nouveau tutorial", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        _card = (RectTransform)go.transform;
        _card.SetParent(_canvas, false);
        Image back = go.GetComponent<Image>();
        back.sprite = ArtNouveauPainter.PaperToast;
        back.type = Image.Type.Sliced;
        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 14, 14);
        layout.spacing = 6f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // Over the windows and the log, under the start menu's kind of windows.
        UiKit.OnTop(go, 75);
        _title = UiKit.Text(_card, "Title", "", 21f, TextAlignmentOptions.Center);
        _title.fontStyle = FontStyles.Bold;
        _text = UiKit.Text(_card, "Text", "", 16f);
        RectTransform row = UiKit.Row(_card, 10f);
        row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        _other = MakeButton(row, Other, out _otherLabel);
        _next = MakeButton(row, Next, out _nextLabel);
        go.SetActive(false);
    }

    private static Button MakeButton(Transform row, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI label)
    {
        Button button = UiKit.MakeButton(row, "Next", 16f, onClick);
        LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = 104f;
        size.minHeight = size.preferredHeight = 34f;
        label = button.GetComponentInChildren<TextMeshProUGUI>();
        return button;
    }

    private void MakeOutline()
    {
        GameObject go = new GameObject("Art Nouveau outline", typeof(RectTransform));
        _outline = (RectTransform)go.transform;
        _outline.SetParent(_canvas, false);
        _outline.anchorMin = _outline.anchorMax = new Vector2(0.5f, 0.5f);
        UiKit.OnTop(go, 74);
        // It only shows: the clicks go through.
        Destroy(go.GetComponent<GraphicRaycaster>());
        for (int i = 0; i < 4; i++)
        {
            GameObject side = new GameObject("Art Nouveau side", typeof(RectTransform), typeof(Image));
            side.transform.SetParent(_outline, false);
            _sides[i] = side.GetComponent<Image>();
            _sides[i].raycastTarget = false;
        }
        UiKit.Stretch(_sides[0].rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, Thickness));
        UiKit.Stretch(_sides[1].rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -Thickness), Vector2.zero);
        UiKit.Stretch(_sides[2].rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(Thickness, 0f));
        UiKit.Stretch(_sides[3].rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-Thickness, 0f), Vector2.zero);
        go.SetActive(false);
    }

    /// <summary>Shows a card, and outlines what it is about. Only what changed is written again.</summary>
    private void Say(string title, string text, RectTransform target, string next = null, string other = "Skip",
        RectTransform upTo = null)
    {
        _target = target;
        _upTo = upTo;
        if (!_card.gameObject.activeSelf)
            _card.gameObject.SetActive(true);
        if (_title.text != title)
            _title.text = title;
        if (_text.text != text)
            _text.text = text;
        // The first and the last cards may be left; a tip only has to be read.
        Label(_next, _nextLabel, next);
        Label(_other, _otherLabel, _step == Step.Tips ? null : other);
        Place();
    }

    private static void Label(Button button, TextMeshProUGUI label, string text)
    {
        if (button.gameObject.activeSelf != (text != null))
            button.gameObject.SetActive(text != null);
        if (text != null && label.text != text)
            label.text = text;
    }

    private void Hide()
    {
        _target = null;
        if (_card.gameObject.activeSelf)
            _card.gameObject.SetActive(false);
    }

    /// <summary>
    /// At the left of the planet; over a panel that isn't talked about in a civilisation's window. The later tips, in the
    /// top right corner, leave the messages in view.
    /// </summary>
    private void Place()
    {
        bool right = _step == Step.Journal && OpenOne() != null;
        bool tip = _step == Step.Tips;
        Vector2 at = tip ? Vector2.one : right ? new Vector2(1f, 0f) : Vector2.zero;
        Vector2 offset = new Vector2(tip || right ? -44f : 44f, tip ? -44f : 40f);
        Vector2 size = new Vector2(_canvas.rect.width * (tip ? 0.235f : 0.27f), _card.sizeDelta.y);
        if (_card.anchorMin == at && _card.anchoredPosition == offset && Mathf.Approximately(_card.sizeDelta.x, size.x))
            return;
        _card.anchorMin = _card.anchorMax = _card.pivot = at;
        _card.anchoredPosition = offset;
        _card.sizeDelta = size;
    }

    private static readonly Vector3[] Corners = new Vector3[4];

    // After the planet has moved the names.
    private void LateUpdate()
    {
        if (_outline == null)
            return;
        bool shown = _target != null && _target.gameObject.activeInHierarchy && _target.lossyScale.x > 0.01f * _canvas.lossyScale.x;
        if (_outline.gameObject.activeSelf != shown)
            _outline.gameObject.SetActive(shown);
        if (!shown)
            return;
        _target.GetWorldCorners(Corners);
        Vector2 low = _canvas.InverseTransformPoint(Corners[0]), high = _canvas.InverseTransformPoint(Corners[2]);
        if (_upTo != null)
        {
            _upTo.GetWorldCorners(Corners);
            low = Vector2.Min(low, _canvas.InverseTransformPoint(Corners[0]));
            high = Vector2.Max(high, _canvas.InverseTransformPoint(Corners[2]));
            // The gauges' names are under them, and wider.
            low -= new Vector2(28f, 24f);
            high += new Vector2(48f, 0f);
        }
        Vector2 middle = (low + high) * 0.5f - _canvas.rect.center;
        _outline.anchoredPosition = middle;
        _outline.sizeDelta = high - low + Vector2.one * (2f * Around);
        Color gold = ArtNouveauPainter.LightGold;
        gold.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
        foreach (Image side in _sides)
            side.color = gold;
    }
}

/// <summary>What the tutorial needs to know of a civilisation's window.</summary>
public partial class Civilisation
{
    public bool IsOpen => _open != null && _open.activeInHierarchy;

    public int SentencesTold => data.sentencesTold;

    /// <summary>The list ("Subjects", "Verbs" or "Objects") of the first word the sentence misses, or null when it is whole.</summary>
    public string MissingWord()
    {
        bool[] there = new bool[3];
        if (_resultPanel != null)
            foreach (Word word in _resultPanel.GetComponentsInChildren<Word>())
                there[(int)word.type] = true;
        return !there[(int)Word.wordType.subject] ? "Subjects" : !there[(int)Word.wordType.verb] ? "Verbs"
            : !there[2] ? "Objects" : null;
    }

    /// <summary>What they are researching, or null.</summary>
    public string ResearchNow()
    {
        JsonParser.Technos tech = data.TechnologyTree.FindLast(t => t.useable && !t.learned);
        return tech?.name;
    }

    /// <summary>A part of the window, or null when it isn't shown.</summary>
    public RectTransform Spot(string part)
    {
        Transform spot;
        switch (part)
        {
            case "Research": spot = _researchPanel; break;
            case "Sentence": spot = _resultPanel.transform; break;
            case "Religion": spot = GaugeOf(_religion); break;
            case "Trust": spot = GaugeOf(_trustIndice); break;
            case "Panel": spot = _subjects.Picker.transform; break;
            default: spot = _open.transform.Find(part); break;
        }
        return spot != null && spot.gameObject.activeInHierarchy ? (RectTransform)spot : null;
    }

    /// <summary>The gauge with the candle the theme draws around it.</summary>
    private static Transform GaugeOf(Slider slider)
    {
        Transform drawn = slider.transform.Find("Art Nouveau gauge");
        return drawn != null ? drawn : slider.transform;
    }
}
