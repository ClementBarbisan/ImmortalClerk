using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's old sentences come back as legends. Each people remembers what it was told; generations later, one of
/// those sentences becomes a commandment, a proverb, a first principle or a war cry, with a word changed on the way, and
/// it goes on changing. The legend moves them a little as the sentence it has become would. Saying it their way pleases
/// them; saying what was really said corrects them, unless they are too devout to believe it. Two peoples who tell the same
/// sentence differently may quarrel over it, or go to war; if they tell it the same way, they become friends.
/// </summary>
public partial class Civilisation
{
    [Header("Legends")]
    [Tooltip("Years before a sentence can become a legend.")]
    [SerializeField, Min(1)] private int _legendAfter = 50;
    [Tooltip("Years between two new legends, and between two changes of the same one, min and max.")]
    [SerializeField] private Vector2Int _yearsPerLegend = new Vector2Int(50, 90);
    [Tooltip("The most legends a people tells.")]
    [SerializeField, Range(0, 6)] private int _mostLegends = 3;
    [Tooltip("How much a legend moves them each time it changes, beside its words' values, and the most a leaning can move.")]
    [SerializeField, Range(0f, 1f)] private float _legendPull = 0.3f;
    [SerializeField, Min(0f)] private float _mostLegendPull = 6f;
    [Tooltip("Trust gained by telling a legend their way, gained by correcting them, and lost when they won't be corrected.")]
    [SerializeField] private Vector3 _legendTrust = new Vector3(6f, 4f, 6f);
    [Tooltip("From this religion on, nobody corrects their legends, not even the one who said the words.")]
    [SerializeField, Range(0f, 100f)] private float _dogmatic = 60f;

    /// <summary>Sentences remembered besides the legends.</summary>
    private const int Remembered = 12;

    private static readonly string[] LegendKinds = { "a commandment", "a proverb", "a first principle", "a war cry" };
    private static readonly string[] LegendOrigins =
    {
        "A priest wrote it down from memory, and his memory was very devout.",
        "Grandparents taught it to grandchildren, and one of them had a mouthful of soup.",
        "A scholar copied it, found a mistake in it, and corrected it. There was no mistake.",
        "An officer shouted it across a battlefield, and the last rank heard what it could."
    };

    /// <summary>The player's sentences they made legends of.</summary>
    public List<JsonParser.Saying> Legends => data.sayings == null ? new List<JsonParser.Saying>() : data.sayings.FindAll(s => s.since > 0);

    /// <summary>They remember a sentence: what was said, and what they heard. Those that changed their life are kept longest.</summary>
    private void RememberSaying(List<string> said, List<string> heard, int weight)
    {
        if (said.Count != 3 || heard.Count != 3)
            return;
        if (data.sayings == null)
            data.sayings = new List<JsonParser.Saying>();
        string words = string.Join(" ", said);
        JsonParser.Saying known = data.sayings.Find(s => s.said == words);
        if (known != null)
        {
            known.weight += weight;
            return;
        }
        data.sayings.Add(new JsonParser.Saying { said = words, told = string.Join(" ", heard), year = Mathf.Max(1, Player.Instance.turn), weight = weight });
        List<JsonParser.Saying> plain = data.sayings.FindAll(s => s.since <= 0);
        if (plain.Count <= Remembered)
            return;
        // The oldest of the least important ones; never the one just said.
        JsonParser.Saying least = plain[0];
        for (int i = 1; i < plain.Count - 1; i++)
            if (plain[i].weight < least.weight)
                least = plain[i];
        data.sayings.Remove(least);
    }

    /// <summary>Each year: an old sentence may become a legend, and the legends change.</summary>
    private void UpdateLegends(int year)
    {
        if (data.sayings == null || data.sayings.Count == 0)
            return;
        foreach (JsonParser.Saying legend in Legends)
        {
            if (year < legend.nextYear)
                continue;
            legend.nextYear = year + RandomRange(_yearsPerLegend);
            string before = legend.told;
            if (Distort(legend))
                TellLegend(legend, "They used to say \"" + before + "\".", false);
        }
        if (year < data.nextLegendYear || Legends.Count >= _mostLegends)
            return;
        List<JsonParser.Saying> old = data.sayings.FindAll(s => s.since <= 0 && year - s.year >= _legendAfter);
        int all = 0;
        foreach (JsonParser.Saying s in old)
            all += Mathf.Max(1, s.weight);
        int pick = Random.Range(0, Mathf.Max(1, all));
        foreach (JsonParser.Saying s in old)
        {
            pick -= Mathf.Max(1, s.weight);
            if (pick >= 0)
                continue;
            data.nextLegendYear = year + RandomRange(_yearsPerLegend);
            if (!Distort(s))
                return;
            s.since = Mathf.Max(1, year);
            s.nextYear = year + RandomRange(_yearsPerLegend);
            TellLegend(s, LegendOrigins[DominantValue()], true);
            return;
        }
    }

    /// <summary>One word of a legend becomes another they know, near it if there is one. False if they know no other.</summary>
    private bool Distort(JsonParser.Saying legend)
    {
        string[] words = legend.told.Split(' ');
        if (words.Length != 3)
            return false;
        int start = Random.Range(0, 3);
        for (int i = 0; i < 3; i++)
        {
            int kind = (start + i) % 3;
            string best = null;
            float most = float.MinValue;
            foreach (JsonParser.Technos tech in data.TechnologyTree)
            {
                if (!tech.learned)
                    continue;
                foreach (JsonParser.Word word in kind == 0 ? tech.words.subjects : kind == 1 ? tech.words.verbs : tech.words.objects)
                {
                    // Never back to what was said: that would be a miracle.
                    if (!word.useable || word.name == words[kind] || Changed(words, kind, word.name) == legend.said)
                        continue;
                    float fit = 2f * WordSense.Nearness(words[kind], word.name) + 0.4f * Knowledge.Knows(word.name) + Random.Range(0f, 0.35f);
                    if (fit <= most)
                        continue;
                    most = fit;
                    best = word.name;
                }
            }
            if (best == null)
                continue;
            legend.told = Changed(words, kind, best);
            return true;
        }
        return false;
    }

    private static string Changed(string[] words, int kind, string by)
    {
        return (kind == 0 ? by : words[0]) + " " + (kind == 1 ? by : words[1]) + " " + (kind == 2 ? by : words[2]);
    }

    private void TellLegend(JsonParser.Saying legend, string how, bool isNew)
    {
        int leaning = DominantValue();
        legend.kind = LegendKinds[leaning];
        string moved = Sway(LegendShift(legend.told, _legendPull));
        // Only a new legend is announced: its later changes are in the journal and among the laws.
        if (isNew)
            Notify(DisplayName + " : \"" + legend.told + "\" is now " + legend.kind + ". You said \"" + legend.said + "\"." + Moved(moved));
        _journal?.Add("legend", "\"" + legend.told + "\"", "In the year " + legend.year + ", you said \"" + legend.said + "\". " + how +
            " Now everyone says \"" + legend.told + "\", and it is " + legend.kind + ". They are sure that it comes from you. " +
            LegendHelp() + MovedSentence(moved));
        Debug.Log("[Legends] " + DisplayName + ", year " + Player.Instance.turn + ": \"" + legend.said + "\" is told \"" + legend.told + "\".");
    }

    /// <summary>For the player: what saying it does.</summary>
    public string LegendHelp()
    {
        return "Say it their way, and they will love you for it. " + (_currentValues.x >= _dogmatic
            ? "Say what you really said, and they will call it a heresy: their religion is too strong."
            : "Say what you really said, and they will believe you, as long as their religion is under " + Mathf.RoundToInt(_dogmatic) + ".");
    }

    /// <summary>Where a legend pushes them: as its words would, never by much.</summary>
    private Vector4 LegendShift(string told, float pull)
    {
        string[] words = told.Split(' ');
        JsonParser.Word[] found = new JsonParser.Word[3];
        if (words.Length == 3)
            foreach (JsonParser.Technos tech in data.TechnologyTree)
            {
                found[0] ??= tech.words.subjects.Find(w => w.name == words[0]);
                found[1] ??= tech.words.verbs.Find(w => w.name == words[1]);
                found[2] ??= tech.words.objects.Find(w => w.name == words[2]);
            }
        if (found[0] == null || found[1] == null || found[2] == null)
            return Vector4.zero;
        Vector4 shift = Diplomacy.MessageOf(found) * pull;
        for (int i = 0; i < 4; i++)
            shift[i] = Mathf.Clamp(shift[i], -_mostLegendPull, _mostLegendPull);
        return shift;
    }

    /// <summary>After a sentence: it may be one of their legends, as they tell it or as it was first said.</summary>
    private void CheckLegend(List<string> said)
    {
        if (done)
            return;
        string words = string.Join(" ", said);
        int year = Player.Instance.turn;
        foreach (JsonParser.Saying legend in Legends)
        {
            if (legend.told == words)
            {
                AddTrustBonus(_legendTrust.x, 30f);
                legend.weight++;
                string again = legend.said == words ? "They had it right." : "They will never know that you first said \"" + legend.said + "\".";
                Notify(DisplayName + " : you said " + legend.kind + " of theirs! They trust you more.");
                _journal?.Add("legend", "The voice said it again", "You told them \"" + words + "\", word for word as they tell it. Some wept. " + again);
                return;
            }
            if (legend.said != words)
                continue;
            if (_currentValues.x >= _dogmatic)
            {
                LoseTrust(_legendTrust.z);
                Notify(DisplayName + " : \"" + words + "\"? A heresy! Everyone knows that it is \"" + legend.told + "\". They trust you less.");
                _journal?.Add("legend", "A heresy", "You told them what you had really said, \"" + words + "\". They explained to you, slowly, that it was \"" +
                                                    legend.told + "\", and that you were mistaken about yourself.");
                return;
            }
            string before = legend.told;
            legend.told = words;
            legend.nextYear = year + RandomRange(_yearsPerLegend);
            AddTrustBonus(_legendTrust.y, 30f);
            Notify(DisplayName + " : they had it wrong all along, and now say \"" + words + "\" again. They trust you more.");
            _journal?.Add("legend", "What was really said", "For years they had said \"" + before + "\". You told them \"" + words +
                                                              "\" again, and they repainted every wall.");
            return;
        }
    }

    /// <summary>They take another people's legend as it tells it, if they have room for one and don't know that sentence yet.</summary>
    public bool TakeLegend(Civilisation from, JsonParser.Saying legend)
    {
        if (done || Legends.Count >= _mostLegends)
            return false;
        if (data.sayings == null)
            data.sayings = new List<JsonParser.Saying>();
        if (data.sayings.Exists(s => s.said == legend.said))
            return false;
        int year = Player.Instance.turn;
        data.sayings.Add(new JsonParser.Saying
        {
            said = legend.said, told = legend.told, year = legend.year, weight = legend.weight, kind = legend.kind,
            since = Mathf.Max(1, year), nextYear = year + RandomRange(_yearsPerLegend)
        });
        _journal?.Add("legend", "\"" + legend.told + "\"", "The " + from.DisplayName + " people taught them this: " + legend.kind +
            ", they say, from the voice that speaks to everyone. You had said \"" + legend.said + "\".");
        return true;
    }

    /// <summary>For the chronicler, or empty.</summary>
    private string DescribeLegends()
    {
        List<string> told = Legends.ConvertAll(s => "\"" + s.told + "\" (" + s.kind + ")");
        return told.Count == 0 ? "" : "They live by old sayings: " + CivilisationJournal.JoinAnd(told) + ".";
    }
}

public partial class Diplomacy
{
    [Header("Legends")]
    [Tooltip("Chance that two peoples who tell the same sentence differently go to war over it, or end their alliance. " +
             "Devout or warlike peoples only; the others just argue.")]
    [Range(0f, 1f)] public float legendWarChance = 0.6f;
    [Tooltip("From this religion on, a people fights for its version, and teaches its legends to those it visits.")]
    [Range(0f, 100f)] public float legendFaith = 50f;
    [Tooltip("Chance that those visited by such a people take one of its legends.")]
    [Range(0f, 1f)] public float legendSpreads = 0.4f;

    /// <summary>
    /// Two peoples meet and tell each other their legends. True if they had one in common: what comes of the meeting is
    /// decided by it.
    /// </summary>
    private bool CompareLegends(Civilisation a, Civilisation b)
    {
        if (a.done || b.done || AtWar(a, b))
            return false;
        foreach (JsonParser.Saying mine in a.Legends)
        {
            JsonParser.Saying theirs = b.Legends.Find(s => s.said == mine.said);
            if (theirs == null)
                continue;
            if (theirs.told == mine.told)
            {
                // Friends already: nothing new.
                if (AreAllies(a, b) || Estranged(a, b) || a.Warlike >= _territory.highValue || b.Warlike >= _territory.highValue)
                    return false;
                string same = "They found out that they both say \"" + mine.told + "\", and it was settled before supper.";
                MakeAlliance(a, b, same, same);
                return true;
            }
            string quarrel = "They say \"{0}\". The {1} people say \"{2}\". Both are sure that it comes from you. You said \"" + mine.said + "\".";
            string forA = string.Format(quarrel, mine.told, b.DisplayName, theirs.told), forB = string.Format(quarrel, theirs.told, a.DisplayName, mine.told);
            bool zealous = Mathf.Max(a.Values.x, b.Values.x) >= legendFaith || Mathf.Max(a.Warlike, b.Warlike) >= _territory.highValue;
            bool allies = AreAllies(a, b);
            Debug.Log("[Legends] " + a.DisplayName + " and " + b.DisplayName + " tell \"" + mine.said + "\" differently.");
            if (zealous && Random.value < legendWarChance && (allies || TruceLeft(a, b) <= 0))
            {
                Notifications.Instance.AddText(a.DisplayName + " says \"" + mine.told + "\", " + b.DisplayName + " says \"" + theirs.told +
                                               "\". You said \"" + mine.said + "\", and nobody asks you.");
                if (allies)
                    EndAlliance(a, b, forA, forB);
                else
                    DeclareWar(a, b, forA);
                return true;
            }
            const string argued = " They argued for three days, and went home with a headache.";
            a.Chronicle("legend", "A quarrel over your words", forA + argued + Civilisation.MovedSentence(a.SwayBy(new Vector4(1f, -1f, 0f, 0f))));
            b.Chronicle("legend", "A quarrel over your words", forB + argued + Civilisation.MovedSentence(b.SwayBy(new Vector4(1f, -1f, 0f, 0f))));
            return true;
        }
        if (a.Values.x >= legendFaith && Random.value < legendSpreads)
            foreach (JsonParser.Saying legend in a.Legends)
                if (b.TakeLegend(a, legend))
                    break;
        return false;
    }
}
