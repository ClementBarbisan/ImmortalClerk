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

    [Header("Disasters")]
    [Tooltip("Years before the first disaster or wonder, and between two, min and max.")]
    [SerializeField] private Vector2Int _firstDisaster = new Vector2Int(35, 70);
    [SerializeField] private Vector2Int _yearsBetweenDisasters = new Vector2Int(45, 90);

    [Header("Words shared")]
    [Tooltip("Years between two words learned from each ally.")]
    [SerializeField] private int _yearsPerAllyWord = 25;
    [Tooltip("Chance that conquering a land takes one of its people's words.")]
    [SerializeField, Range(0f, 1f)] private float _conquestWordChance = 0.35f;

    private float _clashYears;

    // ---------------------------------------------------------------- Every year

    /// <summary>Called each year, before the research: wishes, disasters, words from allies, trust coming back.</summary>
    private void LifeTurn()
    {
        if (done || Player.Instance == null)
            return;
        int year = Player.Instance.turn;
        UpdateWish(year);
        UpdateDisasters(year);
        if (year > 0 && _yearsPerAllyWord > 0 && year % _yearsPerAllyWord == 0 && data.allies != null)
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
            if (year - data.wishYear < _wishPatience)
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
            return;
        data.nextDisasterYear = year + RandomRange(_yearsBetweenDisasters);
        Strike(Disasters.All[Random.Range(0, Disasters.All.Count)], year);
    }

    private void Strike(Disasters.Disaster disaster, int year)
    {
        data.lastDisasterYear = year;
        string protector = Disasters.Protector(disaster, data);
        bool spared = protector != null;
        string text = spared ? string.Format(disaster.spared, protector) : disaster.struck;
        _currentValues += spared ? disaster.sparedShift : disaster.struckShift;
        _currentValues = Vector4.Max(Vector4.zero, Vector4.Min(_currentValues, Vector4.one * 100f));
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

        Notify(DisplayName + " : " + disaster.title + (spared ? " - " + protector + " saved them." : "!"));
        _journal?.Add(disaster.wonder ? "wonder" : "disaster", disaster.title, text, spared ? protector : null);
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
        if (done)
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
        Notifications.Instance.TimeVisible += 2.5f;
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
