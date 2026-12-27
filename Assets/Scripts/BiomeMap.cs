using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The world map behind the civilisations: a new continent every game, painted with biomes
/// (oceans, coasts, deserts, plains, forests, jungles, swamps, taiga, tundra, hills and mountains).
/// It tells where a civilisation can settle and describes the land at any point of the map.
/// Positions are normalised: 0,0 is the bottom left of the background, 1,1 its top right.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class BiomeMap : MonoBehaviour
{
    public enum Biome
    {
        DeepOcean, Ocean, Beach, Desert, Savanna, Grassland, Forest, Jungle, Swamp, Taiga, Tundra, Hills,
        Mountains, SnowPeaks
    }

    public static BiomeMap Instance { get; private set; }

    [Tooltip("0: a new world every game. Any other value always makes the same world.")]
    public int seed = 0;
    [Tooltip("Width of the map texture in pixels; its height follows the background's shape.")]
    [Range(64, 1024)] public int resolution = 384;
    [Tooltip("The height of the sea; how much land there is comes from landShare.")]
    [Range(0.2f, 0.7f)] public float seaLevel = 0.4f;
    [Tooltip("How many regions fit across the map: higher gives smaller, more varied lands.")]
    [Range(1f, 8f)] public float scale = 3f;
    [Tooltip("How strongly the edges of the map sink into the sea, so the land forms a continent.")]
    [Range(0f, 1f)] public float edgeOcean = 0.6f;

    [Tooltip("Share of the map that is land in a new world, whatever its seed; it varies a little around it.")]
    [Range(0.15f, 0.5f)] public float landShare = 0.38f;
    [Tooltip("Islands smaller than this share of the map sink into the sea.")]
    [Range(0f, 0.05f)] public float smallestIsland = 0.013f;
    [Tooltip("Share of the map each people should have for itself on the land it begins on.")]
    [Range(0f, 0.1f)] public float roomToBegin = 0.04f;

    private Biome[,] _biomes;
    private float[,] _elevation;
    /// <summary>The number of the land each point is on (0 at sea), and the size of each land in points.</summary>
    private int[,] _landOf;
    private readonly List<int> _landSizes = new List<int>();
    private int _width;
    private int _height;
    private Texture2D _texture;

    public bool Ready => _biomes != null;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (_texture != null)
            Destroy(_texture);
    }

    // ---------------------------------------------------------------- Generation

    /// <summary>The map's width over its height, fixed when the world is made: it shapes the land.</summary>
    public float Aspect { get; private set; }

    /// <summary>The Aspect of a saved world, or 0 for the window's.</summary>
    [System.NonSerialized] public float savedAspect;

    /// <summary>
    /// False for the games saved before every world had enough land: they keep the map they were begun on.
    /// </summary>
    [System.NonSerialized] public bool enoughLand = true;

    /// <summary>Makes a new world and shows it on this object (a RawImage is added if it has none).</summary>
    public void Generate()
    {
        Instance = this;
        int worldSeed = seed != 0 ? seed : Random.Range(1, int.MaxValue);
        System.Random random = new System.Random(worldSeed);
        Vector2 elevationOffset = new Vector2(random.Next(0, 1000), random.Next(0, 1000));
        Vector2 moistureOffset = new Vector2(random.Next(0, 1000), random.Next(0, 1000));
        Vector2 heatOffset = new Vector2(random.Next(0, 1000), random.Next(0, 1000));

        Rect rect = ((RectTransform)transform).rect;
        float aspect = rect.width > 1f && rect.height > 1f
            ? rect.width / rect.height
            : (float)Screen.width / Mathf.Max(1, Screen.height);
        if (savedAspect > 0f)
            aspect = savedAspect;
        Aspect = aspect;
        _width = resolution;
        _height = Mathf.Max(16, Mathf.RoundToInt(resolution / Mathf.Max(0.1f, aspect)));
        _biomes = new Biome[_width, _height];
        _elevation = new float[_width, _height];
        float[,] moisture = new float[_width, _height];
        float[,] heatNoise = new float[_width, _height];

        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                float u = (x + 0.5f) / _width;
                float v = (y + 0.5f) / _height;
                float nx = u * scale * aspect;
                float ny = v * scale;
                _elevation[x, y] = Fbm(nx + elevationOffset.x, ny + elevationOffset.y, 5);
                moisture[x, y] = Fbm(nx * 1.3f + moistureOffset.x, ny * 1.3f + moistureOffset.y, 4);
                heatNoise[x, y] = Fbm(nx + heatOffset.x, ny + heatOffset.y, 3);
            }
        }
        // Perlin noise stays near 0.5: stretch it to 0..1 so every biome can appear.
        Normalise(_elevation);
        Normalise(moisture);
        Normalise(heatNoise);

        // How far each point is from the sinking edges: 0 on the map's edge, 1 well inside.
        float[,] inside = new float[_width, _height];
        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                float u = (x + 0.5f) / _width;
                float v = (y + 0.5f) / _height;
                // Sink the edges so the land forms a continent with seas around it.
                float edge = Mathf.Min(Mathf.Min(u, 1f - u) * aspect, Mathf.Min(v, 1f - v)) * 2f;
                inside[x, y] = Mathf.SmoothStep(0f, 1f, edge / 0.4f);
                _elevation[x, y] -= edgeOcean * 0.45f * (1f - Mathf.SmoothStep(0f, 0.4f, edge));
            }
        }
        if (enoughLand)
            RaiseLand(inside, landShare + 0.06f * ((float)random.NextDouble() - 0.5f));

        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                float v = (y + 0.5f) / _height;
                float e = _elevation[x, y];
                // North (top) is cold, south (bottom) is hot, with some noise; height cools the land.
                float land = Mathf.Max(0f, e - seaLevel) / Mathf.Max(0.01f, 1f - seaLevel);
                float heat = Mathf.Clamp01((1f - v) * 0.85f + (heatNoise[x, y] - 0.5f) * 0.4f + 0.18f - land * 0.35f);
                _biomes[x, y] = Classify(e, moisture[x, y], heat);
            }
        }

        FindLands();
        Paint();
    }

    /// <summary>
    /// Raises (or lowers) the world until the wanted share of it is land, not counting the smallest islands, which
    /// sink. The edges stay at sea, and the mountains don't get higher.
    /// </summary>
    private void RaiseLand(float[,] inside, float wanted)
    {
        float[,] before = _elevation;
        int points = _width * _height;
        float smallest = smallestIsland * points;
        float low = -0.6f, high = 0.6f;
        for (int step = 0; step < 10; step++)
        {
            float raise = (low + high) / 2f;
            _elevation = new float[_width, _height];
            for (int x = 0; x < _width; x++)
                for (int y = 0; y < _height; y++)
                    _elevation[x, y] = before[x, y] + raise * inside[x, y];
            FindLands();
            int land = 0;
            foreach (int size in _landSizes)
                if (size >= smallest)
                    land += size;
            if (land < wanted * points)
                low = raise;
            else
                high = raise;
        }

        float oldTop = seaLevel, newTop = seaLevel;
        for (int x = 0; x < _width; x++)
        {
            for (int y = 0; y < _height; y++)
            {
                oldTop = Mathf.Max(oldTop, before[x, y]);
                newTop = Mathf.Max(newTop, _elevation[x, y]);
            }
        }
        float flatten = Mathf.Min(1f, (oldTop - seaLevel) / Mathf.Max(0.01f, newTop - seaLevel));
        for (int x = 0; x < _width; x++)
        {
            for (int y = 0; y < _height; y++)
            {
                int land = _landOf[x, y];
                if (land == 0)
                    continue;
                float above = _elevation[x, y] - seaLevel;
                // A sunken island leaves shallow water.
                _elevation[x, y] = seaLevel + (_landSizes[land] < smallest ? -0.01f - above * 0.2f : above * flatten);
            }
        }
    }

    /// <summary>Tells the separate lands of the world from each other, and measures them.</summary>
    private void FindLands()
    {
        _landOf = new int[_width, _height];
        _landSizes.Clear();
        _landSizes.Add(0);
        Stack<int> next = new Stack<int>();
        for (int start = 0; start < _width * _height; start++)
        {
            int land = _landSizes.Count, size = 0;
            Reach(start % _width, start / _width, land, next);
            if (next.Count == 0)
                continue;
            while (next.Count > 0)
            {
                int at = next.Pop(), x = at % _width, y = at / _width;
                size++;
                Reach(x - 1, y, land, next);
                Reach(x + 1, y, land, next);
                Reach(x, y - 1, land, next);
                Reach(x, y + 1, land, next);
            }
            _landSizes.Add(size);
        }
    }

    private void Reach(int x, int y, int land, Stack<int> next)
    {
        if (x < 0 || y < 0 || x >= _width || y >= _height || _landOf[x, y] != 0 || _elevation[x, y] < seaLevel)
            return;
        _landOf[x, y] = land;
        next.Push(y * _width + x);
    }

    /// <summary>The number of the land at a place of the map, 0 at sea.</summary>
    private int LandAt(Vector2 position)
    {
        return _landOf[Mathf.Clamp(Mathf.FloorToInt(position.x * _width), 0, _width - 1),
                       Mathf.Clamp(Mathf.FloorToInt(position.y * _height), 0, _height - 1)];
    }

    /// <summary>
    /// How cramped a people would be at a place, from 0 to 1: the land there, shared with those already on it,
    /// against the room each should have.
    /// </summary>
    private float Cramped(Vector2 position, List<Vector2> others)
    {
        int land = LandAt(position), sharing = 1;
        foreach (Vector2 other in others)
            if (LandAt(other) == land)
                sharing++;
        float room = (float)_landSizes[land] / (_width * _height) / sharing;
        return Mathf.Clamp01(1f - room / Mathf.Max(0.001f, roomToBegin));
    }

    /// <summary>A copy of the painted map, which outlives it.</summary>
    public Texture2D CopyPicture()
    {
        return Instantiate(_texture);
    }

    private Biome Classify(float elevation, float moisture, float heat)
    {
        if (elevation < seaLevel - 0.08f)
            return Biome.DeepOcean;
        if (elevation < seaLevel)
            return Biome.Ocean;
        float height = (elevation - seaLevel) / Mathf.Max(0.01f, 1f - seaLevel);
        if (height > 0.7f)
            return Biome.SnowPeaks;
        if (height > 0.52f)
            return Biome.Mountains;
        if (height < 0.025f)
            return heat < 0.25f ? Biome.Tundra : Biome.Beach;
        if (height > 0.4f)
            return heat < 0.25f ? Biome.Tundra : Biome.Hills;
        if (heat < 0.22f)
            return Biome.Tundra;
        if (heat < 0.4f)
            return moisture > 0.45f ? Biome.Taiga : Biome.Tundra;
        if (heat < 0.68f)
        {
            if (moisture < 0.45f) return Biome.Grassland;
            if (moisture > 0.7f && height < 0.12f) return Biome.Swamp;
            return Biome.Forest;
        }
        if (moisture < 0.42f) return Biome.Desert;
        if (moisture < 0.55f) return Biome.Savanna;
        return moisture > 0.72f && height < 0.12f ? Biome.Swamp : Biome.Jungle;
    }

    private static void Normalise(float[,] values)
    {
        float min = float.MaxValue, max = float.MinValue;
        foreach (float value in values)
        {
            min = Mathf.Min(min, value);
            max = Mathf.Max(max, value);
        }
        float range = Mathf.Max(0.0001f, max - min);
        for (int x = 0; x < values.GetLength(0); x++)
            for (int y = 0; y < values.GetLength(1); y++)
                values[x, y] = (values[x, y] - min) / range;
    }

    private static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f;
        float amplitude = 1f;
        float frequency = 1f;
        float total = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x * frequency, y * frequency) * amplitude;
            total += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return sum / total;
    }

    /// <summary>Paints the biomes with some shading and darker coastlines.</summary>
    private void Paint()
    {
        if (_texture != null)
            Destroy(_texture);
        _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "Biome map"
        };
        Color[] pixels = new Color[_width * _height];
        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                Biome biome = _biomes[x, y];
                Color color = BiomeColor(biome);
                float e = _elevation[x, y];
                if (IsWater(biome))
                {
                    // Deeper water is darker.
                    color = Color.Lerp(color * 0.75f, color, Mathf.InverseLerp(seaLevel - 0.25f, seaLevel, e));
                }
                else
                {
                    // Light from the north-west.
                    float slope = Elevation(x - 1, y + 1) - Elevation(x + 1, y - 1);
                    color *= Mathf.Clamp(1f + slope * 9f, 0.75f, 1.25f);
                    if (IsCoast(x, y))
                        color *= 0.8f;
                }
                color.a = 1f;
                pixels[y * _width + x] = color;
            }
        }
        _texture.SetPixels(pixels);
        _texture.Apply();

        RawImage image = GetComponent<RawImage>();
        if (image == null)
            image = gameObject.AddComponent<RawImage>();
        image.texture = _texture;
        image.color = Color.white;
        // Clicks go through the map to the civilisations and word keepers.
        image.raycastTarget = false;
    }

    private float Elevation(int x, int y)
    {
        return _elevation[Mathf.Clamp(x, 0, _width - 1), Mathf.Clamp(y, 0, _height - 1)];
    }

    private bool IsCoast(int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (IsWater(_biomes[Mathf.Clamp(x + dx, 0, _width - 1), Mathf.Clamp(y + dy, 0, _height - 1)]))
                    return true;
        return false;
    }

    private static Color BiomeColor(Biome biome)
    {
        switch (biome)
        {
            case Biome.DeepOcean: return new Color(0.11f, 0.25f, 0.45f);
            case Biome.Ocean: return new Color(0.2f, 0.42f, 0.62f);
            case Biome.Beach: return new Color(0.86f, 0.8f, 0.6f);
            case Biome.Desert: return new Color(0.89f, 0.76f, 0.5f);
            case Biome.Savanna: return new Color(0.77f, 0.73f, 0.42f);
            case Biome.Grassland: return new Color(0.56f, 0.72f, 0.38f);
            case Biome.Forest: return new Color(0.27f, 0.5f, 0.27f);
            case Biome.Jungle: return new Color(0.13f, 0.43f, 0.22f);
            case Biome.Swamp: return new Color(0.33f, 0.42f, 0.3f);
            case Biome.Taiga: return new Color(0.27f, 0.42f, 0.36f);
            case Biome.Tundra: return new Color(0.72f, 0.75f, 0.7f);
            case Biome.Hills: return new Color(0.55f, 0.56f, 0.38f);
            case Biome.Mountains: return new Color(0.5f, 0.46f, 0.42f);
            default: return new Color(0.93f, 0.94f, 0.96f);
        }
    }

    // ---------------------------------------------------------------- Queries

    public static bool IsWater(Biome biome)
    {
        return biome == Biome.DeepOcean || biome == Biome.Ocean;
    }

    /// <summary>Land a people can settle: not the sea, nor the high mountains and peaks.</summary>
    public static bool IsHabitable(Biome biome)
    {
        return !IsWater(biome) && biome != Biome.Mountains && biome != Biome.SnowPeaks;
    }

    /// <summary>The bottom-right corner holds the speed and achievements buttons, the bottom-left one the log,
    /// the top-left one the year.</summary>
    private static bool UnderButtons(Vector2 position)
    {
        return (position.x > 0.66f && position.y < 0.17f) ||
               (position.x < 0.32f && (position.y < 0.3f || position.y > 0.82f));
    }

    /// <summary>True where a city moving there would be clear of the screen's edges and of the game's buttons.</summary>
    public static bool CanHoldCity(Vector2 position)
    {
        return position.x > 0.1f && position.x < 0.9f && position.y > 0.1f && position.y < 0.9f && !UnderButtons(position);
    }

    public Biome BiomeAt(Vector2 position)
    {
        if (!Ready)
            return Biome.Grassland;
        int x = Mathf.Clamp(Mathf.FloorToInt(position.x * _width), 0, _width - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(position.y * _height), 0, _height - 1);
        return _biomes[x, y];
    }

    /// <summary>
    /// Settlement spots for count civilisations on habitable land, inside the margin, as far apart as possible
    /// and in different biomes when it can. With goodLand, they also look for a place that feeds them, with land all
    /// around; without it, the places are those of the games saved before cities were kept in the save.
    /// </summary>
    public List<Vector2> PickSettlements(int count, float margin, float minDistance, bool goodLand)
    {
        List<Vector2> spots = new List<Vector2>();
        HashSet<Biome> used = new HashSet<Biome>();
        float aspect = (float)_width / Mathf.Max(1, _height);
        for (int i = 0; i < count; i++)
        {
            Vector2 best = new Vector2(Random.Range(margin, 1f - margin), Random.Range(margin, 1f - margin));
            float bestScore = float.MinValue;
            for (int attempt = 0; attempt < 600; attempt++)
            {
                Vector2 candidate = new Vector2(Random.Range(margin, 1f - margin), Random.Range(margin, 1f - margin));
                Biome biome = BiomeAt(candidate);
                // Near the screen's edge, the city would be pushed off its land.
                if (!IsHabitable(biome) || UnderButtons(candidate) || (goodLand && !CanHoldCity(candidate)))
                    continue;
                float nearest = 1f;
                foreach (Vector2 spot in spots)
                {
                    Vector2 delta = candidate - spot;
                    delta.x *= aspect;
                    nearest = Mathf.Min(nearest, delta.magnitude);
                }
                float score = Mathf.Min(nearest, minDistance * 2f) + (used.Contains(biome) ? 0f : 0.15f);
                if (nearest < minDistance)
                    score -= 1f;
                if (goodLand)
                    score -= Hardship(candidate, aspect) + 1.5f * Cramped(candidate, spots) + 2f * Mathf.Max(0f, minDistance * 1.6f - nearest);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            spots.Add(best);
            used.Add(BiomeAt(best));
        }
        return spots;
    }

    /// <summary>
    /// How hard a place would be to begin at, from 0: a poor land, or too little good land within a short walk.
    /// </summary>
    private float Hardship(Vector2 position, float aspect)
    {
        int good = 0, all = 0;
        for (int ring = 1; ring <= 3; ring++)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + ring * 0.5f) * Mathf.PI / 4f;
                Vector2 step = new Vector2(Mathf.Cos(angle) / aspect, Mathf.Sin(angle)) * (0.045f * ring);
                all++;
                // Not across the sea.
                if (Territory.StartsAt(BiomeAt(position + step)) >= 60f && !IsWater(BiomeAt(position + step * 0.5f)))
                    good++;
            }
        }
        return Mathf.Max(0f, 68f - Territory.StartsAt(BiomeAt(position))) * 0.025f +
               Mathf.Max(0f, 0.75f - (float)good / all) * 1.2f;
    }

    /// <summary>How the land looks around a map point, for the chronicler.</summary>
    public string Describe(Vector2 position)
    {
        Biome biome = BiomeAt(position);
        bool coast = false, mountains = false;
        // Look around within a short walk.
        for (int ring = 1; ring <= 2; ring++)
        {
            float radius = 0.035f * ring;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                Biome near = BiomeAt(position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                coast |= IsWater(near);
                mountains |= near == Biome.Mountains || near == Biome.SnowPeaks;
            }
        }

        string text = "They live " + BiomePhrase(biome);
        if (coast && biome != Biome.Beach)
            text += ", close to the sea";
        if (mountains && biome != Biome.Hills)
            text += ", in the shadow of high mountains";
        string north = position.y > 0.66f ? "north" : position.y < 0.33f ? "south" : "";
        string east = position.x > 0.66f ? "east" : position.x < 0.33f ? "west" : "";
        string side = north + east;
        text += side.Length > 0 ? ", in the " + side + " of the continent." : ", at the heart of the continent.";
        return text;
    }

    private static string BiomePhrase(Biome biome)
    {
        switch (biome)
        {
            case Biome.Beach: return "on sandy shores by the sea";
            case Biome.Desert: return "in a hot desert of dunes and rare oases";
            case Biome.Savanna: return "on dry savanna with scattered trees";
            case Biome.Grassland: return "on open grassy plains";
            case Biome.Forest: return "in deep green forests";
            case Biome.Jungle: return "in a steaming jungle";
            case Biome.Swamp: return "in misty marshes and swamps";
            case Biome.Taiga: return "in cold pine forests";
            case Biome.Tundra: return "on frozen treeless tundra";
            case Biome.Hills: return "among rolling rocky hills";
            case Biome.Mountains: return "high in the mountains";
            case Biome.SnowPeaks: return "among snowy peaks";
            default: return "on a small island in the sea";
        }
    }
}
