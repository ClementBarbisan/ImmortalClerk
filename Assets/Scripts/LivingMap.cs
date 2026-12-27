using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small signs of life drawn on the map: each city gains buildings with its discoveries and the monuments of its
/// secret sentences, smoke rises from the cities at war, and boats cross the sea. Only drawing: nothing here
/// changes the game. The pictures are tiny pixel drawings made in code.
/// </summary>
[RequireComponent(typeof(BiomeMap))]
public class LivingMap : MonoBehaviour
{
    [Tooltip("Fishing boats at sea from the start; each people that knows ships or flight adds two.")]
    [Range(0, 10)] public int fishingBoats = 2;
    [Range(0, 20)] public int mostBoats = 8;
    [Tooltip("How fast boats sail, in map heights per second.")]
    public float boatSpeed = 0.018f;
    [Tooltip("Size of a building, in canvas units.")]
    public float buildingSize = 18f;
    [Tooltip("Most buildings in a city (monuments come on top).")]
    [Range(1, 12)] public int mostBuildings = 7;
    [Tooltip("Seconds between two puffs of smoke over a city at war.")]
    [Min(0.1f)] public float smokeEvery = 0.45f;

    private class City
    {
        public RectTransform root;
        public string shown;
        public TextMeshProUGUI people;
        public long counted = -1;
        public int trend;
    }

    private class Boat
    {
        public RectTransform rect;
        public OnPlanet pin;
        public Vector2 from, to;
        public float progress, length;
    }

    private class Puff
    {
        public Image image;
        public OnPlanet pin;
        public Vector2 start;
        public float age, drift;
    }

    private const float PuffSeconds = 3f;

    private BiomeMap _map;
    private RectTransform _layer;
    private readonly Dictionary<Civilisation, City> _cities = new Dictionary<Civilisation, City>();
    private readonly Dictionary<Civilisation, float> _nextPuff = new Dictionary<Civilisation, float>();
    private readonly List<Boat> _boats = new List<Boat>();
    private readonly List<Puff> _puffs = new List<Puff>();
    private float _nextLook;
    private Civilisation[] _civs = new Civilisation[0];

    private void Awake()
    {
        _map = GetComponent<BiomeMap>();
    }

    private void Update()
    {
        if (Player.Instance == null || Territory.Instance == null || !Territory.Instance.Ready)
            return;
        if (_layer == null)
            BuildLayer();
        // Cities change slowly: looked at now and then only.
        if (Time.time >= _nextLook)
        {
            _nextLook = Time.time + 0.5f;
            _civs = FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Civilisation civ in _civs)
                DrawCity(civ);
            CountBoats();
        }
        // Every frame: a city may be on the move.
        foreach (KeyValuePair<Civilisation, City> city in _cities)
            if (city.Key != null)
                PlaceCity(city.Key, city.Value);
        float passed = Player.Instance.Paused ? 0f : Time.deltaTime;
        foreach (Boat boat in _boats)
            Sail(boat, passed);
        Smoke(passed);
    }

    private void BuildLayer()
    {
        // Named "Art Nouveau ..." so the theme leaves it where it is.
        GameObject go = new GameObject("Art Nouveau life", typeof(RectTransform));
        _layer = (RectTransform)go.transform;
        _layer.SetParent(transform, false);
        UiKit.Stretch(_layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _layer.SetAsLastSibling();
    }

    private Image MakeImage(Transform parent, string name, Sprite sprite, float size)
    {
        GameObject go = new GameObject("Art Nouveau " + name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    // ---------------------------------------------------------------- Cities

    private void DrawCity(Civilisation civ)
    {
        if (!_cities.TryGetValue(civ, out City city))
        {
            GameObject go = new GameObject("Art Nouveau city", typeof(RectTransform));
            go.transform.SetParent(_layer, false);
            _cities[civ] = city = new City { root = (RectTransform)go.transform };
        }
        CountPeople(civ, city);
        List<string> buildings = Buildings(civ);
        string shown = string.Join(",", buildings) + civ.done;
        if (shown == city.shown)
            return;
        city.shown = shown;
        for (int i = city.root.childCount - 1; i >= 0; i--)
            Destroy(city.root.GetChild(i).gameObject);
        float step = buildingSize * 0.92f;
        for (int i = 0; i < buildings.Count; i++)
        {
            Image image = MakeImage(city.root, buildings[i], Drawing(buildings[i]), buildingSize);
            image.rectTransform.anchoredPosition = new Vector2((i - (buildings.Count - 1) / 2f) * step, 0f);
            if (civ.done)
                image.color = new Color(0.45f, 0.45f, 0.45f, 0.65f);
        }
    }

    /// <summary>Over the city's name, or under it when there is no room above.</summary>
    private void PlaceCity(Civilisation civ, City city)
    {
        Vector2 at = Planet.PlaceOf(civ);
        bool under = Planet.Instance.Local(at).y > _layer.rect.yMax - 70f;
        OnPlanet.Pin(city.root, at, new Vector2(0f, under ? -25f : 25f));
        if (city.people != null)
            OnPlanet.Pin(city.people.transform.parent, at, new Vector2(0f, under ? -43f : -26f));
    }

    /// <summary>How many people live there, by the city's name: green when they are more each year, red when fewer.</summary>
    private void CountPeople(Civilisation civ, City city)
    {
        long people = civ.People;
        if (people == city.counted && civ.PeopleTrend == city.trend)
            return;
        city.counted = people;
        city.trend = civ.PeopleTrend;
        if (city.people == null)
        {
            Image plate = MakeImage(_layer, "people", null, 10f);
            plate.preserveAspect = false;
            plate.color = new Color(0.1f, 0.12f, 0.12f, 0.6f);
            city.people = UiKit.Text(plate.transform, "Art Nouveau people", "", 14f, TextAlignmentOptions.Center);
            city.people.raycastTarget = false;
            city.people.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Stretch(city.people.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
        RectTransform box = (RectTransform)city.people.transform.parent;
        box.gameObject.SetActive(!civ.done);
        city.people.text = Civilisation.CountPeople(people);
        city.people.color = city.trend > 0 ? new Color(0.72f, 0.88f, 0.62f) : city.trend < 0 ? new Color(0.96f, 0.62f, 0.52f)
            : ArtNouveauPainter.Ivory;
        box.sizeDelta = new Vector2(city.people.GetPreferredValues(city.people.text).x + 12f, 18f);
    }

    /// <summary>What stands in a city: more and taller with its discoveries, its landmark after its strongest leaning.</summary>
    private List<string> Buildings(Civilisation civ)
    {
        int discoveries = civ.DiscoveryCount();
        int count = Mathf.Clamp(1 + (discoveries + 1) / 2, 1, Mathf.Max(1, mostBuildings));
        bool industry = civ.data.TechnologyTree.Exists(t => t.name == "industry" && t.learned);
        string[] landmarks = { "temple", "hall", "observatory", "fort" };
        List<string> buildings = new List<string>();
        for (int i = 0; i < count; i++)
            buildings.Add(i == 2 ? landmarks[civ.DominantValue()]
                : i == 5 ? (industry ? "factory" : "tower")
                : discoveries >= 4 ? "house" : "hut");
        if (civ.Knows("museum"))
            buildings.Add("museum");
        if (civ.data.secrets != null)
            foreach (string id in civ.data.secrets)
                if (Secrets.Find(id)?.monument == true)
                    buildings.Add("monument");
        return buildings;
    }

    // ---------------------------------------------------------------- Boats

    private void CountBoats()
    {
        int wanted = fishingBoats;
        if (Diplomacy.Instance != null)
            foreach (Civilisation civ in _civs)
                if (!civ.done && Diplomacy.Instance.CanSendExpeditions(civ))
                    wanted += 2;
        wanted = Mathf.Min(wanted, mostBoats);
        while (_boats.Count > wanted)
        {
            Destroy(_boats[_boats.Count - 1].rect.gameObject);
            _boats.RemoveAt(_boats.Count - 1);
        }
        if (_boats.Count >= wanted)
            return;
        // One at a time, on open water.
        for (int attempt = 0; attempt < 30; attempt++)
        {
            Vector2 start = new Vector2(Random.Range(0.06f, 0.94f), Random.Range(0.08f, 0.92f));
            if (!BiomeMap.IsWater(_map.BiomeAt(start)))
                continue;
            Boat boat = new Boat { to = start };
            if (!Route(boat))
                continue;
            boat.rect = MakeImage(_layer, "boat", Drawing("boat"), 16f).rectTransform;
            boat.pin = OnPlanet.Pin(boat.rect, start);
            // Under the cities.
            boat.rect.SetAsFirstSibling();
            _boats.Add(boat);
            return;
        }
    }

    /// <summary>A new straight route from where the boat arrived, over water all the way. False if none was found.</summary>
    private bool Route(Boat boat)
    {
        boat.from = boat.to;
        boat.progress = 0f;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float length = Random.Range(0.08f, 0.35f);
            // The length is in map heights.
            Vector2 to = boat.from + new Vector2(Mathf.Cos(angle) / _map.Aspect, Mathf.Sin(angle)) * length;
            if (to.x < 0.05f || to.x > 0.95f || to.y < 0.07f || to.y > 0.93f)
                continue;
            bool water = true;
            for (int i = 1; i <= 24 && water; i++)
                water = BiomeMap.IsWater(_map.BiomeAt(Vector2.Lerp(boat.from, to, i / 24f)));
            if (!water)
                continue;
            boat.to = to;
            boat.length = length;
            return true;
        }
        boat.length = 0.05f;
        return false;
    }

    private void Sail(Boat boat, float passed)
    {
        boat.progress += passed * boatSpeed / Mathf.Max(0.01f, boat.length);
        if (boat.progress >= 1f)
            Route(boat);
        boat.pin.at = Vector2.Lerp(boat.from, boat.to, boat.progress);
        // Rocked by the waves.
        boat.pin.offset = new Vector2(0f, Mathf.Sin(Time.time * 2f + boat.from.x * 40f));
        boat.pin.flipped = boat.to.x < boat.from.x;
    }

    // ---------------------------------------------------------------- Smoke

    private void Smoke(float passed)
    {
        if (passed > 0f)
        {
            foreach (Civilisation civ in _civs)
            {
                if (civ == null || civ.done || !System.Array.Exists(_civs, x => x != null && !x.done && Diplomacy.AtWar(civ, x)))
                    continue;
                if (_nextPuff.TryGetValue(civ, out float next) && Time.time < next)
                    continue;
                _nextPuff[civ] = Time.time + smokeEvery * Random.Range(0.7f, 1.3f);
                Image image = MakeImage(_layer, "smoke", Drawing("smoke"), 10f);
                _puffs.Add(new Puff
                {
                    image = image,
                    pin = OnPlanet.Pin(image.transform, Planet.PlaceOf(civ)),
                    start = new Vector2(Random.Range(-46f, 46f), 26f),
                    drift = Random.Range(4f, 16f)
                });
            }
        }
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            Puff puff = _puffs[i];
            puff.age += passed / PuffSeconds;
            if (puff.age >= 1f)
            {
                Destroy(puff.image.gameObject);
                _puffs.RemoveAt(i);
                continue;
            }
            puff.pin.offset = puff.start + new Vector2(puff.drift, 46f) * puff.age;
            puff.image.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(9f, 24f, puff.age);
            puff.image.color = new Color(0.22f, 0.2f, 0.2f, 0.75f * (1f - puff.age));
        }
    }

    // ---------------------------------------------------------------- Drawings

    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    private static readonly Dictionary<char, Color32> Palette = new Dictionary<char, Color32>
    {
        { '#', new Color32(44, 30, 22, 255) }, { 'r', new Color32(176, 74, 52, 255) },
        { 't', new Color32(201, 162, 92, 255) }, { 'w', new Color32(239, 230, 207, 255) },
        { 'g', new Color32(222, 186, 92, 255) }, { 'b', new Color32(122, 82, 48, 255) },
        { 's', new Color32(158, 154, 146, 255) }, { 'd', new Color32(104, 100, 96, 255) },
        { 'e', new Color32(45, 108, 102, 255) }, { 'o', new Color32(255, 255, 255, 255) }
    };

    private static readonly Dictionary<string, string[]> Grids = new Dictionary<string, string[]>
    {
        { "hut", new[] { "            ", "            ", "            ", "     ##     ", "    #tt#    ", "   #tttt#   ",
                         "  #tttttt#  ", " #tttttttt# ", " ##bbbbbb## ", "  #bb##bb#  ", "  #bb##bb#  ", "  ########  " } },
        { "house", new[] { "            ", "        ##  ", "    ### ##  ", "   #rrr###  ", "  #rrrrrr#  ", " #rrrrrrrr# ",
                           " ########## ", "  #wwwwww#  ", "  #wgw##w#  ", "  #www##w#  ", "  #www##w#  ", "  ########  " } },
        { "temple", new[] { "            ", "     ##     ", "    #gg#    ", "   #wwww#   ", "  #wwwwww#  ", " #wwwwwwww# ",
                            "############", " #w#w##w#w# ", " #w#w##w#w# ", " #w#w##w#w# ", "############", "############" } },
        { "hall", new[] { "     r      ", "     rr     ", "     #      ", "    ####    ", "   #eeee#   ", "  #eeeeee#  ",
                          " ########## ", " #wgwwwwgw# ", " #wwwwwwww# ", " #wgw##wgw# ", " #www##www# ", " ########## " } },
        { "observatory", new[] { "         ## ", "        #g# ", "    ####g#  ", "   #sss##   ", "  #ssssss#  ", "  #ssssss#  ",
                                 "  ########  ", "  #wwwwww#  ", "  #wgwwgw#  ", "  #ww##ww#  ", "  #ww##ww#  ", "  ########  " } },
        { "fort", new[] { "            ", " ## #  # ## ", " #s## ##s## ", " #ssssssss# ", " #s#ssss#s# ", " #ssssssss# ",
                          " #ssssssss# ", " #sss##sss# ", " #ss####ss# ", " #ss####ss# ", " #ss####ss# ", " ########## " } },
        { "tower", new[] { "     ##     ", "    #rr#    ", "   #rrrr#   ", "   ######   ", "   #wgww#   ", "   #wwww#   ",
                           "   #wwgw#   ", "   #wwww#   ", "   #wgww#   ", "   #w##w#   ", "   #w##w#   ", "   ######   " } },
        { "factory", new[] { "  ##        ", "  ##  ##    ", "  #d# #d#   ", "  #d# #d#   ", "  #d###d####", " ##########e",
                             " #rrrrrrrr# ", " #rgrgrgrr# ", " #rrrrrrrr# ", " #rrrr##rr# ", " #rrrr##rr# ", " ########## " } },
        { "museum", new[] { "     ##     ", "   ##ee##   ", " ##eeeeee## ", "############", " #wwwggwww# ", " ########## ",
                            " #w#w##w#w# ", " #w#w##w#w# ", " #w#w##w#w# ", " #w#w##w#w# ", "############", "#ssssssssss#" } },
        { "monument", new[] { "     ##     ", "    #gg#    ", "    #gg#    ", "     ##     ", "    #ss#    ", "    #ss#    ",
                              "    #ss#    ", "    #ss#    ", "   #ssss#   ", "   #ssss#   ", "  ########  ", " #dddddddd# " } },
        { "boat", new[] { "            ", "     #      ", "     ##     ", "     #w#    ", "     #ww#   ", "     #www#  ",
                          "     #wwww# ", "     #####  ", " #   #    # ", " ########## ", "  #bbbbbb#  ", "   ######   " } },
        { "caravan", new[] { "            ", "            ", "            ", "    ##  ### ", "   #tt###t##", "  #tttt#tt##",
                             " #rrrrtttt# ", " #trrrttt#  ", " #tttttt#   ", " #t#tt#t#   ", " #t#  #t#   ", " ##   ##    " } },
        { "tent", new[] { "            ", "    #  #    ", "     ##     ", "     ##     ", "    #ww#    ", "    #rw#    ",
                          "   #wrww#   ", "   #wrrw#   ", "  #ww##rw#  ", "  #wr##rw#  ", " #wwr##rww# ", " ########## " } },
        { "walkers", new[] { "         #  ", "         #r#", "  ##  ## #rr", " #tt##tt##r#", " #tt##tt##  ", "  ##  ## #  ",
                             " #ee##rr##  ", "#eeee#rrrr# ", "#eeee#rrrr# ", " #ee##rr##  ", " #bb##bb#   ", "  ##  ##    " } },
        { "relic", new[] { "            ", "   ######   ", "    #gg#    ", "    #gg#    ", " ###gggg### ", " # #gggg# # ",
                           " ##ggrrgg## ", "  #grrrrg#  ", "  #gggggg#  ", "   #gggg#   ", "    #gg#    ", "   ######   " } },
        { "ruins", new[] { "            ", "  ##        ", " #ss#   ##  ", " #ss#  #ss# ", "  #s#  #ss# ", "  #s#   #s# ",
                           "  #s#   #s# ", "  #s# # #s# ", "  #s###ds#  ", " #sss#ddss# ", "#ddsssdddss#", " ########## " } },
        { "balloon", new[] { "    ####    ", "   #rgrg#   ", "  #rrgrgg#  ", "  #rrgrgg#  ", "  #rrgrgg#  ", "   #rgrg#   ",
                             "    #rg#    ", "    #  #    ", "    #  #    ", "    ####    ", "    #bb#    ", "    ####    " } },
        { "bird", new[] { "            ", "  ##        ", "  #w#    #  ", "  #ww#  ### ", "   #ww##ww##", " # #wwwwww# ",
                          " ##wwwwwww# ", "  #wwwwww#  ", "   ######   ", "     #      ", "            ", "            " } },
    };

    /// <summary>A small pixel drawing by name (hut, temple, boat, balloon, bird, smoke...).</summary>
    public static Sprite Drawing(string name)
    {
        if (Sprites.TryGetValue(name, out Sprite made) && made != null)
            return made;
        const int size = 12;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = name == "smoke" ? FilterMode.Bilinear : FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "Art Nouveau " + name,
            hideFlags = HideFlags.DontSave
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (name == "smoke")
                {
                    float distance = new Vector2(x - 5.5f, y - 5.5f).magnitude / 5.5f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1.2f - distance * 1.2f));
                    continue;
                }
                // The rows are written from the top.
                string row = Grids[name][size - 1 - y];
                if (x < row.Length && Palette.TryGetValue(row[x], out Color32 colour))
                    pixels[y * size + x] = colour;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.DontSave;
        return Sprites[name] = sprite;
    }
}
