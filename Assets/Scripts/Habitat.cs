using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How livable the lands are, from 0 to 100. Each biome starts more or less livable, and what a people discovers
/// wears its lands out year after year (industry and chemistry most of all), faster in fragile biomes; ecology
/// and a few others heal them, and some discoveries make a harsh biome easier to live in. A people whose city
/// land stays tired leaves for a better one, and has to when it is dead; lands left alone recover slowly.
/// </summary>
public partial class Territory
{
    [Header("Livable lands")]
    [Tooltip("Under this, the land is dead: a city has to move at once (0 to 100).")]
    [Range(0f, 100f)] public float unlivable = 35f;
    [Tooltip("Under this, the player is warned, and the people leaves if it lasts.")]
    [Range(0f, 100f)] public float tired = 50f;
    [Tooltip("Years a people stays on a tired land before it leaves for a better one: time for the player to help it heal.")]
    [Min(0)] public int patience = 15;
    [Tooltip("How much better the new home must be for a people to leave a land that is only tired.")]
    [Range(0f, 100f)] public float worthLeaving = 15f;
    [Tooltip("Years between two searches when no better home was found.")]
    [Min(1)] public int yearsBetweenSearches = 5;
    [Tooltip("How far a people on a dead land goes by raft when it can't walk to a better one, as a share of the map's height (0: never).")]
    [Range(0f, 2f)] public float raftDistance = 0.6f;
    [Tooltip("From this on, the land is healthy: disasters are rarer, and harvests good.")]
    [Range(0f, 100f)] public float healthy = 85f;
    [Tooltip("Speeds up or slows down all the wear (0: lands never wear out).")]
    [Min(0f)] public float wearSpeed = 1f;
    [Tooltip("Speeds up or slows down the healing brought by ecology and by caring ideas.")]
    [Min(0f)] public float healSpeed = 2f;
    [Tooltip("Wear of the lands around the city, as a share of the city's own.")]
    [Range(0f, 1f)] public float outerWear = 0.4f;
    [Tooltip("What a land left alone recovers each year.")]
    [Min(0f)] public float recovery = 0.25f;
    [Tooltip("A new home must be at least this livable, and this much better than the old one.")]
    [Range(0f, 100f)] public float goodHome = 46f;
    [Range(0f, 100f)] public float betterBy = 8f;
    [Tooltip("Years before the same people can move again; twice that before a people with nowhere to go suffers again.")]
    [Min(1)] public int yearsBetweenMoves = 25;
    [Tooltip("Smallest distance from another city, as a share of the map's height.")]
    [Range(0f, 0.5f)] public float cityDistance = 0.2f;
    [Tooltip("Seconds a city takes to glide to its new place.")]
    [Min(0.1f)] public float moveSeconds = 4f;
    [Tooltip("Years of research lost by fleeing a dead land or staying on it; half of it when leaving a tired one.")]
    [Min(0)] public int moveDelay = 4;

    private static readonly Color Dust = new Color(0.36f, 0.27f, 0.2f);

    /// <summary>What a year of each discovery takes from the land; under 0, it heals it.</summary>
    private static readonly Dictionary<string, float> Wear = new Dictionary<string, float>
    {
        { "farming", 0.06f }, { "herding", 0.08f }, { "craftship", 0.04f }, { "metallurgy", 0.12f }, { "trade", 0.04f },
        { "warfare", 0.08f }, { "mecanic", 0.1f }, { "electricity", 0.1f }, { "empire", 0.08f }, { "industry", 0.45f },
        { "chemistry", 0.3f }, { "aeronautic", 0.12f }, { "aerospatial", 0.25f },
        { "irrigation", -0.06f }, { "biology", -0.06f }, { "ecology", -0.7f },
        // Ideas: those that take, and those that care, or are content with little.
        { "greed", 0.35f }, { "hedonism", 0.25f }, { "nihilism", 0.2f }, { "nationalism", 0.15f }, { "pride", 0.15f },
        { "fanaticism", 0.1f }, { "fatalism", 0.08f }, { "curiosity", 0.05f },
        { "altruism", -0.35f }, { "stoicism", -0.25f }, { "humanism", -0.2f }, { "justice", -0.15f },
        { "nostalgia", -0.15f }, { "hope", -0.1f }, { "anarchism", -0.08f }, { "loneliness", -0.05f }
    };

    /// <summary>What a discovery does to the land that bears it, in a few words, or null for next to nothing.</summary>
    public static string LandEffect(string tech)
    {
        if (!Wear.TryGetValue(tech, out float amount))
            return null;
        return amount >= 0.2f ? "Their land will suffer from it." : amount >= 0.1f ? "Their land will bear the cost."
            : amount <= -0.2f ? "Their land will heal." : amount <= -0.1f ? "Their land will breathe a little." : null;
    }

    /// <summary>The discoveries that weigh the most on a people's land, or that heal it the most.</summary>
    private static string Foremost(Civilisation civ, float sign)
    {
        List<string> names = new List<string>();
        foreach (JsonParser.Technos tech in civ.data.TechnologyTree)
            if (tech.learned && Wear.TryGetValue(tech.name, out float amount) && amount * sign >= 0.05f)
                names.Add(tech.name);
        names.Sort((a, b) => (Wear[b] * sign).CompareTo(Wear[a] * sign));
        if (names.Count > 3)
            names.RemoveRange(3, names.Count - 3);
        return names.Count == 0 ? null : CivilisationJournal.JoinAnd(names);
    }

    /// <summary>How each biome is to live in, and how fast it wears out.</summary>
    private static Vector2 Living(BiomeMap.Biome biome)
    {
        switch (biome)
        {
            case BiomeMap.Biome.Grassland: return new Vector2(95f, 0.8f);
            case BiomeMap.Biome.Forest: return new Vector2(90f, 1f);
            case BiomeMap.Biome.Savanna: return new Vector2(75f, 1.2f);
            case BiomeMap.Biome.Beach: return new Vector2(72f, 1.1f);
            case BiomeMap.Biome.Hills: return new Vector2(70f, 0.9f);
            case BiomeMap.Biome.Jungle: return new Vector2(68f, 1.3f);
            case BiomeMap.Biome.Taiga: return new Vector2(62f, 1f);
            case BiomeMap.Biome.Swamp: return new Vector2(58f, 1.1f);
            case BiomeMap.Biome.Desert: return new Vector2(52f, 1.4f);
            case BiomeMap.Biome.Tundra: return new Vector2(48f, 1.4f);
            // Peaks, or a city on a tiny island.
            default: return new Vector2(45f, 1f);
        }
    }

    /// <summary>What a people's discoveries add to a biome that is hard to live in.</summary>
    private static float Ease(BiomeMap.Biome biome, Civilisation civ)
    {
        switch (biome)
        {
            case BiomeMap.Biome.Desert:
            case BiomeMap.Biome.Savanna: return Learned(civ, "irrigation") ? 15f : 0f;
            case BiomeMap.Biome.Tundra:
            case BiomeMap.Biome.Taiga:
            case BiomeMap.Biome.Hills: return Learned(civ, "architecture") ? 15f : 0f;
            case BiomeMap.Biome.Jungle:
            case BiomeMap.Biome.Swamp: return Learned(civ, "medicine") ? 15f : 0f;
            case BiomeMap.Biome.Beach: return Learned(civ, "navigation") ? 10f : 0f;
            default: return 0f;
        }
    }

    private static bool Learned(Civilisation civ, string name)
    {
        return civ != null && civ.data.TechnologyTree.Exists(t => t.name == name && t.learned);
    }

    /// <summary>What was taken from each land so far.</summary>
    private float[] _wear;
    private int _wearYear, _wearPainted;

    private BiomeMap.Biome BiomeOf(int cell)
    {
        return _map.BiomeAt(Centre(cell % _cols, cell / _cols));
    }

    /// <summary>The biome of a people's city, where the city really is.</summary>
    private BiomeMap.Biome CityBiome(Civilisation civ)
    {
        return _map.BiomeAt(_cityAt.TryGetValue(civ, out Vector2 at) ? at : Centre(_capital[civ] % _cols, _capital[civ] / _cols));
    }

    private readonly Dictionary<Civilisation, Vector2> _cityAt = new Dictionary<Civilisation, Vector2>();

    private float Livable(BiomeMap.Biome biome, float wear, Civilisation civ)
    {
        return Mathf.Clamp(Living(biome).x + Ease(biome, civ) - wear, 0f, 100f);
    }

    /// <summary>How livable the land of a people's city is, from 0 to 100.</summary>
    public float LivableOf(Civilisation civ)
    {
        return _wear == null || !_capital.TryGetValue(civ, out int cell) ? 100f : Livable(CityBiome(civ), _wear[cell], civ);
    }

    /// <summary>The health of a people's land, from 0 (dead: they have to leave) to 1 (as good as new).</summary>
    public float HealthOf(Civilisation civ)
    {
        return Mathf.InverseLerp(unlivable, healthy, LivableOf(civ));
    }

    /// <summary>The biome a people lives in.</summary>
    public BiomeMap.Biome HomeOf(Civilisation civ)
    {
        return _wear != null && _capital.ContainsKey(civ) ? CityBiome(civ) : BiomeMap.Biome.Grassland;
    }

    /// <summary>What a people takes from its land each year, before the biome counts; under 0, the land heals.</summary>
    public static float WearOf(Civilisation civ)
    {
        float wear = 0f, care = 0f;
        foreach (JsonParser.Technos tech in civ.data.TechnologyTree)
        {
            if (!tech.learned || !Wear.TryGetValue(tech.name, out float amount))
                continue;
            if (amount > 0f)
                wear += amount;
            else
                care += amount;
        }
        // Each new way to wear the land adds a little less, so that learning much isn't always a curse.
        return wear / (1f + wear * 0.5f) + care;
    }

    /// <summary>The state of a people's land in a sentence or two, for its journal.</summary>
    public string DescribeHome(Civilisation civ)
    {
        if (_wear == null || !_capital.ContainsKey(civ))
            return "";
        float livable = LivableOf(civ), wear = WearOf(civ);
        string text = "Their land (" + CityBiome(civ).ToString().ToLowerInvariant() + ") is " + Mathf.RoundToInt(livable) +
                      "% livable. " + (civ.done ? "" : livable < unlivable ? "Famine is at the door. "
                          : livable < tired ? "Famine threatens. " : "");
        if (civ.done)
            return text;
        string harm = Foremost(civ, 1f), care = Foremost(civ, -1f);
        string why = (harm != null ? " It suffers most from " + harm + "." : "") +
                     (care != null ? " It is helped by " + care + "." : "");
        if (wear <= 0f)
            return text + "Their way of life lets it heal." + why;
        return text + (wear < 0.3f ? "Their way of life wears it out slowly." : wear < 0.8f
                   ? "Their way of life wears it out." : "Their way of life is ruining it.") + why +
               " Under " + Mathf.RoundToInt(tired) + "% for long, they will leave for a better one.";
    }

    // ---------------------------------------------------------------- Year after year

    private void StartHabitat(GameSave.State state)
    {
        _wear = new float[_owner.Length];
        if (state != null && state.landsAcross == _cols && state.landWear != null && state.landWear.Count == _wear.Length)
            state.landWear.CopyTo(_wear);
        _wearYear = _wearPainted = Player.Instance.turn;
    }

    private void UpdateHabitat(int year)
    {
        for (; _wearYear < year; _wearYear++)
            AgeLands();
        foreach (Civilisation civ in _civs)
            if (civ != null && !civ.done)
                LookAtHome(civ, year);
        // The lands change colour slowly: painted now and then.
        if (year - _wearPainted >= 5)
        {
            _wearPainted = year;
            Paint();
        }
    }

    private void AgeLands()
    {
        Dictionary<Civilisation, float> taken = new Dictionary<Civilisation, float>();
        foreach (Civilisation civ in _civs)
            if (civ != null && !civ.done)
                taken[civ] = WearOf(civ);
        for (int i = 0; i < _wear.Length; i++)
        {
            if (!_isLand[i])
                continue;
            Civilisation owner = _owner[i];
            float change = -recovery;
            if (owner != null && taken.TryGetValue(owner, out float wear))
            {
                bool city = _capital[owner] == i;
                change = wear > 0f ? wear * wearSpeed * Living(city ? CityBiome(owner) : BiomeOf(i)).y : wear * healSpeed;
                if (!city)
                    change *= outerWear;
            }
            // A dead land can't get worse, so it heals as soon as it is spared.
            _wear[i] = Mathf.Clamp(_wear[i] + change, 0f, Living(BiomeOf(i)).x);
        }
    }

    private void LookAtHome(Civilisation civ, int year)
    {
        float livable = LivableOf(civ);
        if (livable >= tired + 5f)
            civ.data.landWarned = false;
        if (livable < tired && !civ.data.landWarned)
        {
            civ.data.landWarned = true;
            civ.LandTires(livable, WearOf(civ) > 0f);
        }
        if (livable >= tired)
        {
            civ.data.tiredSince = 0;
            return;
        }
        if (civ.data.tiredSince == 0)
            civ.data.tiredSince = Mathf.Max(1, year);
        bool dead = livable < unlivable;
        if ((!dead && year - civ.data.tiredSince < patience) || year < civ.data.nextMoveYear ||
            (_nextSearch.TryGetValue(civ, out int next) && year < next))
            return;
        _nextSearch[civ] = year + yearsBetweenSearches;
        if (FindHome(civ, livable, dead, out Vector2 home))
        {
            civ.data.nextMoveYear = year + yearsBetweenMoves;
            civ.data.tiredSince = 0;
            Move(civ, home, livable, dead);
        }
        // They keep looking, but only suffer from it now and then.
        else if (dead && year >= civ.data.nextSufferYear)
        {
            civ.data.nextSufferYear = year + 2 * yearsBetweenMoves;
            civ.NowhereToGo(moveDelay);
        }
    }

    /// <summary>When each people looks for a better home again.</summary>
    private readonly Dictionary<Civilisation, int> _nextSearch = new Dictionary<Civilisation, int>();

    // ---------------------------------------------------------------- Moving

    /// <summary>
    /// The best place for a new city. From a tired land, only one that is no longer tired and well worth the
    /// journey; from a dead one, any better one, even on a near coast, by raft.
    /// </summary>
    private bool FindHome(Civilisation civ, float now, bool dead, out Vector2 home)
    {
        if (!dead)
            return FindHome(civ, Mathf.Max(tired + 5f, now + worthLeaving), 0f, out home);
        float least = Mathf.Max(goodHome, now + betterBy);
        return FindHome(civ, least, 0f, out home) || (raftDistance > 0f && FindHome(civ, least, raftDistance, out home));
    }

    /// <summary>
    /// The best place at least this livable: not too far, free or already theirs, and reached on foot unless
    /// they can sail or fly, or it is within reach of a raft.
    /// </summary>
    private bool FindHome(Civilisation civ, float least, float raft, out Vector2 home)
    {
        home = Vector2.zero;
        bool anywhere = Learned(civ, "navigation") || Learned(civ, "aeronautic");
        HashSet<int> onFoot = anywhere ? null : Reachable(_capital[civ]);
        float best = float.MinValue;
        for (int i = 0; i < _owner.Length; i++)
        {
            Vector2 at = Centre(i % _cols, i / _cols);
            BiomeMap.Biome biome = _map.BiomeAt(at);
            if (!_isLand[i] || IsCapital(i) || !BiomeMap.CanHoldCity(at) || !BiomeMap.IsHabitable(biome) ||
                (_owner[i] != null && _owner[i] != civ && !_owner[i].done) || (onFoot != null && !onFoot.Contains(i) && Distance(i, _capital[civ], _map.Aspect) > raft))
                continue;
            float livable = Livable(biome, _wear[i], civ);
            if (livable < least)
                continue;
            bool crowded = false;
            foreach (KeyValuePair<Civilisation, int> city in _capital)
                crowded |= city.Key != civ && Distance(i, city.Value, _map.Aspect) < cityDistance;
            if (crowded)
                continue;
            float score = livable - 60f * Distance(i, _capital[civ], _map.Aspect) + Random.Range(0f, 5f);
            if (score > best)
            {
                best = score;
                home = at;
            }
        }
        return best > float.MinValue;
    }

    /// <summary>True if one can walk from one people's city to the other's.</summary>
    public bool SameLand(Civilisation a, Civilisation b)
    {
        return _owner != null && _capital.ContainsKey(a) && _capital.ContainsKey(b) &&
               Reachable(_capital[a]).Contains(_capital[b]);
    }

    /// <summary>The lands that can be walked to from one, diagonals included.</summary>
    private HashSet<int> Reachable(int from)
    {
        HashSet<int> seen = new HashSet<int> { from };
        Queue<int> next = new Queue<int>();
        next.Enqueue(from);
        while (next.Count > 0)
        {
            int cell = next.Dequeue();
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cell % _cols + dx, y = cell / _cols + dy;
                    if (x < 0 || y < 0 || x >= _cols || y >= _rows)
                        continue;
                    int near = Index(x, y);
                    if (_isLand[near] && seen.Add(near))
                        next.Enqueue(near);
                }
            }
        }
        return seen;
    }

    private void Move(Civilisation civ, Vector2 home, float before, bool dead)
    {
        BiomeMap.Biome from = CityBiome(civ);
        int old = _capital[civ];
        RectTransform button = (RectTransform)civ.OpenButton.transform;
        Vector2 start = _map.MapPoint(button.position);
        civ.WriteFounding();

        // Placed at once for the game, then shown gliding there.
        KeepOnScreen.PlaceAt(button, _map.WorldPoint(home));
        Vector2 end = _map.MapPoint(button.position);
        int cell = CellAt(home);
        civ.data.city = home;
        _capital[civ] = cell;
        _cityAt[civ] = home;
        _isLand[cell] = true;
        // The dead lands go back to the wild; the new city takes the free ones around it.
        for (int i = 0; i < _owner.Length; i++)
        {
            if (_owner[i] == civ && i != cell && (i == old || Livable(BiomeOf(i), _wear[i], civ) < unlivable))
            {
                _owner[i] = null;
                Flash(i);
            }
            else if (i == cell || (_isLand[i] && _owner[i] == null && i != old &&
                                   Distance(i, cell, _map.Aspect) <= startRadius * 0.75f))
            {
                _owner[i] = civ;
                Flash(i);
            }
        }
        Paint();
        StartCoroutine(Glide(civ, button, start, end));
        civ.Moved(Phrase(from), Phrase(_map.BiomeAt(home)), before, LivableOf(civ), dead, dead ? moveDelay : moveDelay / 2);
    }

    private void Flash(int cell)
    {
        _flash[cell] = flashSeconds;
        _flashing = true;
    }

    private static string Phrase(BiomeMap.Biome biome)
    {
        return BiomeMap.IsWater(biome) ? "island" : biome.ToString().ToLowerInvariant();
    }

    private IEnumerator Glide(Civilisation civ, RectTransform button, Vector2 start, Vector2 end)
    {
        float z = button.position.z;
        for (float t = 0f; t < 1f && button != null; t += Time.deltaTime / moveSeconds)
        {
            Vector3 at = _map.WorldPoint(Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t)));
            button.position = new Vector3(at.x, at.y, z);
            yield return null;
        }
        if (button != null)
            KeepOnScreen.PlaceAt(button, _map.WorldPoint(civ.data.city));
    }
}
