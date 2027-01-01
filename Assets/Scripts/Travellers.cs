using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Everyone who travels on the map: explorers looking for old ruins, caravans, ships and balloons on their way to
/// another people, and envoys. Each has its people's name and colour, leaves a dotted trail, and goes home with what
/// it found. What a journey leads to happens when it arrives. Journeys aren't saved: after loading a game, explorers
/// set out again.
/// </summary>
public partial class Diplomacy
{
    [Header("Journeys on the map")]
    [Tooltip("Seconds to cross the whole width of the map at speed 1. Faster years make journeys a little faster too.")]
    [Min(0.5f)] public float travelSeconds = 45f;
    [Tooltip("Shortest journey, in seconds, however near.")]
    [Min(0.1f)] public float shortestTravel = 16f;
    [Tooltip("Size of a traveller on the map.")]
    public float travellerSize = 42f;
    [Tooltip("Travellers go home once they have arrived.")]
    public bool showReturn = true;
    [Tooltip("Dots in the trail behind a traveller.")]
    [Range(0, 40)] public int trailDots = 16;

    private class Expedition
    {
        public Civilisation from;
        /// <summary>Who they go to, or null for a place on the map (0..1).</summary>
        public Civilisation to;
        public Vector2 place;
        public bool toPeople;
        /// <summary>What the label says after their name.</summary>
        public string purpose;
        public bool returns, home;
        /// <summary>The way there (0..1), around the sea on foot and around the coasts by ship; null in the air.</summary>
        public List<Vector2> way;
        /// <summary>How far each point of the way is, in map widths.</summary>
        public float[] far;
        public bool sails, afloat = true;
        public float progress, pace = 1f;
        public Action arrive;
        /// <summary>Envoys fly over everyone; the others stop to talk when they meet (Meetings.cs).</summary>
        public bool isEnvoy;
        public Talk talk;
        /// <summary>Set for nomads only, who come from nowhere (Nomads.cs).</summary>
        public Band band;
        /// <summary>One meeting for each journey.</summary>
        public bool met;
        /// <summary>They carry the sickness of an epidemic; how many flee one with them (Contagion).</summary>
        public bool sick;
        public int fleeing;
        /// <summary>What the label says now.</summary>
        public string said;
        public RectTransform marker, icon;
        public TextMeshProUGUI label;
        public RectTransform plate;
        public readonly List<OnPlanet> trail = new List<OnPlanet>();
        /// <summary>Holds the marker where they are on the map.</summary>
        public OnPlanet pin;
    }

    private readonly List<Expedition> _travelling = new List<Expedition>();
    private RectTransform _travelLayer;

    /// <summary>Explorers leave for a place on the map (0..1); arrive is called when they reach it.</summary>
    public void Explore(Civilisation from, Vector2 place, string drawing, Action arrive)
    {
        Depart(new Expedition { from = from, place = place, purpose = "exploring", returns = true, arrive = arrive }, drawing);
    }

    private void Depart(Expedition e, string drawing)
    {
        e.sick = e.from.Contagious;
        e.sails = drawing == "boat";
        if (!e.sails && drawing != "balloon" && !e.isEnvoy && KnowsRoads(e.from))
            e.pace *= roadPace;
        if (e.sails || drawing == "caravan" || drawing == "walkers")
            SetWay(e, _territory.Route(_territory.CityAt(e.from), e.to != null ? _territory.CityAt(e.to) : e.place, e.sails));
        // No way on foot: nobody walks on the sea.
        if (e.way == null && (drawing == "caravan" || drawing == "walkers"))
        {
            drawing = "boat";
            e.sails = true;
            SetWay(e, _territory.Route(_territory.CityAt(e.from), e.to != null ? _territory.CityAt(e.to) : e.place, true));
        }
        Color colour = Color.Lerp(_territory.ColourOf(e.from), Color.white, 0.2f);
        colour.a = 1f;
        MakeMarker(e, drawing, colour);
        e.toPeople = e.to != null;
        _travelling.Add(e);
        Place(e);
    }

    private void MakeMarker(Expedition e, string drawing, Color colour)
    {
        if (_travelLayer == null)
        {
            _travelLayer = (RectTransform)new GameObject("Art Nouveau travellers", typeof(RectTransform)).transform;
            // Over the cities' names, which would hide those who don't go far; under the talks and the windows.
            _travelLayer.SetParent(transform, false);
            UiKit.Stretch(_travelLayer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
        for (int i = 0; e.band == null && i < trailDots; i++)
        {
            Image dot = MakeImage(_travelLayer, "trail", "smoke", 16f);
            dot.color = Color.Lerp(colour, Color.white, 0.45f);
            dot.gameObject.SetActive(false);
            e.trail.Add(OnPlanet.Pin(dot.transform, Vector2.zero));
        }
        e.marker = (RectTransform)new GameObject("Art Nouveau expedition", typeof(RectTransform)).transform;
        e.marker.SetParent(_travelLayer, false);
        e.marker.sizeDelta = new Vector2(travellerSize, travellerSize);
        e.pin = OnPlanet.Pin(e.marker, new Vector2(0.5f, 0.5f));
        // A glow of their colour, so they stand out on any land.
        MakeImage(e.marker, "glow", "smoke", travellerSize * 1.7f).color = colour;
        e.icon = MakeImage(e.marker, "traveller", drawing, travellerSize).rectTransform;
        Image plate = new GameObject("Art Nouveau plate", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        plate.transform.SetParent(e.marker, false);
        plate.color = new Color(0.1f, 0.12f, 0.12f, 0.6f);
        plate.raycastTarget = false;
        e.plate = plate.rectTransform;
        e.label = UiKit.Text(e.marker, "Art Nouveau name", "", 15f, TextAlignmentOptions.Center);
        e.label.color = ArtNouveauPainter.Ivory;
        e.label.raycastTarget = false;
        e.label.textWrappingMode = TextWrappingModes.NoWrap;
        Say(e, e.purpose);
    }

    private void SetWay(Expedition e, List<Vector2> way)
    {
        e.way = way;
        if (way == null)
            return;
        e.far = new float[way.Count];
        for (int i = 1; i < way.Count; i++)
            e.far[i] = e.far[i - 1] + Vector2.Scale(way[i] - way[i - 1], new Vector2(1f, Layer.rect.height / Mathf.Max(1f, Layer.rect.width))).magnitude;
    }

    /// <summary>Where they are on the map after a share of their way.</summary>
    private Vector2 OnWay(Expedition e, float t)
    {
        float far = t * e.far[e.far.Length - 1];
        int i = 1;
        while (i < e.far.Length - 1 && e.far[i] < far)
            i++;
        return Vector2.Lerp(e.way[i - 1], e.way[i], Mathf.InverseLerp(e.far[i - 1], e.far[i], far));
    }

    private static void Say(Expedition e, string what)
    {
        e.said = what;
        if (e.sick)
            what = what.Length > 0 ? what + ", coughing" : "coughing";
        e.label.color = e.sick ? SickColour : ArtNouveauPainter.Ivory;
        e.label.text = NameOf(e) + (what.Length > 0 ? ": " + what : "");
        float width = e.label.GetPreferredValues(e.label.text).x + 10f;
        Vector2 under = new Vector2(0.5f, 0f);
        UiKit.Stretch(e.plate, under, under, new Vector2(-width / 2f, -21f), new Vector2(width / 2f, -3f));
        UiKit.Stretch(e.label.rectTransform, under, under, new Vector2(-width / 2f, -21f), new Vector2(width / 2f, -3f));
    }

    private void MoveExpeditions()
    {
        if (Player.Instance.Paused)
            return;
        float passed = Time.deltaTime * Mathf.Sqrt(Player.Instance.Speed);
        // What an arrival leads to may send others: only those already there move now.
        for (int i = _travelling.Count - 1; i >= 0; i--)
        {
            Expedition e = _travelling[i];
            if (e.from == null || (e.from.done && e.fleeing == 0) || (e.toPeople && e.to == null))
            {
                Remove(e);
                continue;
            }
            if (e.talk != null)
            {
                Bob(e);
                continue;
            }
            float across = e.way != null ? e.far[e.far.Length - 1]
                : Vector2.Distance(MapLocal(e.from), Destination(e)) / Mathf.Max(1f, Layer.rect.width);
            e.progress += passed * e.pace / Mathf.Max(shortestTravel, travelSeconds * across);
            Place(e);
            if (e.progress < 1f)
                continue;
            if (e.home)
            {
                BackHome(e);
                Remove(e);
                continue;
            }
            int relics = e.from.data.relics?.Count ?? 0;
            Action arrive = e.arrive;
            e.arrive = null;
            bool sentAway = StoppedAtTheDoor(e);
            if (!sentAway)
                arrive?.Invoke();
            // The game may have ended there.
            if (e.marker == null || !_travelling.Contains(e))
                continue;
            if (!e.returns || !showReturn)
            {
                Remove(e);
                continue;
            }
            e.home = true;
            if (e.way != null)
            {
                // Their city may have moved since they left.
                List<Vector2> back = _territory.Route(e.way[e.way.Count - 1], _territory.CityAt(e.from), e.sails);
                if (back == null)
                {
                    back = new List<Vector2>(e.way);
                    back.Reverse();
                }
                SetWay(e, back);
            }
            e.progress = 0f;
            foreach (OnPlanet dot in e.trail)
                dot.gameObject.SetActive(false);
            bool relic = (e.from.data.relics?.Count ?? 0) > relics;
            Say(e, relic ? "home with a relic" : sentAway ? "sent away" : "going home");
            if (relic)
                MakeImage(e.marker, "cargo", "relic", travellerSize * 0.6f).rectTransform.anchoredPosition =
                    new Vector2(0f, travellerSize * 0.78f);
        }
        MoveNomads(passed);
        UpdateTalks();
    }

    private void Remove(Expedition e)
    {
        if (e.talk != null)
            EndTalk(e.talk);
        _travelling.Remove(e);
        Destroy(e.marker.gameObject);
        foreach (OnPlanet dot in e.trail)
            Destroy(dot.gameObject);
    }

    private Vector2 Destination(Expedition e)
    {
        return e.to != null ? MapLocal(e.to) : Flat(e.place);
    }

    /// <summary>Where they are now, and the trail behind them: it never shows where they are going.</summary>
    private void Place(Expedition e)
    {
        Vector2 a = MapLocal(e.from), b = Destination(e);
        if (e.home)
            (a, b) = (b, a);
        // A gentle arc in the air.
        Vector2 middle = (a + b) / 2f + Vector2.Perpendicular(b - a) * 0.15f;
        Vector2 At(float t) => e.way != null ? Flat(OnWay(e, t)) : Vector2.Lerp(Vector2.Lerp(a, middle, t), Vector2.Lerp(middle, b, t), t);
        float now = Mathf.Clamp01(e.progress);
        // Drawn on the planet.
        Vector2 size = Layer.rect.size, half = new Vector2(0.5f, 0.5f);
        Vector2 OnMap(float t) => At(t) / size + half;
        e.pin.at = OnMap(now);
        // Their city already says its name.
        bool away = Vector2.Distance(At(now), MapLocal(e.from)) > 48f;
        if (e.plate.gameObject.activeSelf != away)
        {
            e.plate.gameObject.SetActive(away);
            e.label.gameObject.SetActive(away);
        }
        // Only the drawing turns, not the name.
        Bob(e);
        float ahead = At(Mathf.Min(1f, now + 0.03f)).x - At(Mathf.Max(0f, now - 0.03f)).x;
        if (Mathf.Abs(ahead) > 1f)
            e.icon.localScale = new Vector3(ahead < 0f ? -1f : 1f, 1f, 1f);
        // A ship's crew walks once ashore.
        if (e.sails && e.way != null && _territory.AtSea(OnWay(e, now)) != e.afloat)
        {
            e.afloat = !e.afloat;
            e.icon.GetComponent<Image>().sprite = LivingMap.Drawing(e.afloat ? "boat" : _territory.OnFoot(e.from));
        }
        for (int i = 0; i < e.trail.Count; i++)
        {
            float t = (i + 0.5f) / e.trail.Count;
            if (t >= now)
                break;
            e.trail[i].at = OnMap(t);
            if (!e.trail[i].gameObject.activeSelf)
                e.trail[i].gameObject.SetActive(true);
        }
    }

    private static void Bob(Expedition e)
    {
        e.icon.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 2.5f);
    }

    private static Image MakeImage(Transform parent, string name, string drawing, float size)
    {
        Image image = new GameObject("Art Nouveau " + name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        image.sprite = LivingMap.Drawing(drawing);
        image.raycastTarget = false;
        return image;
    }
}
