using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// What a people keeps of the ruins it finds (see Ruins). At first the artefacts are only odd things around the
/// house, and are forgotten in time. History keeps them, with their stories; archaeology finds more of them, and
/// finds the forgotten ones again; a museum shows them, which earns trust and teaches the allies; an archive
/// keeps what the other peoples say too. Whoever conquers a people takes its relics.
/// </summary>
public static class Relics
{
    [Serializable]
    public class Relic
    {
        /// <summary>The artefact (Ruins id) and the name of the ruins it comes from.</summary>
        public string artefact, site;
        /// <summary>The leaning its people reads it with.</summary>
        public int leaning;
        public int year;
        /// <summary>The year of the story its picture illustrates (Reading.toldYear, or when they took it).</summary>
        public int told;
        public string Picture => RelicPictures.Id(artefact, site, leaning, told);
        /// <summary>What its people says it is, and the year of the story (told) for which the chronicler wrote it.</summary>
        public string said;
        public int saidFor = -1;
        /// <summary>For a relic taken from others: who dug it up, and what they said it was.</summary>
        public string finder, finderSaid;
        /// <summary>The people it was taken from, or empty when they dug it up themselves.</summary>
        public string from;
        /// <summary>True once they forgot it somewhere.</summary>
        public bool lost;
    }

    private static UiKit.Window _window;
    /// <summary>The texts of the open window, so a new interpretation shows at once.</summary>
    private static readonly Dictionary<Relic, TextMeshProUGUI> Labels = new Dictionary<Relic, TextMeshProUGUI>();

    /// <summary>What its people says of it, as shown.</summary>
    private static string Label(Relic relic)
    {
        return string.IsNullOrEmpty(relic.said) ? Ruins.Meaning(relic.artefact, relic.leaning) : Ruins.Title(relic.artefact) + relic.said;
    }

    public static void Refresh(Relic relic)
    {
        if (Labels.TryGetValue(relic, out TextMeshProUGUI label) && label != null)
            label.text = Label(relic);
    }

    public static void Open(Civilisation civ)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "Relics", new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.9f));
            UiKit.OnTop(_window.root, 80);
        }
        _window.root.SetActive(true);
        bool history = civ.Knows("history"), museum = civ.Knows("museum"), archive = civ.Knows("archive");
        _window.title.text = (museum ? "The museum of " : "The relics of ") + civ.DisplayName;
        RectTransform content = _window.content;
        UiKit.Clear(content);
        Labels.Clear();
        List<Relic> all = civ.data.relics ?? new List<Relic>();
        List<Relic> kept = all.FindAll(r => !r.lost);
        int lost = all.Count - kept.Count;
        UiKit.Text(content, "Intro", "<i>" + (museum
                ? "Every relic has its place, its label and its story. Please do not touch."
                : history ? "They write down where each thing comes from, so nothing is forgotten any more. A museum would show it to everyone."
                : "They have no history yet: these are only odd things around the house, and they will be forgotten in time.") +
            (archive ? " Their archive also keeps what the other peoples say." : "") + "</i>", 16f);

        List<string> sites = new List<string>();
        foreach (Relic relic in kept)
            if (!sites.Contains(relic.site))
                sites.Add(relic.site);
        foreach (string name in sites)
        {
            Ruins.Site site = Territory.Instance != null ? Territory.Instance.Sites.Find(s => s.name == name) : null;
            Ruins.Reading own = site?.readings.Find(r => r.people == civ.name);
            UiKit.Rule(content);
            UiKit.Text(content, "Site", "<b>From the ruins of the " + name + "</b>", 21f);
            if (own != null)
                UiKit.Text(content, "Story", "<i>" + own.story + "</i>", 17f);
            if (archive && own != null && !string.IsNullOrEmpty(own.before))
                UiKit.Text(content, "Before", "<b>In the archive, what they said in year " + own.beforeYear + ":</b> <i>" + own.before + "</i>", 14f);
            foreach (Relic relic in kept.FindAll(r => r.site == name))
            {
                RectTransform row = UiKit.Row(content);
                RelicPictures.Show(UiKit.Picture(row, RelicPictures.BuiltIn(relic.Picture), 96f), civ.name,
                    relic.Picture);
                RectTransform column = UiKit.Column(row);
                Labels[relic] = UiKit.Text(column, "Relic", Label(relic), 16f);
                UiKit.Text(column, "Origin", "<i>" + (string.IsNullOrEmpty(relic.from) ? "Dug up by the " + civ.DisplayName + " people in year " + relic.year + "."
                    : "Taken from " + relic.from + " in year " + relic.year + ".") + "</i>", 14f);
                if (!string.IsNullOrEmpty(relic.finderSaid))
                    UiKit.Text(column, "Finder", "<b>What the " + relic.finder + " people said, who dug it up:</b> <i>" + relic.finderSaid + "</i>", 14f);
            }
            if (!archive || site == null)
                continue;
            foreach (Ruins.Reading other in site.readings)
                if (other.people != civ.name)
                    UiKit.Text(content, "Other version", "<b>In the archive, what " + civ.NameOf(other.people) + " says:</b> <i>" +
                                                         other.story + "</i>", 14f);
        }
        if (lost > 0)
        {
            UiKit.Rule(content);
            UiKit.Text(content, "Lost", "<i>" + (lost == 1 ? "One more relic was forgotten somewhere." : lost + " more relics were forgotten somewhere.") +
                                        " Archaeology would find " + (lost == 1 ? "it" : "them") + " again.</i>", 15f);
        }
    }
}

/// <summary>How a people comes to keep, show and lose its relics.</summary>
public partial class Civilisation
{
    [Header("Relics")]
    [Tooltip("Years before a relic is forgotten, for a people without history.")]
    [SerializeField, Min(1)] private int _forgottenAfter = 80;
    [Tooltip("Years between two exhibitions of a museum, and the trust each earns.")]
    [SerializeField, Min(1)] private int _yearsBetweenExhibitions = 25;
    [SerializeField, Min(0f)] private float _exhibitionTrust = 2f;
    [Tooltip("Words found in the old stories when they discover the archive, at most.")]
    [SerializeField, Range(0, 6)] private int _archiveWords = 3;

    public bool Knows(string tech)
    {
        return data.TechnologyTree.Exists(t => t.name == tech && t.learned);
    }

    /// <summary>The name of a people from its object name.</summary>
    public string NameOf(string people)
    {
        foreach (Civilisation civ in AllCivilisations())
            if (civ.name == people)
                return civ.DisplayName;
        return "a lost people";
    }

    private List<Relics.Relic> KeptRelics => data.relics == null
        ? new List<Relics.Relic>() : data.relics.FindAll(r => !r.lost);

    public void OpenRelics()
    {
        Relics.Open(this);
    }

    /// <summary>A relic joins what they own.</summary>
    public Relics.Relic AddRelic(string artefact, string site, int leaning, int year, int told, string from = "")
    {
        if (data.relics == null)
            data.relics = new List<Relics.Relic>();
        Relics.Relic relic = new Relics.Relic { artefact = artefact, site = site, leaning = leaning, year = year, told = told, from = from };
        relic.said = InterpretRelic(relic);
        data.relics.Add(relic);
        return relic;
    }

    /// <summary>The relic they keep from these ruins, or null.</summary>
    public Relics.Relic RelicOf(string artefact, string site)
    {
        return data.relics?.Find(r => r.artefact == artefact && r.site == site);
    }

    /// <summary>What they say a relic is, from what they have become, until the chronicler tells it.</summary>
    private string InterpretRelic(Relics.Relic relic)
    {
        List<string> used = new List<string>();
        foreach (Relics.Relic other in data.relics)
            if (other != relic)
                used.Add(other.said);
        return Ruins.Interpretation(relic.artefact, relic.leaning, DiscoveriesInOrder(), used);
    }

    /// <summary>The chronicler's version takes the place of theirs, in the journal too.</summary>
    private void TellRelic(Relics.Relic relic, string said, int told)
    {
        // Told again since: this one is out of date.
        if (this == null || relic.told != told || !data.relics.Contains(relic))
            return;
        if (data.journal != null && !string.IsNullOrEmpty(relic.said))
            foreach (JsonParser.JournalEntry entry in data.journal)
                if (entry.relic == relic.Picture && entry.text != null)
                    entry.text = entry.text.Replace(relic.said, said);
        relic.said = said;
        relic.saidFor = told;
        Relics.Refresh(relic);
        Debug.Log("[Relics] " + DisplayName + " on " + relic.artefact + " (" + relic.site + "): " + said);
    }

    /// <summary>Asks for the pictures of their relics that aren't painted yet.</summary>
    public void PaintRelics()
    {
        if (data.relics == null || done || Player.Instance == null)
            return;
        foreach (Relics.Relic relic in data.relics)
        {
            // Kept since before the peoples said what each relic is.
            if (string.IsNullOrEmpty(relic.said))
                relic.said = InterpretRelic(relic);
            Relics.Relic told = relic;
            int year = relic.told;
            Ruins.Reading own = OwnReading(relic.site);
            string story = own != null ? own.story : "They took it from the " + relic.from + " people, by war. It came from the ruins of the " +
                                                     relic.site + ".";
            Player.Instance.StartCoroutine(RelicPictures.Paint(_imageGenerator, _storyInterpreter, BuildStoryContext("", ""), name,
                relic.artefact, relic.Picture, relic.leaning, story, DiscoveriesInOrder(), relic.said,
                relic.saidFor == year ? null : said => TellRelic(told, said, year)));
        }
    }

    /// <summary>What they say themselves of these ruins, or null.</summary>
    private Ruins.Reading OwnReading(string site)
    {
        return Territory.Instance?.Sites.Find(s => s.name == site)?.readings.Find(r => r.people == name);
    }

    /// <summary>They take relics from a people they conquered, or from its ruins, and read them their own way.</summary>
    public void TakeRelics(Civilisation from, int most)
    {
        List<string> names = new List<string>();
        foreach (Relics.Relic relic in from.KeptRelics)
        {
            if (names.Count >= most)
                break;
            from.data.relics.Remove(relic);
            // They fit it into their own story of those ruins, if they have one.
            Ruins.Reading own = OwnReading(relic.site);
            Relics.Relic taken = AddRelic(relic.artefact, relic.site, own?.leaning ?? DominantValue(), Player.Instance.turn,
                own?.toldYear ?? Player.Instance.turn, from.DisplayName);
            // What those who dug it up said of it stays with it.
            taken.finder = string.IsNullOrEmpty(relic.finderSaid) ? from.DisplayName : relic.finder;
            taken.finderSaid = string.IsNullOrEmpty(relic.finderSaid) ? relic.said : relic.finderSaid;
            names.Add(Ruins.Find(relic.artefact)?.name ?? "something");
        }
        if (names.Count == 0)
            return;
        PaintRelics();
        string list = CivilisationJournal.JoinAnd(names);
        Notify(DisplayName + " : took " + list + " from " + from.DisplayName + ".");
        Chronicle("relic", "The relics of " + from.DisplayName, "They carried away " + list + ". The " + from.DisplayName +
            " people had kept " + (names.Count > 1 ? "them" : "it") + " with care, and had, of course, misunderstood everything.");
        Debug.Log("[Relics] " + DisplayName + " takes " + list + " from " + from.DisplayName + ".");
    }

    /// <summary>Called when a discovery is made: history, archaeology, the museum and the archive act on the relics at once.</summary>
    private void DiscoveredForRelics(string tech)
    {
        List<Relics.Relic> kept = KeptRelics;
        switch (tech)
        {
            case "history":
                Chronicle("relic", "Page one", kept.Count == 0
                    ? "They had counted the years; now they tell what happened in each. The next relic they find will not be forgotten."
                    : "They had counted the years; now they tell what happened in each. Then they looked around the house. " +
                      Upper(Ruins.Find(kept[0].artefact)?.name) + " was holding a door open. From now on, relics are kept, with their stories.");
                break;
            case "archaeology":
                List<Relics.Relic> lost = data.relics == null ? new List<Relics.Relic>() : data.relics.FindAll(r => r.lost);
                foreach (Relics.Relic relic in lost)
                    relic.lost = false;
                if (lost.Count > 0)
                    Notify(DisplayName + " : found " + lost.Count + (lost.Count == 1 ? " forgotten relic" : " forgotten relics") + " again.");
                Chronicle("relic", "Digging with a brush", "They learned to dig slowly, and to look at what they find. They will find ruins, " +
                    "and what they hide, twice as fast." + (lost.Count == 0 ? "" : " They started with their own attics, and found " +
                    (lost.Count == 1 ? "a forgotten relic" : lost.Count + " forgotten relics") + " there."));
                break;
            case "museum":
                data.nextExhibitionYear = Player.Instance.turn + 2;
                Chronicle("relic", "The doors open", kept.Count == 0
                    ? "They built a museum. It is empty, very clean, and popular when it rains. Relics from old ruins would help."
                    : "They built a museum, with a room for " + (kept.Count == 1 ? "their relic" : "their " + kept.Count + " relics") +
                      " and a bench. Its exhibitions will earn trust, and teach their allies.");
                break;
            case "archive":
                List<string> words = new List<string>();
                List<string> sites = new List<string>();
                foreach (Relics.Relic relic in kept)
                {
                    if (sites.Contains(relic.site) || words.Count >= _archiveWords)
                        continue;
                    sites.Add(relic.site);
                    string word = ReadWord(relic.leaning);
                    if (word != null)
                        words.Add(word);
                }
                if (words.Count > 0)
                    Notify(DisplayName + " : read in the old stories: " + string.Join(", ", words) + ".");
                Chronicle("relic", "Everything in its box", "They now keep every story in a box, even those of the peoples who are wrong." +
                    (words.Count == 0 ? "" : " Reading the old ones again, they learned \"" + string.Join("\" and \"", words) + "\"."));
                break;
        }
    }

    private static string Upper(string text)
    {
        return string.IsNullOrEmpty(text) ? "Something" : char.ToUpper(text[0]) + text.Substring(1);
    }

    /// <summary>Each year: without history, old relics are forgotten; a museum now and then shows one.</summary>
    private void UpdateRelics(int year)
    {
        if (data.relics == null || data.relics.Count == 0)
            return;
        // A museum or an archive has its own list of what it holds.
        if (!Knows("history") && !Knows("museum") && !Knows("archive"))
        {
            foreach (Relics.Relic relic in data.relics)
            {
                if (relic.lost || year - relic.year < _forgottenAfter)
                    continue;
                relic.lost = true;
                Chronicle("relic", "Lost in the house", "Nobody remembers what " + (Ruins.Find(relic.artefact)?.name ?? "it") +
                    " was for, or where it is. A people without history forgets.");
                break;
            }
        }
        if (Knows("museum") && year >= data.nextExhibitionYear)
            Exhibit(year);
    }

    private void Exhibit(int year)
    {
        List<Relics.Relic> kept = KeptRelics;
        data.nextExhibitionYear = year + _yearsBetweenExhibitions;
        if (kept.Count == 0)
            return;
        Relics.Relic relic = kept[Random.Range(0, kept.Count)];
        string name = Ruins.Find(relic.artefact)?.name ?? "something";
        AddTrustBonus(_exhibitionTrust, 25f);
        Vector4 shift = new Vector4(0f, 1f, 0f, 0f);
        shift[relic.leaning] += 1f;
        string moved = Sway(shift);
        string visitor = "";
        Ruins.Site site = Territory.Instance != null ? Territory.Instance.Sites.Find(s => s.name == relic.site) : null;
        Ruins.Reading other = site?.readings.Find(r => r.people != this.name && r.leaning != relic.leaning);
        if (other != null)
            visitor = " A visitor from " + NameOf(other.people) + " laughed out loud, and had to be shown the door.";
        List<string> taught = new List<string>();
        foreach (Civilisation ally in AllCivilisations())
            if (ally != this && !ally.done && Diplomacy.AreAllies(this, ally) &&
                ally.BorrowWord(this, "They read it on a label, in the museum of the " + DisplayName + " people.") != null)
                taught.Add(ally.DisplayName);
        Notify(DisplayName + " : the museum shows " + name + " of the " + relic.site + ". Trust grows.");
        _journal?.Add("relic", "The exhibition", "The whole people came to see " + name + " of the " + relic.site + ". On the label: \"" +
            (string.IsNullOrEmpty(relic.said) ? Ruins.Find(relic.artefact)?.meaning[relic.leaning] ?? "" : relic.said) + "\"" + visitor +
            (taught.Count > 0 ? " Their allies came too, and went home with a new word." : "") + MovedSentence(moved), null, null,
            relic.Picture);
        Debug.Log("[Relics] " + DisplayName + " shows " + name + ", taught " + string.Join(", ", taught) + ".");
        UpdateValueEvents();
        CheckCollapse();
    }
}
