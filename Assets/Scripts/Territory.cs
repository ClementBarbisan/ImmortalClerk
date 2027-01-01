using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The lands of the continent and who holds them. The map is cut into a grid of lands; each civilisation
/// starts with those around its city. Every few years each civilisation's leanings act on its borders:
/// - high conquest: it conquers neighbouring lands, free or held by others;
/// - high religion: it converts neighbouring lands, which then join it (across the sea too, once it can sail
///   or fly), and may convert its allies as they are;
/// - a people with only its city left can lose it: conquered, it is no more; converted, it takes the other's faith;
/// - high social life: its trust grows (Civilisation.AddTrustBonus);
/// - high science: others find it harder to conquer its lands.
/// The lands are shown over the map in each civilisation's colour. They are made anew each game, and kept in its save.
/// </summary>
[RequireComponent(typeof(BiomeMap))]
public partial class Territory : MonoBehaviour
{
    public static Territory Instance { get; private set; }

    [Tooltip("Lands across the map; the rows follow the map's shape.")]
    [Range(8, 64)] public int landsAcross = 28;
    [Tooltip("Radius of a civilisation's first lands, as a share of the map's height.")]
    [Range(0.02f, 0.3f)] public float startRadius = 0.09f;
    [Tooltip("Each civilisation starts with at least this many lands, when there are enough around its city.")]
    [Range(1, 30)] public int firstLands = 10;
    [Tooltip("How far from its city a civilisation's first lands can be, as a share of the map's height.")]
    [Range(0.02f, 0.6f)] public float firstLandsWithin = 0.25f;
    [Tooltip("Years between two turns of the borders.")]
    [Min(1)] public int yearsPerTurn = 10;
    [Tooltip("A leaning from this value on is high and acts on the borders.")]
    [Range(0f, 100f)] public float highValue = 60f;
    [Tooltip("Chance to take a land each turn, at a leaning just high, and at 100.")]
    public Vector2 takeChance = new Vector2(0.35f, 0.9f);
    [Tooltip("How much of a conquest a high science stops, at a science just high, and at 100.")]
    public Vector2 scienceDefence = new Vector2(0.4f, 0.85f);
    [Tooltip("How much of a conversion a high religion of the land's holder stops.")]
    [Range(0f, 1f)] public float faithDefence = 0.5f;
    [Tooltip("Chance each turn that a people of high religion converts an ally whose own religion isn't high, at " +
             "just high, and at 100. Allies' lands are never taken.")]
    public Vector2 allyFaithChance = new Vector2(0.08f, 0.3f);
    [Tooltip("Trust gained each turn by a civilisation with a high social life, at just high, and at 100.")]
    public Vector2 trustGain = new Vector2(2f, 6f);
    [Tooltip("The most trust a social life can add.")]
    public float maxTrustBonus = 30f;
    [Tooltip("Trust bonus lost each turn while social life isn't high.")]
    public float trustDecay = 1f;
    [Tooltip("How strongly the lands are tinted over the map.")]
    [Range(0f, 1f)] public float tint = 0.45f;
    [Tooltip("Seconds a land that changes hands flashes, so it can be seen happening.")]
    public float flashSeconds = 2.5f;

    private static readonly Color[] Colours =
    {
        new Color(0.12f, 0.45f, 0.45f), // teal
        new Color(0.66f, 0.27f, 0.16f), // rust
        new Color(0.80f, 0.62f, 0.18f), // gold
        new Color(0.45f, 0.24f, 0.45f), // plum
        new Color(0.38f, 0.50f, 0.20f), // olive
        new Color(0.20f, 0.30f, 0.60f), // blue
        // For those who join during the game (Schisms).
        new Color(0.78f, 0.47f, 0.50f), // rose
        new Color(0.42f, 0.62f, 0.72f), // sky
        new Color(0.42f, 0.30f, 0.20f), // brown
        new Color(0.56f, 0.56f, 0.52f), // stone
    };

    private int _cols;
    private int _rows;
    private bool[] _isLand;
    private Civilisation[] _owner;
    private readonly Dictionary<Civilisation, int> _capital = new Dictionary<Civilisation, int>();
    private readonly List<Civilisation> _civs = new List<Civilisation>();
    private int _lastTurnYear = -1;
    private Texture2D _texture;
    private BiomeMap _map;
    /// <summary>Time left in each land's flash after it changed hands.</summary>
    private float[] _flash;
    private bool _flashing;

    private const int FramesToSettle = 3;
    private int _frames;

    private void Awake()
    {
        Instance = this;
        _map = GetComponent<BiomeMap>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (_texture != null)
            Destroy(_texture);
    }

    /// <summary>True once the lands are shared out.</summary>
    public bool Ready => _owner != null;

    /// <summary>A copy of the coloured lands, drawn over the map, which outlives them.</summary>
    public Texture2D CopyPicture()
    {
        Paint();
        return Instantiate(_texture);
    }

    /// <summary>How many lands a civilisation holds.</summary>
    public int LandsOf(Civilisation civ)
    {
        if (_owner == null)
            return 0;
        int count = 0;
        foreach (Civilisation owner in _owner)
            if (owner == civ)
                count++;
        return count;
    }

    /// <summary>The colour of a civilisation's lands.</summary>
    public Color ColourOf(Civilisation civ)
    {
        int index = _civs.IndexOf(civ);
        return Colours[(index < 0 ? 0 : index) % Colours.Length];
    }

    private void Update()
    {
        if (Player.Instance == null || _map == null || !_map.Ready)
            return;
        int year = Player.Instance.turn;
        // As soon as the peoples are on the map: their names and the screen's frame take a few frames to settle.
        if (_owner == null)
        {
            if (++_frames >= FramesToSettle)
                Build();
            return;
        }
        UpdateHabitat(year);
        UpdateRuins(year);
        if (year - _lastTurnYear >= yearsPerTurn)
        {
            _lastTurnYear = year;
            Turn();
        }
        if (_flashing)
        {
            _flashing = false;
            for (int i = 0; i < _flash.Length; i++)
            {
                if (_flash[i] <= 0f)
                    continue;
                _flash[i] -= Time.deltaTime;
                _flashing |= _flash[i] > 0f;
            }
            Paint();
        }
    }

    // ---------------------------------------------------------------- Setting up

    private void Build()
    {
        float aspect = _map.Aspect;
        _cols = landsAcross;
        _rows = Mathf.Max(4, Mathf.RoundToInt(landsAcross / Mathf.Max(0.1f, aspect)));
        _isLand = new bool[_cols * _rows];
        _owner = new Civilisation[_cols * _rows];
        _flash = new float[_cols * _rows];
        for (int y = 0; y < _rows; y++)
            for (int x = 0; x < _cols; x++)
                _isLand[Index(x, y)] = !BiomeMap.IsWater(_map.BiomeAt(Centre(x, y)));

        _civs.Clear();
        _civs.AddRange(FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        _civs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        // Each land near a city goes to the nearest one; the city's own land always does.
        foreach (Civilisation civ in _civs)
        {
            Vector2 city = Planet.PlaceOf(civ);
            int capital = CellAt(city);
            _cityAt[civ] = city;
            _capital[civ] = capital;
            _isLand[capital] = true;
        }
        for (int i = 0; i < _owner.Length; i++)
        {
            if (!_isLand[i])
                continue;
            Civilisation nearest = null;
            float best = startRadius;
            foreach (Civilisation civ in _civs)
            {
                float distance = Distance(i, _capital[civ], aspect);
                if (distance <= best)
                {
                    best = distance;
                    nearest = civ;
                }
            }
            _owner[i] = nearest;
        }
        foreach (Civilisation civ in _civs)
            _owner[_capital[civ]] = civ;
        if (GameSave.Loaded == null)
            ShareFirstLands(aspect);
        // Kept in the save, so that the city is found again where it was founded.
        foreach (Civilisation civ in _civs)
            civ.data.city = _cityAt[civ];
        Restore(GameSave.Loaded);
        StartHabitat(GameSave.Loaded);
        StartRuins(GameSave.Loaded);

        _lastTurnYear = Player.Instance.turn;
        BuildOverlay();
        Paint();
        foreach (Civilisation civ in _civs)
            Debug.Log("[Lands] " + civ.DisplayName + " starts with " + LandsOf(civ) + " lands.");
    }

    /// <summary>
    /// Each civilisation in turn takes one more free land next to its own, near its city and good to live in, until
    /// all have enough to begin with. When none is left, the nearest across a strait will do.
    /// </summary>
    private void ShareFirstLands(float aspect)
    {
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (Civilisation civ in _civs)
            {
                if (LandsOf(civ) >= firstLands)
                    continue;
                int best = -1;
                float bestScore = float.MaxValue;
                for (int i = 0; i < _owner.Length; i++)
                {
                    if (!_isLand[i] || _owner[i] != null)
                        continue;
                    float distance = Distance(i, _capital[civ], aspect);
                    float score = distance - 0.002f * StartsAt(BiomeOf(i)) + (NextTo(i, civ) ? 0f : 1f);
                    if (distance > firstLandsWithin || score >= bestScore)
                        continue;
                    bestScore = score;
                    best = i;
                }
                if (best < 0)
                    continue;
                _owner[best] = civ;
                grew = true;
            }
        }
    }

    /// <summary>True if a civilisation holds one of the eight lands around this one.</summary>
    private bool NextTo(int cell, Civilisation civ)
    {
        int x = cell % _cols, y = cell / _cols;
        for (int ny = Mathf.Max(0, y - 1); ny <= Mathf.Min(_rows - 1, y + 1); ny++)
            for (int nx = Mathf.Max(0, x - 1); nx <= Mathf.Min(_cols - 1, x + 1); nx++)
                if (_owner[Index(nx, ny)] == civ)
                    return true;
        return false;
    }

    /// <summary>Writes who holds each land.</summary>
    public void Save(GameSave.State state)
    {
        state.landsAcross = _cols;
        state.landWear.AddRange(_wear);
        state.ruins.AddRange(_sites);
        state.keepsRelics = true;
        foreach (Civilisation owner in _owner)
            state.lands.Add(owner == null ? -1 : state.peoples.FindIndex(x => x.name == owner.name));
    }

    /// <summary>In a continued game, the lands are as they were left.</summary>
    private void Restore(GameSave.State state)
    {
        if (state == null)
            return;
        if (state.landsAcross != _cols || state.lands.Count != _owner.Length)
        {
            Debug.LogWarning("[Save] The lands were cut differently in this save: they start again.");
            return;
        }
        for (int i = 0; i < _owner.Length; i++)
        {
            int index = state.lands[i];
            _owner[i] = index < 0 || index >= state.peoples.Count
                ? null
                : _civs.Find(x => x.name == state.peoples[index].name);
        }
    }

    private void BuildOverlay()
    {
        _texture = new Texture2D(_cols * PixelsPerLand, _rows * PixelsPerLand, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Planet.Instance.Cover("lands", _texture);
    }

    /// <summary>Texture pixels per land, enough for smooth, winding borders.</summary>
    private const int PixelsPerLand = 16;

    /// <summary>Which overlay pixels are over land (not sea), so only the land is tinted.</summary>
    private bool[] _landPixel;
    /// <summary>
    /// The land each overlay pixel belongs to. Lands aren't squares: each has a point placed at random in
    /// its cell, a pixel goes to the nearest point, and the pixels are first shifted by a noise, so the
    /// borders wind like real ones.
    /// </summary>
    private int[] _pixelLand;
    [Tooltip("How much the land borders wind, in lands.")]
    [Range(0f, 1.5f)] public float borderWobble = 0.55f;

    private void BuildPixelLands(int width, int height)
    {
        System.Random random = new System.Random(_cols * 7919 + _rows);
        Vector2[] seeds = new Vector2[_cols * _rows];
        for (int i = 0; i < seeds.Length; i++)
            seeds[i] = new Vector2(i % _cols + 0.2f + 0.6f * (float)random.NextDouble(),
                                   i / _cols + 0.2f + 0.6f * (float)random.NextDouble());
        float noiseX = random.Next(0, 1000), noiseY = random.Next(0, 1000);
        _pixelLand = new int[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // In land units: one land is 1 x 1.
                float u = (x + 0.5f) / PixelsPerLand;
                float v = (y + 0.5f) / PixelsPerLand;
                float wu = u + borderWobble * (Wobble(u * 0.7f + noiseX, v * 0.7f) +
                                               0.5f * Wobble(u * 1.9f + noiseX, v * 1.9f + 50f));
                float wv = v + borderWobble * (Wobble(u * 0.7f, v * 0.7f + noiseY) +
                                               0.5f * Wobble(u * 1.9f + 50f, v * 1.9f + noiseY));
                int cx = Mathf.Clamp(Mathf.FloorToInt(wu), 0, _cols - 1);
                int cy = Mathf.Clamp(Mathf.FloorToInt(wv), 0, _rows - 1);
                int best = Index(cx, cy);
                float bestDistance = float.MaxValue;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= _cols || ny >= _rows)
                            continue;
                        float distance = (seeds[Index(nx, ny)] - new Vector2(wu, wv)).sqrMagnitude;
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = Index(nx, ny);
                        }
                    }
                }
                _pixelLand[y * width + x] = best;
            }
        }
    }

    /// <summary>Smooth noise from -0.5 to 0.5.</summary>
    private static float Wobble(float x, float y)
    {
        return Mathf.PerlinNoise(x, y) - 0.5f;
    }

    private void Paint()
    {
        if (_texture == null)
            return;
        int width = _cols * PixelsPerLand;
        int height = _rows * PixelsPerLand;
        if (_landPixel == null)
        {
            _landPixel = new bool[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    _landPixel[y * width + x] =
                        !BiomeMap.IsWater(_map.BiomeAt(new Vector2((x + 0.5f) / width, (y + 0.5f) / height)));
            BuildPixelLands(width, height);
        }

        // The holder of each pixel: its land's holder, on land only.
        Civilisation[] holder = new Civilisation[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (_landPixel[y * width + x])
                    holder[y * width + x] = _owner[_pixelLand[y * width + x]];

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int p = y * width + x;
                Civilisation owner = holder[p];
                if (!_landPixel[p])
                    continue;
                int land = _pixelLand[p];
                // A worn land turns to dust, whoever holds it.
                float dust = Mathf.Clamp01(_wear[land] / 60f);
                if (owner == null)
                {
                    if (dust > 0.05f || _flash[land] > 0f)
                        pixels[p] = new Color(Dust.r, Dust.g, Dust.b, dust * 0.65f);
                    continue;
                }
                // A border where a neighbouring pixel (up to 2 away) is held by someone else, or no one,
                // except the sea: the coast is border enough.
                bool edge = false;
                for (int d = 1; d <= 2 && !edge; d++)
                {
                    edge = Differs(holder, x - d, y, width, height, owner) ||
                           Differs(holder, x + d, y, width, height, owner) ||
                           Differs(holder, x, y - d, width, height, owner) ||
                           Differs(holder, x, y + d, width, height, owner);
                }
                Color colour;
                if (edge)
                {
                    colour = Color.Lerp(ColourOf(owner), Color.black, 0.25f);
                    colour.a = owner.done ? 0.4f : 0.95f;
                }
                else
                {
                    colour = ColourOf(owner);
                    // A civilisation that turned away fades.
                    colour.a = owner.done ? tint * 0.4f : tint;
                    colour = Color.Lerp(colour, new Color(Dust.r, Dust.g, Dust.b, 0.75f), dust * 0.7f);
                }
                if (_flash[land] > 0f)
                {
                    // A land that just changed hands pulses bright in its new colour.
                    float pulse = Mathf.Abs(Mathf.Sin(_flash[land] * Mathf.PI * 2f)) *
                                  Mathf.Clamp01(_flash[land] / flashSeconds + 0.3f);
                    colour = Color.Lerp(colour, Color.white, pulse * 0.6f);
                    colour.a = Mathf.Lerp(colour.a, 0.95f, pulse);
                }
                pixels[p] = colour;
            }
        }
        _texture.SetPixels(pixels);
        _texture.Apply();
    }

    /// <summary>True if the pixel at x, y is land held by someone other than owner (or by no one).</summary>
    private bool Differs(Civilisation[] holder, int x, int y, int width, int height, Civilisation owner)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
            return false;
        int p = y * width + x;
        return _landPixel[p] && holder[p] != owner;
    }

    // ---------------------------------------------------------------- Turns

    private void Turn()
    {
        List<Civilisation> order = new List<Civilisation>(_civs);
        // A different order each turn, so no one always moves first.
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        bool changed = false;
        foreach (Civilisation civ in order)
        {
            if (civ == null || civ.done)
                continue;
            Vector4 values = civ.Values;
            // Their ideas (greed, altruism...) weigh on it too.
            float warlike = civ.Warlike;
            if (warlike >= highValue)
                changed |= Expand(civ, warlike, true);
            // A people that took another's faith no longer spreads its own.
            if (values.x >= highValue && civ.FaithLeader == null)
            {
                changed |= Expand(civ, values.x, false);
                changed |= ConvertAllies(civ, values.x);
            }
            if (values.y >= highValue)
                civ.AddTrustBonus(Mathf.Lerp(trustGain.x, trustGain.y, Strength(values.y)), maxTrustBonus);
            else
                civ.AddTrustBonus(-trustDecay, maxTrustBonus);
        }
        if (changed)
            Paint();
    }

    /// <summary>How far past high a leaning is, from 0 (just high) to 1 (100).</summary>
    private float Strength(float value)
    {
        return Mathf.Clamp01((value - highValue) / Mathf.Max(1f, 100f - highValue));
    }

    /// <summary>Faith passes between friends: an ally may take it, keeping all its lands.</summary>
    private bool ConvertAllies(Civilisation civ, float value)
    {
        bool changed = false;
        foreach (Civilisation ally in _civs)
        {
            if (ally == null || ally == civ || ally.done || ally.FaithLeader == civ || !Diplomacy.AreAllies(civ, ally) ||
                ally.Values.x >= highValue ||
                Random.value > Mathf.Lerp(allyFaithChance.x, allyFaithChance.y, Strength(value)) *
                civ.Nature.preaching * ally.Nature.conversion)
                continue;
            ally.ConvertTo(civ);
            changed = true;
        }
        return changed;
    }

    /// <summary>
    /// True if the land can be taken: not a city, unless it is the last land of a living people (and, for a
    /// conversion, one that doesn't follow this faith yet).
    /// </summary>
    private bool CanTake(int cell, Civilisation civ, bool conquest)
    {
        Civilisation holder = _owner[cell];
        if (!conquest && holder != null && holder.FaithLeader == civ)
            return false;
        return !IsCapital(cell) || (holder != null && !holder.done && LandsOf(holder) == 1);
    }

    /// <summary>
    /// Tries to take one land next to the civilisation's own: by conquest (stopped by the holder's science)
    /// or by conversion (stopped by the holder's religion). Lands held by others come first; allies' lands
    /// are never taken. At war, a civilisation that can cross the sea (Diplomacy) also reaches its enemies'
    /// lands far away, and goes for them first.
    /// </summary>
    private bool Expand(Civilisation civ, float value, bool conquest)
    {
        List<int> held = new List<int>();
        List<int> free = new List<int>();
        List<int> enemy = new List<int>();
        bool overseas = Diplomacy.Instance != null && Diplomacy.Instance.CanSendExpeditions(civ);
        for (int i = 0; i < _owner.Length; i++)
        {
            if (!_isLand[i] || _owner[i] == civ || Diplomacy.AreAllies(civ, _owner[i]))
                continue;
            // Nor by force, during a truce.
            if (conquest && _owner[i] != null && Diplomacy.Instance != null &&
                Diplomacy.Instance.TruceLeft(civ, _owner[i]) > 0)
                continue;
            bool borders = Borders(i, civ);
            if (conquest && _owner[i] != null && CanTake(i, civ, true) && Diplomacy.AtWar(civ, _owner[i]) &&
                (borders || overseas))
                enemy.Add(i);
            // Missionaries sail too, to the lands of living peoples.
            bool mission = !conquest && overseas && _owner[i] != null && !_owner[i].done;
            if (!borders && !mission)
                continue;
            if (_owner[i] == null)
                free.Add(i);
            else if (CanTake(i, civ, conquest))
                held.Add(i);
        }
        // At war, the enemy's lands come first.
        if (enemy.Count > 0)
        {
            held = enemy;
            free.Clear();
        }
        if (held.Count == 0 && free.Count == 0)
            return false;

        // Conquest goes for others' lands when there are any; faith spreads to whatever is nearest.
        int target = conquest && held.Count > 0 || free.Count == 0
            ? held[Random.Range(0, held.Count)]
            : (held.Count > 0 && Random.value < 0.5f ? held[Random.Range(0, held.Count)] : free[Random.Range(0, free.Count)]);
        Civilisation holder = _owner[target];

        float chance = Mathf.Lerp(takeChance.x, takeChance.y, Strength(value));
        if (holder != null && !holder.done)
        {
            Vector4 defence = holder.Values;
            if (conquest && defence.z >= highValue)
                chance *= 1f - Mathf.Lerp(scienceDefence.x, scienceDefence.y, Strength(defence.z));
            if (!conquest && defence.x >= highValue)
                chance *= 1f - faithDefence;
            chance *= conquest ? holder.Nature.weakness : holder.Nature.conversion;
        }
        if (!conquest)
            chance *= civ.Nature.preaching;
        if (Random.value > chance)
        {
            if (holder != null && !holder.done && conquest)
            {
                civ.Battle(holder, false);
                holder.Battle(civ, true);
            }
            if (holder != null && conquest)
                Debug.Log("[Lands] " + holder.DisplayName + " holds off " + civ.DisplayName + "'s armies.");
            return false;
        }

        // Taking a land by force from a people they aren't at war with starts a war.
        if (conquest && holder != null && !holder.done && !Diplomacy.AtWar(civ, holder) && Diplomacy.Instance != null)
            Diplomacy.Instance.DeclareWar(civ, holder,
                "Their armies crossed into the lands of the " + holder.DisplayName + " people.");
        if (conquest && holder != null && !holder.done)
        {
            civ.Battle(holder, true);
            holder.Battle(civ, false);
        }
        bool lastCity = holder != null && !holder.done && IsCapital(target);
        _flash[target] = flashSeconds;
        _flashing = true;
        if (lastCity && !conquest)
        {
            // They keep their city, but take the other people's faith.
            holder.ConvertTo(civ);
            return true;
        }
        _owner[target] = civ;
        if (lastCity)
        {
            holder.FallTo(civ);
            return true;
        }
        civ.GainedLand(holder, conquest);
        if (holder != null)
            holder.LostLand(civ, conquest);
        else
            Debug.Log("[Lands] " + civ.DisplayName + (conquest ? " conquers" : " converts") + " a free land (" +
                      _map.BiomeAt(Centre(target % _cols, target / _cols)) + ").");
        return true;
    }

    /// <summary>Settles up to that many free lands next to a people's own. Returns how many.</summary>
    public int Settle(Civilisation civ, int count)
    {
        if (_owner == null)
            return 0;
        int settled = 0;
        for (; settled < count; settled++)
        {
            List<int> free = new List<int>();
            for (int i = 0; i < _owner.Length; i++)
                if (_isLand[i] && _owner[i] == null && Borders(i, civ))
                    free.Add(i);
            if (free.Count == 0)
                break;
            int cell = free[Random.Range(0, free.Count)];
            _owner[cell] = civ;
            Flash(cell);
        }
        if (settled > 0)
            Paint();
        return settled;
    }

    /// <summary>
    /// A disaster empties one of the civilisation's lands (never its city), on its border if it can: it goes
    /// back to the wild. True if a land was lost.
    /// </summary>
    public bool LoseLand(Civilisation civ)
    {
        if (_owner == null)
            return false;
        List<int> lands = new List<int>();
        List<int> edge = new List<int>();
        for (int i = 0; i < _owner.Length; i++)
        {
            if (_owner[i] != civ || IsCapital(i))
                continue;
            lands.Add(i);
            int x = i % _cols, y = i / _cols;
            if ((x > 0 && _owner[i - 1] != civ) || (x < _cols - 1 && _owner[i + 1] != civ) ||
                (y > 0 && _owner[i - _cols] != civ) || (y < _rows - 1 && _owner[i + _cols] != civ))
                edge.Add(i);
        }
        List<int> pool = edge.Count > 0 ? edge : lands;
        if (pool.Count == 0)
            return false;
        int cell = pool[Random.Range(0, pool.Count)];
        _owner[cell] = null;
        _flash[cell] = flashSeconds;
        _flashing = true;
        Paint();
        return true;
    }

    private bool IsCapital(int cell)
    {
        foreach (int capital in _capital.Values)
            if (capital == cell)
                return true;
        return false;
    }

    /// <summary>True if one of the cell's four neighbours belongs to civ.</summary>
    private bool Borders(int cell, Civilisation civ)
    {
        int x = cell % _cols;
        int y = cell / _cols;
        return (x > 0 && _owner[cell - 1] == civ) || (x < _cols - 1 && _owner[cell + 1] == civ) ||
               (y > 0 && _owner[cell - _cols] == civ) || (y < _rows - 1 && _owner[cell + _cols] == civ);
    }

    // ---------------------------------------------------------------- Grid

    private int Index(int x, int y) => y * _cols + x;

    private Vector2 Centre(int x, int y) => new Vector2((x + 0.5f) / _cols, (y + 0.5f) / _rows);

    private int CellAt(Vector2 point)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(point.x * _cols), 0, _cols - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(point.y * _rows), 0, _rows - 1);
        return Index(x, y);
    }

    /// <summary>Distance between two cells' centres, in shares of the map's height.</summary>
    private float Distance(int a, int b, float aspect)
    {
        Vector2 pa = Centre(a % _cols, a / _cols);
        Vector2 pb = Centre(b % _cols, b / _cols);
        Vector2 delta = pa - pb;
        delta.x *= aspect;
        return delta.magnitude;
    }
}
