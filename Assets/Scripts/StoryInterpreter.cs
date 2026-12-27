using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// The chronicler: before a technology's image is generated, a language model writes how
/// this civilisation came to it, from where it lives on the map, its neighbours, what it values and its
/// earlier discoveries, then describes one image that symbolises it. That description becomes the image prompt.
/// The model (Ollama) runs on the generation server (see GenerationServer): this game sends the chat over
/// the network. Which model, and whether it runs on the CPU, are the server's settings.
/// </summary>
[Serializable]
public class StoryInterpreter
{
    [Tooltip("When off, or when the generation server can't be reached, image prompts are built from the words alone.")]
    public bool enabled = true;
    [Range(0f, 1.5f)] public float temperature = 0.9f;
    [Tooltip("How long to wait for a story, including waiting in the server's queue behind other players.")]
    public int timeoutSeconds = 600;
    [Tooltip("How long to keep retrying while the generation server can't be reached (it may be starting).")]
    public int serverStartupWaitSeconds = 120;

    private static readonly HashSet<string> _warnings = new HashSet<string>();

    private const string SystemPrompt =
        "You are the chronicler of an invented ancient civilisation in a strategy game. " +
        "You are told where this people lives, who its neighbours are, what it values, what it discovered before, " +
        "and the three words with which it was taught a new technology. " +
        "Answer in JSON with two fields. " +
        "\"story\": two or three sentences, in the past tense, telling how this people came to the new technology, " +
        "shaped by its land, its neighbours and its earlier discoveries, and above all by what the three words say: " +
        "the story must follow their meaning, and use each of the three words exactly as it is written. " +
        "\"image\": one sentence of at most 30 words describing one stylised painting of the new technology: " +
        "this people using or making it, with recognisable people and objects drawn simply, and a symbolic touch. " +
        "It must show the three words: who is shown comes from the first word, what they do from the second, " +
        "and what they act on from the third. " +
        "The picture must contain no text, letters or numbers.";

    private const string WordsPrompt =
        "You illustrate the words of an invented ancient civilisation in a strategy game. " +
        "You are told its land, its story, and a technology with its words. " +
        "Answer in JSON with a field named after each word: one sentence of at most 25 words describing one " +
        "stylised painting that shows what the word means, with recognisable people, animals or objects drawn " +
        "simply, and a symbolic touch. Set it in this people's land and story. " +
        "The picture must contain no text, letters or numbers.";

    private const string ReplyPrompt =
        "You are the voice of an invented ancient people in a light-hearted strategy game. An immortal adviser has " +
        "just told you a three-word sentence. You are told who you are and how much you trust the adviser. " +
        "Answer in JSON with one field, \"reply\": one short spoken sentence of at most 18 words, in the first " +
        "person plural, funny and in character, reacting to what the sentence means. Simple words, no insults, " +
        "no quotation marks, and never explain yourself.";

    private const string ReplyFormat =
        "{\"type\":\"object\",\"properties\":{\"reply\":{\"type\":\"string\"}},\"required\":[\"reply\"]}";

    /// <summary>What a people answers to a sentence (context.words); onDone receives null if there is nothing usable.</summary>
    public IEnumerator Reply(Context context, int trust, bool misheard, Action<string> onDone)
    {
        StringBuilder user = new StringBuilder();
        user.Append("People: ").Append(context.civilisation).Append('\n');
        user.Append("Land: ").Append(context.land).Append('\n');
        user.Append("Character: ").Append(context.values).Append('\n');
        user.Append("Trust in the adviser: ").Append(trust).Append(" out of 100\n");
        user.Append("The sentence, as you heard it: ").Append(context.words).Append('\n');
        if (misheard)
            user.Append("You find it a strange thing to say.\n");
        string text = null;
        yield return Chat(ReplyPrompt, user.ToString(), ReplyFormat, "the answer of " + context.civilisation,
            content => text = content);
        string reply = text != null ? ReadField(text, "reply") : null;
        reply = reply?.Trim().Trim('"');
        onDone(string.IsNullOrWhiteSpace(reply) || reply.Length > 160 ? null : reply);
    }

    private const string SelfPrompt =
        "You are the voice of an invented ancient people in a strategy game. The world's story is over, and your people tells " +
        "its own, as it sees itself. You were made by your very first lesson, and you see everything since through what you know " +
        "best; you think it is the only natural way to see the world. Answer in JSON with one field, \"story\": exactly four short " +
        "sentences, at most 65 words in all, as \"we\". First: who you are, and what the first lesson made of you. Second: how you " +
        "see one ordinary thing, which you are given, through what you know best. Third: how one later " +
        "discovery was, to you, only more of the same. Fourth: how it ended, as you see it. Simple words, moving, with a little dry " +
        "humour. Don't list your discoveries, name only those you were told, and use no quotation marks";

    /// <summary>A people's own story, when the game ends; onDone receives null if there is nothing usable.</summary>
    public IEnumerator TellSelf(Context context, List<string> lessons, List<string> ages, string fate, Action<string> onDone)
    {
        StringBuilder user = new StringBuilder();
        user.Append("Your people: ").Append(context.civilisation).Append('\n');
        user.Append("Your land: ").Append(context.land).Append('\n');
        user.Append("Your values: ").Append(context.values).Append('\n');
        // The first lessons made them, the last ones are who they are now.
        List<string> told = lessons.Count > 9 ? lessons.GetRange(0, 4) : lessons;
        user.Append("Your first lesson: the adviser told you ").Append(context.words).Append('\n');
        user.Append("The ordinary thing: ").Append(Ordinary[_told++ % Ordinary.Length]).Append('\n');
        user.Append("What you discovered, in order: ").Append(string.Join(", ", told));
        if (lessons.Count > 9)
            user.Append(", ... ").Append(string.Join(", ", lessons.GetRange(lessons.Count - 5, 5)));
        user.Append('\n');
        if (ages.Count > 0)
            user.Append("Your ages: ").Append(string.Join(", ", ages.GetRange(Mathf.Max(0, ages.Count - 6), Mathf.Min(6, ages.Count))))
                .Append('\n');
        user.Append("How it ended: ").Append(fate).Append('\n');
        string text = null;
        yield return Chat(SelfPrompt, user.ToString(), RuinsFormat, "the own story of " + context.civilisation,
            content => text = content);
        string story = text != null ? ReadField(text, "story")?.Trim() : null;
        onDone(string.IsNullOrWhiteSpace(story) || story.Length < 40 || story.Length > 700 ? null : story);
    }

    /// <summary>Each people tells of another one.</summary>
    private static readonly string[] Ordinary =
        { "rain", "a birth", "bread", "a stranger at the door", "the night", "an old dog", "a closed door", "the wind" };
    private static int _told = new System.Random().Next(100);

    private const string RuinsPrompt =
        "You are the storyteller of an invented ancient people in a light-hearted strategy game. Your people just found " +
        "the ruins of an older civilisation, and explains them through its own values: it sees itself in them, and is " +
        "sure of being right, even if it is wrong. You are told what your people decided about them, what it has " +
        "discovered, and what it lived through. It understands the stones only through what it knows: it recognises " +
        "its own latest discovery in them, and is puzzled by anything it has not discovered. Never mention an " +
        "invention that is not in its discoveries. If it told another story before, it has changed its mind. " +
        "Answer in JSON with one field, \"story\": exactly three short sentences, at most 50 words in all: who they " +
        "were, what the stones show, and how they ended. Speak as \"we\" and call them by their name. They died out long before " +
        "your people came, so you never met, fought or ruled them. Keep what your people decided. Simple words, dry humour.";

    private const string RuinsFormat =
        "{\"type\":\"object\",\"properties\":{\"story\":{\"type\":\"string\"}},\"required\":[\"story\"]}";

    /// <summary>A people's own story of old ruins; onDone receives null if there is nothing usable.</summary>
    public IEnumerator ReadRuins(Context context, string ruins, string kind, string idea, string artefacts,
        List<string> discoveries, string age, List<string> trials, string before, string rivalKind, Action<string> onDone)
    {
        StringBuilder user = new StringBuilder();
        user.Append("Your people: ").Append(context.civilisation).Append('\n');
        user.Append("Your values: ").Append(context.values).Append('\n');
        user.Append("Your land: ").Append(context.land).Append('\n');
        // The latest are the ones that count; a long list would drown them.
        int first = Mathf.Max(0, discoveries.Count - 8);
        user.Append("What you have discovered, the latest last: ").Append(discoveries.Count == 0
            ? "nothing yet, only farming and speech; you live simply" : string.Join(", ", discoveries.GetRange(first, discoveries.Count - first)))
            .Append('\n');
        if (!string.IsNullOrEmpty(age))
            user.Append("Your present age: ").Append(age).Append('\n');
        if (trials.Count > 0)
            user.Append("What you lived through: ").Append(string.Join(", ", trials)).Append('\n');
        user.Append("The ruins of: the ").Append(ruins).Append('\n');
        user.Append("What you decided they were: ").Append(kind).Append('\n');
        user.Append("What you say so far: ").Append(idea).Append('\n');
        user.Append("Found there: ").Append(artefacts).Append('\n');
        if (!string.IsNullOrEmpty(before))
            user.Append("What you used to say, and no longer believe: ").Append(before).Append('\n');
        if (rivalKind != null)
            user.Append("Another people wrongly says they were ").Append(rivalKind).Append(".\n");
        string text = null;
        yield return Chat(RuinsPrompt, user.ToString(), RuinsFormat, "the ruins of the " + ruins, content => text = content);
        string story = text != null ? ReadField(text, "story")?.Trim() : null;
        onDone(string.IsNullOrWhiteSpace(story) || story.Length < 40 || story.Length > 500 ? null : story);
    }

    private const string RelicPrompt =
        "An invented ancient people keeps an object from old ruins, and tells a story about those ruins. Nobody really knows " +
        "what the object is: it is strange, and stays a little mysterious. It is " +
        "decorated with small pictures from that story. You are told the people's values and discoveries, the object, what the " +
        "people believes it was, and the story. Answer in JSON with two fields. " +
        "\"interpretation\": what this people says the object was and how it knows, in one or two short sentences, at most 35 words. " +
        "Keep what they believe, say it in their own voice as \"we\", and let their values and one of their discoveries show in " +
        "how they explain it. The object was made and used by the people of the ruins, long before: call those \"they\". They are sure of being right, even if they are wrong. Simple words, dry humour. Never mention an " +
        "invention that is not in their discoveries. " +
        "\"motifs\": the two or three things to paint on the object, at most 10 words in all. " +
        "Only animals, plants, people, buildings or simple shapes that the story itself names, in its own words. " +
        "In the motifs, don't name the object, the people or anything the story does not name. No text, letters or numbers.";

    private const string RelicFormat =
        "{\"type\":\"object\",\"properties\":{\"interpretation\":{\"type\":\"string\"},\"motifs\":{\"type\":\"string\"}},\"required\":[\"interpretation\",\"motifs\"]}";

    /// <summary>What a people's story puts on a relic, for its picture, and what they say it was; onDone receives null for
    /// what isn't usable.</summary>
    public IEnumerator DescribeRelic(Context context, string relic, string meaning, string story, List<string> discoveries,
        Action<string, string> onDone)
    {
        StringBuilder user = new StringBuilder();
        user.Append("The people: ").Append(context.civilisation).Append(", ").Append(context.values).Append('\n');
        int first = Mathf.Max(0, discoveries.Count - 5);
        user.Append("Their discoveries, the latest last: ").Append(discoveries.Count == 0
            ? "none yet, only farming and speech" : string.Join(", ", discoveries.GetRange(first, discoveries.Count - first))).Append('\n');
        user.Append("The object: ").Append(relic).Append('\n');
        user.Append("What they believe it was: ").Append(meaning).Append('\n');
        user.Append("Their story: ").Append(story).Append('\n');
        string text = null;
        yield return Chat(RelicPrompt, user.ToString(), RelicFormat, "the picture of " + relic, content => text = content);
        string motifs = text != null ? ReadField(text, "motifs")?.Trim() : null;
        string said = text != null ? ReadField(text, "interpretation")?.Trim() : null;
        onDone(string.IsNullOrWhiteSpace(motifs) || motifs.Length > 120 ? null : motifs,
            string.IsNullOrWhiteSpace(said) || said.Length < 25 || said.Length > 320 ? null : said);
    }

    private const string EraPrompt =
        "You are the chronicler of an invented ancient civilisation in a strategy game. " +
        "Years have passed since your last entry. You are told where this people lives, its neighbours, " +
        "what it values now and how much each value grew or faded since then, the trials it lives through, " +
        "the lands it won by war or by faith or lost to its neighbours, its alliances and wars, and what it discovered. Answer in JSON with two fields. " +
        "\"title\": a short name for this age, at most 6 words. " +
        "\"story\": two or three sentences, in the past tense, telling how life changed for this people " +
        "over these years. It must follow its values: the strongest shapes daily life, those that grew " +
        "take more room, those that faded lose it. Mention the trials, the lands won or lost, and the alliances and wars if there are any. " +
        "Don't repeat the earlier chronicle: continue it.";

    /// <summary>JSON schema Ollama must follow for an era: title and story.</summary>
    private const string EraFormat =
        "{\"type\":\"object\",\"properties\":{\"title\":{\"type\":\"string\"},\"story\":{\"type\":\"string\"}}," +
        "\"required\":[\"title\",\"story\"]}";

    /// <summary>JSON schema Ollama must follow: story and image.</summary>
    private const string AnswerFormat =
        "{\"type\":\"object\",\"properties\":{\"story\":{\"type\":\"string\"},\"image\":{\"type\":\"string\"}}," +
        "\"required\":[\"story\",\"image\"]}";

    /// <summary>
    /// What the chronicler knows when a civilisation starts researching a technology.
    /// </summary>
    public class Context
    {
        /// <summary>The civilisation's image folder name (its GameObject name).</summary>
        public string folder;
        public string civilisation;
        public string land;
        public string neighbours;
        public string values;
        public string technology;
        public string words;
        /// <summary>The game year, or -1 if unknown.</summary>
        public int year = -1;
        public List<string> history = new List<string>();
    }

    [Serializable]
    public class Story
    {
        public string story;
        /// <summary>The scene for the technology's image.</summary>
        public string image;
    }

    /// <summary>The chronicler's story of the years since its latest entry.</summary>
    [Serializable]
    public class Era
    {
        public string title;
        public string story;
    }

    /// <summary>
    /// Writes how this civilisation's life changed over the years since the latest era: shaped by its values
    /// now (context.values), how they moved (shift), its trials (events) and what it discovered (discoveries).
    /// onDone receives null if it couldn't.
    /// </summary>
    public IEnumerator DescribeEra(Context context, int yearsPassed, string shift, List<string> events,
                                   List<string> discoveries, string lands, Action<Era> onDone)
    {
        if (!enabled)
        {
            onDone(null);
            yield break;
        }

        StringBuilder user = new StringBuilder();
        user.Append("Civilisation: ").Append(context.civilisation).Append('\n');
        if (context.year >= 0)
            user.Append("Year: ").Append(context.year).Append('\n');
        user.Append("Years since the last entry: ").Append(yearsPassed).Append('\n');
        user.Append("Land: ").Append(context.land).Append('\n');
        user.Append("Neighbours: ").Append(context.neighbours).Append('\n');
        user.Append("Values now: ").Append(context.values).Append('\n');
        user.Append("Change since the last entry: ").Append(string.IsNullOrEmpty(shift) ? "none" : shift).Append('\n');
        user.Append("Trials: ").Append(events.Count > 0 ? string.Join(", ", events) : "none").Append('\n');
        if (!string.IsNullOrEmpty(lands))
            user.Append("Lands: ").Append(lands).Append('\n');
        user.Append("Discovered in these years: ")
            .Append(discoveries.Count > 0 ? string.Join(", ", discoveries) : "nothing new").Append('\n');
        if (context.history.Count > 0)
            user.Append("Earlier chronicle:\n- ").Append(string.Join("\n- ", context.history)).Append('\n');

        string text = null;
        yield return Chat(EraPrompt, user.ToString(), EraFormat, "the age of " + context.civilisation,
            content => text = content);
        Era era = null;
        if (text != null)
        {
            try
            {
                era = JsonUtility.FromJson<Era>(text);
            }
            catch (Exception e)
            {
                Warn("Couldn't read the age Ollama wrote for " + context.civilisation + " (" + e.Message + ").");
            }
        }
        if (era == null || string.IsNullOrWhiteSpace(era.story))
            era = null;
        onDone(era);
    }

    /// <summary>A string field of a JSON object, unescaped, or null (JsonUtility can't read fields named at runtime).</summary>
    private static string ReadField(string json, string name)
    {
        Match match = Regex.Match(json, Regex.Escape(Quote(name)) + "\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        if (!match.Success)
            return null;
        return Regex.Unescape(match.Groups[1].Value);
    }

    /// <summary>Writes the story; onDone receives null if it couldn't.</summary>
    public IEnumerator Interpret(Context context, Action<Story> onDone)
    {
        if (!enabled)
        {
            onDone(null);
            yield break;
        }

        StringBuilder user = new StringBuilder();
        user.Append("Civilisation: ").Append(context.civilisation).Append('\n');
        user.Append("Land: ").Append(context.land).Append('\n');
        user.Append("Neighbours: ").Append(context.neighbours).Append('\n');
        user.Append("Values: ").Append(context.values).Append('\n');
        if (context.year >= 0)
            user.Append("Year: ").Append(context.year).Append('\n');
        if (context.history.Count > 0)
            user.Append("Earlier chronicle:\n- ").Append(string.Join("\n- ", context.history)).Append('\n');
        user.Append("New technology: ").Append(context.technology).Append('\n');
        user.Append("Words that taught it: ").Append(context.words).Append('\n');

        string text = null;
        yield return Chat(SystemPrompt, user.ToString(), AnswerFormat,
            "the story of " + context.technology, content => text = content);
        if (text == null)
        {
            onDone(null);
            yield break;
        }

        Story story = null;
        try
        {
            story = JsonUtility.FromJson<Story>(text);
        }
        catch (Exception e)
        {
            Warn("Couldn't read the story Ollama wrote for " + context.technology + " (" + e.Message + ").");
        }
        if (story == null || string.IsNullOrWhiteSpace(story.image))
            story = null;
        onDone(story);
    }

    /// <summary>
    /// Describes, for each word of a technology, one stylised picture showing what it means, set in this
    /// civilisation's land and story (context.history). onDone receives the scenes it could write, by word.
    /// </summary>
    public IEnumerator DescribeWords(Context context, List<string> words, Action<Dictionary<string, string>> onDone)
    {
        Dictionary<string, string> scenes = new Dictionary<string, string>();
        if (!enabled || words.Count == 0)
        {
            onDone(scenes);
            yield break;
        }

        StringBuilder user = new StringBuilder();
        user.Append("Civilisation: ").Append(context.civilisation).Append('\n');
        user.Append("Land: ").Append(context.land).Append('\n');
        if (context.history.Count > 0)
            user.Append("Story:\n- ").Append(string.Join("\n- ", context.history)).Append('\n');
        user.Append("Technology: ").Append(context.technology).Append('\n');
        user.Append("Words: ").Append(string.Join(", ", words)).Append('\n');

        StringBuilder properties = new StringBuilder();
        StringBuilder required = new StringBuilder();
        foreach (string word in words)
        {
            properties.Append(properties.Length > 0 ? "," : "").Append(Quote(word)).Append(":{\"type\":\"string\"}");
            required.Append(required.Length > 0 ? "," : "").Append(Quote(word));
        }
        string format = "{\"type\":\"object\",\"properties\":{" + properties + "},\"required\":[" + required + "]}";

        string text = null;
        yield return Chat(WordsPrompt, user.ToString(), format, "the words of " + context.technology,
            content => text = content);
        if (text != null)
        {
            foreach (string word in words)
            {
                string scene = ReadField(text, word);
                if (!string.IsNullOrWhiteSpace(scene))
                    scenes[word] = scene;
            }
        }
        onDone(scenes);
    }

    /// <summary>
    /// Sends one chat to the generation server, answered in JSON following format; onContent receives the answer,
    /// or null if there's none (logged once).
    /// </summary>
    private IEnumerator Chat(string system, string user, string format, string what, Action<string> onContent)
    {
        // format is a JSON schema, sent as it is.
        string body = "{\"what\":" + Quote(what) +
                      ",\"format\":" + format +
                      ",\"temperature\":" + temperature.ToString("R", CultureInfo.InvariantCulture) +
                      ",\"system\":" + Quote(system) +
                      ",\"user\":" + Quote(user) + "}";

        float giveUpTime = Time.realtimeSinceStartup + serverStartupWaitSeconds;
        string error = null;
        string text = null;
        while (true)
        {
            using (UnityWebRequest request = GenerationServer.Post("/v1/chat", body, timeoutSeconds))
            {
                UnityWebRequestAsyncOperation operation;
                try
                {
                    operation = request.SendWebRequest();
                }
                catch (InvalidOperationException e)
                {
                    error = e.Message;
                    break;
                }
                yield return operation;

                PendingPictures.ServerAnswered(request.result != UnityWebRequest.Result.ConnectionError);
                if (request.result == UnityWebRequest.Result.Success)
                {
                    text = request.downloadHandler.text;
                    break;
                }
                if (request.result != UnityWebRequest.Result.ConnectionError ||
                    Time.realtimeSinceStartup >= giveUpTime)
                {
                    error = GenerationServer.DescribeError(request);
                    break;
                }
            }
            yield return new WaitForSecondsRealtime(3f);
        }

        if (text == null)
        {
            Warn("The generation server couldn't write " + what + " (" + error + "). " +
                 "Is Server/start_server.bat running, at " + GenerationServer.Url + "?");
            onContent(null);
            yield break;
        }

        string content = null;
        try
        {
            content = JsonUtility.FromJson<ChatReply>(text).content;
        }
        catch (Exception e)
        {
            Warn("Couldn't read what the server wrote for " + what + " (" + e.Message + ").");
        }
        onContent(content);
    }

    [Serializable]
    private class ChatReply
    {
        public string content;
    }

    private static string Quote(string s)
    {
        StringBuilder quoted = new StringBuilder("\"");
        foreach (char c in s)
        {
            if (c == '"' || c == '\\') quoted.Append('\\').Append(c);
            else if (c == '\n') quoted.Append("\\n");
            else if (c < ' ') quoted.Append("\\u").Append(((int)c).ToString("x4"));
            else quoted.Append(c);
        }
        return quoted.Append('"').ToString();
    }

    private static void Warn(string message)
    {
        if (_warnings.Add(message))
            Debug.LogWarning("[StoryInterpreter] " + message + " Using the words alone for the image.");
    }

    // ---------------------------------------------------------------- Map

    /// <summary>
    /// The land at a point of the map (0..1 from the bottom left), from the biome map. Without one, a rough
    /// guess: north to south goes from cold to hot, the west edge is coast, the east is mountains.
    /// </summary>
    public static string DescribeLand(Vector2 position)
    {
        // The real land of the biome map, when there is one.
        if (BiomeMap.Instance != null && BiomeMap.Instance.Ready)
            return BiomeMap.Instance.Describe(position);
        string climate;
        if (position.y > 0.75f) climate = "the cold far north, with tundra, long snowy winters and short summers";
        else if (position.y > 0.5f) climate = "temperate northern lands of pine forests, rivers and rain";
        else if (position.y > 0.25f) climate = "warm southern lands of dry hills, olive groves and grassland";
        else climate = "the hot far south, where desert meets steaming jungle";

        string terrain;
        if (position.x < 0.2f) terrain = "on the western coast, facing the open sea";
        else if (position.x > 0.8f) terrain = "far inland to the east, among high mountains";
        else if (position.x < 0.4f) terrain = "a few days' walk from the western sea";
        else if (position.x > 0.6f) terrain = "in the eastern foothills";
        else terrain = "in the open plains at the heart of the continent";

        return "They live in " + climate + ", " + terrain + ".";
    }

    /// <summary>Where the other civilisations are, seen from this one.</summary>
    public static string DescribeNeighbours(Vector2 position, List<KeyValuePair<string, Vector2>> others)
    {
        if (others.Count == 0)
            return "They know of no other people.";
        others.Sort((a, b) => (a.Value - position).sqrMagnitude.CompareTo((b.Value - position).sqrMagnitude));
        List<string> parts = new List<string>();
        foreach (KeyValuePair<string, Vector2> other in others)
        {
            Vector2 offset = other.Value - position;
            float distance = offset.magnitude;
            string how = distance < 0.25f ? "close by" : distance < 0.55f ? "a long journey away" : "at the edge of the known world";
            parts.Add(other.Key + " lives " + how + " to the " + Compass(offset));
        }
        return string.Join("; ", parts) + ".";
    }

    private static string Compass(Vector2 offset)
    {
        string[] names = { "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east" };
        float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
        int index = Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8;
        return names[index];
    }
}
