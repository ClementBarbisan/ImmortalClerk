using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// A people can split in two. Torn between two strong leanings, or spread over a very wide country, it quarrels for some
/// years; if its social life stays too weak to hold it together, part of it leaves and founds a people of its own. Some
/// also refuse to follow when the whole people moves. The new people has its own name, city, journal and trust. Each side
/// keeps some words the other loses, and leans its own way, so they soon understand the same sentence differently.
/// </summary>
public partial class Civilisation
{
    [Header("Peoples that split")]
    [Tooltip("The year from which a people may split.")]
    [SerializeField, Min(0)] private int _splitFrom = 60;
    [Tooltip("The fewest people there must be to split.")]
    [SerializeField, Min(200)] private int _splitPeople = 1500;
    [Tooltip("They are torn when their two strongest leanings are both over the first value, and closer than the second.")]
    [SerializeField] private Vector2 _torn = new Vector2(52f, 6f);
    [Tooltip("They drift apart from this many lands on.")]
    [SerializeField, Min(2)] private int _tooWide = 18;
    [Tooltip("A social life from this value on holds them together.")]
    [SerializeField, Range(0f, 100f)] private float _holdsTogether = 55f;
    [Tooltip("Years they quarrel before they part: time for the player to reconcile them.")]
    [SerializeField, Min(1)] private int _yearsToPart = 20;
    [Tooltip("Years before the same people can quarrel again.")]
    [SerializeField, Min(0)] private int _yearsBetweenQuarrels = 100;
    [Tooltip("Share of the people that leaves, at least and at most.")]
    [SerializeField] private Vector2 _leavingShare = new Vector2(0.3f, 0.45f);
    [Tooltip("Chance that some refuse to follow when the whole people moves.")]
    [SerializeField, Range(0f, 1f)] private float _leftBehindChance = 0.35f;

    /// <summary>Never more peoples than this in a world, the fallen ones included, and alive at once. (Their names in the
    /// save are one digit: they stay in order.)</summary>
    private const int MostPeoples = 10, MostAlive = 8;

    private const string Torn = "torn", Wide = "wide", LeftBehind = "move";

    private static readonly string[] LivesFor = { "for their gods", "for each other", "for knowledge", "for conquest" };
    private static readonly string[] LeaningNames = { "religion", "social life", "science", "conquest" };

    /// <summary>True when the years of quarrel are over and there is room for one more people.</summary>
    public bool ReadyToPart => !done && data.quarrelSince > 0 && !InEpidemic &&
                               Player.Instance.turn - data.quarrelSince >= _yearsToPart && RoomForOneMore();

    private static bool RoomForOneMore()
    {
        Civilisation[] all = AllCivilisations();
        return all.Length < MostPeoples && System.Array.FindAll(all, c => !c.done).Length < MostAlive;
    }

    /// <summary>Their two strongest leanings, the strongest first.</summary>
    private void Strongest(out int first, out int second)
    {
        first = DominantValue();
        second = -1;
        for (int i = 0; i < 4; i++)
            if (i != first && (second < 0 || _currentValues[i] > _currentValues[second]))
                second = i;
    }

    /// <summary>What pulls them apart now, or null. A quarrel already going on ends a little past the level that starts it.</summary>
    private string WhatDivides(bool already)
    {
        if (_currentValues.y >= _holdsTogether || People < (already ? _splitPeople * 3 / 4 : _splitPeople))
            return null;
        Strongest(out int first, out int second);
        if (_currentValues[second] >= _torn.x - (already ? 3f : 0f) &&
            _currentValues[first] - _currentValues[second] <= _torn.y + (already ? 4f : 0f))
            return Torn;
        return LandCount() >= _tooWide - (already ? 3 : 0) ? Wide : null;
    }

    /// <summary>Each year: a quarrel begins, goes on, or is forgotten.</summary>
    private void UpdateQuarrel(int year)
    {
        if (data.quarrelSince <= 0)
        {
            if (year < _splitFrom || year < data.nextQuarrelYear || InEpidemic)
                return;
            string cause = WhatDivides(false);
            if (cause == null || !RoomForOneMore())
                return;
            data.quarrel = cause;
            data.quarrelSince = Mathf.Max(1, year);
            string why = Quarrel();
            Notify(DisplayName + " : " + why + " In about " + _yearsToPart + " years, they will part. " + Remedy());
            _journal?.Add("event", "A people divided", "They no longer agree: " + why + " " + Remedy());
            Sfx.Play(Sfx.Kind.Wish);
            Debug.Log("[Schisms] " + DisplayName + ", year " + year + ": " + cause + ".");
            return;
        }
        // Those who stayed behind don't wait to be asked.
        if (data.quarrel == LeftBehind)
            return;
        if (WhatDivides(true) != null)
        {
            if (year - data.quarrelSince == _yearsToPart / 2)
                Notify(DisplayName + " : they are still divided, and will part in about " + (_yearsToPart - _yearsToPart / 2) + " years. " + Remedy());
            return;
        }
        EndQuarrel(year);
        Notify(DisplayName + " : they are one people again.");
        _journal?.Add("event", "One people again", "They had talked of leaving each other. Then somebody cooked for everyone, and nobody remembers how it began.");
    }

    private void EndQuarrel(int year)
    {
        data.quarrel = "";
        data.quarrelSince = 0;
        data.nextQuarrelYear = year + _yearsBetweenQuarrels;
    }

    private string Quarrel()
    {
        Strongest(out int first, out int second);
        return data.quarrel == Torn
            ? "half of them live " + LivesFor[first] + ", the other half " + LivesFor[second] + "."
            : "their country is so wide that those at its two ends have never met.";
    }

    private string Remedy()
    {
        Strongest(out int first, out int second);
        return "A social life of " + Mathf.RoundToInt(_holdsTogether) + " would hold them together" + (data.quarrel == Torn
            ? ", and so would choosing between " + LeaningNames[first] + " and " + LeaningNames[second] + "." : ".");
    }

    /// <summary>The whole people just moved, and some may not have followed.</summary>
    private void SomeStayBehind()
    {
        int year = Player.Instance.turn;
        if (done || year < data.nextQuarrelYear || People < _splitPeople || _currentValues.y >= _holdsTogether ||
            !RoomForOneMore() || Random.value >= _leftBehindChance)
            return;
        data.quarrel = LeftBehind;
        // They part as soon as the year is over.
        data.quarrelSince = Mathf.Max(1, year - _yearsToPart);
    }

    // ---------------------------------------------------------------- The parting

    /// <summary>Part of the people leaves and founds another one, which is returned; null if it finds nowhere to live.</summary>
    public Civilisation Part()
    {
        int year = Player.Instance.turn;
        CivilisationSpawner spawner = FindFirstObjectByType<CivilisationSpawner>();
        if (spawner == null || Territory.Instance == null || !Territory.Instance.FindSecondHome(this, out Vector2 home))
        {
            if (data.quarrel == LeftBehind)
                EndQuarrel(year);
            else
                // They look for a place again in some years.
                data.quarrelSince = year - _yearsToPart + 5;
            return null;
        }
        string cause = data.quarrel;
        Strongest(out int first, out int second);
        long leaving = System.Math.Max(2 * FewestPeople, (long)(People * (double)Random.Range(_leavingShare.x, _leavingShare.y)));

        // Each goes further its own way.
        Vector4 theirs = _currentValues;
        theirs[second] += 9f;
        theirs[first] -= 8f;
        for (int i = 0; i < 4; i++)
            theirs[i] = Mathf.Clamp(theirs[i], 15f, 80f);
        string moved = Sway(GaugeShift(first, 4f) + GaugeShift(second, -4f));

        EndQuarrel(year);
        JsonParser.Data born = JsonUtility.FromJson<JsonParser.Data>(JsonUtility.ToJson(data));
        List<string> kept = new List<string>(), taken = new List<string>();
        ShareWords(born, kept, taken);
        born.civName = CivilisationNames.Generate();
        born.parent = name;
        born.partedYear = Mathf.Max(1, year);
        born.city = home;
        born.people = born.mostPeople = leaving;
        data.people = data.mostPeople = System.Math.Max(FewestPeople, People - leaving);
        StartAfresh(ref born, year);
        string why = cause == Torn
            ? "Half of the " + DisplayName + " people lived " + LivesFor[first] + ", the other half " + LivesFor[second] + "."
            : cause == Wide ? "The country of the " + DisplayName + " people had grown so wide that its two ends no longer understood each other."
            : "When the " + DisplayName + " people packed everything and moved, some sat down and refused.";
        born.journal = new List<JsonParser.JournalEntry>
        {
            new JsonParser.JournalEntry
            {
                year = year, kind = "founding", title = "The parting",
                text = why + " In the year " + year + ", about " + CountPeople(leaving) +
                       " of them left and took a name of their own. They know what you taught the " + DisplayName + " people, or most of it." +
                       (taken.Count > 0 ? " Only they still say " + Quoted(taken) + "." : "") +
                       (kept.Count > 0 ? " They left behind " + Quoted(kept) + "." : "")
            }
        };
        Civilisation child = spawner.Found(born, theirs, this);
        Territory.Instance.Divide(this, child, home);
        RefreshWordLists();
        _mind = null;
        Debug.Log("[Schisms] " + DisplayName + ", year " + year + ": " + child.DisplayName + " leaves with " + leaving + " people (" + cause + ").");

        string told = why + " About " + CountPeople(leaving) + " people left, and call themselves the " + child.DisplayName + " people now." +
                      (kept.Count > 0 ? " Only those who stayed still say " + Quoted(kept) + "." : "") +
                      (taken.Count > 0 ? " The others took with them " + Quoted(taken) + "." : "");
        _journal?.Add("parting", "The " + child.DisplayName + " people leaves them", told + MovedSentence(moved));
        // On the Player, and once the new people has started: its journal is there then.
        Player.Instance.StartCoroutine(Farewell(child, cause, why, moved));
        return child;
    }

    private static string Quoted(List<string> words) => CivilisationJournal.JoinAnd(words.ConvertAll(w => "\"" + w + "\""));

    /// <summary>
    /// Of each discovery they knew several words for, one stays with those who stay (kept), and if they knew three or more, one
    /// leaves with the others (taken).
    /// </summary>
    private void ShareWords(JsonParser.Data born, List<string> kept, List<string> taken)
    {
        for (int i = 0; i < data.TechnologyTree.Count; i++)
        {
            JsonParser.Technos mine = data.TechnologyTree[i], theirs = born.TechnologyTree[i];
            if (!mine.learned || mine.dependances.Count == 0)
                continue;
            List<JsonParser.Word> known = new List<JsonParser.Word>(), same = new List<JsonParser.Word>();
            for (int kind = 0; kind < 3; kind++)
            {
                List<JsonParser.Word> a = kind == 0 ? mine.words.subjects : kind == 1 ? mine.words.verbs : mine.words.objects,
                    b = kind == 0 ? theirs.words.subjects : kind == 1 ? theirs.words.verbs : theirs.words.objects;
                for (int j = 0; j < a.Count; j++)
                    if (a[j].useable)
                    {
                        known.Add(a[j]);
                        same.Add(b[j]);
                    }
            }
            if (known.Count < 2)
                continue;
            int stays = Random.Range(0, known.Count), leaves = (stays + Random.Range(1, known.Count)) % known.Count;
            same[stays].useable = false;
            kept.Add(known[stays].name);
            if (known.Count < 3)
                continue;
            known[leaves].useable = false;
            taken.Add(known[leaves].name);
        }
    }

    /// <summary>What a new people doesn't bring along: friends, enemies, relics, secrets, wishes and the rest of its old life.</summary>
    private static void StartAfresh(ref JsonParser.Data born, int year)
    {
        born.allies = new List<string>();
        born.enemies = new List<string>();
        born.activeEvents = new List<string>();
        born.heardWords = new List<string>();
        born.explained = new List<string>();
        born.recentDisasters = new List<string>();
        born.secrets = new List<string>();
        born.relics = new List<Relics.Relic>();
        born.portraits = new List<JsonParser.Portrait>();
        born.wish = born.omen = born.conqueredBy = "";
        born.wishYear = born.nextWishYear = born.extraWords = 0;
        born.lastDisasterYear = born.nextDisasterYear = born.lastRuinYear = 0;
        born.nextEnvoyYear = born.nextExpeditionYear = born.nextExhibitionYear = 0;
        born.nextMoveYear = born.nextSufferYear = born.tiredSince = 0;
        born.landWarned = born.secondChance = false;
        born.misunderstood = born.sentencesTold = 0;
        born.lastEraYear = 0;
        born.eraValues = Vector4.zero;
        // The player didn't neglect them: they weren't there.
        born.lastSpokenYear = year;
        born.neglect = born.clash = 0f;
        // They tell the same legends, and will soon tell them differently.
        if (born.sayings != null)
            foreach (JsonParser.Saying saying in born.sayings)
                if (saying.since > 0)
                    saying.nextYear = year + Random.Range(10, 40);
    }

    private IEnumerator Farewell(Civilisation child, string cause, string why, string moved)
    {
        yield return null;
        if (this == null || child == null)
            yield break;
        Notify(DisplayName + " : " + CountPeople(child.People) + " of them leave, and become the " + child.DisplayName + " people. They will listen to you, in their own way.");
        EraSummary.Show(DisplayName, Player.Instance.turn, "One people becomes two", why + " About " + CountPeople(child.People) +
            " people left, and call themselves the " + child.DisplayName + " people now.", moved, null);
        Sfx.Play(Sfx.Kind.Rumble);
        Diplomacy.Instance?.PartWays(this, child, cause == Torn, why);
    }
}

public partial class Diplomacy
{
    /// <summary>What two peoples are to each other when one leaves the other: after a quarrel between leanings, conquest
    /// makes it a war; otherwise warm peoples stay friends. In any other case, they leave each other alone for a while.</summary>
    public void PartWays(Civilisation parent, Civilisation child, bool quarrel, string why)
    {
        if (parent.done || child.done)
            return;
        if (quarrel && Mathf.Max(parent.Warlike, child.Warlike) >= _territory.highValue - 5f)
            DeclareWar(child, parent, why + " They fought over who was leaving whom.");
        else if (!quarrel && parent.Friendly >= friendlySocial - 10f && child.Friendly >= friendlySocial - 10f)
            MakeAlliance(parent, child, "They parted from the " + child.DisplayName + " people as friends, after a long goodbye.",
                "They parted from the " + parent.DisplayName + " people as friends, after a long goodbye.");
        else
        {
            _truces[Key(parent, child)] = Year + truceYears;
            string text = "They parted without a war. Both swore to leave each other alone for " + truceYears + " years.";
            parent.Chronicle("peace", "Parted from " + child.DisplayName, text);
            child.Chronicle("peace", "Parted from " + parent.DisplayName, text);
        }
    }
}

public partial class Territory
{
    /// <summary>
    /// A place for a second city: on a good land, theirs if possible, far enough from every other city, and reached on
    /// foot unless they can sail or fly.
    /// </summary>
    public bool FindSecondHome(Civilisation civ, out Vector2 home)
    {
        home = Vector2.zero;
        if (_owner == null || _wear == null || !_capital.ContainsKey(civ))
            return false;
        HashSet<int> onFoot = Learned(civ, "navigation") || Learned(civ, "aeronautic") ? null : Reachable(_capital[civ]);
        float best = float.MinValue;
        for (int i = 0; i < _owner.Length; i++)
        {
            Vector2 at = Centre(i % _cols, i / _cols);
            BiomeMap.Biome biome = _map.BiomeAt(at);
            if (!_isLand[i] || IsCapital(i) || !BiomeMap.CanHoldCity(at) || !BiomeMap.IsHabitable(biome) ||
                (_owner[i] != null && _owner[i] != civ && !_owner[i].done) || (onFoot != null && !onFoot.Contains(i)))
                continue;
            float livable = Livable(biome, _wear[i], civ);
            if (livable < tired + 5f)
                continue;
            bool crowded = false;
            foreach (int city in _capital.Values)
                crowded |= Distance(i, city, _map.Aspect) < cityDistance;
            if (crowded)
                continue;
            float score = livable - 60f * Distance(i, _capital[civ], _map.Aspect) + (_owner[i] == civ ? 30f : 0f) + Random.Range(0f, 5f);
            if (score <= best)
                continue;
            best = score;
            home = at;
        }
        return best > float.MinValue;
    }

    /// <summary>A new people takes the lands of another that are nearer to its own city, and the free ones around it.</summary>
    public void Divide(Civilisation civ, Civilisation child, Vector2 home)
    {
        int cell = CellAt(home), old = _capital[civ];
        _civs.Add(child);
        _capital[child] = cell;
        _cityAt[child] = home;
        _isLand[cell] = true;
        for (int i = 0; i < _owner.Length; i++)
        {
            float far = Distance(i, cell, _map.Aspect);
            if (i != cell && !(_owner[i] == civ && i != old && far < Distance(i, old, _map.Aspect)) &&
                !(_isLand[i] && _owner[i] == null && far <= startRadius * 0.75f))
                continue;
            _owner[i] = child;
            Flash(i);
        }
        // Enough to begin with, when there is some free land.
        int lands = LandsOf(child);
        if (lands < firstLands / 2)
            Settle(child, firstLands / 2 - lands);
        Paint();
    }
}

public static class SchismPictures
{
    /// <summary>A new people keeps the pictures it painted while it was part of another. Those of an older game go.</summary>
    public static void Inherit(string parent, string child)
    {
        string from = TechImageGenerator.ImageFolder(parent), to = TechImageGenerator.ImageFolder(child);
        try
        {
            if (Directory.Exists(to))
                Directory.Delete(to, true);
            RelicPictures.Forget(child);
            SelfPortraits.Forget(child);
            // The technologies' and the words', not the relics' nor the self-portraits.
            foreach (string folder in new[] { "", "_words" })
            {
                string source = Path.Combine(from, folder), target = Path.Combine(to, folder);
                if (!Directory.Exists(source))
                    continue;
                Directory.CreateDirectory(target);
                foreach (string file in Directory.GetFiles(source, "*.png"))
                    File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Schisms] Can't copy the pictures of " + parent + ": " + e.Message);
        }
    }
}
