using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nomads wander over the lands, belong to no one, and carry words from one people to the next. An expedition that
/// passes near them stops to talk in pictures (Meetings.cs). What it does then depends on its people's leanings, the
/// strongest being the most likely:
/// - religion: it preaches; the nomads leave with some of its words, and it hears a word of faith;
/// - social life: a word for a word, and some nomads may settle with them;
/// - science: it asks questions until they have swapped two words each;
/// - conquest: it takes their words and gives nothing; they keep away from its people for a long time.
/// A people that leans nowhere is too shy to trade.
/// </summary>
public partial class Diplomacy
{
    [Header("Nomads")]
    [Tooltip("Bands of nomads on the map.")]
    [Range(0, 6)] public int nomadBands = 2;
    [Tooltip("Seconds they would take to cross the whole width of the map at speed 1.")]
    [Min(1f)] public float nomadSeconds = 70f;
    [Tooltip("Seconds they stay at each camp, at least and at most.")]
    public Vector2 campSeconds = new Vector2(6f, 16f);
    [Tooltip("Words they carry at most; they forget the oldest.")]
    [Range(2, 40)] public int nomadWords = 14;
    [Tooltip("Years during which they avoid a people that robbed them.")]
    [Min(0)] public int nomadsRemember = 45;
    [Tooltip("Leanings under this value don't guide an expedition's behaviour with nomads.")]
    [Range(0f, 99f)] public float shyUnder = 25f;
    [Tooltip("Chance that some nomads settle with a friendly people, and how many of them.")]
    [Range(0f, 1f)] public float settleChance = 0.5f;
    public Vector2Int settlers = new Vector2Int(12, 60);

    [System.Serializable]
    public class NomadCamp
    {
        public Vector2 at;
        public List<string> words = new List<string>();
    }

    /// <summary>A band of nomads; its Expedition has no people, and is what others meet.</summary>
    private class Band
    {
        public int number;
        public NomadCamp camp;
        public Expedition traveller;
        public float wait;
        public bool walking;
    }

    private static readonly Color NomadColour = new Color(0.93f, 0.88f, 0.76f, 1f);

    private List<Band> _bands;

    private static string NameOf(Expedition e) => e.band != null ? "Nomads" : e.from.DisplayName;

    /// <summary>Which two are meeting, to leave some years between their talks.</summary>
    private static string MeetingKey(Expedition a, Expedition b)
    {
        if (a.band != null)
            (a, b) = (b, a);
        return b.band != null ? "nomads" + b.band.number + "|" + a.from.name : Key(a.from, b.from);
    }

    private void SaveNomads(GameSave.State state)
    {
        Write(_lastMeeting, state.meetings, state.meetingYears);
        if (_bands != null)
            foreach (Band band in _bands)
                state.nomads.Add(band.camp);
    }

    private void MakeBands()
    {
        _bands = new List<Band>();
        List<NomadCamp> camps = GameSave.Loaded?.nomads;
        List<Civilisation> civs = new List<Civilisation>(
            FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        for (int i = civs.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (civs[i], civs[j]) = (civs[j], civs[i]);
        }
        for (int i = 0; i < nomadBands; i++)
        {
            NomadCamp camp = camps != null && i < camps.Count ? camps[i] : null;
            if (camp == null)
            {
                camp = new NomadCamp();
                // On the land of a people when it is large enough, each band on another one if possible.
                bool found = false;
                for (int k = 0; k < civs.Count && !found; k++)
                    found = _territory.FindCamp(_territory.CityAt(civs[(i + k) % civs.Count]), out camp.at);
                if (!found && !_territory.FindCamp(null, out camp.at))
                    return;
                if (civs.Count > 0)
                    HearWords(camp, civs[0]);
            }
            Band band = new Band { number = i, camp = camp, wait = Random.Range(campSeconds.x, campSeconds.y) };
            band.traveller = new Expedition { band = band, purpose = "" };
            MakeMarker(band.traveller, "tent", NomadColour);
            _bands.Add(band);
            PlaceBand(band);
        }
    }

    /// <summary>The words they know when the world begins: heard far away.</summary>
    private void HearWords(NomadCamp camp, Civilisation any)
    {
        List<string> all = new List<string>();
        foreach (JsonParser.Technos tech in any.data.TechnologyTree)
            foreach (List<JsonParser.Word> words in new[] { tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in words)
                    all.Add(word.name);
        for (int i = 0; i < nomadWords / 2 && all.Count > 0; i++)
        {
            int pick = Random.Range(0, all.Count);
            camp.words.Add(all[pick]);
            all.RemoveAt(pick);
        }
    }

    private void MoveNomads(float passed)
    {
        if (_bands == null)
            MakeBands();
        foreach (Band band in _bands)
        {
            Expedition e = band.traveller;
            if (e.talk != null)
            {
                if (band.walking)
                    Bob(e);
                continue;
            }
            if (!band.walking)
            {
                band.wait -= passed;
                if (band.wait > 0f)
                    continue;
                band.wait = campSeconds.x;
                if (!_territory.FindCamp(band.camp.at, out Vector2 next))
                    continue;
                SetWay(e, _territory.Route(band.camp.at, next, false));
                if (e.way == null)
                    continue;
                e.progress = 0f;
                SetWalking(band, true);
            }
            e.progress = Mathf.Min(1f, e.progress + passed / Mathf.Max(1f, nomadSeconds * e.far[e.far.Length - 1]));
            Vector2 before = band.camp.at;
            band.camp.at = OnWay(e, e.progress);
            if (Mathf.Abs(band.camp.at.x - before.x) > 0.00001f)
                e.icon.localScale = new Vector3(band.camp.at.x < before.x ? -1f : 1f, 1f, 1f);
            PlaceBand(band);
            Bob(e);
            if (e.progress < 1f)
                continue;
            SetWalking(band, false);
            band.wait = Random.Range(campSeconds.x, campSeconds.y);
        }
    }

    private void SetWalking(Band band, bool walking)
    {
        band.walking = walking;
        band.traveller.icon.GetComponent<Image>().sprite = LivingMap.Drawing(walking ? "caravan" : "tent");
        band.traveller.icon.anchoredPosition = Vector2.zero;
        if (!walking)
            band.traveller.icon.localScale = Vector3.one;
    }

    private void PlaceBand(Band band)
    {
        band.traveller.pin.at = band.camp.at;
    }

    /// <summary>What an expedition does with nomads, after its people's leanings.</summary>
    private enum Manner { Preach, Share, Ask, Rob, Shy }

    private Manner MannerOf(Civilisation civ)
    {
        Vector4 values = civ.Values;
        float[] leanings = { values.x, civ.Friendly, values.z, civ.Warlike };
        float all = 0f;
        for (int i = 0; i < 4; i++)
        {
            // Squared: the strongest leaning speaks much louder than the others.
            float over = Mathf.Max(0f, leanings[i] - shyUnder);
            all += leanings[i] = over * over;
        }
        if (all <= 0f)
            return Manner.Shy;
        float pick = Random.value * all;
        for (int i = 0; i < 3; i++)
        {
            pick -= leanings[i];
            if (pick < 0f)
                return (Manner)i;
        }
        return Manner.Rob;
    }

    private void TradeWithNomads(Civilisation civ, Band band)
    {
        Manner manner = MannerOf(civ);
        // What they learn, what they give, how they are changed by it.
        int learn = manner == Manner.Ask || manner == Manner.Rob ? 2 : manner == Manner.Shy ? 0 : 1;
        int give = manner == Manner.Ask || manner == Manner.Preach ? 2 : manner == Manner.Share ? 1 : 0;
        List<string> given = civ.WordsToGive(give, band.camp.words);
        List<string> learned = new List<string>();
        for (int i = 0; i < learn; i++)
        {
            string word = civ.LearnFromNomads(band.camp.words, manner == Manner.Rob ? 3 : (int)manner);
            if (word != null)
                learned.Add(word);
        }
        band.camp.words.AddRange(given);
        if (band.camp.words.Count > nomadWords)
            band.camp.words.RemoveRange(0, band.camp.words.Count - nomadWords);

        string news, title, text;
        Vector4 shift;
        switch (manner)
        {
            case Manner.Preach:
                title = "A sermon for the nomads";
                news = "preaches to nomads";
                text = "Their travellers met nomads, and spoke to them of the gods until the fire went out. The nomads were very polite.";
                shift = new Vector4(2f, 0f, 0f, 0f);
                break;
            case Manner.Share:
                title = "A fire shared with nomads";
                news = "shares a fire with nomads";
                text = "Their travellers met nomads, shared their soup, and traded words with them.";
                shift = new Vector4(0f, 2f, 0f, 0f);
                if (Random.value < settleChance)
                {
                    int many = Random.Range(settlers.x, settlers.y + 1);
                    civ.Welcome(many);
                    text += " " + many + " of them liked the soup so much that they came to live with them.";
                }
                break;
            case Manner.Ask:
                title = "A thousand questions";
                news = "questions nomads";
                text = "Their travellers met nomads, and asked them the name of everything in sight. The nomads asked back.";
                shift = new Vector4(0f, 0f, 2f, 0f);
                break;
            case Manner.Rob:
                title = "Nomads robbed";
                news = "robs nomads";
                text = "Their travellers met nomads, and took what they had, even their words. The nomads will keep away from them for years.";
                shift = new Vector4(0f, -1f, 0f, 2f);
                _lastMeeting[MeetingKey(new Expedition { from = civ }, band.traveller)] = Year + nomadsRemember - yearsBetweenMeetings;
                break;
            default:
                title = "Shy travellers";
                news = "waves at nomads";
                text = "Their travellers met nomads. Everyone waved, nobody dared to begin, and each went their way.";
                shift = Vector4.zero;
                break;
        }
        if (learned.Count > 0)
            text += " They learned \"" + string.Join("\" and \"", learned) + "\".";
        if (given.Count > 0)
            text += " The nomads left with \"" + string.Join("\" and \"", given) + "\", to tell others.";
        Notifications.Instance.AddText(civ.DisplayName + " " + news +
                                       (learned.Count > 0 ? ": new " + (learned.Count > 1 ? "words " : "word ") + string.Join(", ", learned) + "." : "."));
        civ.Chronicle("expedition", title, text + Civilisation.MovedSentence(civ.SwayBy(shift)));
        Debug.Log("[Nomads] " + civ.DisplayName + " meets them: " + manner + ".");
    }
}

/// <summary>What nomads bring to a people, and take from it.</summary>
public partial class Civilisation
{
    /// <summary>
    /// Learns a word from a category they discovered: one the nomads carry if there is one, otherwise one they knew
    /// all along, among those that lean the most a given way. Null when there is nothing left to learn.
    /// </summary>
    public string LearnFromNomads(List<string> carried, int leaning)
    {
        List<KeyValuePair<JsonParser.Technos, JsonParser.Word>> heard = new List<KeyValuePair<JsonParser.Technos, JsonParser.Word>>(),
            others = new List<KeyValuePair<JsonParser.Technos, JsonParser.Word>>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            foreach (List<JsonParser.Word> words in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in words)
                    if (!word.useable)
                        (carried.Contains(word.name) ? heard : others).Add(new KeyValuePair<JsonParser.Technos, JsonParser.Word>(tech, word));
        }
        List<KeyValuePair<JsonParser.Technos, JsonParser.Word>> from = heard.Count > 0 ? heard : others;
        if (from.Count == 0)
            return null;
        from.Sort((a, b) => b.Value.value[leaning].CompareTo(a.Value.value[leaning]));
        KeyValuePair<JsonParser.Technos, JsonParser.Word> pick = from[Random.Range(0, (from.Count + 2) / 3)];
        pick.Value.useable = true;
        RefreshWordLists();
        PaintLearnedWord(pick.Value.name, pick.Key.name, new List<string>());
        return pick.Value.name;
    }

    /// <summary>Words of theirs that the nomads don't carry yet; not those everyone knows from the start.</summary>
    public List<string> WordsToGive(int count, List<string> carried)
    {
        List<string> mine = new List<string>(), given = new List<string>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned || tech.dependances.Count == 0)
                continue;
            foreach (List<JsonParser.Word> words in new[] { tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in words)
                    if (word.useable && !carried.Contains(word.name))
                        mine.Add(word.name);
        }
        while (given.Count < count && mine.Count > 0)
        {
            int pick = Random.Range(0, mine.Count);
            given.Add(mine[pick]);
            mine.RemoveAt(pick);
        }
        return given;
    }

    /// <summary>Newcomers settle with them.</summary>
    public void Welcome(int many)
    {
        data.people = People + many;
        _journal?.ShowLatest();
    }
}
