using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a civilisation may ask of the player ("Our gods are silent"), and what answers it: a sentence that
/// raises one of its leanings enough, or a sentence with a word of one of the categories it names.
/// </summary>
public static class Wishes
{
    public class Wish
    {
        public string id;
        /// <summary>What the people say.</summary>
        public string plea;
        /// <summary>The leaning a sentence must raise (0 religion, 1 social, 2 science, 3 conquest), or -1.</summary>
        public int gauge = -1;
        /// <summary>The categories whose words answer it (any of the sentence's three words).</summary>
        public string[] techs = new string[0];
        /// <summary>A hint for the player, in the notification.</summary>
        public string hint;
    }

    /// <summary>How much a sentence must raise the leaning a wish names.</summary>
    public const float GaugeRise = 3f;

    public static readonly List<Wish> All = new List<Wish>
    {
        new Wish { id = "gods", plea = "Our gods are silent.", gauge = 0, hint = "words of faith" },
        new Wish { id = "quarrels", plea = "Our villages are quarrelling.", gauge = 1, hint = "words that bring people together" },
        new Wish { id = "mysteries", plea = "We do not understand the world around us.", gauge = 2, hint = "words of knowledge" },
        new Wish { id = "borders", plea = "Our borders are weak.", gauge = 3, hint = "words of strength" },
        new Wish { id = "hunger", plea = "Hunger walks among us.", techs = new[] { "farming", "herding", "irrigation", "cooking" }, hint = "words of food" },
        new Wish { id = "sea", plea = "We fear the sea.", techs = new[] { "navigation", "cartography", "trade" }, hint = "words of the sea and of travel" },
        new Wish { id = "sickness", plea = "Sickness spreads among us.", techs = new[] { "medicine", "biology", "chemistry" }, hint = "words of healing" },
        new Wish { id = "memory", plea = "Our elders forget the old tales.", techs = new[] { "oral", "written", "mythology", "music", "printing", "history", "archive" }, hint = "words of tales and memory" },
        new Wish { id = "enemies", plea = "Our enemies are many.", techs = new[] { "warfare", "strategy", "metallurgy", "diplomacy" }, hint = "words of war or of peace" },
        new Wish { id = "legacy", plea = "We want to leave something that lasts.", techs = new[] { "architecture", "art", "theatre", "museum" }, hint = "words of building and art" },
    };

    public static Wish Find(string id)
    {
        return string.IsNullOrEmpty(id) ? null : All.Find(w => w.id == id);
    }

    /// <summary>
    /// True if the player can answer it now: a wish for a leaning always, a wish for categories once the
    /// civilisation has discovered one of them (otherwise it has no word to answer with).
    /// </summary>
    public static bool CanAnswer(Wish wish, JsonParser.Data data)
    {
        if (wish == null)
            return false;
        if (wish.gauge >= 0)
            return true;
        foreach (string name in wish.techs)
            if (data.TechnologyTree.Exists(t => t.name == name && t.learned))
                return true;
        return false;
    }

    /// <summary>True if the sentence answers the wish: one of its words is of a named category, or it raised the leaning.</summary>
    public static bool Answers(Wish wish, List<string> sentenceTechs, Vector4 before, Vector4 after)
    {
        if (wish == null)
            return false;
        if (wish.gauge >= 0 && after[wish.gauge] - before[wish.gauge] >= GaugeRise)
            return true;
        foreach (string tech in sentenceTechs)
            if (System.Array.IndexOf(wish.techs, tech) >= 0)
                return true;
        return false;
    }
}
