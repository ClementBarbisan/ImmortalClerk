using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

/// <summary>
/// Generates a civilisation's own image for each technology it researches. The images are made by the
/// generation server (see GenerationServer), which runs Forge with SD-Turbo on the machine with the GPU:
/// this game only sends the prompt over the network. The images of the parent technologies are blended
/// and sent as the img2img source, so every new technology grows out of the ones before it.
/// The model, steps and sampler are the server's settings (Server/server_config.json).
/// </summary>
[Serializable]
public class TechImageGenerator
{
    [Tooltip("When off, or when the generation server can't be reached, the shared images from Resources are used.")]
    public bool enabled = true;

    [Tooltip("The first techs' pictures and their words' come with the game (Resources/SharedPictures). Untick after " +
             "changing the style to have the server paint them again (in the player's TechImages/_start and _words " +
             "folders); to ship those, copy them there under the tech's or word's name.")]
    public bool useBuiltInPictures = true;

    [Header("Prompt")]
    [TextArea] public string styleDescription =
        "a stylised hand-painted picture, recognisable subjects drawn with simplified shapes, bold colours " +
        "and visible brush strokes, a few symbolic touches, no text or letters";
    [Tooltip("The style of the technologies' and words' pictures: one clear subject each (Resources/techScenes.json " +
             "and wordScenes.json).")]
    [TextArea] public string techStyleDescription =
        "a sober hand-painted picture of one single subject, drawn large with simple shapes and very few details, " +
        "alone on a plain empty background, muted earthy colours, calm soft light, no text or letters";
    [Tooltip("The same for a picture that comes from a sentence: its background is the sentence's object's.")]
    [TextArea] public string sentenceStyleDescription =
        "a sober hand-painted picture of one main subject, drawn large with simple shapes and few details, " +
        "calm soft light, no text or letters";
    [Tooltip("How many of a civilisation's style traits touch a picture that doesn't come from a sentence: " +
             "more of them crowd it.")]
    [Range(0, 12)] public int techStyleTraits = 2;
    [Tooltip("How far a technology's picture may move away from its sentence's images: they give it their colours, " +
             "without hiding its subject.")]
    [Range(0f, 1f)] public float techDenoisingStrength = 0.85f;
    [Tooltip("How much a technology's or word's picture takes the colours of the pictures of the sentence that led to " +
             "it (0 = its own, 1 = theirs).")]
    [Range(0f, 1f)] public float sentenceColours = 0.6f;
    [Tooltip("How vivid a technology's or word's picture is (1 = as painted, 0 = grey).")]
    [Range(0f, 1f)] public float vividness = 0.8f;
    [Tooltip("How much the sentence's images fade into one plain colour before a technology or word is painted over " +
             "them: it leaves the background empty around the subject (0 = not at all, 1 = only their colour is left).")]
    [Range(0f, 1f)] public float plainBackground = 0.2f;
    [Tooltip("Puts the thing the sentence was about far behind the subject. Off: the sentence only gives how many there are " +
             "(its subject), its style and its colours.")]
    public bool sentenceBehind = false;
    [Tooltip("What the strongest leaning adds around a technology's subject. Keep it small.")]
    public string religionTouch = "soft golden light";
    public string socialTouch = "soft green light";
    public string scienceTouch = "soft blue light";
    public string conquestTouch = "soft red light";
    [Tooltip("How many words of a civilisation's latest sentences shape its own style (their traits in " +
             "Resources/wordScenes.json), newest first.")]
    [Range(1, 12)] public int styleWordCount = 6;
    [Tooltip("What a civilisation leaning towards religion values; used for its two strongest leanings.")]
    public string religionStyle = "sacred rituals, temples and mystic signs";
    public string socialStyle = "crowds, festivals and shared villages";
    public string scienceStyle = "instruments, measurements and precise diagrams";
    public string conquestStyle = "weapons, banners and fortifications";

    [Header("Leanings in the pictures")]
    [Tooltip("What each leaning puts in a new technology's picture: the strongest one always shows, the second " +
             "when it is nearly as strong.")]
    public string religionVisual = "golden light, a temple, halos and sacred symbols";
    public string socialVisual = "a lively crowd together, garlands, lanterns and green gardens";
    public string scienceVisual = "brass instruments, geometric diagrams and cool blue light";
    public string conquestVisual = "armed soldiers, crimson banners and fortress walls";
    [Tooltip("The colour each leaning gives the picture.")]
    public Color religionColour = new Color(0.95f, 0.74f, 0.25f);
    public Color socialColour = new Color(0.45f, 0.72f, 0.35f);
    public Color scienceColour = new Color(0.25f, 0.52f, 0.85f);
    public Color conquestColour = new Color(0.75f, 0.13f, 0.12f);
    [Tooltip("How much the strongest leaning colours the picture: when it is weak (30 or less), and when it is " +
             "very strong (80 or more). 0 leaves the colours alone.")]
    public Vector2 leaningTint = new Vector2(0.1f, 0.3f);

    [Header("Generation")]
    [Tooltip("Part of the shared images' names: change it (for example to the server's new model) to make new " +
             "ones instead of loading those already made.")]
    public string sharedImageTag = "sd_turbo.safetensors";
    [Tooltip("Tech images show at about 120 px in game. SD-Turbo is trained at 512.")]
    public int imageSize = 512;
    [Tooltip("Size of the blend of older images sent with a request; the server enlarges it. Smaller is quicker to send " +
             "over a slow connection, and most of it is painted over anyway.")]
    [Range(128, 512)] public int blendSize = 256;
    [Tooltip("How far a new image may move away from the blended sentence images (0 = copy, 1 = ignore them). " +
             "0.6 keeps their layout and colours; with SD-Turbo's 4 steps, 0.75 and up all give the same image, " +
             "where they barely show.")]
    [Range(0f, 1f)] public float denoisingStrength = 0.6f;
    [Tooltip("An image taking longer than this to make is logged as a warning (the first one also loads the model).")]
    public float targetSeconds = 20f;
    [Tooltip("How long to wait for an image, including waiting in the server's queue behind other players.")]
    public int timeoutSeconds = 1800;
    [Tooltip("How long to keep retrying while the generation server can't be reached (it may be starting).")]
    public int serverStartupWaitSeconds = 300;

    private static readonly HashSet<string> _warnings = new HashSet<string>();

    public static string ImageFolder(string civName)
    {
        return Path.Combine(Application.persistentDataPath, "TechImages", civName);
    }

    public static string ImagePath(string civName, string techName)
    {
        return Path.Combine(ImageFolder(civName), techName + ".png");
    }

    // ---------------------------------------------------------------- Prompts

    /// <summary>
    /// Prompt for a new technology: the words that led to it, what its parents were made of,
    /// the civilisation's strongest leanings and the shared style.
    /// </summary>
    public string BuildPrompt(string techName, string phrase, List<string> parentPhrases, Vector4 civValues,
        bool hasReferences, string painterStyle = null)
    {
        StringBuilder prompt = new StringBuilder("A stylised painting of ");
        if (!string.IsNullOrEmpty(phrase))
            prompt.Append('"').Append(phrase).Append("\", the discovery of ").Append(techName);
        else
            prompt.Append(techName);
        prompt.Append(". ");
        if (parentPhrases.Count > 0)
            prompt.Append("It grew out of ").Append(string.Join(" and ", parentPhrases)).Append(". ");
        prompt.Append(DescribeLeanings(civValues)).Append(' ');
        prompt.Append(VisualLeanings(civValues));
        prompt.Append(PainterSentence(painterStyle)).Append(' ');
        prompt.Append("Style: ").Append(styleDescription).Append('.');
        return prompt.ToString();
    }

    /// <summary>
    /// Prompt for a new technology: its one subject first, shown through the sentence that
    /// discovered it (SentencePrompt), and a touch of the civilisation's strongest leaning. Null when Resources/techScenes.json has no subject for it.
    /// </summary>
    public string BuildTechPrompt(string techName, Vector4 civValues, string painterStyle,
        List<string> sentence = null)
    {
        string subject = TechSubject(techName);
        if (subject == null)
            return null;
        string[] touches = { religionTouch, socialTouch, scienceTouch, conquestTouch };
        int first = 0;
        for (int i = 1; i < 4; i++)
            if (civValues[i] > civValues[first])
                first = i;
        return SentencePrompt(_techScenes[techName], null, sentence, touches[first]) ??
               SimplePrompt(subject, painterStyle, touches[first]);
    }

    /// <summary>
    /// Prompt for a word: the one thing that shows it (Resources/wordScenes.json), shown through the
    /// sentence it was learned from (SentencePrompt). Null when it has none.
    /// </summary>
    public string BuildWordSubjectPrompt(string wordName, string painterStyle = null,
        List<string> sentence = null)
    {
        return WordScenes.TryGetValue(wordName, out string scene) && !string.IsNullOrWhiteSpace(scene)
            ? SentencePrompt(scene, wordName, sentence, null) ?? SimplePrompt(Subject(scene), painterStyle, null)
            : null;
    }

    /// <summary>
    /// The small hint of a sentence (subject, verb, object) in a picture: its object, far behind. The rest of the
    /// sentence only gives its style. Nothing when its object is the word being painted, or without sentenceBehind.
    /// </summary>
    private string SentenceHint(List<string> sentence, string painted)
    {
        return sentenceBehind && sentence != null && sentence.Count >= 3 &&
               !string.Equals(sentence[2], painted, StringComparison.OrdinalIgnoreCase) &&
               WordScenes.TryGetValue(sentence[2], out string scene) && !string.IsNullOrWhiteSpace(scene)
            ? " Far behind it, tiny, " + scene.Trim() + "." : "";
    }

    /// <summary>
    /// A picture that comes from a sentence shows all of it: its subject says how many there are (the "amount" of
    /// Resources/wordScenes.json: one, a few, a heap...), its verb how they are painted, its object what fills the
    /// background. Null without a whole sentence.
    /// </summary>
    private string SentencePrompt(string scene, string painted, List<string> sentence, string around)
    {
        if (sentence == null || sentence.Count < 3)
            return null;
        string verb = Trait(sentence[1]), background = Trait(sentence[2]);
        scene = scene.Trim();
        if (WordAmounts.TryGetValue(sentence[0], out string amount) && amount.Contains("{0}"))
            scene = amount.Trim().Replace("{0}", scene);
        else if (Trait(sentence[0]) != null)
            verb = verb == null ? Trait(sentence[0]) : verb + ", " + Trait(sentence[0]);
        string prompt = Subject(scene) + SentenceHint(sentence, painted);
        if (!string.IsNullOrWhiteSpace(around))
            prompt += " Around it, " + around.Trim() + ".";
        if (verb != null)
            prompt += " Painted with " + verb + ".";
        if (background != null)
            prompt += " The background is filled with " + background + ".";
        return prompt + " Style: " + sentenceStyleDescription + ".";
    }

    /// <summary>A word's style trait, or null.</summary>
    private static string Trait(string word)
    {
        return WordStyles.TryGetValue(word, out string trait) && !string.IsNullOrWhiteSpace(trait) ? trait.Trim() : null;
    }

    private string SimplePrompt(string subject, string painterStyle, string around)
    {
        string prompt = subject;
        if (!string.IsNullOrWhiteSpace(around))
            prompt += " Around it, " + around.Trim() + ".";
        if (!string.IsNullOrWhiteSpace(painterStyle) && techStyleTraits > 0)
        {
            string[] traits = painterStyle.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            prompt += " Painted with " + string.Join(", ", traits, 0, Mathf.Min(techStyleTraits, traits.Length)).TrimEnd('.') + ".";
        }
        return prompt + " Style: " + techStyleDescription + ".";
    }

    private static Dictionary<string, string> _techScenes;

    /// <summary>A technology's subject as the start of a prompt, or null.</summary>
    private static string TechSubject(string techName)
    {
        if (_techScenes == null)
        {
            _techScenes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            TextAsset file = Resources.Load<TextAsset>("techScenes");
            TechSceneList list = file != null ? JsonUtility.FromJson<TechSceneList>(file.text) : null;
            if (list?.scenes != null)
                foreach (TechScene entry in list.scenes)
                    if (!string.IsNullOrEmpty(entry.tech) && !string.IsNullOrWhiteSpace(entry.scene))
                        _techScenes[entry.tech] = entry.scene.Trim();
        }
        return _techScenes.TryGetValue(techName, out string scene)
            ? Subject(scene) : null;
    }

    private static string Subject(string scene)
    {
        scene = scene.Trim();
        return char.ToUpper(scene[0]) + scene.Substring(1) + ", large in the centre.";
    }

    /// <summary>
    /// Image prompt from the chronicler's description of the scene, in the shared style, optionally with
    /// a painter style, the sentence that led to it and the civilisation's leanings (VisualLeanings).
    /// </summary>
    public string BuildScenePrompt(string scene, string painterStyle = null, string sentence = null,
        string leanings = null)
    {
        string fromSentence = string.IsNullOrWhiteSpace(sentence)
            ? ""
            : " It shows \"" + sentence.Trim() + "\".";
        // The leanings come before the style: the model listens most to what comes first.
        string withLeanings = string.IsNullOrEmpty(leanings) ? "" : " " + leanings;
        return scene.Trim() + fromSentence + withLeanings + PainterSentence(painterStyle) + " Style: " + styleDescription + ".";
    }

    /// <summary>
    /// Image prompt for one of a civilisation's own word cards when the chronicler couldn't describe it,
    /// painted its way.
    /// </summary>
    public string BuildCivWordPrompt(string wordName, string techName, string painterStyle)
    {
        return BuildWordSubjectPrompt(wordName, painterStyle) ??
               BuildScenePrompt(StylisedWordScene(wordName, techName), painterStyle);
    }

    private static string StylisedWordScene(string wordName, string techName)
    {
        if (WordScenes.TryGetValue(wordName, out string scene) && !string.IsNullOrWhiteSpace(scene))
            return "A stylised painting of " + scene.Trim() + ".";
        return "A stylised painting showing what the word \"" + wordName + "\" means, in the world of " +
               techName + ".";
    }

    /// <summary>
    /// A civilisation's own style, from the words of its latest sentences (newest first): each word adds
    /// its visual trait, so the style keeps changing with what it is told. Null when no word has a trait.
    /// </summary>
    public string BuildCivStyle(List<string> recentWords)
    {
        if (recentWords == null)
            return null;
        List<string> traits = new List<string>();
        foreach (string word in recentWords)
        {
            if (traits.Count >= styleWordCount)
                break;
            if (WordStyles.TryGetValue(word, out string trait) && !string.IsNullOrWhiteSpace(trait) &&
                !traits.Contains(trait.Trim()))
                traits.Add(trait.Trim());
        }
        return traits.Count > 0 ? string.Join(", ", traits) : null;
    }

    [Serializable] private class WordScene { public string word; public string scene; public string style; public string amount; }
    [Serializable] private class TechScene { public string tech; public string scene; }
    [Serializable] private class TechSceneList { public TechScene[] scenes; }
    [Serializable] private class WordSceneList { public WordScene[] scenes; }

    private static Dictionary<string, string> _wordScenes;
    private static Dictionary<string, string> _wordStyles;
    private static Dictionary<string, string> _wordAmounts;

    /// <summary>Hand-written image scene for each word, from Resources/wordScenes.json.</summary>
    private static Dictionary<string, string> WordScenes
    {
        get
        {
            LoadWordScenes();
            return _wordScenes;
        }
    }

    /// <summary>Visual trait (colour, shape or texture) each word gives a style, from Resources/wordScenes.json.</summary>
    private static Dictionary<string, string> WordStyles
    {
        get
        {
            LoadWordScenes();
            return _wordStyles;
        }
    }

    /// <summary>What a sentence's subject (one, many, none...) does to the thing painted, {0}, from Resources/wordScenes.json.</summary>
    private static Dictionary<string, string> WordAmounts
    {
        get
        {
            LoadWordScenes();
            return _wordAmounts;
        }
    }

    private static void LoadWordScenes()
    {
        if (_wordScenes != null)
            return;
        _wordScenes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _wordStyles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _wordAmounts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        TextAsset file = Resources.Load<TextAsset>("wordScenes");
        if (file == null)
            return;
        WordSceneList list = JsonUtility.FromJson<WordSceneList>(file.text);
        if (list?.scenes == null)
            return;
        foreach (WordScene entry in list.scenes)
        {
            if (string.IsNullOrEmpty(entry.word))
                continue;
            _wordScenes[entry.word] = entry.scene;
            _wordStyles[entry.word] = entry.style;
            if (!string.IsNullOrWhiteSpace(entry.amount))
                _wordAmounts[entry.word] = entry.amount;
        }
    }

    private static string PainterSentence(string painterStyle)
    {
        if (string.IsNullOrWhiteSpace(painterStyle))
            return "";
        string style = painterStyle.Trim();
        return " Painted with " + style + (style.EndsWith(".") ? "" : ".");
    }

    /// <summary>The civilisation's two strongest leanings, as a sentence.</summary>
    public string DescribeLeanings(Vector4 values)
    {
        List<KeyValuePair<float, string>> traits = new List<KeyValuePair<float, string>>
        {
            new KeyValuePair<float, string>(values.x, religionStyle),
            new KeyValuePair<float, string>(values.y, socialStyle),
            new KeyValuePair<float, string>(values.z, scienceStyle),
            new KeyValuePair<float, string>(values.w, conquestStyle)
        };
        traits.RemoveAll(x => string.IsNullOrEmpty(x.Value));
        if (traits.Count == 0)
            return "";
        traits.Sort((a, b) => b.Key.CompareTo(a.Key));
        string sentence = "The people who made it value " + traits[0].Value +
                          (traits[0].Key >= 70f ? " above all" : "");
        if (traits.Count > 1)
            sentence += ", and also " + traits[1].Value;
        return sentence + ".";
    }

    /// <summary>What the leanings put in a picture: the strongest one, and the second if it is close behind.</summary>
    public string VisualLeanings(Vector4 values)
    {
        string[] visuals = { religionVisual, socialVisual, scienceVisual, conquestVisual };
        int first = 0;
        for (int i = 1; i < 4; i++)
            if (values[i] > values[first])
                first = i;
        int second = -1;
        for (int i = 0; i < 4; i++)
            if (i != first && (second < 0 || values[i] > values[second]))
                second = i;
        string text = (values[first] >= 60f ? "The whole scene is filled with " : "Around it, ") + visuals[first];
        if (values[second] >= 40f && values[first] - values[second] <= 10f)
            text += ", with " + visuals[second];
        return text + ".";
    }

    /// <summary>The colour the leanings give a picture; its alpha is how strongly.</summary>
    public Color LeaningTint(Vector4 values)
    {
        Color[] colours = { religionColour, socialColour, scienceColour, conquestColour };
        float strongest = Mathf.Max(Mathf.Max(values.x, values.y), Mathf.Max(values.z, values.w));
        Color mix = Color.clear;
        float total = 0f;
        for (int i = 0; i < 4; i++)
        {
            // The strongest leanings rule the mix.
            float weight = Mathf.Pow(Mathf.Clamp01(values[i] / Mathf.Max(1f, strongest)), 8f);
            mix += colours[i] * weight;
            total += weight;
        }
        mix /= Mathf.Max(0.001f, total);
        mix.a = Mathf.Lerp(leaningTint.x, leaningTint.y, Mathf.InverseLerp(30f, 80f, strongest));
        return mix;
    }

    private string BuildStartPrompt(JsonParser.Technos tech)
    {
        string subject = TechSubject(tech.name);
        if (subject != null)
            return subject + " Style: " + techStyleDescription + ".";
        List<string> words = new List<string>();
        foreach (JsonParser.Word word in tech.words.subjects) words.Add(word.name);
        foreach (JsonParser.Word word in tech.words.verbs) words.Add(word.name);
        foreach (JsonParser.Word word in tech.words.objects) words.Add(word.name);
        string prompt = "A stylised painting of " + tech.name + ", people practising it";
        if (words.Count > 0)
            prompt += ", with " + string.Join(", ", words);
        return prompt + ". Style: " + styleDescription + ".";
    }

    private string BuildWordPrompt(string wordName, string techName)
    {
        return BuildWordSubjectPrompt(wordName) ??
               StylisedWordScene(wordName, techName) + " Style: " + styleDescription + ".";
    }

    // ---------------------------------------------------------------- Shared images

    /// <summary>
    /// Shared images (starting techs, words) are the same for every civilisation and kept between games.
    /// The settings' hash is in the name, so changing the prompt, model or size makes new ones.
    /// </summary>
    private string SharedImagePath(string folder, string name, string prompt)
    {
        uint hash = 2166136261;
        // "|4" was the step count, when it was set here: kept so the images already made are still found.
        foreach (char c in prompt + "|" + sharedImageTag + "|" + imageSize + "|4")
            hash = (hash ^ c) * 16777619;
        return Path.Combine(Application.persistentDataPath, "TechImages", folder,
            name + "_" + hash.ToString("x8") + ".png");
    }

    /// <summary>
    /// Shared images of the starting techs and of the words the player already knows: the starting techs' words,
    /// plus, in a loaded game, the words found before. Other words get their images when they are discovered
    /// (Civilisation.PaintLearnedWord), not before. Those that come with the game aren't made.
    /// </summary>
    public IEnumerator GenerateSharedImages(List<JsonParser.Technos> techs, ICollection<string> knownWords = null)
    {
        if (!enabled)
            yield break;

        List<SharedJob> jobs = new List<SharedJob>();
        foreach (JsonParser.Technos tech in techs)
        {
            if (tech.dependances.Count > 0)
                continue;
            string techName = tech.name;
            if (useBuiltInPictures && TechImageLibrary.BuiltInTech(techName) != null)
                continue;
            AddJob(jobs, "_start", techName, BuildStartPrompt(tech), PendingPictures.StartKey(techName),
                sprite => TechImageLibrary.SetStartSprite(techName, sprite));
        }

        List<JsonParser.Technos> ordered = techs.FindAll(x => x.dependances.Count == 0);
        ordered.AddRange(techs.FindAll(x => x.dependances.Count > 0));
        HashSet<string> done = new HashSet<string>();
        foreach (JsonParser.Technos tech in ordered)
        {
            List<JsonParser.Word> words = new List<JsonParser.Word>(tech.words.subjects);
            words.AddRange(tech.words.verbs);
            words.AddRange(tech.words.objects);
            bool startingTech = tech.dependances.Count == 0;
            foreach (JsonParser.Word word in words)
            {
                string wordName = word.name;
                bool known = startingTech || (knownWords != null && knownWords.Contains(wordName));
                if (!known || !done.Add(wordName))
                    continue;
                if (startingTech && useBuiltInPictures && TechImageLibrary.BuiltInWord(wordName) != null)
                    continue;
                // A word found in an earlier session keeps the image painted when it was discovered.
                string discovered = Path.Combine(ImageFolder("_sentences"), wordName + ".png");
                if (!startingTech && TryLoad(discovered, out Texture2D found))
                {
                    TechImageLibrary.SetWordSprite(wordName, TechImageLibrary.ToSprite(found, true));
                    continue;
                }
                AddJob(jobs, "_words", wordName, BuildWordPrompt(wordName, tech.name), PendingPictures.WordKey(wordName),
                    sprite => TechImageLibrary.SetWordSprite(wordName, sprite));
            }
        }

        foreach (SharedJob job in jobs)
        {
            yield return LoadOrGenerate(job);
            PendingPictures.End(job.key);
        }
    }

    private class SharedJob
    {
        public string name, prompt, path, key;
        public Action<Sprite> onSprite;
    }

    /// <summary>Queues a shared image; it counts as being made from now on, unless it already was.</summary>
    private void AddJob(List<SharedJob> jobs, string folder, string name, string prompt, string key, Action<Sprite> onSprite)
    {
        SharedJob job = new SharedJob { name = name, prompt = prompt, key = key, onSprite = onSprite };
        job.path = SharedImagePath(folder, name, prompt);
        jobs.Add(job);
        PendingPictures.Begin(key);
    }

    private IEnumerator LoadOrGenerate(SharedJob job)
    {
        string path = job.path, name = job.name;
        Action<Sprite> onSprite = job.onSprite;
        if (TryLoad(path, out Texture2D current))
        {
            onSprite(TechImageLibrary.ToSprite(current, true));
            yield break;
        }

        // Settings changed: show the previous version until the new one is ready.
        List<string> previous = PreviousVersions(path, name);
        if (previous.Count > 0 && TryLoad(previous[0], out Texture2D old))
            onSprite(TechImageLibrary.ToSprite(old, true));

        yield return Generate(name, job.prompt, new List<Sprite>(), path, texture =>
        {
            onSprite(TechImageLibrary.ToSprite(texture, true));
            foreach (string file in previous)
                File.Delete(file);
        });
    }

    private static bool TryLoad(string path, out Texture2D texture)
    {
        texture = null;
        if (!File.Exists(path))
            return false;
        texture = new Texture2D(2, 2);
        if (texture.LoadImage(File.ReadAllBytes(path)))
            return true;
        Object.Destroy(texture);
        texture = null;
        return false;
    }

    /// <summary>Older images of the same name (other settings hash), newest first.</summary>
    private static List<string> PreviousVersions(string path, string name)
    {
        List<string> files = new List<string>();
        string folder = Path.GetDirectoryName(path);
        if (!Directory.Exists(folder))
            return files;
        Regex sameName = new Regex("^" + Regex.Escape(name) + "_[0-9a-f]{8}\\.png$");
        foreach (string file in Directory.GetFiles(folder, "*.png"))
        {
            if (file != path && sameName.IsMatch(Path.GetFileName(file)))
                files.Add(file);
        }
        files.Sort((a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
        return files;
    }

    // ---------------------------------------------------------------- Generation server

    /// <summary>
    /// Asks the generation server for an image, saves it to outputPath and passes it to onDone.
    /// With parent images it sends their blend for img2img (coloured by tint, as strongly as its alpha),
    /// otherwise it's txt2img. With takeColours, the image also takes the parents' colours (sentenceColours).
    /// </summary>
    public IEnumerator Generate(string label, string prompt, List<Sprite> parents, string outputPath,
        Action<Texture2D> onDone, Color tint = default, float strength = -1f, bool takeColours = false)
    {
        // Measured now: the parents may be gone when the image comes back.
        PicturePalette palette = takeColours && parents.Count > 0 ? PaletteOf(parents, tint) : null;
        float giveUpTime = Time.realtimeSinceStartup + serverStartupWaitSeconds;
        ImageRequest body = new ImageRequest
        {
            label = label,
            prompt = prompt,
            width = imageSize,
            height = imageSize,
            init_image = parents.Count > 0 ? BlendToBase64(parents, tint, takeColours ? plainBackground : 0f) : "",
            denoising_strength = strength >= 0f ? strength : denoisingStrength
        };

        Reply reply = new Reply();
        string json = JsonUtility.ToJson(body);
        // Includes waiting behind other images in the server's queue: that's how long the player waits.
        float started = Time.realtimeSinceStartup;
        yield return Send(() => GenerationServer.Post("/v1/image", json, timeoutSeconds), reply, giveUpTime);
        float seconds = Time.realtimeSinceStartup - started;
        if (!reply.ok)
        {
            Warn("The generation server couldn't make " + label + " (" + reply.error + "). " +
                 "Is Server/start_server.bat running, at " + GenerationServer.Url + "?");
            yield break;
        }

        ImageReply response = JsonUtility.FromJson<ImageReply>(reply.text);
        if (response == null || string.IsNullOrEmpty(response.image))
        {
            Warn("The generation server returned no image for " + label + ".");
            yield break;
        }
        // A JPEG, or a PNG from an older server: both load, whatever the file is called.
        byte[] picture = Convert.FromBase64String(response.image);
        Texture2D texture = new Texture2D(2, 2);
        if (!texture.LoadImage(picture))
        {
            Warn("Couldn't read the image the server made for " + label + ".");
            Object.Destroy(texture);
            yield break;
        }
        if (palette != null)
        {
            palette.Recolour(texture, sentenceColours, vividness);
            picture = texture.EncodeToJPG(90);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        File.WriteAllBytes(outputPath, picture);
        string timing = "[TechImageGenerator] " + label + ": " +
                        seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s (made in " +
                        response.seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s, queued " +
                        response.waited.ToString("0.0", CultureInfo.InvariantCulture) + " s)";
        if (response.seconds > targetSeconds)
            Debug.LogWarning(timing + ", over the " + targetSeconds + " s target. Is something else using the GPU?");
        else
            Debug.Log(timing);
        onDone(texture);
    }

    [Serializable]
    private class ImageRequest
    {
        public string label;
        public string prompt;
        public int width;
        public int height;
        // Empty for txt2img.
        public string init_image;
        public float denoising_strength;
    }

    [Serializable]
    private class ImageReply
    {
        public string image;
        public float seconds;
        public float waited;
    }

    // ---------------------------------------------------------------- HTTP

    /// <summary>
    /// Sends a request, retrying while the generation server can't be reached until giveUpTime
    /// (it may still be starting: in the Editor it's launched when entering Play mode).
    /// </summary>
    private IEnumerator Send(Func<UnityWebRequest> create, Reply reply, float giveUpTime)
    {
        while (true)
        {
            using (UnityWebRequest request = create())
            {
                UnityWebRequestAsyncOperation operation;
                try
                {
                    operation = request.SendWebRequest();
                }
                catch (InvalidOperationException e)
                {
                    reply.error = "Unity refused the request: " + e.Message +
                                  ". Set Player Settings > Other Settings > Allow downloads over HTTP";
                    yield break;
                }
                yield return operation;

                // The server waits for Forge itself; only an unreachable server is retried here.
                bool notUpYet = request.result == UnityWebRequest.Result.ConnectionError;
                PendingPictures.ServerAnswered(!notUpYet);
                if (!notUpYet || Time.realtimeSinceStartup >= giveUpTime)
                {
                    reply.ok = request.result == UnityWebRequest.Result.Success;
                    reply.error = reply.ok ? null : GenerationServer.DescribeError(request);
                    reply.text = request.downloadHandler != null ? request.downloadHandler.text : null;
                    yield break;
                }
            }
            yield return new WaitForSecondsRealtime(3f);
        }
    }

    private class Reply
    {
        public bool ok;
        public string error;
        public string text;
    }

    // ---------------------------------------------------------------- Images

    /// <summary>Averages the parent images (drawn over white) into one JPEG (light to send), base64 encoded; plain fades
    /// it into its average colour.</summary>
    private string BlendToBase64(List<Sprite> parents, Color tint, float plain)
    {
        Color[] sum = new Color[blendSize * blendSize];
        foreach (Sprite parent in parents)
        {
            Texture2D copy = ReadableCopy(parent, blendSize);
            Color[] pixels = copy.GetPixels();
            for (int i = 0; i < sum.Length; i++)
            {
                Color c = pixels[i];
                sum[i] += new Color(c.r * c.a + 1f - c.a, c.g * c.a + 1f - c.a, c.b * c.a + 1f - c.a, 1f);
            }
            Object.Destroy(copy);
        }
        for (int i = 0; i < sum.Length; i++)
        {
            sum[i] = Tinted(sum[i] / parents.Count, tint);
        }
        if (plain > 0f)
        {
            Color average = Color.clear;
            foreach (Color c in sum)
                average += c;
            average /= sum.Length;
            for (int i = 0; i < sum.Length; i++)
                sum[i] = Color.Lerp(sum[i], average, plain);
        }

        Texture2D blend = new Texture2D(blendSize, blendSize, TextureFormat.RGB24, false);
        blend.SetPixels(sum);
        blend.Apply();
        string base64 = Convert.ToBase64String(blend.EncodeToJPG(80));
        Object.Destroy(blend);
        return base64;
    }

    /// <summary>Coloured by the leanings, its lights and shadows kept.</summary>
    private static Color Tinted(Color c, Color tint)
    {
        if (tint.a <= 0f)
            return c;
        float light = 0.25f + 1.1f * c.grayscale;
        c = Color.Lerp(c, new Color(tint.r * light, tint.g * light, tint.b * light, 1f), tint.a);
        c.a = 1f;
        return c;
    }

    /// <summary>The colours of these images together, coloured by the leanings as their blend is.</summary>
    private static PicturePalette PaletteOf(List<Sprite> parents, Color tint)
    {
        PicturePalette palette = new PicturePalette();
        foreach (Sprite parent in parents)
        {
            Texture2D copy = ReadableCopy(parent, 64);
            foreach (Color c in copy.GetPixels())
                palette.Add(Tinted(Color.Lerp(Color.white, new Color(c.r, c.g, c.b, 1f), c.a), tint));
            Object.Destroy(copy);
        }
        return palette;
    }

    /// <summary>Copies a sprite into a readable size x size texture, so it works without Read/Write enabled.</summary>
    private static Texture2D ReadableCopy(Sprite sprite, int size)
    {
        Texture source = sprite.texture;
        Rect rect = sprite.textureRect;
        Vector2 scale = new Vector2(rect.width / source.width, rect.height / source.height);
        Vector2 offset = new Vector2(rect.x / source.width, rect.y / source.height);

        RenderTexture target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, target, scale, offset);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        copy.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
        return copy;
    }

    private static void Warn(string message)
    {
        if (_warnings.Add(message))
            Debug.LogWarning("[TechImageGenerator] " + message + " Falling back to the shared images.");
    }
}
