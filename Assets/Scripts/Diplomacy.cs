using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Expeditions, alliances and wars. A civilisation that knows how to cross the sea (navigation, its ships)
/// or the sky (aeronautic) sends an expedition to another civilisation every so often; what comes of it
/// follows its leanings:
/// - its ideas weigh on each choice (Concepts): greed and pride towards war, altruism and hope towards alliances;
/// - a high conquest sends them more often, and declares war;
/// - a high social life, or close values, offers an alliance, which the other accepts unless it is warlike;
/// - otherwise the explorers just meet the other people.
/// Allies never take each other's lands. At war, a civilisation that can cross the sea can conquer its
/// enemy's lands anywhere, not only along its borders (see Territory). A war ends once neither side is
/// warlike any more and it has lasted long enough. A civilisation that conquers another's land without
/// an expedition starts a war too.
/// The player can end both, from the Relations window: a people that trusts them enough asks its enemy for
/// peace (followed by a truce) or leaves an alliance, and trusts them a little less for it.
/// A people that trusts the player enough also sends envoys with three words of theirs (EnvoyWindow, Deliver).
/// The expeditions travel across the map (Travellers.cs), and alliances and wars are drawn as lines between the cities.
/// </summary>
[RequireComponent(typeof(Territory))]
public partial class Diplomacy : MonoBehaviour
{
    public static Diplomacy Instance { get; private set; }

    [Tooltip("Technologies that let a civilisation send expeditions: ships, or flight.")]
    public string[] expeditionTechs = { "navigation", "aeronautic" };
    [Tooltip("Years between two expeditions of a civilisation, min and max.")]
    public Vector2Int yearsBetweenExpeditions = new Vector2Int(40, 75);
    [Tooltip("How much longer between two caravans, for peoples that only travel on foot (they know herding or roads).")]
    [Min(1f)] public float caravanYears = 1.6f;
    [Tooltip("How many times more often a people of high conquest sends expeditions, at a conquest just high, and at 100.")]
    public Vector2 conquestExpeditions = new Vector2(1.6f, 3f);
    [Tooltip("How much faster travellers on foot go once their people knows the word \"road\".")]
    [Min(1f)] public float roadPace = 1.6f;
    [Tooltip("Shortest war, in years.")]
    [Min(0)] public int minWarYears = 30;
    [Tooltip("A social life from this value on offers an alliance.")]
    [Range(0f, 100f)] public float friendlySocial = 50f;
    [Tooltip("Values closer than this (sum of the four gaps) also make an alliance likely.")]
    public float closeValues = 60f;
    [Header("Asked by the player")]
    [Tooltip("The trust a people needs in the player to ask for peace or leave an alliance when told to. A warlike " +
             "enemy needs as much to lay down its arms.")]
    [Range(0f, 100f)] public float trustToAsk = 50f;
    [Tooltip("Trust the people loses in the player for it.")]
    [Min(0f)] public float peaceCost = 5f;
    [Min(0f)] public float breakCost = 5f;
    [Tooltip("Years without war between two peoples after a peace the player asked for.")]
    [Min(0)] public int truceYears = 25;
    [Tooltip("Years before two peoples may be allies again after the player had one leave.")]
    [Min(0)] public int estrangedYears = 25;
    [Tooltip("The trust a people needs in the player to send an envoy with their words.")]
    [Range(0f, 100f)] public float envoyTrust = 30f;
    [Tooltip("Years before the same people sends another envoy.")]
    [Min(0)] public int yearsBetweenEnvoys = 12;
    [Tooltip("The trust a people needs in the player to send an expedition when told to.")]
    [Range(0f, 100f)] public float expeditionTrust = 30f;
    [Tooltip("Years before the player can have the same people send another expedition (those they send themselves " +
             "don't count).")]
    [Min(0)] public int yearsBetweenSent = 15;
    [Tooltip("Chance that explorers sent by the player find old ruins, when there are some they can reach.")]
    [Range(0f, 1f)] public float exploreLuck = 0.5f;
    [Tooltip("From this tone on (social life minus conquest of the whole sentence), a message is kind.")]
    public float kindTone = 10f;
    [Tooltip("Under this tone, a message is harsh.")]
    public float harshTone = -6f;
    [Tooltip("A message this kind makes even a warlike people accept peace.")]
    public float movingTone = 24f;
    [Tooltip("How much of the words' values moves the people that hears them.")]
    [Range(0f, 1f)] public float messageImpact = 0.25f;
    [Tooltip("Words two peoples teach each other when they become allies, if they know some the other doesn't.")]
    [Min(0)] public int allianceWords = 2;
    private static readonly Color AllianceColour = new Color(0.30f, 0.62f, 0.38f, 0.9f);
    private static readonly Color WarColour = new Color(0.62f, 0.13f, 0.15f, 0.95f);

    private readonly Dictionary<Civilisation, int> _nextExpedition = new Dictionary<Civilisation, int>();
    /// <summary>Years a warlike people gained on its next expedition.</summary>
    private readonly Dictionary<Civilisation, float> _hurry = new Dictionary<Civilisation, float>();
    private int _lastYear = -1;
    private readonly Dictionary<string, int> _warStarted = new Dictionary<string, int>();
    /// <summary>How many a people lost in its war with another, by DeadKey.</summary>
    private readonly Dictionary<string, int> _warDead = new Dictionary<string, int>();
    // The year each truce ends, and the year from which former allies may be friends again.
    private readonly Dictionary<string, int> _truces = new Dictionary<string, int>();
    private readonly Dictionary<string, int> _estranged = new Dictionary<string, int>();
    private readonly Dictionary<string, PlanetLine> _lines = new Dictionary<string, PlanetLine>();
    private RectTransform _layer;
    private Territory _territory;

    private void Awake()
    {
        Instance = this;
        _territory = GetComponent<Territory>();
        GameSave.State saved = GameSave.Loaded;
        if (saved == null)
            return;
        Read(saved.wars, saved.warYears, _warStarted);
        Read(saved.warDead, saved.warDeadCounts, _warDead);
        Read(saved.truces, saved.truceYears, _truces);
        Read(saved.estranged, saved.estrangedYears, _estranged);
        Read(saved.meetings, saved.meetingYears, _lastMeeting);
    }

    private static void Read(List<string> keys, List<int> years, Dictionary<string, int> into)
    {
        // Older saves have no truces.
        if (keys == null || years == null)
            return;
        for (int i = 0; i < keys.Count && i < years.Count; i++)
            into[keys[i]] = years[i];
    }

    private static void Write(Dictionary<string, int> from, List<string> keys, List<int> years)
    {
        foreach (KeyValuePair<string, int> pair in from)
        {
            keys.Add(pair.Key);
            years.Add(pair.Value);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Writes when each war began and each truce ends (who is at war is in each people's own data).</summary>
    public void Save(GameSave.State state)
    {
        Write(_warStarted, state.wars, state.warYears);
        Write(_warDead, state.warDead, state.warDeadCounts);
        Write(_truces, state.truces, state.truceYears);
        Write(_estranged, state.estranged, state.estrangedYears);
        SaveNomads(state);
    }

    // ---------------------------------------------------------------- Relations

    public static bool AreAllies(Civilisation a, Civilisation b)
    {
        return a != null && b != null && a.data.allies != null && a.data.allies.Contains(b.name);
    }

    public static bool AtWar(Civilisation a, Civilisation b)
    {
        return a != null && b != null && a.data.enemies != null && a.data.enemies.Contains(b.name);
    }

    /// <summary>Years left before a and b may go to war again (0 when there is no truce).</summary>
    public int TruceLeft(Civilisation a, Civilisation b)
    {
        return a != null && b != null && _truces.TryGetValue(Key(a, b), out int end) ? Mathf.Max(0, end - Year) : 0;
    }

    /// <summary>How long a and b have been at war.</summary>
    public int WarYears(Civilisation a, Civilisation b)
    {
        return _warStarted.TryGetValue(Key(a, b), out int started) ? Mathf.Max(0, Year - started) : 0;
    }

    /// <summary>How many civ lost in its war with enemy, since it began.</summary>
    public int WarDead(Civilisation civ, Civilisation enemy)
    {
        return _warDead.TryGetValue(DeadKey(civ, enemy), out int dead) ? dead : 0;
    }

    /// <summary>Some of civ's people died fighting enemy. Only wars are counted, not a raid that led to none.</summary>
    public void CountDead(Civilisation civ, Civilisation enemy, double dead)
    {
        if (AtWar(civ, enemy))
            // Small numbers count now and then, as in the population.
            _warDead[DeadKey(civ, enemy)] = (int)System.Math.Min(int.MaxValue, WarDead(civ, enemy) + System.Math.Floor(dead + Random.value));
    }

    private static string DeadKey(Civilisation civ, Civilisation enemy) => civ.name + ">" + enemy.name;

    /// <summary>What the war cost civ, in a sentence, or nothing.</summary>
    private string CostOfWar(Civilisation civ, Civilisation enemy)
    {
        int dead = WarDead(civ, enemy);
        return dead > 0 ? " The war took about " + Civilisation.CountPeople(dead) + " of their people." : "";
    }

    private bool Estranged(Civilisation a, Civilisation b)
    {
        return _estranged.TryGetValue(Key(a, b), out int end) && Year < end;
    }

    /// <summary>Why a wouldn't ask b for peace if the player told it to, or why b would refuse; null if they agree.</summary>
    public string WhyNoPeace(Civilisation a, Civilisation b)
    {
        if (a.Trust < trustToAsk)
            return NeedsTrust(a);
        if (b.Warlike >= _territory.highValue && b.Trust < trustToAsk)
            return "The " + b.DisplayName + " people is too warlike to accept: calm its conquest, or earn its trust (" +
                   Mathf.RoundToInt(trustToAsk) + ").";
        return null;
    }

    /// <summary>Why a wouldn't leave its alliance if the player told it to; null if it would.</summary>
    public string WhyNoBreak(Civilisation a)
    {
        return a.Trust < trustToAsk ? NeedsTrust(a) : null;
    }

    private string NeedsTrust(Civilisation civ)
    {
        return "They don't trust you enough to listen (" + Mathf.FloorToInt(civ.Trust) + " of " +
               Mathf.RoundToInt(trustToAsk) + ").";
    }

    /// <summary>The player has a ask b for peace. False if one of them refuses.</summary>
    public bool AskPeace(Civilisation a, Civilisation b)
    {
        if (!AtWar(a, b) || a.done || b.done || WhyNoPeace(a, b) != null)
            return false;
        _truces[Key(a, b)] = Year + truceYears;
        string truce = " Both swore to a truce of " + truceYears + " years.";
        MakePeace(a, b,
            "On your advice, they offered peace to the " + b.DisplayName + " people, who accepted." + truce,
            "The " + a.DisplayName + " people offered them peace, and they accepted." + truce);
        a.LoseTrust(peaceCost);
        return true;
    }

    /// <summary>The player has a leave its alliance with b. False if it refuses.</summary>
    public bool BreakAlliance(Civilisation a, Civilisation b)
    {
        if (!AreAllies(a, b) || a.done || b.done || WhyNoBreak(a) != null)
            return false;
        EndAlliance(a, b, "On your advice, they left their alliance with the " + b.DisplayName + " people.",
            "The " + a.DisplayName + " people turned their back on the alliance.");
        a.LoseTrust(breakCost);
        return true;
    }

    private void EndAlliance(Civilisation a, Civilisation b, string whyA, string whyB)
    {
        a.data.allies?.Remove(b.name);
        b.data.allies?.Remove(a.name);
        _estranged[Key(a, b)] = Year + estrangedYears;
        Notifications.Instance.AddText(a.DisplayName + " and " + b.DisplayName + " are no longer allies.");
        a.Chronicle("alliance", "Alliance with " + b.DisplayName + " broken",
            whyA + Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.Break)));
        b.Chronicle("alliance", "Alliance with " + a.DisplayName + " broken",
            whyB + Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.Break)));
        Debug.Log("[Diplomacy] " + a.DisplayName + " and " + b.DisplayName + " are no longer allies.");
    }

    /// <summary>True if the civilisation knows how to cross the sea or the sky.</summary>
    public bool CanSendExpeditions(Civilisation civ)
    {
        foreach (string techName in expeditionTechs)
        {
            JsonParser.Technos tech = civ.data.TechnologyTree.Find(x => x.name == techName);
            if (tech != null && tech.learned)
                return true;
        }
        return false;
    }

    /// <summary>Starts a war between a and b (ending any alliance), announced with why.</summary>
    public void DeclareWar(Civilisation a, Civilisation b, string why)
    {
        if (a == null || b == null || AtWar(a, b) || TruceLeft(a, b) > 0)
            return;
        SetRelation(a, b, false);
        _warStarted[Key(a, b)] = Year;
        _warDead.Remove(DeadKey(a, b));
        _warDead.Remove(DeadKey(b, a));
        Notifications.Instance.AddText(a.DisplayName + " declares war on " + b.DisplayName + "!");
        Sfx.Play(Sfx.Kind.War);
        a.Chronicle("war", "War with " + b.DisplayName,
            why + Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.War)));
        b.Chronicle("war", "War with " + a.DisplayName,
            "The " + a.DisplayName + " people declared war on them." +
            Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.War)));
        Debug.Log("[Diplomacy] " + a.DisplayName + " declares war on " + b.DisplayName + ".");
    }

    private void MakeAlliance(Civilisation a, Civilisation b, string whyA = null, string whyB = null)
    {
        SetRelation(a, b, true);
        Achievements.Add(Achievements.Friends);
        Notifications.Instance.AddText(a.DisplayName + " and " + b.DisplayName + " become allies.");
        a.Chronicle("alliance", "Alliance with " + b.DisplayName,
            (whyA ?? "Their expedition reached the " + b.DisplayName + " people, who accepted their friendship.") +
            " Allies never take each other's lands." +
            Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.Alliance)));
        b.Chronicle("alliance", "Alliance with " + a.DisplayName,
            (whyB ?? "An expedition of the " + a.DisplayName + " people came in friendship, and they became allies.") +
            Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.Alliance)));
        Debug.Log("[Diplomacy] " + a.DisplayName + " and " + b.DisplayName + " become allies.");
        // Friends talk: each learns words of the other. BorrowWord tells of them.
        for (int i = 0; i < allianceWords; i++)
        {
            a.BorrowWord(b, "The " + b.DisplayName + " people taught it to them when they became allies.");
            b.BorrowWord(a, "The " + a.DisplayName + " people taught it to them when they became allies.");
        }
    }

    private void MakePeace(Civilisation a, Civilisation b, string textA, string textB)
    {
        a.data.enemies?.Remove(b.name);
        b.data.enemies?.Remove(a.name);
        _warStarted.Remove(Key(a, b));
        textA += CostOfWar(a, b);
        textB += CostOfWar(b, a);
        _warDead.Remove(DeadKey(a, b));
        _warDead.Remove(DeadKey(b, a));
        Notifications.Instance.AddText(a.DisplayName + " and " + b.DisplayName + " make peace.");
        a.Chronicle("peace", "Peace with " + b.DisplayName,
            textA + Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.Peace)));
        b.Chronicle("peace", "Peace with " + a.DisplayName,
            textB + Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.Peace)));
        Debug.Log("[Diplomacy] " + a.DisplayName + " and " + b.DisplayName + " make peace.");
    }

    /// <summary>Sets a and b as allies (alliance true) or enemies, on both sides.</summary>
    private static void SetRelation(Civilisation a, Civilisation b, bool alliance)
    {
        foreach ((Civilisation one, Civilisation other) in new[] { (a, b), (b, a) })
        {
            if (one.data.allies == null) one.data.allies = new List<string>();
            if (one.data.enemies == null) one.data.enemies = new List<string>();
            one.data.allies.Remove(other.name);
            one.data.enemies.Remove(other.name);
            (alliance ? one.data.allies : one.data.enemies).Add(other.name);
        }
    }

    /// <summary>For the chronicler: who they are allied with and at war with, or null.</summary>
    public static string Describe(Civilisation civ)
    {
        List<string> allies = Names(civ.data.allies);
        List<string> enemies = Names(civ.data.enemies);
        if (allies.Count == 0 && enemies.Count == 0)
            return null;
        string text = "";
        if (allies.Count > 0)
            text += "Allied with " + CivilisationJournal.JoinAnd(allies) + ". ";
        if (enemies.Count > 0)
            text += "At war with " + CivilisationJournal.JoinAnd(enemies) + ".";
        return text.Trim();
    }

    private static List<string> Names(List<string> objectNames)
    {
        List<string> names = new List<string>();
        if (objectNames == null)
            return names;
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (objectNames.Contains(civ.name))
                names.Add(civ.DisplayName);
        return names;
    }

    private static string Key(Civilisation a, Civilisation b)
    {
        return string.CompareOrdinal(a.name, b.name) < 0 ? a.name + "|" + b.name : b.name + "|" + a.name;
    }

    private static int Year => Player.Instance != null ? Player.Instance.turn : 0;

    // ---------------------------------------------------------------- Expeditions

    private void Update()
    {
        if (Player.Instance == null || !_territory.Ready)
            return;
        Civilisation[] civs = FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Civilisation civ in civs)
        {
            if (civ.done)
                continue;
            bool ships = CanSendExpeditions(civ);
            if (!ships && !WalksFar(civ))
                continue;
            // While conquest is high, the wait for the next one goes by faster.
            if (Year > _lastYear && _lastYear >= 0 && _nextExpedition.ContainsKey(civ) && civ.Warlike >= _territory.highValue)
                _hurry[civ] = (_hurry.TryGetValue(civ, out float hurry) ? hurry : 0f) + (Year - _lastYear) *
                    (Mathf.Lerp(conquestExpeditions.x, conquestExpeditions.y, Mathf.InverseLerp(_territory.highValue, 100f, civ.Warlike)) - 1f);
            if (!_nextExpedition.TryGetValue(civ, out int next))
            {
                // The first expedition leaves soon after they learn how.
                _nextExpedition[civ] = Year + Random.Range(2, 6);
                continue;
            }
            if (Year + (_hurry.TryGetValue(civ, out float gained) ? gained : 0f) < next)
                continue;
            _hurry.Remove(civ);
            _nextExpedition[civ] = Year + Mathf.Max(1, Mathf.RoundToInt(
                Random.Range(yearsBetweenExpeditions.x, yearsBetweenExpeditions.y + 1) * civ.Nature.travelYears *
                (ships ? 1f : caravanYears)));
            Launch(civ, civs, ships);
        }
        _lastYear = Year;
        EndWars(civs);
        MoveExpeditions();
        DrawRelations(civs);
    }

    private void Launch(Civilisation from, Civilisation[] civs, bool ships)
    {
        // Without ships or wings, only those they can walk to.
        if (!ships)
            civs = System.Array.FindAll(civs, x => x != from && _territory.SameLand(from, x));
        // Peoples they have no ties with yet come first, then the others.
        List<Civilisation> unknown = new List<Civilisation>();
        List<Civilisation> known = new List<Civilisation>();
        foreach (Civilisation civ in civs)
        {
            if (civ == from || civ.done)
                continue;
            (AreAllies(from, civ) || AtWar(from, civ) ? known : unknown).Add(civ);
        }
        List<Civilisation> pool = unknown.Count > 0 ? unknown : known;
        // Now and then (or when there is no one else), the ruins of a fallen people.
        List<Civilisation> ruins = new List<Civilisation>();
        foreach (Civilisation civ in civs)
            if (civ != from && civ.done)
                ruins.Add(civ);
        if (ruins.Count > 0 && (pool.Count == 0 || Random.value < 0.3f))
            pool = ruins;
        if (pool.Count == 0)
            return;
        // The map shows it leave: no message.
        Visit(from, pool[Random.Range(0, pool.Count)]);
    }

    /// <summary>Why the player can't have a people send an expedition now, or null if it can.</summary>
    public string WhyNoExpedition(Civilisation from)
    {
        if (from.Trust < expeditionTrust)
            return "They trust you too little to leave home for you (" + Mathf.FloorToInt(from.Trust) + " of " +
                   Mathf.RoundToInt(expeditionTrust) + ").";
        int wait = from.data.nextExpeditionYear - Year;
        return wait > 0 ? "Their next expedition will be ready in " + wait + (wait == 1 ? " year." : " years.") : null;
    }

    /// <summary>Whether a people knows how to get to another: with ships or wings, or with herds or roads on the same land.</summary>
    public bool CanReach(Civilisation from, Civilisation to)
    {
        return CanSendExpeditions(from) || (WalksFar(from) && _territory.SameLand(from, to));
    }

    /// <summary>On foot, herds or roads take a people anywhere on its land; without them it stays near its city.</summary>
    public static bool WalksFar(Civilisation civ)
    {
        return Knows(civ, "herding") || KnowsRoads(civ);
    }

    private static bool KnowsRoads(Civilisation civ)
    {
        return civ.data.TechnologyTree.Exists(x => x.words.objects.Exists(w => w.name == "road" && w.useable));
    }

    /// <summary>The player has a people visit another, or the ruins of a fallen one. False if it can't.</summary>
    public bool SendExpedition(Civilisation from, Civilisation to)
    {
        if (from.done || WhyNoExpedition(from) != null || !CanReach(from, to))
            return false;
        from.data.nextExpeditionYear = Year + yearsBetweenSent;
        bool ships = CanSendExpeditions(from);
        Notifications.Instance.AddText(from.DisplayName + " sends " + (ships || !Knows(from, "herding") ? "an expedition" : "a caravan") +
                                       " to " + to.DisplayName + ".");
        Visit(from, to);
        return true;
    }

    /// <summary>The player has a people explore the world, where old ruins may be hidden. False if it can't.</summary>
    public bool SendExplorers(Civilisation from)
    {
        if (from.done || WhyNoExpedition(from) != null || !_territory.SendExplorers(from, exploreLuck))
            return false;
        from.data.nextExpeditionYear = Year + yearsBetweenSent;
        Notifications.Instance.AddText(from.DisplayName + " sends explorers into the unknown.");
        return true;
    }

    private void Visit(Civilisation from, Civilisation to)
    {
        Depart(new Expedition { from = from, to = to, purpose = "to " + to.DisplayName, returns = true,
            arrive = () => Arrive(from, to) }, _territory.WayTo(from, _territory.CityAt(to)));
    }

    // ---------------------------------------------------------------- Envoys

    private static bool Knows(Civilisation civ, string techName)
    {
        return civ.data.TechnologyTree.Exists(x => x.name == techName && x.learned);
    }

    /// <summary>What three words (subject, verb, object) are worth together, as in a sentence of the player.</summary>
    public static Vector4 MessageOf(JsonParser.Word[] words)
    {
        return Vector4.Scale(words[1].value + words[2].value, words[0].value);
    }

    /// <summary>How kind a message is: what it says of living together, less what it says of taking.</summary>
    public static float Tone(Vector4 meaning)
    {
        return meaning.y - meaning.w;
    }

    public static string DescribeTone(float tone)
    {
        if (Instance == null)
            return "";
        return tone >= Instance.movingTone ? "It would move a stone to tears."
            : tone >= Instance.kindTone ? "It sounds kind."
            : tone > Instance.harshTone ? "It could mean anything."
            : tone > Instance.harshTone * 2.5f ? "It sounds harsh." : "It sounds like a declaration of war.";
    }

    /// <summary>Why a people can't send an envoy now, or null if it can.</summary>
    public string WhyNoEnvoy(Civilisation from)
    {
        if (from.Trust < envoyTrust)
            return "They trust you too little to carry your words (" + Mathf.FloorToInt(from.Trust) + " of " +
                   Mathf.RoundToInt(envoyTrust) + ").";
        int wait = from.data.nextEnvoyYear - Year;
        return wait > 0 ? "Their next envoy will be ready in " + wait + (wait == 1 ? " year." : " years.") : null;
    }

    /// <summary>Sends an envoy with three words. False if they can't.</summary>
    public bool SendEnvoy(Civilisation from, Civilisation to, JsonParser.Word[] words)
    {
        if (from.done || to.done || words[0] == null || words[1] == null || words[2] == null || WhyNoEnvoy(from) != null)
            return false;
        from.data.nextEnvoyYear = Year + yearsBetweenEnvoys;
        string message = words[0].name + " " + words[1].name + " " + words[2].name;
        Notifications.Instance.AddText(from.DisplayName + " sends an envoy to " + to.DisplayName + ": \"" + message + "\".");
        Vector4 meaning = MessageOf(words);
        Depart(new Expedition { from = from, to = to, purpose = "envoy to " + to.DisplayName, pace = 2f, isEnvoy = true,
            arrive = () => Deliver(from, to, message, meaning) }, "bird");
        return true;
    }

    /// <summary>
    /// The message is heard: it moves the people a little, then a kind one can bring peace or an alliance, a harsh
    /// one war or the end of an alliance, and an unclear one puzzles everybody.
    /// </summary>
    private void Deliver(Civilisation from, Civilisation to, string message, Vector4 meaning)
    {
        if (from.done || to.done)
        {
            Notifications.Instance.AddText("The envoy of " + from.DisplayName + " finds no one to talk to.");
            return;
        }
        float tone = Tone(meaning), high = _territory.highValue;
        string shift = to.SwayBy(meaning * messageImpact);
        string answer;
        System.Action then = null;
        if (tone >= kindTone)
        {
            if (AtWar(from, to))
            {
                if (to.Warlike < high || tone >= movingTone)
                {
                    answer = "Put the swords away. Someone said something nice.";
                    _truces[Key(from, to)] = Year + truceYears;
                    string truce = " Both swore to a truce of " + truceYears + " years.";
                    then = () => MakePeace(from, to,
                        "Their envoy said \"" + message + "\", and the " + to.DisplayName + " people laid down its arms." + truce,
                        "An envoy of the " + from.DisplayName + " people said \"" + message + "\", and they laid down their arms." + truce);
                }
                else
                    answer = "Lovely words. We will put them on your tombstone.";
            }
            else if (AreAllies(from, to))
                answer = "We were just talking about you! Only good things.";
            else if (Estranged(from, to))
                answer = "We remember what you did. But it was nicely said.";
            else if (to.Warlike >= high)
                answer = "Is this a trick? It sounds like a trick.";
            else if (!CanSendExpeditions(from) && !CanSendExpeditions(to) && !_territory.SameLand(from, to))
                answer = "You seem kind. A pity you live so far away. Build a ship!";
            else if (to.Friendly < friendlySocial)
                answer = "That is kind. We are shy. Write again.";
            else
            {
                answer = "At last, a friend with good manners!";
                then = () => MakeAlliance(from, to, "Their envoy said \"" + message + "\" to the " + to.DisplayName +
                                                    " people, who accepted their friendship.",
                    "An envoy of the " + from.DisplayName + " people said \"" + message + "\", and they became allies.");
            }
        }
        else if (tone <= harshTone)
        {
            if (AtWar(from, to))
                answer = "We heard you the first time. We have catapults, you know.";
            else if (AreAllies(from, to))
            {
                answer = "And we lent you our best goat!";
                then = () => EndAlliance(from, to,
                    "Their envoy said \"" + message + "\" to the " + to.DisplayName + " people, who left the alliance.",
                    "An envoy of the " + from.DisplayName + " people said \"" + message + "\". They left the alliance.");
            }
            else if (TruceLeft(from, to) > 0)
                answer = "You are lucky that we swore an oath.";
            else if (to.Warlike >= high - 15f)
            {
                answer = "So be it. Somebody wake the generals!";
                then = () => DeclareWar(to, from, "An envoy of the " + from.DisplayName + " people came to say \"" +
                                                  message + "\", and they took offence.");
            }
            else
                answer = "How rude! We fed your envoy, and this is what we get.";
        }
        else
        {
            string[] puzzled =
            {
                "We read it upside down as well. It did not help.",
                "Our wisest elder says that it is probably about cheese.",
                "Thank you? We think? Please send a longer one.",
                "We hung it on the wall. People like it."
            };
            answer = puzzled[Random.Range(0, puzzled.Length)];
        }
        Notifications.Instance.AddText(to.DisplayName + " : \"" + answer + "\"");
        from.Chronicle("envoy", "Envoy to " + to.DisplayName,
            "Their envoy said \"" + message + "\". The answer: \"" + answer + "\"");
        to.Chronicle("envoy", "Envoy from " + from.DisplayName,
            "An envoy of the " + from.DisplayName + " people said \"" + message + "\". They answered: \"" + answer + "\"" +
            Civilisation.MovedSentence(shift));
        Debug.Log("[Diplomacy] Envoy of " + from.DisplayName + " to " + to.DisplayName + ": " + message + " (tone " + tone + ").");
        then?.Invoke();
    }

    /// <summary>What the expedition leads to, from both peoples' leanings.</summary>
    private void Arrive(Civilisation from, Civilisation to)
    {
        if (from.done)
            return;
        // The ruins of a fallen people: the explorers may find one of its words.
        if (to.done)
        {
            Notifications.Instance.AddText(from.DisplayName + " explores the ruins of " + to.DisplayName + ".");
            from.Sway(Civilisation.Encounter.Ruins);
            from.ExploreRuins(to);
            _territory.VisitFallen(from, to);
            return;
        }
        if (CompareLegends(from, to))
            return;
        Vector4 mine = from.Values, theirs = to.Values;
        float high = _territory.highValue;
        bool hostile = from.Warlike >= high && from.Warlike >= from.Friendly;
        // A truce is kept, even by the warlike: they only visit.
        if (hostile && TruceLeft(from, to) <= 0)
        {
            if (!AtWar(from, to))
                DeclareWar(from, to, AreAllies(from, to)
                    ? "Their warlords turned on their allies, the " + to.DisplayName + " people."
                    : "Their expedition reached the " + to.DisplayName + " people, and came back wanting their lands.");
            return;
        }
        if (AreAllies(from, to) || AtWar(from, to))
            return;
        float gap = Mathf.Abs(mine.x - theirs.x) + Mathf.Abs(mine.y - theirs.y) +
                    Mathf.Abs(mine.z - theirs.z) + Mathf.Abs(mine.w - theirs.w);
        // A people that shuns others isn't drawn to them by likeness alone.
        if (!hostile && (from.Friendly >= friendlySocial || gap - from.Nature.friendship * 2f <= closeValues))
        {
            if (to.Warlike < high && to.Nature.friendship > -20f && !Estranged(from, to))
            {
                MakeAlliance(from, to);
            }
            else
            {
                Notifications.Instance.AddText(to.DisplayName + " turns away the envoys of " + from.DisplayName + ".");
                from.Chronicle("expedition", "Envoys turned away",
                    "Their expedition offered friendship to the " + to.DisplayName + " people, " +
                    (to.Warlike >= high ? "a warlike people " : "") + "who sent the envoys back." +
                    (Estranged(from, to) ? " The broken alliance is still remembered." : ""));
            }
            return;
        }
        from.Chronicle("expedition", "Expedition to " + to.DisplayName,
            "Their explorers reached the " + to.DisplayName + " people and came back with stories of them." +
            Civilisation.MovedSentence(from.Sway(Civilisation.Encounter.Expedition)));
        to.Chronicle("expedition", "Visitors from " + from.DisplayName,
            "Explorers of the " + from.DisplayName + " people came to their shores." +
            Civilisation.MovedSentence(to.Sway(Civilisation.Encounter.Expedition)));
    }

    /// <summary>Wars end once they have lasted long enough and neither side is warlike any more.</summary>
    private void EndWars(Civilisation[] civs)
    {
        float high = _territory.highValue;
        for (int i = 0; i < civs.Length; i++)
        {
            for (int j = i + 1; j < civs.Length; j++)
            {
                Civilisation a = civs[i], b = civs[j];
                if (!AtWar(a, b))
                    continue;
                if (!_warStarted.TryGetValue(Key(a, b), out int started))
                    _warStarted[Key(a, b)] = started = Year;
                bool warlike = (!a.done && a.Warlike >= high) || (!b.done && b.Warlike >= high);
                if (!warlike && Year - started >= minWarYears)
                {
                    const string text = "After years of war, neither people wanted to fight any longer.";
                    MakePeace(a, b, text, text);
                }
            }
        }
    }

    // ---------------------------------------------------------------- Drawing

    /// <summary>The layer over the lands where the expeditions and relations are drawn.</summary>
    private RectTransform Layer
    {
        get
        {
            if (_layer != null)
                return _layer;
            // Named "Art Nouveau ..." so the theme leaves it where it is.
            GameObject go = new GameObject("Art Nouveau relations", typeof(RectTransform));
            _layer = (RectTransform)go.transform;
            _layer.SetParent(transform, false);
            _layer.anchorMin = Vector2.zero;
            _layer.anchorMax = Vector2.one;
            _layer.offsetMin = Vector2.zero;
            _layer.offsetMax = Vector2.zero;
            // Over the lands (the first child), under anything else on the map.
            _layer.SetSiblingIndex(Mathf.Min(1, transform.childCount - 1));
            return _layer;
        }
    }

    /// <summary>A place of the map (0..1) laid flat, in canvas units from its centre: how far things are is told there.</summary>
    private Vector2 Flat(Vector2 at) => Vector2.Scale(at - new Vector2(0.5f, 0.5f), Layer.rect.size);

    private Vector2 MapLocal(Civilisation civ) => Flat(Planet.PlaceOf(civ));

    /// <summary>A line between the cities of each pair of allies (green) or enemies (red).</summary>
    private void DrawRelations(Civilisation[] civs)
    {
        HashSet<string> shown = new HashSet<string>();
        for (int i = 0; i < civs.Length; i++)
        {
            for (int j = i + 1; j < civs.Length; j++)
            {
                Civilisation a = civs[i], b = civs[j];
                bool war = AtWar(a, b);
                if (!war && !AreAllies(a, b))
                    continue;
                string key = Key(a, b);
                shown.Add(key);
                if (!_lines.TryGetValue(key, out PlanetLine line) || line == null)
                {
                    GameObject go = new GameObject("Art Nouveau relation", typeof(RectTransform), typeof(CanvasRenderer),
                        typeof(PlanetLine));
                    go.transform.SetParent(Layer, false);
                    line = go.GetComponent<PlanetLine>();
                    line.raycastTarget = false;
                    UiKit.Stretch(line.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    _lines[key] = line;
                }
                // War lines pulse.
                float thickness = war ? 4f + Mathf.PingPong(Time.time * 4f, 2f) : 3f;
                line.Draw(Planet.PlaceOf(a), Planet.PlaceOf(b), thickness, war ? WarColour : AllianceColour);
            }
        }
        List<string> gone = new List<string>();
        foreach (KeyValuePair<string, PlanetLine> pair in _lines)
            if (!shown.Contains(pair.Key))
                gone.Add(pair.Key);
        foreach (string key in gone)
        {
            if (_lines[key] != null)
                Destroy(_lines[key].gameObject);
            _lines.Remove(key);
        }
    }
}
