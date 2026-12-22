using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// A civilisation's life between sentences: the wishes it makes, the words it tires of, the sentences that go
/// against what it is, disasters and wonders, words shared with allies or taken by conquest, and its ruins.
/// </summary>
public partial class Civilisation
{
    [Header("Wishes")]
    [Tooltip("Years between a wish being answered (or forgotten) and the next one, min and max.")]
    [SerializeField] private Vector2Int _yearsBetweenWishes = new Vector2Int(20, 40);
    [Tooltip("Years a wish waits for an answer before they give up on it, and lose some trust in you.")]
    [SerializeField] private int _wishPatience = 45;
    [Tooltip("Trust gained by answering a wish (it also earns a word at their next discovery).")]
    [SerializeField] private float _wishTrust = 8f;

    [Header("Repetition and clashes")]
    [Tooltip("How many of the latest words they remember: a word heard often among them moves them less.")]
    [SerializeField] private int _heardMemory = 15;
    [Tooltip("A leaning under this is foreign to them: a sentence raising it a lot costs trust.")]
    [SerializeField] private float _foreignBelow = 25f;
    [Tooltip("How much a sentence must raise a foreign leaning to clash, and the trust it costs.")]
    [SerializeField] private float _clashRise = 4f;
    [SerializeField] private float _clashTrust = 6f;
    [Tooltip("Years for one point of lost trust to come back.")]
    [SerializeField] private int _yearsPerClashPoint = 3;

    [Header("Neglect")]
    [Tooltip("Years without a sentence from you before their trust starts to fade (patient peoples wait longer).")]
    [SerializeField] private int _neglectAfter = 30;
    [Tooltip("Trust lost each year after that, and the most that silence can take.")]
    [SerializeField] private float _neglectPerYear = 0.5f;
    [SerializeField] private float _maxNeglect = 40f;
    [Tooltip("Part of that lost trust a sentence gives back at once; the rest returns one point a year.")]
    [SerializeField, Range(0f, 1f)] private float _neglectForgiven = 0.5f;

    [Header("Disasters")]
    [Tooltip("Years before the first disaster or wonder, and between two, min and max.")]
    [SerializeField] private Vector2Int _firstDisaster = new Vector2Int(35, 70);
    [SerializeField] private Vector2Int _yearsBetweenDisasters = new Vector2Int(45, 90);

    [Header("Words shared")]
    [Tooltip("Years between two words learned from each ally.")]
    [SerializeField] private int _yearsPerAllyWord = 25;
    [Tooltip("Chance that conquering a land takes one of its people's words.")]
    [SerializeField, Range(0f, 1f)] private float _conquestWordChance = 0.35f;

    [Header("Events move the leanings (religion, social, science, conquest)")]
    [Tooltip("These events never push a leaning under or over these: only words and disasters can go further.")]
    [SerializeField] private Vector2 _swayLimits = new Vector2(15f, 80f);
    [SerializeField] private Vector4 _warShift = new Vector4(0f, -4f, 0f, 6f);
    [SerializeField] private Vector4 _peaceShift = new Vector4(0f, 4f, 0f, -5f);
    [SerializeField] private Vector4 _allianceShift = new Vector4(0f, 5f, 2f, -3f);
    [SerializeField] private Vector4 _expeditionShift = new Vector4(0f, 1f, 3f, 0f);
    [SerializeField] private Vector4 _ruinsShift = new Vector4(3f, 0f, 3f, 0f);
    [Tooltip("For each land taken from another people, and for the people that loses it (at most every Territory turn).")]
    [SerializeField] private Vector4 _landConqueredShift = new Vector4(0f, -1f, 0f, 1f);
    [SerializeField] private Vector4 _landConqueredLossShift = new Vector4(1f, 0f, 0f, 1f);
    [SerializeField] private Vector4 _landConvertedShift = new Vector4(1f, 0f, 0f, 0f);
    [SerializeField] private Vector4 _landConvertedLossShift = new Vector4(-1f, 1f, 0f, 0f);
    [Tooltip("What Dogma, the Age of Reason... take from the leaning they silence (given back when they end).")]
    [SerializeField] private float _eventShift = 5f;
    [Tooltip("How fast the sliders glide to their new place after an event, in points per second.")]
    [SerializeField] private float _glideSpeed = 5f;

    private bool _swayed;
    private float _clashYears;

    public enum Encounter { War, Peace, Alliance, Expedition, Ruins }

    /// <summary>An event of Diplomacy moves the leanings. Returns how, for the journal (null if nothing moved).</summary>
    public string Sway(Encounter encounter)
    {
        return Sway(encounter == Encounter.War ? _warShift
            : encounter == Encounter.Peace ? _peaceShift
            : encounter == Encounter.Alliance ? _allianceShift
            : encounter == Encounter.Ruins ? _ruinsShift : _expeditionShift);
    }

    private string Sway(Vector4 shift)
    {
        if (done)
            return null;
        Vector4 before = _currentValues;
        for (int i = 0; i < 4; i++)
        {
            // Towards the limit at most; a leaning already past it stays where it is.
            if (shift[i] > 0f)
                _currentValues[i] = Mathf.Max(before[i], Mathf.Min(before[i] + shift[i], _swayLimits.y));
            else if (shift[i] < 0f)
                _currentValues[i] = Mathf.Min(before[i], Mathf.Max(before[i] + shift[i], _swayLimits.x));
        }
        _swayed = true;
        _trustIndice.value = ComputeNextTrustIndice();
        return CivilisationJournal.DescribeShift(before, _currentValues);
    }

    /// <summary>What the ideas they discovered (greed, altruism...) do to their decisions.</summary>
    public Concepts.Nature Nature => Concepts.Sum(Concepts.Of(data));

    /// <summary>Their conquest and their social life as they weigh on a decision, their ideas included.</summary>
    public float Warlike => _currentValues.w + Nature.war;
    public float Friendly => _currentValues.y + Nature.friendship;

    /// <summary>A concept was just discovered: it moves their leanings, and they are told apart by it.</summary>
    private void TakeConcept(string tech)
    {
        Concepts.Concept concept = Concepts.Find(tech);
        if (concept == null)
            return;
        string moved = Sway(concept.lean);
        Notify(DisplayName + " : " + concept.id + " takes hold. They " + concept.text + "." + Moved(moved));
        _journal?.Add("event", "The age of " + concept.id, concept.origin + " From now on they " + concept.text + "." +
                                                           MovedSentence(moved));
        Debug.Log("[Concepts] " + DisplayName + ": " + concept.id + Moved(moved) + ".");
    }

    /// <summary>Each year the concepts pull the leanings a little further their way, within Concepts.PullLimits.</summary>
    private void ConceptsPull(List<Concepts.Concept> concepts)
    {
        if (concepts.Count == 0)
            return;
        Vector4 pull = Vector4.zero;
        foreach (Concepts.Concept c in concepts)
            pull += c.lean * (Concepts.PullPerCentury / 100f);
        for (int i = 0; i < 4; i++)
        {
            float value = _currentValues[i];
            if (pull[i] > 0f)
                _currentValues[i] = Mathf.Max(value, Mathf.Min(value + pull[i], Concepts.PullLimits.y));
            else if (pull[i] < 0f)
                _currentValues[i] = Mathf.Min(value, Mathf.Max(value + pull[i], Concepts.PullLimits.x));
        }
        _trustIndice.value = ComputeNextTrustIndice();
    }

    private static Vector4 GaugeShift(int gauge, float amount)
    {
        Vector4 shift = Vector4.zero;
        if (gauge >= 0)
            shift[gauge] = amount;
        return shift;
    }

    /// <summary>How the leanings moved, after a notification.</summary>
    public static string Moved(string shift)
    {
        return string.IsNullOrEmpty(shift) ? "" : " (" + shift + ")";
    }

    /// <summary>How the leanings moved, after a journal entry.</summary>
    public static string MovedSentence(string shift)
    {
        return string.IsNullOrEmpty(shift) ? "" : " Their leanings moved: " + shift + ".";
    }

    /// <summary>After an event the sliders glide to their new place, green when they rise and red when they fall.</summary>
    private void GlideSliders()
    {
        UnityEngine.UI.Slider[] sliders = { _religion, _social, _science, _conquest };
        bool arrived = true;
        for (int i = 0; i < 4; i++)
        {
            float target = Mathf.Clamp(_currentValues[i], sliders[i].minValue, sliders[i].maxValue);
            float gap = target - sliders[i].value;
            sliders[i].colors = Mathf.Abs(gap) < 0.05f ? _normalColors : gap > 0f ? _aboveColors : _beneathColors;
            sliders[i].value = Mathf.MoveTowards(sliders[i].value, target, _glideSpeed * Time.deltaTime);
            if (Mathf.Abs(target - sliders[i].value) >= 0.05f)
                arrived = false;
        }
        if (arrived)
            _swayed = false;
    }

    // ---------------------------------------------------------------- Every year

    /// <summary>Called each year, before the research: wishes, disasters, words from allies, trust coming back.</summary>
    private void LifeTurn()
    {
        if (done || Player.Instance == null)
            return;
        int year = Player.Instance.turn;
        ConceptsPull(Concepts.Of(data));
        // Wars, alliances and lands may have pushed a leaning past a level since last year.
        UpdateValueEvents();
        UpdateNeglect(year);
        UpdateWish(year);
        UpdateDisasters(year);
        // Twice as often with the Peacemaker achievement.
        int allyYears = Achievements.Has(Achievements.Friends) ? Mathf.Max(1, _yearsPerAllyWord / 2) : _yearsPerAllyWord;
        if (year > 0 && allyYears > 0 && year % allyYears == 0 && data.allies != null)
        {
            foreach (Civilisation ally in AllCivilisations())
                if (ally != this && !ally.done && Diplomacy.AreAllies(this, ally))
                    BorrowWord(ally, "Their allies the " + ally.DisplayName + " taught it to them.");
        }
        if (data.clash > 0f && ++_clashYears >= Mathf.Max(1, _yearsPerClashPoint))
        {
            _clashYears = 0f;
            data.clash = Mathf.Max(0f, data.clash - 1f);
            _trustIndice.value = ComputeNextTrustIndice();
        }
    }

    // ---------------------------------------------------------------- Neglect

    /// <summary>Silence never takes trust under this: they must still open their door (see RefusesUnder).</summary>
    private const float NeglectFloor = 15f;

    /// <summary>The trust left once the player's silence is counted.</summary>
    private float AfterNeglect(float trust)
    {
        return trust <= NeglectFloor ? trust : Mathf.Max(NeglectFloor, trust - data.neglect);
    }

    /// <summary>A people the player leaves alone too long trusts them less each year, until they speak again.</summary>
    private void UpdateNeglect(int year)
    {
        float before = data.neglect;
        if (year - data.lastSpokenYear > Mathf.Max(1, _neglectAfter + Nature.patience))
            data.neglect = Mathf.Min(_maxNeglect, data.neglect + _neglectPerYear);
        else
            data.neglect = Mathf.Max(0f, data.neglect - 1f);
        if (Mathf.Approximately(before, data.neglect))
            return;
        _trustIndice.value = ComputeNextTrustIndice();
        // Told once for each silence: when it starts to cost trust.
        if (before <= 0f && data.neglect > 0f)
        {
            Notify(DisplayName + " : they haven't heard from you for " + (year - data.lastSpokenYear) +
                   " years - their trust is fading.");
            _journal?.Add("wish", "A long silence",
                "You had not spoken to them for " + (year - data.lastSpokenYear) + " years. " +
                "Their trust in you fades a little each year, until you speak to them again.");
        }
    }

    /// <summary>The player told them a sentence: the silence is over and partly forgiven.</summary>
    private void EndSilence()
    {
        data.lastSpokenYear = Player.Instance.turn;
        data.neglect *= 1f - _neglectForgiven;
    }

    private static Civilisation[] AllCivilisations()
    {
        return FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    // ---------------------------------------------------------------- Wishes

    /// <summary>The wish they are making now, or null.</summary>
    public Wishes.Wish CurrentWish => Wishes.Find(data.wish);

    private void UpdateWish(int year)
    {
        if (data.nextWishYear == 0)
            data.nextWishYear = year + RandomRange(_yearsBetweenWishes) / 2;
        Wishes.Wish wish = CurrentWish;
        if (wish != null)
        {
            if (year - data.wishYear < _wishPatience + Nature.patience +
                (Achievements.Has(Achievements.Listener) ? 20 : 0))
                return;
            // Unanswered: they stop asking, a little disappointed.
            data.wish = "";
            data.clash += _clashTrust / 2f;
            _trustIndice.value = ComputeNextTrustIndice();
            data.nextWishYear = year + RandomRange(_yearsBetweenWishes);
            Notify(DisplayName + " : no one answered them (\"" + wish.plea + "\").");
            _journal?.Add("wish", "A plea unanswered",
                "They had said \"" + wish.plea + "\", and no answer came. They trust you a little less.");
            return;
        }
        if (year < data.nextWishYear)
            return;
        // A wish for their weakest leaning, or for a need, by chance.
        List<Wishes.Wish> pool = new List<Wishes.Wish>();
        int weakest = 0;
        for (int i = 1; i < 4; i++)
            if (_currentValues[i] < _currentValues[weakest])
                weakest = i;
        // Only wishes they have words to answer with.
        foreach (Wishes.Wish w in Wishes.All)
            if ((w.gauge < 0 || w.gauge == weakest) && Wishes.CanAnswer(w, data))
                pool.Add(w);
        MakeWish(pool[Random.Range(0, pool.Count)], year);
    }

    private void MakeWish(Wishes.Wish wish, int year)
    {
        if (wish == null)
            return;
        data.wish = wish.id;
        data.wishYear = year;
        Notify(DisplayName + " : \"" + wish.plea + "\" (answer with " + wish.hint + ")");
        _journal?.Add("wish", "\"" + wish.plea + "\"",
            "They asked you for " + wish.hint + ". A sentence that answers them will earn their trust, " +
            "and their next discovery will teach them one more word.");
        Sfx.Play(Sfx.Kind.Wish);
    }

    /// <summary>After a sentence: was it the answer to their wish?</summary>
    private void CheckWish(List<string> sentenceTechs, Vector4 before)
    {
        Wishes.Wish wish = CurrentWish;
        if (wish == null || !Wishes.Answers(wish, sentenceTechs, before, _currentValues))
            return;
        data.wish = "";
        Achievements.Add(Achievements.Listener);
        data.extraWords++;
        data.nextWishYear = Player.Instance.turn + RandomRange(_yearsBetweenWishes);
        data.clash = Mathf.Max(0f, data.clash - _wishTrust);
        AddTrustBonus(_wishTrust, 40f);
        Notify(DisplayName + " : you answered them - trust grows, and they will learn one more word.");
        _journal?.Add("wish", "A plea answered",
            "They had said \"" + wish.plea + "\", and your words answered them. Their trust in you grew, " +
            "and their next discovery will teach them one more word.");
        Sfx.Play(Sfx.Kind.Chime);
    }

    // ---------------------------------------------------------------- Words heard too often

    /// <summary>How fresh a word is to them: 1 for a new word, less the more often they heard it lately.</summary>
    public float Freshness(string word)
    {
        if (data.heardWords == null)
            return 1f;
        int count = 0;
        foreach (string heard in data.heardWords)
            if (heard == word)
                count++;
        // Heard once more before they tire of it, with the Orator achievement.
        if (Achievements.Has(Achievements.Orator))
            count--;
        return count <= 1 ? 1f : count == 2 ? 0.6f : 0.35f;
    }

    /// <summary>How much a sentence moves them, from its words' freshness.</summary>
    private float SentenceFreshness(List<string> sentence)
    {
        if (sentence.Count == 0)
            return 1f;
        float total = 0f;
        foreach (string word in sentence)
            total += Freshness(word);
        return total / sentence.Count;
    }

    /// <summary>The freshness of the sentence being built, for the gauges' preview.</summary>
    private float PreviewFreshness()
    {
        List<string> words = new List<string>();
        foreach (Word word in _resultPanel.GetComponentsInChildren<Word>())
            if (word.word != null)
                words.Add(word.word.name);
        return SentenceFreshness(words);
    }

    private void RememberHeard(List<string> sentence)
    {
        List<string> stale = new List<string>();
        foreach (string word in sentence)
            if (Freshness(word) < 1f)
                stale.Add(word);
        if (data.heardWords == null)
            data.heardWords = new List<string>();
        data.heardWords.AddRange(sentence);
        int keep = Mathf.Max(3, _heardMemory);
        if (data.heardWords.Count > keep)
            data.heardWords.RemoveRange(0, data.heardWords.Count - keep);
        if (stale.Count > 0)
            Notify(DisplayName + " : they have heard \"" + string.Join("\", \"", stale) +
                   "\" too often - it moves them less.");
    }

    // ---------------------------------------------------------------- Clashes

    /// <summary>A sentence that raised a leaning foreign to them a lot goes against what they are: trust is lost.</summary>
    private void CheckClash(Vector4 before)
    {
        string[] names = { "religion", "social life", "science", "conquest" };
        for (int i = 0; i < 4; i++)
        {
            if (before[i] >= _foreignBelow || _currentValues[i] - before[i] < _clashRise)
                continue;
            data.clash += _clashTrust;
            _trustIndice.value = ComputeNextTrustIndice();
            Notify(DisplayName + " : " + names[i] + " is foreign to them - your words troubled them.");
            _journal?.Add("clash", "Troubling words",
                "Your words pushed them towards " + names[i] + ", which is foreign to who they are. " +
                "They trust you a little less, for a while.");
            return;
        }
    }

    // ---------------------------------------------------------------- Disasters

    private void UpdateDisasters(int year)
    {
        if (data.nextDisasterYear == 0)
        {
            data.nextDisasterYear = year + RandomRange(_firstDisaster);
            return;
        }
        if (year < data.nextDisasterYear)
        {
            if (string.IsNullOrEmpty(data.omen) && data.nextDisasterYear - year <= OmenYears &&
                Achievements.Has(Achievements.Shield))
                ShowOmen(year);
            return;
        }
        data.nextDisasterYear = year + RandomRange(_yearsBetweenDisasters);
        Disasters.Disaster disaster = Disasters.All.Find(d => d.id == data.omen) ??
                                      Disasters.All[Random.Range(0, Disasters.All.Count)];
        data.omen = "";
        Strike(disaster, year);
    }

    private const int OmenYears = 20;

    /// <summary>Chooses what will strike next and announces it (the Forewarned achievement).</summary>
    private void ShowOmen(int year)
    {
        Disasters.Disaster next = Disasters.All[Random.Range(0, Disasters.All.Count)];
        data.omen = next.id;
        string protector = Disasters.Protector(next, data);
        string help = protector != null
            ? "Their " + protector + " will serve them well."
            : (next.wonder ? "They would make the most of it with " : "They would be protected by ") +
              string.Join(" or ", next.protectors) + ".";
        int years = data.nextDisasterYear - year;
        Notify(DisplayName + " : omens of " + next.title + " in " + years + " years. " + help);
        _journal?.Add("omen", "Omens of " + next.title,
            "The signs announce it in about " + years + " years. " + help);
    }

    private void Strike(Disasters.Disaster disaster, int year)
    {
        data.lastDisasterYear = year;
        string protector = Disasters.Protector(disaster, data);
        bool spared = protector != null;
        if (spared)
            Achievements.Add(Achievements.Shield);
        string text = spared ? string.Format(disaster.spared, protector) : disaster.struck;
        Vector4 before = _currentValues;
        _currentValues += spared ? disaster.sparedShift : disaster.struckShift;
        _currentValues = Vector4.Max(Vector4.zero, Vector4.Min(_currentValues, Vector4.one * 100f));
        _swayed = true;
        string moved = CivilisationJournal.DescribeShift(before, _currentValues);
        if (!spared && !disaster.wonder)
        {
            if (disaster.losesLand && Territory.Instance != null && Territory.Instance.LoseLand(this))
                text += " (a land lost)";
            if (disaster.delayYears > 0)
            {
                bool slowed = false;
                foreach (JsonParser.Technos tech in data.TechnologyTree)
                {
                    if (!tech.useable || tech.learned)
                        continue;
                    tech.time += disaster.delayYears;
                    slowed = true;
                }
                if (slowed)
                    text += " Their research was set back " + disaster.delayYears + " years.";
            }
        }
        _trustIndice.value = ComputeNextTrustIndice();
        if (data.recentDisasters == null)
            data.recentDisasters = new List<string>();
        data.recentDisasters.Add(disaster.title + (spared ? " (weathered thanks to " + protector + ")" : ""));

        Notify(DisplayName + " : " + disaster.title + (spared ? " - " + protector + " saved them." : "!") + Moved(moved));
        _journal?.Add(disaster.wonder ? "wonder" : "disaster", disaster.title, text + MovedSentence(moved),
            spared ? protector : null);
        Sfx.Play(disaster.wonder || spared ? Sfx.Kind.Chime : Sfx.Kind.Rumble);
        Debug.Log("[Disasters] " + DisplayName + ", year " + year + ": " + disaster.title +
                  (spared ? " (spared by " + protector + ")" : ""));
        UpdateResearchPanel();
        UpdateValueEvents();
        CheckCollapse();
        // Struck, they turn to the player for help.
        if (!spared && !done && CurrentWish == null)
        {
            Wishes.Wish plea = Wishes.Find(disaster.wish);
            // A need they have no words for yet becomes a plea for their weakest leaning.
            if (!Wishes.CanAnswer(plea, data))
            {
                int weakest = 0;
                for (int i = 1; i < 4; i++)
                    if (_currentValues[i] < _currentValues[weakest])
                        weakest = i;
                plea = Wishes.All.Find(w => w.gauge == weakest);
            }
            MakeWish(plea, year);
        }
    }

    // ---------------------------------------------------------------- Words from others

    /// <summary>
    /// Learns one word another civilisation knows and this one doesn't, from a category this one has
    /// discovered (so it shows in its lists). Returns the word, or null if there was none to learn.
    /// </summary>
    public string BorrowWord(Civilisation from, string how)
    {
        if (from == null || from == this)
            return null;
        HashSet<string> theirs = from.UsableWords();
        List<KeyValuePair<JsonParser.Technos, JsonParser.Word>> candidates =
            new List<KeyValuePair<JsonParser.Technos, JsonParser.Word>>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            foreach (List<JsonParser.Word> words in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in words)
                    if (!word.useable && theirs.Contains(word.name))
                        candidates.Add(new KeyValuePair<JsonParser.Technos, JsonParser.Word>(tech, word));
        }
        if (candidates.Count == 0)
            return null;
        KeyValuePair<JsonParser.Technos, JsonParser.Word> pick = candidates[Random.Range(0, candidates.Count)];
        pick.Value.useable = true;
        RefreshWordLists();
        PaintLearnedWord(pick.Value.name, pick.Key.name, new List<string>());
        Notify(DisplayName + " : new word " + pick.Value.name + " (from " + from.DisplayName + ")");
        _journal?.Add("word", "Learned the word \"" + pick.Value.name + "\"",
            how + " It belongs to " + pick.Key.name + ".", null, pick.Value.name);
        return pick.Value.name;
    }

    /// <summary>An expedition reached the ruins of a fallen civilisation: it may find one of its words.</summary>
    public void ExploreRuins(Civilisation ruins)
    {
        string word = BorrowWord(ruins, "Their explorers found it carved in the ruins of the " +
                                        ruins.DisplayName + " people.");
        if (word == null)
            Chronicle("expedition", "The ruins of " + ruins.DisplayName,
                "Their explorers walked the ruins of the " + ruins.DisplayName + " people, but found nothing they " +
                "could read.");
    }

    // ---------------------------------------------------------------- Ruins

    /// <summary>A civilisation that turned away stays on the map as ruins.</summary>
    private void MarkRuins()
    {
        if (OpenButton == null)
            return;
        TMP_Text label = OpenButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = "Ruins of " + DisplayName;
        CanvasGroup group = OpenButton.GetComponent<CanvasGroup>();
        if (group == null)
            group = OpenButton.AddComponent<CanvasGroup>();
        group.alpha = 0.55f;
    }

    /// <summary>Ends the civilisation if trust or a leaning went too far.</summary>
    private void CheckCollapse()
    {
        if (done || Forgiven())
            return;
        if (_trustIndice.value < 2f)
            CloseCiv("trust");
        else if (_currentValues.x >= 100f || _currentValues.x <= 2f)
            CloseCiv("religion");
        else if (_currentValues.y >= 100f || _currentValues.y <= 2f)
            CloseCiv("social");
        else if (_currentValues.z >= 100f || _currentValues.z <= 2f)
            CloseCiv("science");
        else if (_currentValues.w >= 100f || _currentValues.w <= 2f)
            CloseCiv("conquest");
    }

    private bool AboutToLeave()
    {
        if (_trustIndice.value < 2f)
            return true;
        for (int i = 0; i < 4; i++)
            if (_currentValues[i] >= 100f || _currentValues[i] <= 2f)
                return true;
        return false;
    }

    /// <summary>
    /// The second chance (What Silence Teaches achievement): once a game, a people about to turn away stays,
    /// its extreme leanings eased and its grudges forgotten.
    /// </summary>
    private bool Forgiven()
    {
        if (!Achievements.Has(Achievements.Mourner) || !AboutToLeave())
            return false;
        foreach (Civilisation civ in AllCivilisations())
            if (civ.data.secondChance)
                return false;
        data.secondChance = true;
        data.clash = 0f;
        data.neglect = 0f;
        for (int i = 0; i < 4; i++)
            _currentValues[i] = Mathf.Clamp(_currentValues[i], 20f, 80f);
        _religion.value = _currentValues.x;
        _social.value = _currentValues.y;
        _science.value = _currentValues.z;
        _conquest.value = _currentValues.w;
        _trustIndice.value = ComputeNextTrustIndice();
        Notify(DisplayName + " : they were about to turn away, but give you a second chance.");
        _journal?.Add("wish", "A second chance",
            "They were about to turn away from you. Instead they forgave, and their leanings eased. " +
            "It won't happen again.");
        Sfx.Play(Sfx.Kind.Chime);
        return true;
    }

    // ---------------------------------------------------------------- Conquered or converted

    /// <summary>Under this trust a people refuses to be spoken to.</summary>
    public const float RefusesUnder = 10f;

    /// <summary>True when they still live but no longer let the player speak to them.</summary>
    public bool RefusesToListen => !done && _trustIndice.value < RefusesUnder;

    /// <summary>The living people whose faith this one follows, or null when it follows its own.</summary>
    public Civilisation FaithLeader
    {
        get
        {
            if (string.IsNullOrEmpty(data.faith))
                return null;
            foreach (Civilisation civ in AllCivilisations())
                if (civ.name == data.faith)
                    return civ.done ? null : civ;
            return null;
        }
    }

    private static string PeopleName(string objectName)
    {
        foreach (Civilisation civ in AllCivilisations())
            if (civ.name == objectName)
                return civ.DisplayName;
        return "enemy";
    }

    /// <summary>Their last city was taken: this civilisation is no more.</summary>
    public void FallTo(Civilisation conqueror)
    {
        if (done)
            return;
        data.conqueredBy = conqueror.name;
        Notify(conqueror.DisplayName + " takes the last city of " + DisplayName + ": they are no more.");
        conqueror.Chronicle("conquest", "The fall of " + DisplayName,
            "They took the last city of the " + DisplayName + " people, who are no more.");
        Debug.Log("[Lands] " + conqueror.DisplayName + " takes the last city of " + DisplayName + ".");
        Sfx.Play(Sfx.Kind.War);
        CloseCiv("conquered");
    }

    /// <summary>They take another people's faith. They live on, but no longer spread a faith of their own.</summary>
    public void ConvertTo(Civilisation leader)
    {
        if (done || FaithLeader == leader)
            return;
        data.faith = leader.name;
        string moved = Sway(new Vector4(5f, 0f, 0f, 0f));
        // Those who followed them follow the new faith too.
        foreach (Civilisation civ in AllCivilisations())
            if (civ != leader && civ != this && !civ.done && civ.data.faith == name)
                civ.data.faith = leader.name;
        Notify(DisplayName + " takes the faith of " + leader.DisplayName + "." + Moved(moved));
        _journal?.Add("conversion", "The faith of " + leader.DisplayName,
            "They gave up their old beliefs and took the faith of the " + leader.DisplayName + " people." +
            MovedSentence(moved));
        leader.Chronicle("conversion", "The conversion of " + DisplayName,
            "The " + DisplayName + " people took their faith.");
        Debug.Log("[Lands] " + DisplayName + " takes the faith of " + leader.DisplayName + ".");
        Sfx.Play(Sfx.Kind.Chime);
    }

    // ---------------------------------------------------------------- Scores and summaries

    /// <summary>How many technologies they discovered beyond the starting ones.</summary>
    public int DiscoveryCount()
    {
        return data.TechnologyTree.FindAll(x => x.learned && x.dependances.Count > 0).Count;
    }

    public int Lands => LandCount();

    /// <summary>Their strongest leaning: 0 religion, 1 social, 2 science, 3 conquest.</summary>
    public int DominantValue()
    {
        int best = 0;
        for (int i = 1; i < 4; i++)
            if (_currentValues[i] > _currentValues[best])
                best = i;
        return best;
    }

    /// <summary>The title of their latest age, or null.</summary>
    public string LatestAge()
    {
        if (data.journal == null)
            return null;
        for (int i = data.journal.Count - 1; i >= 0; i--)
            if (data.journal[i].kind == "era")
                return data.journal[i].title;
        return null;
    }

    /// <summary>The file of the picture of their latest discovery, or null.</summary>
    public string LatestDiscoveryFile()
    {
        if (data.journal != null)
            for (int i = data.journal.Count - 1; i >= 0; i--)
                if (data.journal[i].kind == "discovery" && !string.IsNullOrEmpty(data.journal[i].tech))
                    return TechImageFile(data.journal[i].tech);
        return null;
    }

    /// <summary>What became of them, for the score screen: conquered, converted, or null.</summary>
    public string Fate()
    {
        if (!string.IsNullOrEmpty(data.conqueredBy))
            return "conquered by " + PeopleName(data.conqueredBy) + " in year " + data.fallenYear;
        if (done)
            return "fell in year " + data.fallenYear;
        Civilisation leader = FaithLeader;
        return leader != null ? "follows the faith of " + leader.DisplayName : null;
    }

    /// <summary>The picture of their latest discovery (for an age's chapter card), or null.</summary>
    private Sprite LatestDiscoverySprite()
    {
        if (data.journal == null)
            return null;
        for (int i = data.journal.Count - 1; i >= 0; i--)
            if (data.journal[i].kind == "discovery" && !string.IsNullOrEmpty(data.journal[i].tech))
                return GetTechSprite(data.journal[i].tech);
        return null;
    }

    /// <summary>The file of their own picture of a technology, if they have one.</summary>
    public string TechImageFile(string techName)
    {
        return TechImageGenerator.ImagePath(gameObject.name, techName);
    }

    public void OpenKnowledgeTree()
    {
        KnowledgeTree tree = GetComponent<KnowledgeTree>();
        if (tree == null)
            tree = gameObject.AddComponent<KnowledgeTree>();
        tree.Open(this, (RectTransform)_open.transform);
    }

    /// <summary>Buys the hint for a technology: they trust you a little less for asking.</summary>
    public void BuyHint(string techName, float trustCost)
    {
        if (data.hints == null)
            data.hints = new List<string>();
        if (data.hints.Contains(techName))
            return;
        data.hints.Add(techName);
        data.clash += trustCost;
        _trustIndice.value = ComputeNextTrustIndice();
        CheckCollapse();
    }

    private void Notify(string text)
    {
        if (Notifications.Instance == null)
            return;
        Notifications.Instance.gameObject.SetActive(true);
        Notifications.Instance.AddText(text);
    }

    private static int RandomRange(Vector2Int range)
    {
        int min = Mathf.Max(1, Mathf.Min(range.x, range.y));
        int max = Mathf.Max(min, Mathf.Max(range.x, range.y));
        return Random.Range(min, max + 1);
    }

    /// <summary>A "Tree" button in the corner of the research panel, which opens the tree of knowledge.</summary>
    private void AddTreeButton()
    {
        if (_researchPanel == null)
            return;
        Button button = UiKit.MakeButton(_researchPanel, "Tree", 15f, OpenKnowledgeTree);
        button.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(64f, 28f);
        rect.anchoredPosition = new Vector2(-62f, -38f);
    }
}
