using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes a new biome map on the background, then settles the civilisations on habitable land,
/// far from each other and in different biomes when possible.
/// </summary>
public class CivilisationSpawner : MonoBehaviour
{
    [SerializeField] private GameObject _background;
    [SerializeField] private Civilisation _civilisation;
    [SerializeField] private int _maxCiv = 3;
    [SerializeField, Range(0f, 0.5f)] private float _margin = 0.08f;
    [Tooltip("Smallest distance between two civilisations, as a share of the map's height.")]
    [SerializeField, Range(0f, 0.6f)] private float _minDistance = 0.25f;

    /// <summary>Makes the world from a seed: the same seed gives the same map, places and peoples' names.</summary>
    public void SpawnCivilisations(int seed)
    {
        BiomeMap map = _background.GetComponent<BiomeMap>();
        if (map == null)
            map = _background.AddComponent<BiomeMap>();
        Random.InitState(seed);
        map.seed = seed;
        // A saved game keeps its world's shape, whatever the window is now.
        GameSave.State saved = GameSave.Loaded;
        map.savedAspect = saved != null ? saved.aspect : 0f;
        map.enoughLand = saved == null || saved.enoughLand;
        map.Generate();
        Planet planet = Planet.Show(map);
        // The lands each civilisation holds, shown over the map.
        if (map.GetComponent<Territory>() == null)
            map.gameObject.AddComponent<Territory>();
        // Expeditions, alliances and wars, once herding, ships or flight are known.
        if (map.GetComponent<Diplomacy>() == null)
            map.gameObject.AddComponent<Diplomacy>();
        // Buildings, boats and smoke.
        if (map.GetComponent<LivingMap>() == null)
            map.gameObject.AddComponent<LivingMap>();
        // One more people once the stars were reached (Beyond the Sky achievement).
        int count = saved != null ? saved.peoples.Count : _maxCiv + (Achievements.Has(Achievements.Stars) ? 1 : 0);
        var spots = map.PickSettlements(count, _margin, _minDistance, saved == null);
        // The first peoples are the same for a seed, with or without the one more.
        Random.InitState(seed + 1);

        // Its own dice: the names a seed gives stay the same.
        System.Random arts = new System.Random(seed);
        HashSet<string> taken = new HashSet<string>();
        if (saved != null)
            foreach (var people in saved.peoples)
                if (!string.IsNullOrEmpty(people.data.artCulture))
                    taken.Add(people.data.artCulture);
        for (int i = 0; i < count; i++)
        {
            GameSave.Next = saved?.peoples.Find(x => x.name == i.ToString());
            Civilisation civ = Instantiate(_civilisation, transform);
            GameSave.Next = null;
            civ.name = i.ToString();
            // On its spot of the planet, and kept in its save.
            if (civ.data.city == Vector2.zero)
                civ.data.city = spots[i];
            spots[i] = civ.data.city;
            KeepOnScreen.Leave(civ.OpenButton);
            OnPlanet.Pin(civ.OpenButton.transform, spots[i]);
            civ.gameObject.layer = default;
            // Named now, from the seed (a civilisation loaded from a save keeps its name).
            if (string.IsNullOrEmpty(civ.data.civName))
                civ.data.civName = CivilisationNames.Generate();
            // Games saved before get theirs now.
            if (ArtCultures.Find(civ.data.artCulture) == null)
                civ.data.artCulture = ArtCultures.Choose(map.BiomeAt(spots[i]), taken, arts);
            taken.Add(civ.data.artCulture);
            Debug.Log("[Map] Civilisation " + civ.name + " settles in " + map.BiomeAt(spots[i]) + " and paints like the " +
                      civ.data.artCulture + " art.");
        }
        planet.LookAt(spots);
        // The rest of the game isn't bound to the seed.
        Random.InitState(System.Environment.TickCount);
    }

    /// <summary>During the game, a people parted from another (Schisms): made like one of a saved game.</summary>
    public Civilisation Found(JsonParser.Data data, Vector4 values, Civilisation parent)
    {
        string number = FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length.ToString();
        SchismPictures.Inherit(parent.name, number);
        GameSave.Next = new GameSave.People { name = number, values = values, data = data };
        Civilisation civ = Instantiate(_civilisation, transform);
        GameSave.Next = null;
        civ.name = number;
        KeepOnScreen.Leave(civ.OpenButton);
        OnPlanet.Pin(civ.OpenButton.transform, data.city);
        civ.gameObject.layer = default;
        return civ;
    }
}
