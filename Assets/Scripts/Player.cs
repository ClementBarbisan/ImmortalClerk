using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class Player : MonoBehaviour
{
    public static Player Instance;
    [FormerlySerializedAs("Data")] public JsonParser.Data data;
    [FormerlySerializedAs("Turn")] public int turn = 0;
    private Civilisation[] _civilisations;
    private RaycastHit2D _hit;
    private float _turns = 0;
    private TextMeshProUGUI _turnText;
    [SerializeField] private GameObject _prefabWordKeeper;
    [SerializeField] private Transform _parent;
    public bool debug;
    [Tooltip("Seconds between two saves of the game (it is also saved when the game is left).")]
    [Min(1f)] public float autosaveSeconds = 10f;
    private float _nextSave;

    [Header("Word keepers (in years: see secondsPerYear)")]
    [Tooltip("Years before the first word keeper of a new game, min and max (both included).")]
    public Vector2Int firstKeeperDelay = new Vector2Int(0, 4);
    [Tooltip("Years before the first word keeper after loading a saved game, min and max (both included).")]
    public Vector2Int loadedKeeperDelay = new Vector2Int(20, 29);
    [Tooltip("Years between the end of a word keeper and the next one, min and max (both included).")]
    public Vector2Int keeperInterval = new Vector2Int(10, 19);

    private int _turnPast;
    [HideInInspector]
    public bool wordKeep = true;
    public int lastTurn;
    private List<GameObject> _wordKeepers;
    private bool _open;

    [Header("Speed")]
    [Tooltip("How long one year lasts, in seconds, at speed 1. The speeds below multiply it.")]
    [Min(0.05f)] public float secondsPerYear = 1f;
    [Tooltip("The speeds of the one, two and three arrows buttons: 2 is twice as fast.")]
    public float[] speeds = { 1f, 2f, 4f };
    /// <summary>0: paused, 1 to 3: that many arrows.</summary>
    private int _speedIndex = 1;
    private GameObject _speedBox;
    private readonly Image[] _speedIcons = new Image[4];

    /// <summary>The world's seed: the same seed makes the same map and the same peoples' names.</summary>
    public int Seed { get; private set; }

    /// <summary>The seed for this game: the one chosen in the start menu, or a new one.</summary>
    public static int ChooseSeed()
    {
        int seed = PlayerPrefs.GetInt("seed", 0);
        return seed != 0 ? seed : Random.Range(100000, 1000000);
    }

    public void AddTurn()
    {
        for (int i = 0; i < _civilisations.Length; i++)
            if (!_ended)
                _civilisations[i].AddTurn();
        CheckEndings();
        if (!_ended)
            Goals.Check(_civilisations);
        if (!_ended && !_open)
            PartPeoples();
        _turnText.text = "Year " + turn;
    }

    /// <summary>A people that has quarrelled long enough becomes two, one a year at most, and never behind a window.</summary>
    private void PartPeoples()
    {
        foreach (Civilisation civ in _civilisations)
        {
            Civilisation born = civ.ReadyToPart ? civ.Part() : null;
            if (born == null)
                continue;
            Array.Resize(ref _civilisations, _civilisations.Length + 1);
            _civilisations[_civilisations.Length - 1] = born;
            return;
        }
    }

    /// <summary>
    /// The year sits in the top-left corner, right of the civilisation window's Exit button and left of the
    /// value gauges, inside the screen frame. Long years shrink instead of overflowing.
    /// </summary>
    private static void PlaceYear(TextMeshProUGUI year)
    {
        RectTransform rect = year.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(92f, -64f);
        rect.sizeDelta = new Vector2(150f, 50f);
        year.alignment = TextAlignmentOptions.MidlineLeft;
        year.textWrappingMode = TextWrappingModes.NoWrap;
        year.enableAutoSizing = true;
        year.fontSizeMin = 12f;
        year.fontSizeMax = 36f;
    }

    private void OnDestroy()
    {
        SaveFile.CallOnLeave("", "");
        // The pictures asked for this game stop with it; the next one asks for the shared ones it misses.
        PendingPictures.Clear();
        TechImageLibrary.StartImagesRequested = false;
    }

    private void Awake()
    {
        // hit = new RaycastHit2D();
        Instance = this;
        Achievements.EarnedThisGame.Clear();
        WorldHistory.Clear();
        ClerkMirror.Clear();
        // A UI game doesn't need more; rendering uncapped heats the GPU that also generates the tech images.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;
        _wordKeepers = new List<GameObject>();
        _turnText = GameObject.FindWithTag("Turn").GetComponent<TextMeshProUGUI>();
        PlaceYear(_turnText);
        if (PlayerPrefs.HasKey("debug"))
            debug = bool.Parse(PlayerPrefs.GetString("debug"));
        if (GameSave.Loaded == null)
        {
            data = JsonParser.Instance.GetData();
            for (int i = 0; i < data.TechnologyTree.Count; i++)
            {
                if (data.TechnologyTree[i].dependances.Count == 0)
                {
                    var tmpStruct = data.TechnologyTree[i];
                    tmpStruct.useable = true;
                    tmpStruct.learned = true;
                    for (int j = 0; j < tmpStruct.words.objects.Count; j++)
                    {
                        var tmpStructDescends = tmpStruct.words.objects[j];
                        tmpStructDescends.useable = true;
                        tmpStruct.words.objects[j] = tmpStructDescends;
                    }
                    for (int j = 0; j < tmpStruct.words.subjects.Count; j++)
                    {
                        var tmpStructDescends = tmpStruct.words.subjects[j];
                        tmpStructDescends.useable = true;
                        tmpStruct.words.subjects[j] = tmpStructDescends;
                    }
                    for (int j = 0; j < tmpStruct.words.verbs.Count; j++)
                    {
                        var tmpStructDescends = tmpStruct.words.verbs[j];
                        tmpStructDescends.useable = true;
                        tmpStruct.words.verbs[j] = tmpStructDescends;
                    }
                    data.TechnologyTree[i] = tmpStruct;
                }
                // else if (debug)
                // {
                //     JsonParser.Technos tmpStruct = data.TechnologyTree[i];
                //     tmpStruct.useable = Random.Range(0, 5) < 2;
                //     tmpStruct.learned = tmpStruct.useable;
                //     data.TechnologyTree[i] = tmpStruct;
                // }
            }
            _turnPast = RandomYears(firstKeeperDelay);
        }
        else
        {
            // The year is already played: it doesn't come again.
            _turns = turn = GameSave.Loaded.year;
            _turnText.text = "Year " + turn;
            data = JsonParser.Instance.UpdateToCurrentTree(GameSave.Loaded.player);
            // lastTurn isn't saved: count the first delay from the loaded year, not from year 0.
            lastTurn = (int)_turns;
            _turnPast = RandomYears(loadedKeeperDelay);
        }
    }

    /// <summary>Writes the game in progress, to continue it later.</summary>
    private void SaveGame()
    {
        // Nothing to keep before the lands are shared out, or once the game ended. A guided game takes the place of the
        // saved one only when the player plays on.
        if (_ended || Tutorial.Guiding || _civilisations == null || Territory.Instance == null || !Territory.Instance.Ready)
            return;
        _nextSave = Time.unscaledTime + autosaveSeconds;
        GameSave.State state = new GameSave.State
        {
            year = turn,
            seed = Seed,
            aspect = BiomeMap.Instance.Aspect,
            enoughLand = BiomeMap.Instance.enoughLand,
            player = data
        };
        List<Civilisation> civs = new List<Civilisation>(_civilisations);
        civs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        foreach (Civilisation civ in civs)
            state.peoples.Add(new GameSave.People { name = civ.name, values = civ.Values, data = civ.data });
        Territory.Instance.Save(state);
        if (Diplomacy.Instance != null)
            Diplomacy.Instance.Save(state);
        GameSave.Write(state);
    }

    // A browser doesn't say when its tab closes, but the game loses the focus (or is paused) first.
    private void OnApplicationFocus(bool focus)
    {
        if (!focus)
            SaveGame();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveGame();
    }

    // Start is called before the first frame update
    void Start()
    {
        Seed = GameSave.Loaded != null ? GameSave.Loaded.seed : ChooseSeed();
        FindFirstObjectByType<CivilisationSpawner>().SpawnCivilisations(Seed);
        _civilisations = FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        // A refreshed or closed page doesn't quit the game: it is saved there and then.
        SaveFile.CallOnLeave(gameObject.name, nameof(SaveGame));
        BuildSpeedBox();
        if (Tutorial.Wanted && GameSave.Loaded == null)
            Tutorial.Begin(gameObject);
    }

    /// <summary>For the tutorial: the civilisations, the box of the speed buttons, and the button of a word keeper there is.</summary>
    public IReadOnlyList<Civilisation> Civilisations => _civilisations;
    /// <summary>True while a civilisation's or a word keeper's window is open.</summary>
    public bool WindowOpen => _open;
    public RectTransform SpeedSpot => _speedBox != null ? (RectTransform)_speedBox.transform : null;
    public GameObject FirstKeeper => _wordKeepers.Count > 0 && _wordKeepers[0] != null
        ? _wordKeepers[0].GetComponent<WordKeeper>().buttonOpen : null;

    /// <summary>
    /// In the bottom-right corner of the map: buttons to pause the years or speed them up, and the world's
    /// seed, to share. Hidden while a civilisation's window is open.
    /// </summary>
    private void BuildSpeedBox()
    {
        Transform canvas = _turnText != null ? _turnText.canvas.rootCanvas.transform : UiKit.RootCanvas();
        if (canvas == null)
            return;
        _speedBox = new GameObject("Speed", typeof(RectTransform));
        RectTransform box = (RectTransform)_speedBox.transform;
        box.SetParent(canvas, false);
        // In the bottom-right corner, where no city is placed (BiomeMap.PickSettlements).
        box.anchorMin = box.anchorMax = new Vector2(1f, 0f);
        box.pivot = new Vector2(1f, 0f);
        box.sizeDelta = new Vector2(336f, 58f);
        box.anchoredPosition = new Vector2(-44f, 30f);
        UiKit.OnTop(_speedBox, 50);
        // Pause, one, two and three arrows, from left to right.
        for (int i = 0; i < _speedIcons.Length; i++)
        {
            int index = i;
            _speedIcons[i] = UiKit.MakeIconButton(box, "Speed " + i, ArtNouveauPainter.SpeedIcon(i), () => ChooseSpeed(index));
            RectTransform buttonRect = (RectTransform)_speedIcons[i].transform.parent;
            buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(1f, 1f);
            buttonRect.sizeDelta = new Vector2(52f, 32f);
            buttonRect.anchoredPosition = new Vector2(-(3 - i) * 55f, 0f);
        }
        ShowSpeed();
        Button deeds = UiKit.MakeButton(box, "Achievements", 14f, Achievements.Open);
        RectTransform deedsRect = (RectTransform)deeds.transform;
        deedsRect.anchorMin = deedsRect.anchorMax = deedsRect.pivot = new Vector2(0f, 1f);
        deedsRect.sizeDelta = new Vector2(112f, 32f);
        Button menu = UiKit.MakeButton(box, "Menu", 13f, BackToMenu);
        RectTransform menuRect = (RectTransform)menu.transform;
        menuRect.anchorMin = menuRect.anchorMax = menuRect.pivot = Vector2.zero;
        menuRect.sizeDelta = new Vector2(54f, 24f);
        Button task = UiKit.MakeButton(box, "Task", 13f, () => Goals.Open(_civilisations));
        RectTransform taskRect = (RectTransform)task.transform;
        taskRect.anchorMin = taskRect.anchorMax = taskRect.pivot = Vector2.zero;
        taskRect.sizeDelta = new Vector2(54f, 24f);
        taskRect.anchoredPosition = new Vector2(58f, 0f);
        TextMeshProUGUI seed = UiKit.Text(box, "Seed", "World " + Seed, 12f, TextAlignmentOptions.Center);
        seed.color = Color.white;
        UiKit.Stretch(seed.rectTransform, new Vector2(0.4f, 0f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero);
        Debug.Log("[Map] World seed " + Seed + ".");
    }

    /// <summary>Saves the game and goes back to the start menu, where Continue takes it up again.</summary>
    public void BackToMenu()
    {
        if (_ended)
            return;
        SaveGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex - 1);
    }

    /// <summary>One of the speed buttons: 0 stops the years, 1 to 3 are the speeds.</summary>
    private void ChooseSpeed(int index)
    {
        _speedIndex = index;
        ShowSpeed();
    }

    /// <summary>Lights the logo of the current speed.</summary>
    private void ShowSpeed()
    {
        for (int i = 0; i < _speedIcons.Length; i++)
        {
            if (_speedIcons[i] == null)
                continue;
            Color color = i == _speedIndex ? ArtNouveauPainter.LightGold : ArtNouveauPainter.Ivory;
            color.a = i == _speedIndex ? 1f : 0.85f;
            _speedIcons[i].color = color;
        }
    }

    public float Speed
    {
        get
        {
            // The years wait for a player who is learning.
            if (_speedIndex == 0 || Tutorial.Guiding)
                return 0f;
            if (speeds == null || speeds.Length == 0)
                return _speedIndex;
            // The three arrows go twice as fast with the Immortal Clerk achievement.
            float speed = speeds[Mathf.Clamp(_speedIndex - 1, 0, speeds.Length - 1)];
            return _speedIndex == 3 && Achievements.Has(Achievements.Elder) ? speed * 2f : speed;
        }
    }

    /// <summary>True while the player stopped the years.</summary>
    public bool Paused => Speed <= 0f;

    [Header("Endings")]
    [Tooltip("Years every living people may refuse to listen (trust under 10) before the game is lost.")]
    public int unheardYears = 15;
    [Tooltip("Years all the living peoples (two at least) must stay allied with each other to win the Great Peace.")]
    public int peaceYears = 80;
    [Tooltip("Years of world war (more than half of the living peoples at war) before the game is lost in ashes. " +
             "Each other year takes back two, and a people conquered starts the count again.")]
    public int ashesYears = 100;
    [Tooltip("To win with the old ruins, one people must find them all; also dig up every artefact in them, and know " +
             "history, when these are ticked.")]
    public bool ruinsNeedArtefacts = true;
    public bool ruinsNeedHistory = true;
    [Tooltip("Technologies the Library doesn't need: the stars are an ending of their own.")]
    public string[] notInLibrary = { "aerospatial" };
    private int _inLibrary = -1;
    private int _conqueredPeoples = -1;
    private bool _ended;

    /// <summary>
    /// Called when a civilisation reaches the stars ("end", its summary already made) or falls (why): the game
    /// is lost once none is left.
    /// </summary>
    public void Done(string level)
    {
        if (level == "end")
        {
            EndGame(true);
            return;
        }
        if (!_ended && Array.TrueForAll(_civilisations, x => x.done))
        {
            GameSummary.Fail();
            EndGame(false);
        }
    }

    /// <summary>Wipes the saves and shows the Finish or the Fail scene, where GameSummary tells the ending.</summary>
    private void EndGame(bool won)
    {
        if (_ended)
            return;
        _ended = true;
        Debug.Log("[Endings] Year " + turn + ": " + GameSummary.Title + ".");
        WorldHistory.Capture(turn, Seed, _civilisations);
        ClerkMirror.Capture(turn, _civilisations);
        PlayerPrefs.DeleteAll();
        GameSave.Delete();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + (won ? 1 : 2));
    }

    /// <summary>
    /// Each year: one people conquered all the others, converted all the others, or no living people has
    /// listened for unheardYears. Peoples that fell on their own don't stand in the way, but at least one must
    /// have been conquered (or converted). Then the library, the great peace and the ashes.
    /// </summary>
    private void CheckEndings()
    {
        if (_ended || _civilisations.Length < 2)
            return;
        foreach (Civilisation civ in _civilisations)
        {
            if (civ.done)
                continue;
            int conquered = 0, converted = 0, free = 0;
            foreach (Civilisation other in _civilisations)
            {
                if (other == civ)
                    continue;
                if (other.data.conqueredBy == civ.name)
                    conquered++;
                else if (!other.done && other.FaithLeader == civ)
                    converted++;
                else if (!other.done)
                    free++;
            }
            if (free > 0 || conquered + converted == 0)
                continue;
            if (converted > 0)
                GameSummary.Faith(civ);
            else
                GameSummary.Conquest(civ);
            EndGame(true);
            return;
        }

        if (CheckLibrary() || CheckRuins() || CheckPeace() || CheckAshes())
            return;

        if (!Array.TrueForAll(_civilisations, x => x.done || x.RefusesToListen))
        {
            data.unheardSince = 0;
            return;
        }
        if (data.unheardSince <= 0)
        {
            data.unheardSince = turn;
            Notifications.Instance.AddText("No people listens to you any more. Win one back within " + unheardYears +
                                           " years, or your words will be forgotten. Speak to them!");
        }
        else if (turn - data.unheardSince >= unheardYears)
        {
            GameSummary.Unheard();
            EndGame(false);
        }
    }

    /// <summary>
    /// Won once each technology was discovered by one people or another, those that fell included. Tells how far
    /// the library is at each quarter, then for each of the last three.
    /// </summary>
    private bool CheckLibrary()
    {
        int total = 0;
        List<string> missing = new List<string>();
        foreach (JsonParser.Technos tech in _civilisations[0].data.TechnologyTree)
        {
            if (tech.dependances.Count == 0 || Array.IndexOf(notInLibrary, tech.name) >= 0)
                continue;
            total++;
            if (!Array.Exists(_civilisations, x => x.data.TechnologyTree.Exists(y => y.name == tech.name && y.learned)))
                missing.Add(tech.name);
        }
        if (total == 0)
            return false;
        int known = total - missing.Count;
        int before = _inLibrary;
        _inLibrary = known;
        if (missing.Count == 0)
        {
            // The picture of a discovery of the most learned people.
            Civilisation scholar = _civilisations[0];
            foreach (Civilisation civ in _civilisations)
                if (civ.DiscoveryCount() > scholar.DiscoveryCount())
                    scholar = civ;
            GameSummary.Library(scholar.LatestDiscoveryFile());
            EndGame(true);
            return true;
        }
        // Nothing to tell on the first check (a game just started or loaded).
        if (before >= 0 && known > before)
        {
            if (missing.Count <= 3)
                Notifications.Instance.AddText("The Library: only " + CivilisationJournal.JoinAnd(missing) + " still missing.");
            else if (known * 4 / total > before * 4 / total)
                Notifications.Instance.AddText("The Library: the peoples together know " + known + " of " + total +
                                               " technologies.");
        }
        return false;
    }

    /// <summary>Won once one people found all the old ruins (two at least), and what they hide.</summary>
    private bool CheckRuins()
    {
        if (Territory.Instance == null || !Territory.Instance.Ready)
            return false;
        // Those of peoples that fell during the game don't count.
        List<Ruins.Site> sites = Territory.Instance.Sites.FindAll(s => string.IsNullOrEmpty(s.fallen));
        if (sites.Count < 2)
            return false;
        foreach (Civilisation civ in _civilisations)
        {
            if (civ.done || (ruinsNeedHistory && !civ.Knows("history")) || !sites.TrueForAll(s => s.readings.Exists(r =>
                    r.people == civ.name && (!ruinsNeedArtefacts || r.found >= s.artefacts.Count))))
                continue;
            GameSummary.Past(civ, sites.ConvertAll(s => s.name));
            EndGame(true);
            return true;
        }
        return false;
    }

    /// <summary>Won once all the living peoples have been allied with each other for peaceYears.</summary>
    private bool CheckPeace()
    {
        Civilisation[] living = Array.FindAll(_civilisations, x => !x.done);
        bool allied = living.Length >= 2 &&
                      Array.TrueForAll(living, x => Array.TrueForAll(living, y => x == y || Diplomacy.AreAllies(x, y)));
        if (!allied)
        {
            if (data.peaceSince > 0)
                Notifications.Instance.AddText("The great peace is broken.");
            data.peaceSince = 0;
            return false;
        }
        if (data.peaceSince <= 0)
        {
            data.peaceSince = turn;
            Notifications.Instance.AddText("All the peoples are allied. If it lasts " + peaceYears +
                                           " years, it will be the Great Peace.");
        }
        int years = turn - data.peaceSince;
        // A peace nobody owes to the player isn't won.
        if (years >= peaceYears && !Array.TrueForAll(living, x => x.RefusesToListen))
        {
            GameSummary.Peace(years);
            EndGame(true);
            return true;
        }
        if (years > 0 && years == peaceYears / 2)
            Notifications.Instance.AddText("The peace has held for " + years + " years: " + (peaceYears - years) +
                                           " more for the Great Peace.");
        return false;
    }

    /// <summary>
    /// Lost after ashesYears of world war. A people conquered starts the count again, so a war that is being
    /// won can still end in One Crown.
    /// </summary>
    private bool CheckAshes()
    {
        int conquered = Array.FindAll(_civilisations, x => !string.IsNullOrEmpty(x.data.conqueredBy)).Length;
        if (_conqueredPeoples >= 0 && conquered > _conqueredPeoples)
            data.ashesYears = 0;
        _conqueredPeoples = conquered;

        Civilisation[] living = Array.FindAll(_civilisations, x => !x.done);
        int fighting = Array.FindAll(living, x => Array.Exists(living, y => Diplomacy.AtWar(x, y))).Length;
        if (fighting * 2 <= living.Length)
        {
            data.ashesYears = Mathf.Max(0, data.ashesYears - 2);
            return false;
        }
        data.ashesYears++;
        if (data.ashesYears >= ashesYears)
        {
            GameSummary.Ashes();
            EndGame(false);
            return true;
        }
        if (data.ashesYears == ashesYears / 2 || data.ashesYears == ashesYears * 4 / 5)
            Notifications.Instance.AddText("Most of the world is at war. " + (ashesYears - data.ashesYears) +
                                           " more years of it, and nothing will be left but ashes.");
        return false;
    }

    public void DeleteWordKeeper(GameObject obj)
    {
        _wordKeepers.Remove(obj);
    }

    public void Close()
    {
        _open = false;
        if (_speedBox != null)
            _speedBox.SetActive(true);
        for (int i = 0; i < _civilisations.Length; i++)
            _civilisations[i].gameObject.SetActive(true);
        for (int i = 0; i < _wordKeepers.Count; i++)
        {
            _wordKeepers[i].gameObject.SetActive(true);
        }
    }

    public void Open(GameObject obj)
    {
        _open = true;
        if (_speedBox != null)
            _speedBox.SetActive(false);
        for (int i = 0; i < _civilisations.Length; i++)
        {
            if (_civilisations[i].gameObject != obj)
                _civilisations[i].gameObject.SetActive(false);
        }
        for (int i = 0; i < _wordKeepers.Count; i++)
        {
            if (_wordKeepers[i].gameObject != obj)
                _wordKeepers[i].gameObject.SetActive(false);
        }

    }

    /// <summary>A random number of years in a min-max range, both included (in either order).</summary>
    private static int RandomYears(Vector2Int range)
    {
        int min = Mathf.Max(0, Mathf.Min(range.x, range.y));
        int max = Mathf.Max(0, Mathf.Max(range.x, range.y));
        return Random.Range(min, max + 1);
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    void Update()
    {
        _turns += Time.deltaTime * Speed / Mathf.Max(0.05f, secondsPerYear);
        if (Time.unscaledTime >= _nextSave)
            SaveGame();
        if (turn != (int)(_turns))
        {
            turn = (int)(_turns);
            Achievements.Reach(Achievements.Elder, turn);
            AddTurn();
        }

        // A word keeper needs a technology learned beyond the starting ones; until then the timer just waits,
        // so the first keeper comes as soon as one is learned instead of vanishing on the spot.
        if (wordKeep && _turnPast < turn - lastTurn &&
            data.TechnologyTree.Exists(x => x.learned && x.dependances.Count > 0))
        {
            wordKeep = false;
            // lastTurn = turn;
            GameObject go = Instantiate(_prefabWordKeeper, new Vector2(Screen.width / 2f, Screen.height / 2f), Quaternion.identity, _parent);
            go.transform.localScale = Vector3.one;
            GameObject openButton = go.GetComponent<WordKeeper>().buttonOpen;
            // On the side of the planet the player is looking at.
            KeepOnScreen.Leave(openButton);
            OnPlanet.Pin(openButton.transform, Planet.Instance.PlaceInView());
            _wordKeepers.Add(go);
            if (_open)
                go.SetActive(false);
            _turnPast = RandomYears(keeperInterval);
        }
    }
}
