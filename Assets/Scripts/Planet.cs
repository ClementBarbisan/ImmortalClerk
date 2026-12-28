using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shows the world as a planet: drag it to turn it, use the wheel to come closer. Only drawing: the game keeps
/// thinking on the flat map (0..1 in both directions, see BiomeMap), whose west and east edges, all sea, meet behind.
/// Whatever stands on the map is pinned to the planet (OnPlanet) and goes round with it.
/// </summary>
[RequireComponent(typeof(BiomeMap))]
public class Planet : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public static Planet Instance { get; private set; }

    [Tooltip("The planet's radius, as a share of the screen's height.")]
    [Range(0.2f, 0.6f)] public float size = 0.43f;
    [Tooltip("How much closer the wheel can bring it.")]
    [Range(1f, 5f)] public float closest = 2.6f;
    [Tooltip("Seconds the planet takes to stop turning once let go.")]
    [Range(0f, 3f)] public float glideSeconds = 0.5f;

    /// <summary>What the flat map covers from south to north; the poles are beyond it.</summary>
    public const float MapLatitudes = 144f * Mathf.Deg2Rad;
    /// <summary>How far one can lean over the poles.</summary>
    private const float MostTilt = 70f * Mathf.Deg2Rad;

    private RectTransform _rect;
    private RectTransform _surface, _shade;
    private readonly List<PlanetSurface> _surfaces = new List<PlanetSurface>();
    private Texture2D _ground, _light, _sky;
    /// <summary>The longitude and latitude facing the player.</summary>
    private Vector2 _facing;
    private Vector2 _speed;
    private float _zoom = 1f, _wantedZoom = 1f;
    private bool _dragging;
    private Vector4 _drawn;

    /// <summary>Goes up each time the planet turned or changed size: what is drawn on it must be drawn again.</summary>
    public int Turns { get; private set; }

    /// <summary>True once the player has dragged it or used the wheel.</summary>
    public bool Moved { get; private set; }

    /// <summary>The planet's radius, in canvas units.</summary>
    public float Radius => _rect.rect.height * size * _zoom;

    /// <summary>Makes the planet of a map just generated.</summary>
    public static Planet Show(BiomeMap map)
    {
        Planet planet = map.GetComponent<Planet>();
        if (planet == null)
            planet = map.gameObject.AddComponent<Planet>();
        planet.Build(map);
        return planet;
    }

    private void Awake()
    {
        Instance = this;
        _rect = (RectTransform)transform;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        foreach (Texture2D texture in new[] { _ground, _light, _sky })
            if (texture != null)
                Destroy(texture);
    }

    // ---------------------------------------------------------------- From the map to the screen

    /// <summary>
    /// Where a point of the map (0..1) is drawn, in this object's space. Its z tells how much it faces the player:
    /// 1 in the middle of the planet, 0 on its edge, negative behind.
    /// </summary>
    public Vector3 Local(Vector2 at)
    {
        return Turned((at.x - 0.5f) * 2f * Mathf.PI, (at.y - 0.5f) * MapLatitudes);
    }

    /// <summary>The same for a longitude and a latitude.</summary>
    public Vector3 Turned(float longitude, float latitude)
    {
        longitude -= _facing.x;
        float flat = Mathf.Cos(latitude);
        float x = flat * Mathf.Sin(longitude), y = Mathf.Sin(latitude), z = flat * Mathf.Cos(longitude);
        float cos = Mathf.Cos(_facing.y), sin = Mathf.Sin(_facing.y);
        Vector2 centre = _rect.rect.center;
        return new Vector3(centre.x + x * Radius, centre.y + (y * cos - z * sin) * Radius, y * sin + z * cos);
    }

    /// <summary>The point of the map (0..1) drawn at a place of this object's space, on the side facing the player.</summary>
    private Vector2 MapAt(Vector2 local)
    {
        Vector2 seen = Vector2.ClampMagnitude((local - _rect.rect.center) / Radius, 1f);
        float depth = Mathf.Sqrt(Mathf.Max(0f, 1f - seen.sqrMagnitude));
        float cos = Mathf.Cos(_facing.y), sin = Mathf.Sin(_facing.y);
        float y = seen.y * cos + depth * sin, z = depth * cos - seen.y * sin;
        float longitude = Mathf.Atan2(seen.x, z) + _facing.x, latitude = Mathf.Asin(Mathf.Clamp(y, -1f, 1f));
        return new Vector2(Mathf.Repeat(longitude / (2f * Mathf.PI) + 0.5f, 1f), Mathf.Clamp01(latitude / MapLatitudes + 0.5f));
    }

    /// <summary>Where a people's city stands on the map (0..1), also while it moves.</summary>
    public static Vector2 PlaceOf(Civilisation civ)
    {
        OnPlanet pin = civ.OpenButton != null ? civ.OpenButton.GetComponent<OnPlanet>() : null;
        return pin != null ? pin.at : civ.data.city;
    }

    /// <summary>
    /// A place on land, in plain view and clear of the cities' names, for something that must be seen. When the player
    /// looks at the open sea, the land that faces them most.
    /// </summary>
    public Vector2 PlaceInView()
    {
        Civilisation[] civs = FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int attempt = 0; attempt < 150; attempt++)
        {
            // When it is close, only a part of the planet is on screen.
            Vector2 seen = MapAt(_rect.rect.center + Random.insideUnitCircle * (_rect.rect.height * Mathf.Min(0.3f, size * 0.7f)));
            if (OnLand(seen) && ClearOfCities(seen, civs))
                return seen;
        }
        Vector2 at = MapAt(_rect.rect.center);
        float best = float.MinValue;
        for (int attempt = 0; attempt < 600; attempt++)
        {
            Vector2 place = new Vector2(Random.value, Random.Range(0.08f, 0.92f));
            if (!OnLand(place))
                continue;
            // Land near a city is better than none.
            float facing = Local(place).z - (ClearOfCities(place, civs) ? 0f : 4f);
            if (facing <= best)
                continue;
            best = facing;
            at = place;
        }
        return at;
    }

    /// <summary>True if a place is on land, with some land around it, and not too near the poles.</summary>
    private static bool OnLand(Vector2 at)
    {
        if (at.y <= 0.08f || at.y >= 0.92f)
            return false;
        if (BiomeMap.Instance == null)
            return true;
        foreach (Vector2 step in new[] { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            if (BiomeMap.IsWater(BiomeMap.Instance.BiomeAt(at + step * 0.008f)))
                return false;
        return true;
    }

    private bool ClearOfCities(Vector2 at, Civilisation[] civs)
    {
        Vector3 local = Local(at);
        foreach (Civilisation civ in civs)
        {
            Vector3 city = Local(PlaceOf(civ));
            if (city.z * local.z >= 0f && Mathf.Abs(city.x - local.x) <= 110f && Mathf.Abs(city.y - local.y) <= 70f)
                return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- Turning

    /// <summary>Turns the planet so that these places of the map are in view, as well as they can be together.</summary>
    public void LookAt(List<Vector2> places)
    {
        if (places.Count == 0)
            return;
        Vector3 middle = Vector3.zero;
        foreach (Vector2 at in places)
            middle += Direction(at);
        // Places all around it have no middle: the first one, then.
        if (middle.magnitude < 0.3f)
            middle = Direction(places[0]);
        middle.Normalize();
        Face(new Vector2(Mathf.Atan2(middle.x, middle.z), Mathf.Asin(middle.y) * 0.7f));
    }

    private static Vector3 Direction(Vector2 at)
    {
        float longitude = (at.x - 0.5f) * 2f * Mathf.PI, latitude = (at.y - 0.5f) * MapLatitudes;
        return new Vector3(Mathf.Cos(latitude) * Mathf.Sin(longitude), Mathf.Sin(latitude), Mathf.Cos(latitude) * Mathf.Cos(longitude));
    }

    private void Face(Vector2 facing)
    {
        _facing = new Vector2(Mathf.Repeat(facing.x + Mathf.PI, 2f * Mathf.PI) - Mathf.PI, Mathf.Clamp(facing.y, -MostTilt, MostTilt));
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _dragging = eventData.button == PointerEventData.InputButton.Left;
        _speed = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_dragging)
            return;
        // The land follows the finger.
        Vector2 turn = -eventData.delta / (Mathf.Max(0.01f, transform.lossyScale.x) * Radius);
        Face(_facing + turn);
        Moved = true;
        _speed = Vector2.Lerp(_speed, turn / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.5f);
        _lastDrag = Time.unscaledTime;
    }

    private float _lastDrag;

    public void OnEndDrag(PointerEventData eventData)
    {
        _dragging = false;
        // Held still before being let go: it stays there.
        if (Time.unscaledTime - _lastDrag > 0.08f)
            _speed = Vector2.zero;
        _speed = Vector2.ClampMagnitude(_speed, 6f);
    }

    public void OnScroll(PointerEventData eventData)
    {
        Moved = true;
        _wantedZoom = Mathf.Clamp(_wantedZoom * Mathf.Pow(1.15f, Mathf.Clamp(eventData.scrollDelta.y, -3f, 3f)), 1f, closest);
    }

    private void LateUpdate()
    {
        if (_surface == null)
            return;
        float passed = Time.unscaledDeltaTime;
        if (!_dragging && _speed != Vector2.zero)
        {
            Face(_facing + _speed * passed);
            _speed = glideSeconds > 0f ? _speed * Mathf.Exp(-3f * passed / glideSeconds) : Vector2.zero;
            if (_speed.magnitude < 0.01f)
                _speed = Vector2.zero;
        }
        _zoom = Mathf.Abs(_wantedZoom - _zoom) < 0.002f ? _wantedZoom : Mathf.Lerp(_zoom, _wantedZoom, 1f - Mathf.Exp(-12f * passed));

        Vector4 now = new Vector4(_facing.x, _facing.y, Radius, _rect.rect.width);
        if (now != _drawn)
        {
            _drawn = now;
            Turns++;
            foreach (PlanetSurface surface in _surfaces)
                if (surface != null)
                    surface.SetVerticesDirty();
            _shade.sizeDelta = Vector2.one * (2f * Radius * LightReach);
        }
        OnPlanet.PlaceAll(this);
    }

    // ---------------------------------------------------------------- Drawing

    private const float LightReach = 1.15f;

    private void Build(BiomeMap map)
    {
        // Under everything else on the map. Named "Art Nouveau ..." so the theme leaves it as it is.
        _surface = (RectTransform)new GameObject("Art Nouveau planet", typeof(RectTransform)).transform;
        _surface.SetParent(transform, false);
        UiKit.Stretch(_surface, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _surface.SetAsFirstSibling();

        Texture2D flat = map.CopyPicture();
        _ground = MakeGround(flat, map.seed);
        Destroy(flat);
        // The whole planet, and what the drags and the wheel are felt on.
        AddSurface("ground", _ground, Mathf.PI).raycastTarget = true;

        _light = MakeLight();
        RawImage shade = new GameObject("Art Nouveau light", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        _shade = shade.rectTransform;
        _shade.SetParent(_surface, false);
        shade.texture = _light;
        shade.raycastTarget = false;

        // The flat map was shown here: the sky takes its place.
        _sky = MakeSky();
        RawImage behind = GetComponent<RawImage>();
        behind.texture = _sky;
        behind.color = Color.white;
    }

    /// <summary>Covers the planet with a picture of the flat map (the lands held), under the light.</summary>
    public PlanetSurface Cover(string name, Texture2D picture)
    {
        PlanetSurface surface = AddSurface(name, picture, MapLatitudes);
        _shade.SetAsLastSibling();
        return surface;
    }

    private PlanetSurface AddSurface(string name, Texture2D picture, float latitudes)
    {
        PlanetSurface surface = new GameObject("Art Nouveau " + name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(PlanetSurface)).GetComponent<PlanetSurface>();
        surface.transform.SetParent(_surface, false);
        UiKit.Stretch(surface.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        surface.planet = this;
        surface.picture = picture;
        surface.latitudes = latitudes;
        surface.raycastTarget = false;
        _surfaces.Add(surface);
        return surface;
    }

    /// <summary>
    /// The flat map with what a planet needs: seas and ice at the poles, and its two sides grown into each other where
    /// they meet, along a winding coast rather than a straight cut.
    /// </summary>
    private static Texture2D MakeGround(Texture2D flat, int seed)
    {
        int width = flat.width, rows = flat.height;
        int height = Mathf.RoundToInt(rows * Mathf.PI / MapLatitudes), south = (height - rows) / 2;
        Color[] from = flat.GetPixels(), to = new Color[width * height];
        Color ice = new Color(0.9f, 0.93f, 0.96f), sea = new Color(0.1f, 0.23f, 0.42f);
        int[] line = MeetingLine(from, width, rows, Mathf.RoundToInt(width * 0.05f));
        float shift = seed % 997;
        for (int y = 0; y < height; y++)
        {
            // Beyond the map, its last lands seen as in a mirror: they end there without being drawn out to the pole.
            int row = y - south;
            row = Mathf.Clamp(row < 0 ? -1 - row : row >= rows ? 2 * rows - 1 - row : row, 0, rows - 1);
            float beyond = Mathf.Max(south - y, y - south - rows + 1) / Mathf.Max(1f, south);
            // Closer to a pole, going round is shorter: the coasts must wind less often there.
            float round = 6f * Mathf.Cos(((y + 0.5f) / height - 0.5f) * Mathf.PI), up = y * 0.09f;
            for (int x = 0; x < width; x++)
            {
                // Between the middle of the back and the line where the two sides meet, one side goes on over the other.
                int east = x < width / 2 ? x : x - width;
                bool over = east >= 0 ? east < line[row] : east >= line[row];
                int column = over ? width - 1 - x : x;
                Color colour = from[row * width + column];
                float turn = (x + 0.5f) / width * 2f * Mathf.PI;
                float rough = Rough(shift + 20f + round * Mathf.Cos(turn), shift + 20f + round * Mathf.Sin(turn) + up);
                if (y < south + rows / 2)
                {
                    if (beyond > rough * 0.45f - 0.12f && colour.b < colour.r + 0.15f)
                        colour = sea;
                    if (beyond > 0.55f + rough * 0.3f)
                        colour = ice;
                }
                else if (beyond > rough * 0.5f - 0.05f)
                    colour = ice;
                colour.a = 1f;
                to[y * width + x] = colour;
            }
        }
        Texture2D ground = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = "Planet ground", filterMode = FilterMode.Bilinear, wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp };
        ground.SetPixels(to);
        ground.Apply(false, true);
        return ground;
    }

    /// <summary>
    /// For each row, how far east of the map's edge its two sides meet: the winding line along which they look the
    /// most alike, through the sea when it can.
    /// </summary>
    private static int[] MeetingLine(Color[] from, int width, int rows, int reach)
    {
        int across = reach * 2 + 1;
        float[,] cost = new float[rows, across];
        for (int y = 0; y < rows; y++)
        {
            for (int i = 0; i < across; i++)
            {
                int off = i - reach, column = off >= 0 ? off : -1 - off;
                Color a = from[y * width + column], b = from[y * width + width - 1 - column];
                float own = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + 0.002f * Mathf.Abs(off);
                float before = y == 0 ? 0f : cost[y - 1, i];
                if (y > 0 && i > 0)
                    before = Mathf.Min(before, cost[y - 1, i - 1] + 0.01f);
                if (y > 0 && i < across - 1)
                    before = Mathf.Min(before, cost[y - 1, i + 1] + 0.01f);
                cost[y, i] = own + before;
            }
        }
        int[] line = new int[rows];
        int at = 0;
        for (int i = 1; i < across; i++)
            if (cost[rows - 1, i] < cost[rows - 1, at])
                at = i;
        for (int y = rows - 1; y >= 0; y--)
        {
            line[y] = at - reach;
            if (y == 0)
                break;
            int best = at;
            if (at > 0 && cost[y - 1, at - 1] + 0.01f < cost[y - 1, best])
                best = at - 1;
            if (at < across - 1 && cost[y - 1, at + 1] + 0.01f < cost[y - 1, best] + (best == at ? 0f : 0.01f))
                best = at + 1;
            at = best;
        }
        return line;
    }

    private static float Rough(float x, float y)
    {
        return Mathf.Clamp01(Mathf.PerlinNoise(x, y) * 0.65f + Mathf.PerlinNoise(x * 2.7f + 9f, y * 2.7f) * 0.35f);
    }

    /// <summary>What makes it round: lit from the top left, dark towards the other edge, a gold rim and a pale air around.</summary>
    private static Texture2D MakeLight()
    {
        const int pixels = 512;
        Color[] to = new Color[pixels * pixels];
        Color air = new Color(0.55f, 0.78f, 0.9f), night = new Color(0.02f, 0.05f, 0.12f), rim = ArtNouveauPainter.Gold;
        Vector3 sun = new Vector3(-0.45f, 0.5f, 0.74f).normalized;
        float sharp = pixels / (2f * LightReach);
        for (int y = 0; y < pixels; y++)
        {
            for (int x = 0; x < pixels; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / pixels - 0.5f, (y + 0.5f) / pixels - 0.5f) * (2f * LightReach);
                float r = p.magnitude;
                Color colour;
                if (r < 1f)
                {
                    float lit = Vector3.Dot(new Vector3(p.x, p.y, Mathf.Sqrt(1f - r * r)), sun);
                    colour = night;
                    colour.a = 0.62f * Mathf.Pow(Mathf.Clamp01(1f - lit) / 1.4f, 1.6f);
                    // Seen through more air near the edge.
                    float haze = 0.35f * Mathf.Pow(r, 10f) * Mathf.Clamp01(0.4f + lit);
                    float alpha = haze + colour.a * (1f - haze);
                    colour = Color.Lerp(colour, air, alpha > 0f ? haze / alpha : 0f);
                    colour.a = alpha;
                }
                else
                {
                    colour = air;
                    colour.a = 0.45f * Mathf.Pow(Mathf.Clamp01(1f - (r - 1f) / (LightReach - 1f)), 3f);
                }
                float line = Mathf.Clamp01(1.8f - Mathf.Abs(r - 1f) * sharp);
                rim.a = Mathf.Max(colour.a, line);
                to[y * pixels + x] = Color.Lerp(colour, rim, line);
            }
        }
        Texture2D light = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false)
            { name = "Planet light", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        light.SetPixels(to);
        light.Apply(false, true);
        return light;
    }

    private static Texture2D MakeSky()
    {
        const int width = 960, height = 540;
        // Not the game's random numbers: a seed must give the same world as before.
        System.Random random = new System.Random(7);
        Color[] to = new Color[width * height];
        Color high = new Color(0.04f, 0.09f, 0.15f), low = new Color(0.07f, 0.17f, 0.2f);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                to[y * width + x] = Color.Lerp(low, high, (float)y / height);
        for (int i = 0; i < 420; i++)
        {
            int x = random.Next(1, width - 1), y = random.Next(1, height - 1);
            float bright = (float)random.NextDouble();
            Color star = Color.Lerp(ArtNouveauPainter.Ivory, ArtNouveauPainter.LightGold, (float)random.NextDouble());
            to[y * width + x] = Color.Lerp(to[y * width + x], star, 0.25f + 0.75f * bright);
            if (bright < 0.88f)
                continue;
            foreach (int near in new[] { -1, 1, -width, width })
                to[y * width + x + near] = Color.Lerp(to[y * width + x + near], star, 0.4f);
        }
        Texture2D sky = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = "Sky", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        sky.SetPixels(to);
        sky.Apply(false, true);
        return sky;
    }
}
