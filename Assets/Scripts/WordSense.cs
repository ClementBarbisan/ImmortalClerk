using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Which of a technology's words follow best from the sentence that taught it: those that share its themes (death,
/// water, trade...: Resources/wordThemes.json) and lean the same way. A word is compared with how well it fits any
/// sentence that leads to the technology, so the same few words don't always win.
/// </summary>
public static class WordSense
{
    [Serializable]
    private class Theme
    {
        public string name;
        public List<string> words;
    }

    [Serializable]
    private class File
    {
        public List<Theme> themes;
    }

    /// <summary>How much themes, and leanings, count.</summary>
    private const float ThemeWeight = 4f, LeaningWeight = 0.4f;
    /// <summary>How much what the people knows best counts beside the sentence: two peoples told the same words don't
    /// always learn the same one.</summary>
    private const float MindWeight = 0.6f;
    /// <summary>How much of a word's usual fit is taken from its fit with the sentence.</summary>
    private const float UsualWeight = 0.65f;

    private static Dictionary<string, List<Theme>> _themes;

    private static List<Theme> ThemesOf(string word)
    {
        if (_themes == null)
        {
            _themes = new Dictionary<string, List<Theme>>();
            TextAsset text = Resources.Load<TextAsset>("wordThemes");
            try
            {
                File file = text != null ? JsonUtility.FromJson<File>(text.text) : null;
                foreach (Theme theme in file?.themes ?? new List<Theme>())
                {
                    _sizes[theme.name] = theme.words.Count;
                    foreach (string name in theme.words)
                    {
                        if (!_themes.TryGetValue(name, out List<Theme> themes))
                            _themes[name] = themes = new List<Theme>();
                        if (!themes.Contains(theme))
                            themes.Add(theme);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WordSense] Couldn't read Resources/wordThemes.json: " + e.Message);
            }
        }
        return _themes.TryGetValue(word, out List<Theme> found) ? found : new List<Theme>();
    }

    /// <summary>
    /// The words not known yet, the closest to the sentence (subject, verb, object) first. In their usual order when
    /// there is no such sentence. With the people's mind, what it knows best counts a little too.
    /// </summary>
    public static List<JsonParser.Word> Closest(List<JsonParser.Word> words, List<string> sentence, JsonParser.Technos tech,
        List<JsonParser.Technos> tree, Mind mind = null)
    {
        List<JsonParser.Word> unknown = words.FindAll(w => !w.useable);
        if (sentence.Count != 3 || unknown.Count < 2)
            return unknown;
        JsonParser.Word subject = null, verb = null, obj = null;
        List<JsonParser.Word> verbs = new List<JsonParser.Word>(), objects = new List<JsonParser.Word>();
        foreach (JsonParser.Technos other in tree)
        {
            subject ??= other.words.subjects.Find(w => w.name == sentence[0]);
            verb ??= other.words.verbs.Find(w => w.name == sentence[1]);
            obj ??= other.words.objects.Find(w => w.name == sentence[2]);
            if (!tech.dependances.Contains(other.name))
                continue;
            verbs.AddRange(other.words.verbs);
            objects.AddRange(other.words.objects);
        }
        if (subject == null || verb == null || obj == null)
            return unknown;

        Vector4 meaning = Vector4.Scale(verb.value + obj.value, subject.value);
        Dictionary<JsonParser.Word, float> fits = new Dictionary<JsonParser.Word, float>();
        foreach (JsonParser.Word word in unknown)
        {
            float usual = 0f;
            foreach (JsonParser.Word v in verbs)
                foreach (JsonParser.Word o in objects)
                    usual += Fit(word, v, o, v.value + o.value);
            usual /= Mathf.Max(1, verbs.Count * objects.Count);
            fits[word] = Fit(word, verb, obj, meaning) - UsualWeight * usual + (mind != null ? MindWeight * mind.Knows(word.name) : 0f);
        }
        // Ties keep the tree's order.
        List<JsonParser.Word> order = new List<JsonParser.Word>(unknown);
        order.Sort((a, b) => fits[a] != fits[b] ? fits[b].CompareTo(fits[a]) : unknown.IndexOf(a).CompareTo(unknown.IndexOf(b)));
        return order;
    }

    /// <summary>The names of a word's themes.</summary>
    public static List<string> ThemesFor(string word) => ThemesOf(word).ConvertAll(t => t.name);

    /// <summary>How many words a theme has.</summary>
    public static int ThemeSize(string theme)
    {
        return _sizes.TryGetValue(theme, out int size) ? size : 1;
    }

    private static readonly Dictionary<string, int> _sizes = new Dictionary<string, int>();

    /// <summary>How much two words have to do with each other: 0 when they share no theme.</summary>
    public static float Nearness(string word, string other) => Shared(ThemesOf(word), other);

    private static float Fit(JsonParser.Word word, JsonParser.Word verb, JsonParser.Word obj, Vector4 meaning)
    {
        List<Theme> mine = ThemesOf(word.name);
        float themes = Shared(mine, verb.name) + Shared(mine, obj.name);
        float lengths = word.value.magnitude * meaning.magnitude;
        return ThemeWeight * themes / Mathf.Pow(Mathf.Max(1, mine.Count), 0.25f) +
               (lengths > 0f ? LeaningWeight * Vector4.Dot(word.value, meaning) / lengths : 0f);
    }

    /// <summary>A theme of few words says more than a wide one.</summary>
    private static float Shared(List<Theme> mine, string word)
    {
        List<Theme> theirs = ThemesOf(word);
        float shared = 0f;
        foreach (Theme theme in theirs)
            if (mine.Contains(theme))
                shared += 1f / Mathf.Sqrt(theme.words.Count);
        return theirs.Count > 0 ? shared / Mathf.Sqrt(theirs.Count) : 0f;
    }
}
