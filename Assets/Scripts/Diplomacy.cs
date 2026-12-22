using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Expeditions, alliances and wars. A civilisation that knows how to cross the sea (navigation, its ships)
/// or the sky (aeronautic) sends an expedition to another civilisation every so often; what comes of it
/// follows its leanings:
/// - its ideas weigh on each choice (Concepts): greed and pride towards war, altruism and hope towards alliances;
/// - a high conquest declares war;
/// - a high social life, or close values, offers an alliance, which the other accepts unless it is warlike;
/// - otherwise the explorers just meet the other people.
/// Allies never take each other's lands. At war, a civilisation that can cross the sea can conquer its
/// enemy's lands anywhere, not only along its borders (see Territory). A war ends once neither side is
/// warlike any more and it has lasted long enough. A civilisation that conquers another's land without
/// an expedition starts a war too.
/// The expeditions travel across the map, and alliances and wars are drawn as lines between the cities.
/// </summary>
[RequireComponent(typeof(Territory))]
public class Diplomacy : MonoBehaviour
{
    public static Diplomacy Instance { get; private set; }

    [Tooltip("Technologies that let a civilisation send expeditions: ships, or flight.")]
    public string[] expeditionTechs = { "navigation", "aeronautic" };
    [Tooltip("Years between two expeditions of a civilisation, min and max.")]
    public Vector2Int yearsBetweenExpeditions = new Vector2Int(15, 30);
    [Tooltip("Shortest war, in years.")]
    [Min(0)] public int minWarYears = 30;
    [Tooltip("A social life from this value on offers an alliance.")]
    [Range(0f, 100f)] public float friendlySocial = 50f;
    [Tooltip("Values closer than this (sum of the four gaps) also make an alliance likely.")]
    public float closeValues = 60f;
    [Tooltip("Seconds an expedition takes to cross the map.")]
    public float travelSeconds = 3f;

    private static readonly Color AllianceColour = new Color(0.30f, 0.62f, 0.38f, 0.9f);
    private static readonly Color WarColour = new Color(0.62f, 0.13f, 0.15f, 0.95f);
    private static readonly Color ExpeditionColour = new Color(0.93f, 0.80f, 0.40f, 1f);

    private class Expedition
    {
        public Civilisation from;
        public Civilisation to;
        public float progress;
        public RectTransform marker;
    }

    private readonly Dictionary<Civilisation, int> _nextExpedition = new Dictionary<Civilisation, int>();
    private readonly Dictionary<string, int> _warStarted = new Dictionary<string, int>();
    private readonly List<Expedition> _travelling = new List<Expedition>();
    private readonly Dictionary<string, Image> _lines = new Dictionary<string, Image>();
    private RectTransform _layer;
    private Territory _territory;

    private void Awake()
    {
        Instance = this;
        _territory = GetComponent<Territory>();
        GameSave.State saved = GameSave.Loaded;
        if (saved != null)
            for (int i = 0; i < saved.wars.Count && i < saved.warYears.Count; i++)
                _warStarted[saved.wars[i]] = saved.warYears[i];
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Writes when each war began (who is at war is in each people's own data).</summary>
    public void Save(GameSave.State state)
    {
        foreach (KeyValuePair<string, int> war in _warStarted)
        {
            state.wars.Add(war.Key);
            state.warYears.Add(war.Value);
        }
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
        if (a == null || b == null || AtWar(a, b))
            return;
        SetRelation(a, b, false);
        _warStarted[Key(a, b)] = Year;
        Notifications.Instance.AddText(a.DisplayName + " declares war on " + b.DisplayName + "!");
        Sfx.Play(Sfx.Kind.War);
        a.Chronicle("war", "War with " + b.DisplayName,
            why + Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.War)));
        b.Chronicle("war", "War with " + a.DisplayName,
            "The " + a.DisplayName + " people declared war on them." +
            Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.War)));
        Debug.Log("[Diplomacy] " + a.DisplayName + " declares war on " + b.DisplayName + ".");
    }

    private void MakeAlliance(Civilisation a, Civilisation b)
    {
        SetRelation(a, b, true);
        Achievements.Add(Achievements.Friends);
        Notifications.Instance.AddText(a.DisplayName + " and " + b.DisplayName + " become allies.");
        a.Chronicle("alliance", "Alliance with " + b.DisplayName,
            "Their expedition reached the " + b.DisplayName + " people, who accepted their friendship. " +
            "Allies never take each other's lands." +
            Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.Alliance)));
        b.Chronicle("alliance", "Alliance with " + a.DisplayName,
            "An expedition of the " + a.DisplayName + " people came in friendship, and they became allies." +
            Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.Alliance)));
        Debug.Log("[Diplomacy] " + a.DisplayName + " and " + b.DisplayName + " become allies.");
    }

    private void MakePeace(Civilisation a, Civilisation b)
    {
        a.data.enemies?.Remove(b.name);
        b.data.enemies?.Remove(a.name);
        _warStarted.Remove(Key(a, b));
        Notifications.Instance.AddText(a.DisplayName + " and " + b.DisplayName + " make peace.");
        string text = "After years of war, neither people wanted to fight any longer.";
        a.Chronicle("peace", "Peace with " + b.DisplayName,
            text + Civilisation.MovedSentence(a.Sway(Civilisation.Encounter.Peace)));
        b.Chronicle("peace", "Peace with " + a.DisplayName,
            text + Civilisation.MovedSentence(b.Sway(Civilisation.Encounter.Peace)));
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
            if (civ.done || !CanSendExpeditions(civ))
                continue;
            if (!_nextExpedition.TryGetValue(civ, out int next))
            {
                // The first expedition leaves soon after they learn how.
                _nextExpedition[civ] = Year + Random.Range(2, 6);
                continue;
            }
            if (Year < next)
                continue;
            _nextExpedition[civ] = Year + Mathf.Max(1, Mathf.RoundToInt(
                Random.Range(yearsBetweenExpeditions.x, yearsBetweenExpeditions.y + 1) * civ.Nature.travelYears));
            Launch(civ, civs);
        }
        EndWars(civs);
        MoveExpeditions();
        DrawRelations(civs);
    }

    private void Launch(Civilisation from, Civilisation[] civs)
    {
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
        Civilisation to = pool[Random.Range(0, pool.Count)];
        Notifications.Instance.AddText(from.DisplayName + " sends an expedition to " + to.DisplayName + ".");
        _travelling.Add(new Expedition { from = from, to = to, marker = MakeMarker() });
    }

    private void MoveExpeditions()
    {
        if (Player.Instance != null && Player.Instance.Paused)
            return;
        for (int i = _travelling.Count - 1; i >= 0; i--)
        {
            Expedition e = _travelling[i];
            e.progress += Time.deltaTime / Mathf.Max(0.1f, travelSeconds);
            if (e.from == null || e.to == null)
            {
                Destroy(e.marker.gameObject);
                _travelling.RemoveAt(i);
                continue;
            }
            Vector2 a = MapLocal(e.from), b = MapLocal(e.to);
            // A gentle arc, like a ship's route.
            Vector2 middle = (a + b) / 2f + Vector2.Perpendicular(b - a) * 0.15f;
            float t = Mathf.Clamp01(e.progress);
            e.marker.anchoredPosition = Vector2.Lerp(Vector2.Lerp(a, middle, t), Vector2.Lerp(middle, b, t), t);
            if (e.progress < 1f)
                continue;
            Destroy(e.marker.gameObject);
            _travelling.RemoveAt(i);
            Arrive(e.from, e.to);
        }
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
            return;
        }
        Vector4 mine = from.Values, theirs = to.Values;
        float high = _territory.highValue;
        if (from.Warlike >= high && from.Warlike >= from.Friendly)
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
        if (from.Friendly >= friendlySocial || gap - from.Nature.friendship * 2f <= closeValues)
        {
            if (to.Warlike < high && to.Nature.friendship > -20f)
            {
                MakeAlliance(from, to);
            }
            else
            {
                Notifications.Instance.AddText(to.DisplayName + " turns away the envoys of " + from.DisplayName + ".");
                from.Chronicle("expedition", "Envoys turned away",
                    "Their expedition offered friendship to the " + to.DisplayName + " people, " +
                    (to.Warlike >= high ? "a warlike people " : "") + "who sent the envoys back.");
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
                    MakePeace(a, b);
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

    private Vector2 MapLocal(Civilisation civ)
    {
        Vector3 local = Layer.InverseTransformPoint(civ.OpenButton.transform.position);
        return new Vector2(local.x, local.y) - Layer.rect.center;
    }

    private RectTransform MakeMarker()
    {
        GameObject go = new GameObject("Art Nouveau expedition", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(Layer, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(14f, 14f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image image = go.GetComponent<Image>();
        image.color = ExpeditionColour;
        image.raycastTarget = false;
        // A dark outline so it shows over any land.
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.1f, 0.08f, 0.05f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, 1.5f);
        return rect;
    }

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
                if (!_lines.TryGetValue(key, out Image line) || line == null)
                {
                    GameObject go = new GameObject("Art Nouveau relation", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(Layer, false);
                    line = go.GetComponent<Image>();
                    line.raycastTarget = false;
                    _lines[key] = line;
                }
                line.color = war ? WarColour : AllianceColour;
                Vector2 from = MapLocal(a), to = MapLocal(b);
                RectTransform rect = line.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = (from + to) / 2f;
                // War lines pulse.
                float thickness = war ? 4f + Mathf.PingPong(Time.time * 4f, 2f) : 3f;
                rect.sizeDelta = new Vector2(Vector2.Distance(from, to), thickness);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
            }
        }
        List<string> gone = new List<string>();
        foreach (KeyValuePair<string, Image> pair in _lines)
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
