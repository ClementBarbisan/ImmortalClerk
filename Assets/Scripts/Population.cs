using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// How many people a civilisation is. Its prosperity (0 to 100) decides if they are more or fewer each year: a healthy
/// land, a warm social life, allies and what feeds or heals them raise it; wars lower it. Their lands and discoveries
/// give room to a certain number. Wars, disasters and forced journeys take lives, and a land that changes hands takes its
/// people with it. A plague goes on for years among a people without a graveyard, and can take the last of them.
/// </summary>
public partial class Civilisation
{
    [Header("Population")]
    [Tooltip("How many they are when the world begins, at least and at most.")]
    [SerializeField] private Vector2Int _firstPeople = new Vector2Int(700, 1400);
    [Tooltip("How many people a healthy land can feed, before any discovery.")]
    [SerializeField, Min(1)] private int _peoplePerLand = 1500;
    [Tooltip("Under this prosperity they are fewer each year, over it they are more.")]
    [SerializeField, Range(1f, 99f)] private float _steadyProsperity = 40f;
    [Tooltip("Share of the people born each year at best, and lost each year at worst.")]
    [SerializeField, Range(0f, 0.2f)] private float _mostBirths = 0.03f;
    [SerializeField, Range(0f, 0.2f)] private float _mostDeaths = 0.025f;
    [Tooltip("Share of the people lost when they leave a tired land, and a dead one.")]
    [SerializeField] private Vector2 _lostOnTheWay = new Vector2(0.03f, 0.12f);

    [Tooltip("Share of the people that dies each year of a war, against an enemy as many as they are and neither warlike nor peaceful.")]
    [SerializeField, Range(0f, 0.1f)] private float _warDeaths = 0.009f;
    [Tooltip("The most that all their wars together can take in a year.")]
    [SerializeField, Range(0f, 0.2f)] private float _mostWarDeaths = 0.03f;
    [Tooltip("Share of the people lost in a battle for a land, by those who win it and by those who lose it.")]
    [SerializeField] private Vector2 _battleDeaths = new Vector2(0.01f, 0.025f);

    [Tooltip("How many years an epidemic lasts without a graveyard, at least and at most.")]
    [SerializeField] private Vector2Int _epidemicYears = new Vector2Int(10, 30);
    [Tooltip("Share of the people it takes the first year, what each year adds to it, and the most it takes in a year.")]
    [SerializeField] private Vector3 _epidemicDeaths = new Vector3(0.04f, 0.01f, 0.16f);
    [Tooltip("Years between two messages about an epidemic.")]
    [SerializeField, Min(1)] private int _epidemicNews = 8;

    /// <summary>They are never fewer than this while the civilisation lives: an epidemic that leaves no more ends it.</summary>
    private const long FewestPeople = 50;

    /// <summary>How much more room each discovery makes, as a share of what the lands feed at first.</summary>
    private static readonly Dictionary<string, float> Room = new Dictionary<string, float>
    {
        { "herding", 0.3f }, { "irrigation", 0.6f }, { "cooking", 0.3f }, { "architecture", 0.5f }, { "trade", 0.4f },
        { "medicine", 0.8f }, { "navigation", 0.3f }, { "biology", 0.8f }, { "chemistry", 0.8f }, { "electricity", 1f },
        { "industry", 1.5f }, { "genetics", 1f }
    };

    /// <summary>What a disaster takes when nothing protects them, as a share of the people.</summary>
    private static readonly Dictionary<string, float> Deadly = new Dictionary<string, float>
    {
        { "plague", 0.22f }, { "famine", 0.16f }, { "earthquake", 0.09f }, { "drought", 0.08f }, { "flood", 0.06f }, { "storm", 0.03f }
    };

    private static readonly string[] Feeding = { "herding", "irrigation", "cooking", "medicine", "trade", "biology" };

    private float _growth;

    /// <summary>How many they are (0 once they are gone).</summary>
    public long People
    {
        get
        {
            if (done)
                return 0;
            // A new world, or a game saved before peoples were counted.
            if (data.people <= 0)
                data.people = Player.Instance == null || Player.Instance.turn < 5
                    ? System.Math.Min(Random.Range(_firstPeople.x, _firstPeople.y + 1), MostPeople * 3 / 4) : System.Math.Max(_firstPeople.x, MostPeople / 2);
            return data.people;
        }
    }

    /// <summary>-1 when they are fewer each year, 1 when they are more, 0 when it hardly changes.</summary>
    public int PeopleTrend => _growth > 0.001f ? 1 : _growth < -0.001f ? -1 : 0;

    /// <summary>How well they live, from 0 to 100.</summary>
    public float Prosperity
    {
        get
        {
            float prosperity = 15f + 35f * LandHealth + 0.2f * _currentValues.y;
            foreach (string tech in Feeding)
                if (Knows(tech))
                    prosperity += 4f;
            foreach (Civilisation other in AllCivilisations())
            {
                if (other == this || other.done)
                    continue;
                if (Diplomacy.AtWar(this, other))
                    prosperity -= 12f;
                else if (Diplomacy.AreAllies(this, other))
                    prosperity += 5f;
            }
            return Mathf.Clamp(prosperity, 0f, 100f);
        }
    }

    /// <summary>How many their lands can feed with what they know.</summary>
    private long MostPeople
    {
        get
        {
            float room = 1f;
            foreach (KeyValuePair<string, float> tech in Room)
                if (Knows(tech.Key))
                    room += tech.Value;
            return (long)(Mathf.Max(1, LandCount()) * (double)_peoplePerLand * room * LawRoom * Mathf.Lerp(0.3f, 1f, LandHealth));
        }
    }

    /// <summary>A year of births and deaths.</summary>
    private void UpdatePeople()
    {
        long before = People, most = System.Math.Max(FewestPeople, MostPeople);
        float prosperity = Prosperity;
        _growth = prosperity >= _steadyProsperity
            ? _mostBirths * Mathf.InverseLerp(_steadyProsperity, 100f, prosperity)
            : -_mostDeaths * Mathf.InverseLerp(_steadyProsperity, 0f, prosperity);
        // Fewer births as the lands fill up, and hunger once there are too many.
        float full = (float)((double)before / most);
        if (_growth > 0f)
            _growth *= Mathf.Max(0f, 1f - full);
        if (full > 1f)
            _growth -= _mostDeaths * Mathf.Min(1f, full - 1f);
        _growth += LawGrowth(full);
        _growth -= WarYear(before);
        double change = before * (double)_growth;
        // Small peoples change by one now and then.
        data.people = System.Math.Max(FewestPeople, before + (long)System.Math.Floor(change + Random.value));
        for (long mark = 10000; mark <= 10000000; mark *= 10)
            if (before < mark && data.people >= mark && data.mostPeople < mark)
                Chronicle("event", CountPeople(mark) + " people", "They counted themselves, lost count, and counted again: they are now more than " +
                                                                  CountPeople(mark) + ".");
        data.mostPeople = System.Math.Max(data.mostPeople, data.people);
        _journal?.ShowLatest();
    }

    /// <summary>
    /// The share of the people their wars take this year: more against a large or warlike enemy, less for a people that
    /// is hard to beat (Nature.weakness). Each war keeps count of its dead (Diplomacy).
    /// </summary>
    private float WarYear(long people)
    {
        List<KeyValuePair<Civilisation, float>> wars = new List<KeyValuePair<Civilisation, float>>();
        float total = 0f;
        foreach (Civilisation enemy in AllCivilisations())
        {
            if (enemy == this || enemy.done || !Diplomacy.AtWar(this, enemy))
                continue;
            float number = Mathf.Clamp(Mathf.Sqrt((float)((double)enemy.People / System.Math.Max(1, people))), 0.5f, 2f);
            float share = _warDeaths * number * Mathf.Lerp(0.5f, 1.5f, enemy.Warlike / 100f) * Nature.weakness;
            wars.Add(new KeyValuePair<Civilisation, float>(enemy, share));
            total += share;
        }
        // A people almost gone hides more than it fights.
        if (total <= 0f || people <= FewestPeople)
            return 0f;
        float kept = Mathf.Min(1f, _mostWarDeaths / total);
        foreach (KeyValuePair<Civilisation, float> war in wars)
            Diplomacy.Instance?.CountDead(this, war.Key, people * (double)(war.Value * kept));
        return total * kept;
    }

    /// <summary>Called by Territory: they fought another people for a land, and won or lost.</summary>
    public void Battle(Civilisation enemy, bool won)
    {
        if (done)
            return;
        long lost = LosePeople(won ? _battleDeaths.x : _battleDeaths.y);
        Diplomacy.Instance?.CountDead(this, enemy, lost);
    }

    /// <summary>A share of the people dies. Returns how many.</summary>
    private long LosePeople(float share)
    {
        long before = People;
        data.people = System.Math.Max(FewestPeople, before - (long)(before * (double)Mathf.Clamp01(share)));
        _journal?.ShowLatest();
        return System.Math.Max(0, before - data.people);
    }

    /// <summary>What an unprotected disaster costs in lives, in a sentence for the journal.</summary>
    private string DisasterDeaths(string disaster, float harder)
    {
        if (!Deadly.TryGetValue(disaster, out float share))
            return "";
        long lost = LosePeople(Mathf.Min(0.5f, share * harder * LawShelter(disaster)));
        return lost > 0 ? " About " + CountPeople(lost) + " people died." : "";
    }

    // ---------------------------------------------------------------- Epidemics

    /// <summary>True while a sickness spreads among them year after year.</summary>
    public bool InEpidemic => !done && data.epidemicSince > 0;

    /// <summary>True if they have a law for their dead: a plague then ends with the year it came.</summary>
    public bool HasGraveyard => Laws.Find(StateOf(Laws.Graves)?.law) != null;

    /// <summary>
    /// A plague struck them and nothing they know protects them. Without a graveyard it becomes an epidemic. Returns
    /// what happens to their dead, for the journal. dead: how many it has taken already; length: how long it lasts, beside one
    /// born at home; cause: where it comes from, for the message.
    /// </summary>
    private string StartEpidemic(int year, long dead, float length = 1f, string cause = null)
    {
        if (HasGraveyard)
            return " They buried their dead in the graveyard, and the sickness stayed there with them.";
        data.epidemicSince = Mathf.Max(1, year);
        data.epidemicUntil = year + Mathf.Max(3, Mathf.RoundToInt(Random.Range(_epidemicYears.x, _epidemicYears.y + 1) * length));
        data.epidemicDead = dead;
        string cure = EpidemicCure();
        Notify(DisplayName + " : " + (cause != null ? "the plague, " + cause + "! T" : "t") + "hey have no graveyard, and the sickness spreads from their dead. It could take them all. " + cure);
        return " They have no graveyard: the dead lie in the streets, and the sickness spreads from them. " + cure;
    }

    private string EpidemicCure()
    {
        return "Only a graveyard or medicine would stop it. " + Hint(Laws.All.Find(s => s.id == Laws.Graves));
    }

    /// <summary>A year of epidemic: it kills more each year until a graveyard, a remedy or time ends it, or nobody is left.</summary>
    private void UpdateEpidemic(int year)
    {
        if (!InEpidemic)
            return;
        string protector = Disasters.Protector(Disasters.All.Find(d => d.id == "plague"), data);
        if (HasGraveyard || protector != null || year >= data.epidemicUntil)
        {
            EndEpidemic(HasGraveyard ? "They buried their dead at last, and the sickness went into the ground with them."
                : protector != null ? "Their " + protector + " found the remedy, and the sick got up again."
                : "One spring, nobody new fell ill. They still have no graveyard, and the next sickness will find them the same.");
            return;
        }
        int years = year - data.epidemicSince;
        if (years <= 0)
            return;
        float share = Mathf.Min(_epidemicDeaths.z, _epidemicDeaths.x + _epidemicDeaths.y * (years - 1)) * LawShelter("plague") *
                      (1f + _harderOnDeadLand * (1f - LandHealth));
        long before = People, lost = System.Math.Min(before, (long)System.Math.Ceiling(before * (double)Mathf.Clamp01(share)));
        _growth -= share;
        if (before - lost <= FewestPeople)
        {
            // Too few are left to bury each other.
            data.epidemicDead += before;
            data.epidemicSince = 0;
            data.wipedOut = true;
            Debug.Log("[Epidemics] " + DisplayName + ", year " + year + ": nobody left after " + years + " years.");
            CloseCiv("epidemic");
            return;
        }
        data.people = before - lost;
        data.epidemicDead += lost;
        if (years % _epidemicNews == 0)
            Notify(DisplayName + " : the epidemic has taken about " + CountPeople(data.epidemicDead) + " people, and " +
                   CountPeople(data.people) + " are left. " + EpidemicCure());
        Diplomacy.Instance?.Flee(this);
        _journal?.ShowLatest();
    }

    private void EndEpidemic(string why)
    {
        int years = Mathf.Max(1, Player.Instance.turn - data.epidemicSince);
        string toll = data.epidemicDead <= 0 ? "" : " It took about " + CountPeople(data.epidemicDead) + " people in " + years +
                                                    (years == 1 ? " year." : " years.");
        data.epidemicSince = 0;
        // They fear its return from now on.
        data.lastPlagueYear = Mathf.Max(1, Player.Instance.turn);
        Notify(DisplayName + " : the epidemic is over." + toll);
        _journal?.Add("disaster", "The end of the epidemic", why + toll);
        Debug.Log("[Epidemics] " + DisplayName + ", year " + Player.Instance.turn + ": over." + toll);
    }

    /// <summary>The people of a land taken from another civilisation are theirs now.</summary>
    private void TakePeopleOf(Civilisation holder)
    {
        if (holder.done)
            return;
        long moved = System.Math.Min(holder.People / (holder.LandCount() + 1), holder.People - FewestPeople);
        if (moved <= 0)
            return;
        holder.data.people -= moved;
        data.people = People + moved;
    }

    /// <summary>How many they are, and where it is going.</summary>
    public string DescribePeople()
    {
        return done ? "" : "<b>" + CountPeople(People) + "</b> people, " +
                           (PeopleTrend > 0 ? "more every year" : PeopleTrend < 0 ? "fewer every year" : "about as many as last year") +
                           (InEpidemic ? ". <b>An epidemic is spreading</b>, and they have no graveyard" : "");
    }

    /// <summary>A number of people, easy to read: 940, 12,400, 1.3 million.</summary>
    public static string CountPeople(long people)
    {
        if (people >= 1000000)
            return (people / 1000000d).ToString("0.#", CultureInfo.InvariantCulture) + " million";
        return (people >= 10000 ? people / 100 * 100 : people).ToString("#,0", CultureInfo.InvariantCulture);
    }
}
