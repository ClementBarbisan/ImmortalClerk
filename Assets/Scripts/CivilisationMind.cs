using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// How a civilisation understands what it is told: a word too far from what it knows is taken for the nearest thing it
/// does know. The player sees it on the word before speaking. Once told, the word is explained: next time they
/// understand it.
/// </summary>
public partial class Civilisation
{
    [Header("Understanding")]
    [Tooltip("How many discoveries they need before what they know shapes how they understand.")]
    [SerializeField, Min(1)] private int _mindFrom = 2;
    [Tooltip("A word they know less than this (0 to 1, 1 being what they know best) is taken for another.")]
    [SerializeField, Range(0f, 1f)] private float _foreignWord = 0.25f;
    [Tooltip("They only take it for something they know at least this well.")]
    [SerializeField, Range(0f, 1f)] private float _wellKnown = 0.25f;

    /// <summary>One word of a sentence taken for another.</summary>
    private class Reading
    {
        public Word card;
        public JsonParser.Technos tech;
        public JsonParser.Word word;
        /// <summary>What they know that made them understand it so (a theme).</summary>
        public string because;
    }

    private Mind _mind;
    private int _mindYear = -1;

    /// <summary>What they know best now.</summary>
    public Mind Knowledge
    {
        get
        {
            int year = Player.Instance != null ? Player.Instance.turn : 0;
            if (_mind == null || _mindYear != year)
            {
                _mind = Mind.Of(data);
                _mindYear = year;
            }
            return _mind;
        }
    }

    /// <summary>For the chronicler: what they see everything through; empty while they learned little.</summary>
    private string DescribeMind()
    {
        return Knowledge.Discoveries < _mindFrom ? ""
            : "They understand everything through what they know best: " + Mind.Names(Knowledge.Best(2)) + ".";
    }

    /// <summary>
    /// The word of this sentence they will take for another, or null: the verb or the object they know the least
    /// about, when it is foreign enough. A secret sentence is always understood.
    /// </summary>
    private Reading Read(Word[] cards)
    {
        if (cards == null || cards.Length != 3 || Knowledge.Discoveries < _mindFrom)
            return null;
        List<string> sentence = new List<string> { "", "", "" };
        foreach (Word card in cards)
            if (card.word != null)
                sentence[(int)card.type] = card.word.name;
        if (Secrets.Match(sentence) != null)
            return null;
        // The word they know the least about first; the other one if nothing they know comes near it.
        List<Word> foreign = new List<Word>();
        foreach (Word card in cards)
            if (card.type != Word.wordType.subject && card.word != null &&
                (data.explained == null || !data.explained.Contains(card.word.name)) &&
                Knowledge.Knows(card.word.name) < _foreignWord)
                foreign.Add(card);
        foreign.Sort((x, y) => Knowledge.Knows(x.word.name).CompareTo(Knowledge.Knows(y.word.name)));
        foreach (Word card in foreign)
        {
            Reading reading = NearestKnown(card);
            if (reading != null)
                return reading;
        }
        return null;
    }

    /// <summary>What they know that comes the nearest to a word, or null when nothing does.</summary>
    private Reading NearestKnown(Word foreign)
    {
        Reading reading = null;
        float best = 0f, enough = Mathf.Max(_wellKnown, 2f * Knowledge.Knows(foreign.word.name));
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            foreach (JsonParser.Word word in foreign.type == Word.wordType.verb ? tech.words.verbs : tech.words.objects)
            {
                if (!word.useable || word.name == foreign.word.name || ForbiddenBy(word) != null)
                    continue;
                float known = Knowledge.Knows(word.name);
                // Something they know well, that has to do with what was said.
                float fit = known < enough ? 0f : WordSense.Nearness(foreign.word.name, word.name) * known * known;
                if (fit <= best)
                    continue;
                best = fit;
                reading = new Reading { card = foreign, tech = tech, word = word, because = Knowledge.BestOf(word.name) };
            }
        }
        return reading;
    }

    /// <summary>They take a word for another: from here on, the sentence is what they understood.</summary>
    private Reading Understand()
    {
        Reading reading = Read(_words);
        if (reading == null)
            return null;
        if (data.explained == null)
            data.explained = new List<string>();
        data.explained.Add(reading.card.word.name);
        data.misunderstood++;
        reading.card.technos = reading.tech;
        reading.card.word = reading.word;
        if (reading.card.type == Word.wordType.verb)
            tmpVerb = reading.word.value;
        else
            tmpObject = reading.word.value;
        return reading;
    }

    // ---------------------------------------------------------------- Shown before speaking

    private Reading _preview;
    private readonly JsonParser.Word[] _previewed = new JsonParser.Word[3];
    private int _previewYear = -1;
    private GameObject _readingBadge;

    /// <summary>Keeps up with the sentence being built, and shows on the foreign word what they will take it for.</summary>
    private void PreviewReading()
    {
        bool changed = Player.Instance.turn != _previewYear;
        for (int i = 0; i < 3; i++)
        {
            JsonParser.Word word = _words.Length == 3 ? _words[i].word : null;
            changed |= _previewed[i] != word;
            _previewed[i] = word;
        }
        if (!changed)
            return;
        _previewYear = Player.Instance.turn;
        Reading before = _preview;
        _preview = Read(_words);
        if (_readingBadge != null && before != null && _preview != null && before.card == _preview.card &&
            before.word == _preview.word)
            return;
        if (_readingBadge != null)
            Destroy(_readingBadge);
        if (_preview != null)
            ShowReading(_preview);
    }

    /// <summary>A small picture in the corner of the word's card: what they will understand.</summary>
    private void ShowReading(Reading reading)
    {
        Image picture = UiKit.Picture(reading.card.transform, null, 60f);
        _readingBadge = picture.gameObject;
        _readingBadge.name = "Art Nouveau reading";
        _readingBadge.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform rect = (RectTransform)_readingBadge.transform;
        UiKit.Stretch(rect, new Vector2(0.52f, 0.52f), new Vector2(1.1f, 1.1f), Vector2.zero, Vector2.zero);
        ShowWord(picture, reading.word.name);
    }

    /// <summary>The line under the sentence: what they will take the word for, and why.</summary>
    private static string DescribeReading(Reading reading)
    {
        return reading == null ? "" : "To them, \"" + reading.card.word.name + "\" is \"" + reading.word.name +
                                      "\": they know " + Mind.Name(reading.because) + " better.";
    }

    /// <summary>The technologies of the verb and the object, as they will understand them.</summary>
    private List<string> UnderstoodTechs()
    {
        List<string> techs = new List<string>();
        foreach (Word word in _words)
            if (word.type != Word.wordType.subject)
                techs.Add((_preview != null && _preview.card == word ? _preview.tech : word.technos).name);
        return techs;
    }
}
