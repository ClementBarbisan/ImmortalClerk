using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a people knows best, from what it learned: the themes (death, water, trade...: Resources/wordThemes.json) of
/// the sentences that taught it something first of all, then of what it heard lately and of its discoveries' words. The words
/// every people starts with don't count, so two peoples only differ by what they were taught. It decides how they
/// understand a sentence (CivilisationMind), and what they build (SelfPortraits).
/// </summary>
public class Mind
{
    private class Look
    {
        /// <summary>How a text names the theme.</summary>
        public string name;
        /// <summary>What those who know it best put on their building.</summary>
        public string builds;
    }

    private static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
    {
        { "death", new Look { name = "death", builds = "rows of carved bones on the walls" } },
        { "life", new Look { name = "life", builds = "green sprouts growing out of the walls" } },
        { "human", new Look { name = "people", builds = "large human statues as columns" } },
        { "mind", new Look { name = "thought", builds = "a giant open eye above the door" } },
        { "nature", new Look { name = "nature", builds = "trees and leaves covering the roof" } },
        { "stone", new Look { name = "stone", builds = "massive rough stone blocks" } },
        { "water", new Look { name = "water", builds = "waterfalls and a blue pool around it" } },
        { "underground", new Look { name = "the underground", builds = "a dark cave entrance under it" } },
        { "fire", new Look { name = "fire", builds = "big flames burning on the roof" } },
        { "food", new Look { name = "food", builds = "a roof of golden wheat and fruit baskets" } },
        { "drink", new Look { name = "drink", builds = "giant clay jars on each side" } },
        { "writing", new Look { name = "writing", builds = "long blank paper scrolls hanging on the walls" } },
        { "memory", new Look { name = "memory", builds = "small portraits hung all over the walls" } },
        { "voice", new Look { name = "speech", builds = "giant horns on the roof" } },
        { "music", new Look { name = "music", builds = "harps and drums as columns" } },
        { "sorrow", new Look { name = "sorrow", builds = "long black drapes and closed shutters" } },
        { "story", new Look { name = "stories", builds = "giant theatre masks on the front" } },
        { "number", new Look { name = "numbers", builds = "rows of counting beads along the walls" } },
        { "order", new Look { name = "order", builds = "perfectly aligned identical columns" } },
        { "gods", new Look { name = "the gods", builds = "a golden altar and a halo above the roof" } },
        { "gift", new Look { name = "giving", builds = "a wide open gate with baskets of gifts" } },
        { "future", new Look { name = "what comes next", builds = "a giant hourglass on top" } },
        { "sky", new Look { name = "the sky", builds = "a dome covered with stars" } },
        { "light", new Look { name = "light", builds = "a shining golden sun on top" } },
        { "night", new Look { name = "the night", builds = "a crescent moon on top" } },
        { "travel", new Look { name = "travel", builds = "wheels under it and sails on top" } },
        { "tools", new Look { name = "tools", builds = "giant hammers crossed over the door" } },
        { "making", new Look { name = "making things", builds = "wooden scaffolding and a workshop" } },
        { "cloth", new Look { name = "cloth", builds = "colourful woven fabrics hanging from the roof" } },
        { "animals", new Look { name = "animals", builds = "giant horned animal heads on the front" } },
        { "defence", new Look { name = "walls", builds = "thick walls and battlements" } },
        { "war", new Look { name = "war", builds = "spears, shields and red banners" } },
        { "power", new Look { name = "power", builds = "a giant golden crown on top" } },
        { "punishment", new Look { name = "punishment", builds = "iron bars and heavy chains" } },
        { "fairness", new Look { name = "fairness", builds = "giant scales on top" } },
        { "trade", new Look { name = "trade", builds = "market stalls all around it" } },
        { "wealth", new Look { name = "wealth", builds = "gold walls and jewels" } },
        { "theft", new Look { name = "theft", builds = "hidden doors and masked windows" } },
        { "care", new Look { name = "care", builds = "bundles of healing herbs hanging on the front" } },
        { "sickness", new Look { name = "sickness", builds = "cracked walls wrapped in bandages" } },
        { "beauty", new Look { name = "beauty", builds = "flowers climbing on every wall" } },
        { "joy", new Look { name = "joy", builds = "garlands and coloured lanterns" } },
        { "home", new Look { name = "home", builds = "a chimney with smoke and warm lit windows" } },
        { "together", new Look { name = "being together", builds = "many small houses joined to it" } },
        { "alone", new Look { name = "solitude", builds = "one tiny window, on top of a lonely rock" } },
        { "denial", new Look { name = "refusal", builds = "a door and windows closed with planks" } },
        { "patience", new Look { name = "patience", builds = "a snail shell roof" } },
        { "matter", new Look { name = "matter", builds = "large crystals growing on it" } },
        { "energy", new Look { name = "energy", builds = "lightning striking its metal tower" } },
        { "knowledge", new Look { name = "knowledge", builds = "walls made of giant books" } },
        { "seeing", new Look { name = "looking closely", builds = "a giant round lens on the roof" } },
        { "machine", new Look { name = "machines", builds = "giant gears and pipes on the walls" } },
        { "change", new Look { name = "change", builds = "butterfly wings on the roof" } },
    };

    private readonly Dictionary<string, float> _weights = new Dictionary<string, float>();
    private float _strongest;

    /// <summary>How many discoveries made them.</summary>
    public int Discoveries { get; private set; }

    public static Mind Of(JsonParser.Data data)
    {
        Mind mind = new Mind();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned || tech.dependances.Count == 0)
                continue;
            mind.Discoveries++;
            foreach (List<JsonParser.Word> words in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in words)
                    if (word.useable)
                        mind.Learn(word.name, 0.5f);
            if (!string.IsNullOrEmpty(tech.imagePhrase))
                foreach (string word in tech.imagePhrase.Split(' '))
                    mind.Learn(word, 2f);
        }
        foreach (string word in data.heardWords ?? new List<string>())
            mind.Learn(word, 0.7f);
        return mind;
    }

    /// <summary>The same from a list of words and how often each was said (the clerk's own mind).</summary>
    public static Mind Of(List<JsonParser.Said> said)
    {
        Mind mind = new Mind();
        foreach (JsonParser.Said word in said)
            mind.Learn(word.word, word.count);
        return mind;
    }

    private void Learn(string word, float weight)
    {
        List<string> themes = WordSense.ThemesFor(word);
        foreach (string theme in themes)
        {
            // A wide theme says less than one of few words.
            _weights.TryGetValue(theme, out float before);
            float now = before + weight / Mathf.Sqrt(themes.Count * WordSense.ThemeSize(theme));
            _weights[theme] = now;
            _strongest = Mathf.Max(_strongest, now);
        }
    }

    /// <summary>How well they know what a word is about: 0 not at all, 1 better than anything.</summary>
    public float Knows(string word)
    {
        List<string> themes = WordSense.ThemesFor(word);
        // A word about nothing in particular is never foreign.
        if (themes.Count == 0)
            return 1f;
        float best = 0f;
        foreach (string theme in themes)
            best = Mathf.Max(best, Weight(theme));
        return best;
    }

    private float Weight(string theme)
    {
        return _strongest > 0f && _weights.TryGetValue(theme, out float weight) ? weight / _strongest : 0f;
    }

    /// <summary>The themes they know best, the best first.</summary>
    public List<string> Best(int count)
    {
        List<string> themes = new List<string>(_weights.Keys);
        themes.RemoveAll(t => !Looks.ContainsKey(t));
        themes.Sort((a, b) => _weights[a] != _weights[b]
            ? _weights[b].CompareTo(_weights[a]) : string.CompareOrdinal(a, b));
        return themes.Count > count ? themes.GetRange(0, count) : themes;
    }

    /// <summary>Which of a word's themes they know best, or null.</summary>
    public string BestOf(string word)
    {
        string best = null;
        foreach (string theme in WordSense.ThemesFor(word))
            if (Looks.ContainsKey(theme) && (best == null || Weight(theme) > Weight(best)))
                best = theme;
        return best;
    }

    /// <summary>True when none of their words was about this.</summary>
    public bool Ignores(string theme) => Weight(theme) <= 0f && Looks.ContainsKey(theme);

    public static string Name(string theme) => Looks.TryGetValue(theme, out Look look) ? look.name : theme;
    public static string Builds(string theme) => Looks.TryGetValue(theme, out Look look) ? look.builds : null;

    /// <summary>"death, war and power".</summary>
    public static string Names(List<string> themes) => CivilisationJournal.JoinAnd(themes.ConvertAll(Name));
}
