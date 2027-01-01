using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The situations a people is in, the laws it made for them (Laws), and what those do. A sentence with the right words
/// makes a law at once; a people with a strong social life votes on it first.
/// </summary>
public partial class Civilisation
{
    [Header("Laws")]
    [Tooltip("They are too many once they fill this share of what their lands can feed, until they are under the second.")]
    [SerializeField] private Vector2 _crowded = new Vector2(0.8f, 0.65f);
    [Tooltip("They are too few once they are under this share of the most they ever were, until they are over the second.")]
    [SerializeField] private Vector2 _dwindled = new Vector2(0.5f, 0.75f);
    [Tooltip("A leaning from the first value on can be made into law, until it falls under the second.")]
    [SerializeField] private Vector2 _strongLeaning = new Vector2(60f, 50f);
    [Tooltip("Two leanings from the first value on, together, call for laws of their own, until one falls under the second.")]
    [SerializeField] private Vector2 _strongTogether = new Vector2(55f, 46f);
    [Tooltip("A leaning under the first value calls for laws too, until it is over the second.")]
    [SerializeField] private Vector2 _weakLeaning = new Vector2(22f, 32f);
    [Tooltip("Some laws are only for a people with a leaning from this value on.")]
    [SerializeField, Range(0f, 100f)] private float _leaningLawFrom = 50f;
    [Tooltip("They have hardly any land left under this many lands, until they have the second.")]
    [SerializeField] private Vector2Int _cornered = new Vector2Int(7, 9);
    [Tooltip("Their country is wide from this many lands on, until it is under the second.")]
    [SerializeField] private Vector2Int _vast = new Vector2Int(20, 15);
    [Tooltip("They have more than enough on a land this livable that is at most this full (0 to 1).")]
    [SerializeField, Range(0f, 100f)] private float _kindLand = 80f;
    [SerializeField, Range(0f, 1f)] private float _roomToSpare = 0.4f;
    [Tooltip("Years they live among the ruins of a disaster that struck them.")]
    [SerializeField, Min(0)] private int _ruinedYears = 30;
    [Tooltip("They doubt the player under this trust, until it is over the second.")]
    [SerializeField] private Vector2 _doubted = new Vector2(30f, 42f);
    [Tooltip("Relics that make them think of a law about old things.")]
    [SerializeField, Min(1)] private int _relicsForLaw = 2;
    [Tooltip("Years they fear a plague's return.")]
    [SerializeField, Min(0)] private int _plagueFear = 50;
    [Tooltip("The year from which they wonder where to put their dead.")]
    [SerializeField, Min(0)] private int _gravesFrom = 20;
    [Tooltip("Years between two troubles while a crisis has no law, and the share of the people each costs.")]
    [SerializeField, Min(1)] private int _yearsPerTrouble = 25;
    [SerializeField, Range(0f, 0.2f)] private float _troubleDeaths = 0.02f;
    [Tooltip("Years a law outlives the situation it was made for.")]
    [SerializeField, Min(0)] private int _lawOutlives = 40;
    [Tooltip("Years before the player is told again of a situation that comes back.")]
    [SerializeField, Min(0)] private int _yearsBeforeRetold = 60;
    [Tooltip("A people with a social life from this value on votes on its laws.")]
    [SerializeField, Range(0f, 100f)] private float _votesFrom = 60f;

    /// <summary>A law that lowers their number stops doing it under this share of what the lands can feed.</summary>
    private const float RoomEnough = 0.6f;

    /// <summary>In the order of the leanings.</summary>
    private static readonly string[] LeaningSituations = { "devout", "close", "learned", "conquering" };
    private static readonly string[] WeakSituations = { "godless", "scattered", "unlearned", "gentle" };

    /// <summary>Two leanings strong together.</summary>
    private static readonly Dictionary<string, Vector2Int> TogetherSituations = new Dictionary<string, Vector2Int>
    {
        { "zealous", new Vector2Int(0, 3) }, { "stargazers", new Vector2Int(0, 2) }, { "parish", new Vector2Int(0, 1) },
        { "commons", new Vector2Int(1, 2) }, { "banners", new Vector2Int(1, 3) }, { "engineers", new Vector2Int(2, 3) }
    };

    /// <summary>True if their leanings let them make this law: some are only for the devout, the learned...</summary>
    public bool CanMake(Laws.Law law)
    {
        return law.leaning == null || _currentValues[(int)law.leaning.Value] >= _leaningLawFrom;
    }

    /// <summary>The laws in force.</summary>
    public List<Laws.Law> LawsInForce
    {
        get
        {
            List<Laws.Law> laws = new List<Laws.Law>();
            if (data.situations != null)
                foreach (JsonParser.SituationState state in data.situations)
                    if (Laws.Find(state.law) is Laws.Law law)
                        laws.Add(law);
            return laws;
        }
    }

    /// <summary>True when their laws are voted.</summary>
    public bool Votes => _currentValues.y >= _votesFrom;

    /// <summary>How they stand in a situation, or null if they never were in it.</summary>
    public JsonParser.SituationState StateOf(string situation)
    {
        return data.situations?.Find(s => s.id == situation);
    }

    /// <summary>How full their lands are: 1 when they can't feed one more.</summary>
    private float Fullness => (float)((double)People / System.Math.Max(FewestPeople, MostPeople));

    // ---------------------------------------------------------------- What the laws do

    /// <summary>What their laws take from the land each year; under 0, they heal it.</summary>
    public float LawWear
    {
        get
        {
            float wear = 0f;
            foreach (Laws.Law law in LawsInForce)
                wear += law.wear;
            return wear;
        }
    }

    /// <summary>What their laws add to their number each year, and take from it while their land is rather full.</summary>
    private float LawGrowth(float full)
    {
        float growth = 0f;
        foreach (Laws.Law law in LawsInForce)
            if (law.growth > 0f)
                growth += law.growth * Mathf.Max(0f, 1f - full);
            else if (full > RoomEnough)
                growth += law.growth;
        return growth;
    }

    private float LawRoom
    {
        get
        {
            float room = 1f;
            foreach (Laws.Law law in LawsInForce)
                room *= law.room;
            return room;
        }
    }

    /// <summary>How much of a disaster's deaths their laws leave.</summary>
    private float LawShelter(string disaster)
    {
        float left = 1f;
        foreach (Laws.Law law in LawsInForce)
            left *= law.shelter * (disaster == "plague" ? law.plague : 1f);
        return left;
    }

    /// <summary>Their laws for the chronicler, or null.</summary>
    private string DescribeLaws()
    {
        List<string> laws = new List<string>();
        foreach (Laws.Law law in LawsInForce)
            laws.Add(law.text);
        return laws.Count == 0 ? null : "By law, they " + CivilisationJournal.JoinAnd(laws) + ".";
    }

    // ---------------------------------------------------------------- Situations

    /// <summary>Is it happening now? A situation already going on lasts a little past the level that starts it.</summary>
    private bool Happening(string situation, bool already, int year)
    {
        switch (situation)
        {
            case "crowded": return Fullness >= (already ? _crowded.y : _crowded.x);
            case Laws.Graves: return already || year >= _gravesFrom || InEpidemic;
            case "plague": return data.lastPlagueYear > 0 && year - data.lastPlagueYear < _plagueFear || AllySick();
            case "hunger": return Territory.Instance.LivableOf(this) < Territory.Instance.tired + (already ? 5f : 0f);
            case "war":
                foreach (Civilisation other in AllCivilisations())
                    if (other != this && !other.done && Diplomacy.AtWar(this, other))
                        return true;
                return false;
            case "dwindling": return People < data.mostPeople * (double)(already ? _dwindled.y : _dwindled.x);
            case "cornered": return LandCount() < (already ? _cornered.y : _cornered.x);
            case "ruined": return data.lastRuinYear > 0 && year - data.lastRuinYear < _ruinedYears;
            case "doubted": return _trustIndice.value < (already ? _doubted.y : _doubted.x);
            case "allied":
                foreach (Civilisation other in AllCivilisations())
                    if (other != this && !other.done && Diplomacy.AreAllies(this, other))
                        return true;
                return false;
            case "plenty":
                return Territory.Instance.LivableOf(this) >= _kindLand - (already ? 10f : 0f) &&
                       Fullness <= _roomToSpare + (already ? 0.15f : 0f);
            case "vast": return LandCount() >= (already ? _vast.y : _vast.x);
            case "haunted": return (data.relics?.FindAll(r => !r.lost).Count ?? 0) >= _relicsForLaw;
            default:
                if (TogetherSituations.TryGetValue(situation, out Vector2Int two))
                    return Mathf.Min(_currentValues[two.x], _currentValues[two.y]) >= (already ? _strongTogether.y : _strongTogether.x);
                int leaning = System.Array.IndexOf(LeaningSituations, situation);
                if (leaning >= 0)
                    return _currentValues[leaning] >= (already ? _strongLeaning.y : _strongLeaning.x);
                int weak = System.Array.IndexOf(WeakSituations, situation);
                return weak >= 0 && _currentValues[weak] <= (already ? _weakLeaning.y : _weakLeaning.x);
        }
    }

    /// <summary>Each year: situations begin and end, a crisis without a law brings trouble, and old laws are forgotten.</summary>
    private void UpdateLaws(int year)
    {
        // The lands must be shared out first.
        if (Territory.Instance == null || !Territory.Instance.Ready)
            return;
        if (data.situations == null)
            data.situations = new List<JsonParser.SituationState>();
        foreach (Laws.Situation situation in Laws.All)
        {
            JsonParser.SituationState state = StateOf(situation.id);
            bool now = Happening(situation.id, state != null && state.active, year);
            if (state == null)
            {
                if (!now)
                    continue;
                state = new JsonParser.SituationState { id = situation.id };
                data.situations.Add(state);
            }
            if (now && !state.active)
            {
                state.active = true;
                state.since = year;
                state.nextTrouble = year + _yearsPerTrouble;
                if (string.IsNullOrEmpty(state.law) && (state.told == 0 || year - state.told >= _yearsBeforeRetold))
                {
                    state.told = Mathf.Max(1, year);
                    TellSituation(situation);
                }
            }
            else if (!now && state.active)
            {
                state.active = false;
                state.since = year;
            }

            Laws.Law law = Laws.Find(state.law);
            if (law != null && !state.active && year - state.since >= _lawOutlives)
            {
                state.law = "";
                _journal?.Add("law", law.title + " is forgotten",
                    "Nobody remembered why the law had them " + law.text + ", and one day they stopped.");
            }
            else if (law == null && state.active && situation.unanswered != null && year >= state.nextTrouble)
            {
                state.nextTrouble = year + _yearsPerTrouble;
                string moved = Sway(situation.lean);
                long lost = LosePeople(_troubleDeaths);
                Notify(DisplayName + " : they still " + situation.text + ", and have no law for it." + Moved(moved));
                _journal?.Add("law", "A trouble without a law", situation.unanswered +
                    (lost > 0 ? " About " + CountPeople(lost) + " people died." : "") + " " + Hint(situation) + MovedSentence(moved));
            }
        }
    }

    private void TellSituation(Laws.Situation situation)
    {
        // Only a crisis is worth a message; the others are in the journal and the Laws window.
        if (situation.crisis)
        {
            Notify(DisplayName + " : they " + situation.text + ". They need a law. " + Hint(situation));
            Sfx.Play(Sfx.Kind.Wish);
        }
        _journal?.Add("law", situation.title, "They " + situation.text + ". " + Hint(situation));
        Debug.Log("[Laws] " + DisplayName + ", year " + Player.Instance.turn + ": " + situation.id + ".");
    }

    /// <summary>For the player: a word they know for each law they could make now.</summary>
    private string Hint(Laws.Situation situation)
    {
        HashSet<string> known = UsableWords();
        List<string> words = new List<string>();
        foreach (Laws.Law law in situation.laws)
        {
            if (!CanMake(law))
                continue;
            string word = System.Array.Find(law.words, known.Contains);
            string with = law.with != null ? System.Array.Find(law.with, known.Contains) : null;
            if (word == null || (law.with != null && with == null))
                continue;
            word = "\"" + word + "\"" + (with != null ? " with \"" + with + "\"" : "");
            if (!words.Contains(word))
                words.Add(word);
        }
        return words.Count == 0 ? "They don't know the words for a law yet."
            : (words.Count == 1 ? "The word " : "Words like ") + CivilisationJournal.JoinAnd(words) + " could become one.";
    }

    // ---------------------------------------------------------------- Making a law

    /// <summary>
    /// After a sentence: if its words fit the situation they are in, it becomes a law, in place of the one they had for
    /// it. With the subject "none" it repeals that law instead. A people that votes may refuse either. True if the
    /// sentence was about a law.
    /// </summary>
    private bool CheckLaw(List<string> sentence)
    {
        if (done || sentence.Count != 3 || data.situations == null)
            return false;
        bool repeal = sentence[0] == Laws.Repeal;
        List<Laws.Situation> situations = new List<Laws.Situation>(Laws.All);
        // While the sick die in the streets, a graveyard comes before anything else.
        if (InEpidemic)
        {
            Laws.Situation graves = situations.Find(s => s.id == Laws.Graves);
            situations.Remove(graves);
            situations.Insert(0, graves);
        }
        foreach (Laws.Situation situation in situations)
        {
            JsonParser.SituationState state = StateOf(situation.id);
            if (state == null)
                continue;
            Laws.Law old = Laws.Find(state.law);
            if (repeal)
            {
                if (old == null || !Laws.Fits(old, sentence[1], sentence[2]))
                    continue;
                if (Vote(old, situation, true, sentence, out string ended))
                    RepealLaw(state, old, sentence, ended);
                return true;
            }
            if (!state.active)
                continue;
            Laws.Law law = System.Array.Find(situation.laws, l => CanMake(l) && Laws.Fits(l, sentence[1], sentence[2]));
            if (law == null || law == old)
                continue;
            if (Vote(law, situation, false, sentence, out string count))
                PassLaw(state, law, old, sentence, count);
            return true;
        }
        return false;
    }

    /// <summary>
    /// The share of the people for a law, from 0 to 100, before the mood of the day: how much they trust the player,
    /// how well the law suits their leanings, and how badly they need one.
    /// </summary>
    private float Support(Laws.Law law, Laws.Situation situation, bool repeal)
    {
        float suits = 0f, weight = 0f;
        for (int i = 0; i < 4; i++)
        {
            suits += law.lean[i] * (_currentValues[i] - 45f);
            weight += Mathf.Abs(law.lean[i]);
        }
        float opinion = 0.8f * suits / Mathf.Max(1f, weight) + (situation.crisis && StateOf(situation.id).active ? 10f : 0f) +
                        (situation.id == Laws.Graves && InEpidemic ? 30f : 0f);
        return 52f + 0.35f * (_trustIndice.value - 50f) + (repeal ? -opinion : opinion);
    }

    /// <summary>
    /// A people with a strong social life votes. True if the law is accepted, or if they don't vote; count tells the
    /// result, for the journal. A refusal is announced here.
    /// </summary>
    private bool Vote(Laws.Law law, Laws.Situation situation, bool repeal, List<string> sentence, out string count)
    {
        count = "";
        if (!Votes)
            return true;
        int yes = Mathf.RoundToInt(Mathf.Clamp(Support(law, situation, repeal) + Random.Range(-10f, 10f), 3f, 97f));
        bool accepted = yes > 50;
        Debug.Log("[Laws] " + DisplayName + " votes on " + (repeal ? "the end of " : "") + law.id + ": " + yes + "% for.");
        if (accepted)
        {
            count = " They voted, " + yes + " for and " + (100 - yes) + " against in every hundred.";
            return true;
        }
        Notify(DisplayName + " : they voted against " + (repeal ? "the end of " : "") + law.title + " (" + yes + "% for).");
        _journal?.Add("law", (repeal ? "The vote to end " : "The vote on ") + law.title,
            "You said \"" + string.Join(" ", sentence) + "\". They put it to the vote: should they " + (repeal ? "no longer " : "") +
            law.text + "? Only " + yes + " in every hundred said yes, and nothing changed. " +
            "The more they trust you, and the better a law suits them, the more vote for it.");
        return false;
    }

    private void PassLaw(JsonParser.SituationState state, Laws.Law law, Laws.Law old, List<string> sentence, string count)
    {
        state.law = law.id;
        state.lawYear = Player.Instance.turn;
        string text = "You said \"" + string.Join(" ", sentence) + "\", and it became a law: from now on they " + law.text + "." + count +
                      " " + law.origin + (old != null ? " It takes the place of " + old.title + "." : "");
        if (law.deaths > 0f)
        {
            long lost = LosePeople(law.deaths);
            if (lost > 0)
                text += " About " + CountPeople(lost) + " people died of it the first year.";
        }
        if (law.lands > 0)
        {
            int settled = Territory.Instance != null ? Territory.Instance.Settle(this, law.lands) : 0;
            text += settled > 0 ? " They settled " + settled + (settled == 1 ? " new land." : " new lands.")
                : " But there is no free land around theirs, and they all came back for dinner.";
        }
        if (law.trust > 0f)
        {
            data.trustBonus = Mathf.Min(Mathf.Max(data.trustBonus, Territory.Instance.maxTrustBonus), data.trustBonus + law.trust);
            _trustIndice.value = ComputeNextTrustIndice();
            text += " They trust you a little more.";
        }
        string moved = Sway(law.lean);
        Notify(DisplayName + " : " + (count.Length > 0 ? "they voted for a new law! " : "a new law! ") + law.title + ": they " +
               law.text + "." + Moved(moved));
        _journal?.Add("law", law.title, text + MovedSentence(moved));
        Sfx.Play(Sfx.Kind.Chime);
        Debug.Log("[Laws] " + DisplayName + ", year " + state.lawYear + ": " + law.id + " (" + state.id + ").");
    }

    private void RepealLaw(JsonParser.SituationState state, Laws.Law law, List<string> sentence, string count)
    {
        state.law = "";
        state.nextTrouble = Player.Instance.turn + _yearsPerTrouble;
        // Half of what it did to them stays.
        string moved = Sway(law.lean * -0.5f);
        Notify(DisplayName + " : " + law.title + " is repealed." + Moved(moved));
        _journal?.Add("law", law.title + " is repealed", "You said \"" + string.Join(" ", sentence) +
            "\", and they struck out the law that had them " + law.text + "." + count + MovedSentence(moved));
        Sfx.Play(Sfx.Kind.Chime);
        Debug.Log("[Laws] " + DisplayName + " repeals " + law.id + ".");
    }

    public void OpenLaws()
    {
        LawsWindow window = GetComponent<LawsWindow>();
        if (window == null)
            window = gameObject.AddComponent<LawsWindow>();
        window.Open(this, (RectTransform)_open.transform);
    }
}
