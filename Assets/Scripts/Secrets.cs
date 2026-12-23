using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sentences that make something unexpected happen when a people hears them: a festival, a silly cult, a
/// monument on the map. Each happens once to a people; the collection of those the player found is kept from one
/// game to the next, in its own file (the start menu's Reset erases it).
/// </summary>
public static class Secrets
{
    public class Secret
    {
        public string id, title, clue, text;
        /// <summary>Any of these words fits in each place.</summary>
        public string[] subjects, verbs, objects;
        /// <summary>What it moves: religion, social, science, conquest.</summary>
        public Vector4 lean;
        /// <summary>True when they build something that stays on the map.</summary>
        public bool monument;
    }

    /// <summary>Trust a people gains from a secret sentence.</summary>
    public const float Trust = 5f;

    private static readonly string[] One = { "one" }, None = { "none" }, Few = { "few", "some" },
        Everyone = { "all", "many", "most", "lot" };

    public static readonly List<Secret> All = new List<Secret>
    {
        new Secret { id = "spring", title = "The Festival of First Leaves",
            subjects = Everyone, verbs = new[] { "sing", "celebrate" }, objects = new[] { "nature" },
            lean = new Vector4(1f, 6f, 0f, -3f),
            clue = "Everyone raises their voice for what grows.",
            text = "They went out to sing to the trees, and nobody wanted to go home. Every year since, on the first " +
                   "green day, the whole people sings until it has no voice left." },
        new Secret { id = "stone", title = "The Talking Stone",
            subjects = One, verbs = new[] { "listen", "hear" }, objects = new[] { "stone" },
            lean = new Vector4(7f, 0f, -3f, 0f), monument = true,
            clue = "Someone, alone, waits for a rock to speak.",
            text = "A shepherd sat by a stone for nine days, waiting for it to speak. On the tenth, he said that it " +
                   "had. The stone now has a roof, a priest and opening hours." },
        new Secret { id = "handprints", title = "The Cave of Hands",
            subjects = Everyone, verbs = new[] { "engrave" }, objects = new[] { "cave" },
            lean = new Vector4(2f, 4f, 2f, 0f), monument = true,
            clue = "A whole people leaves its mark in the dark.",
            text = "One by one they pressed a hand to the wall and cut its outline into the rock. The smallest hand " +
                   "is the highest up: someone was lifted to reach." },
        new Secret { id = "tearless", title = "The Day Without Tears",
            subjects = None, verbs = new[] { "mourn" }, objects = new[] { "death" },
            lean = new Vector4(-3f, 6f, 0f, 0f),
            clue = "No tears, even at the end.",
            text = "For one day it was forbidden to cry at a funeral. They told jokes about the dead instead, and " +
                   "found that they missed them more, and better." },
        new Secret { id = "well", title = "The Happy Well",
            subjects = Everyone, verbs = new[] { "brew", "ferment" }, objects = new[] { "water", "well" },
            lean = new Vector4(0f, 8f, -4f, -2f),
            clue = "Everyone makes a drink out of nearly nothing.",
            text = "Something fell into the well. Nobody asked what. It was the best harvest anyone can't remember." },
        new Secret { id = "tellsecret", title = "The Worst-Kept Secret",
            subjects = One, verbs = new[] { "tell" }, objects = new[] { "secret" },
            lean = new Vector4(0f, 5f, 2f, 0f),
            clue = "A single whisper, about the thing one must never say.",
            text = "He told only one person, who told only one person. By evening the whole people knew, and had " +
                   "promised not to say a word." },
        new Secret { id = "moneytree", title = "The Money Tree",
            subjects = One, verbs = new[] { "plant" }, objects = new[] { "coin", "gem", "wealth" },
            lean = new Vector4(-1f, 3f, -2f, 2f), monument = true,
            clue = "A gardener with rich seeds.",
            text = "She buried her savings and watered them every morning. A tree did grow there. It bears plums, " +
                   "but the plums are very expensive." },
        new Secret { id = "moon", title = "The Sale of the Moon",
            subjects = One, verbs = new[] { "sell", "buy", "lend" }, objects = new[] { "moon" },
            lean = new Vector4(-3f, 3f, 0f, 3f),
            clue = "A bold merchant looks up.",
            text = "A merchant sold the moon to a neighbour for eleven goats. The neighbour now charges for " +
                   "moonlight, and most people pay, to be safe." },
        new Secret { id = "goat", title = "The Trial of the Goat",
            subjects = Everyone, verbs = new[] { "judge", "punish", "imprison" }, objects = new[] { "animal", "herd" },
            lean = new Vector4(0f, 5f, 3f, -2f),
            clue = "The court sits, and the accused has four legs.",
            text = "A goat was accused of eating the law. It was given a lawyer and a fair hearing, ate the second " +
                   "copy during the verdict, and was set free on a technicality." },
        new Secret { id = "stonebread", title = "Stone Bread",
            subjects = Few, verbs = new[] { "bake", "cook", "roast" }, objects = new[] { "stone" },
            lean = new Vector4(0f, 2f, 4f, 0f),
            clue = "A few cooks take on something very hard.",
            text = "The loaves broke four teeth and one table. A mason tasted one, thought for a while, and ordered " +
                   "two thousand for a wall." },
        new Secret { id = "strike", title = "The Gods on Holiday",
            subjects = None, verbs = new[] { "obey" }, objects = new[] { "gods" },
            lean = new Vector4(-8f, 3f, 3f, 0f),
            clue = "Heaven gives an order, and nobody moves.",
            text = "They stopped obeying the gods for a week, to see. It rained on the right days all the same. The " +
                   "priests explained that the gods had been on holiday, and had left instructions." },
        new Secret { id = "comet", title = "The Prophecy of the Late Comet",
            subjects = One, verbs = new[] { "predict", "foresee" }, objects = new[] { "comet", "star" },
            lean = new Vector4(4f, 0f, 5f, 0f), monument = true,
            clue = "One seer announces a visitor in the sky.",
            text = "She said the comet would come on the fourth night. It came on the ninth. She declared the first " +
                   "four nights invalid, and they built her a tower to be wrong from." },
        new Secret { id = "colossus", title = "The Colossus",
            subjects = Everyone, verbs = new[] { "create", "design", "produce" }, objects = new[] { "statue", "carving" },
            lean = new Vector4(3f, 3f, 0f, 3f), monument = true,
            clue = "A whole people makes someone very large.",
            text = "Everybody was to carve one part, and nobody asked how big the others' were. The Colossus has one " +
                   "enormous ear. They say it is the ear that listens to you." },
        new Secret { id = "monster", title = "The Polite Monster",
            subjects = Everyone, verbs = new[] { "welcome", "forgive", "help" }, objects = new[] { "monster", "enemy" },
            lean = new Vector4(0f, 8f, 0f, -7f),
            clue = "Open arms for the one everyone fears.",
            text = "They laid a place for the monster at the long table. It came, wiped its feet, and has minded the " +
                   "children on market days ever since." },
        new Secret { id = "quiet", title = "The Great Quiet",
            subjects = Everyone, verbs = new[] { "listen", "hear", "meditate" }, objects = new[] { "silence", "nothing", "void" },
            lean = new Vector4(5f, 0f, 3f, -6f),
            clue = "Everyone together, ears open, and not a sound.",
            text = "For an hour nobody spoke. They heard the river, then the grass, then someone's stomach. It was " +
                   "the best hour of the century, and the laughter after it was the second best." },
        new Secret { id = "nothing", title = "The Feast of Nothing",
            subjects = Everyone, verbs = new[] { "celebrate" }, objects = new[] { "nothing", "void", "dust" },
            lean = new Vector4(-3f, 8f, 0f, -2f),
            clue = "A party without the least reason.",
            text = "There was nothing to celebrate, so they celebrated that. Empty plates were passed around, empty " +
                   "cups were raised, and everyone agreed that nothing had ever gone so well." },
        new Secret { id = "robot", title = "The Robot's Question",
            subjects = One, verbs = new[] { "question", "tell", "think", "doubt" }, objects = new[] { "robot", "automation" },
            lean = new Vector4(2f, 0f, 7f, 0f), monument = true,
            clue = "Someone has a talk with a machine.",
            text = "They asked the machine whether it was happy. It thought for three days and asked them the same. " +
                   "They still meet on Thursdays." },
        new Secret { id = "vote", title = "The Republic of Sheep",
            subjects = Everyone, verbs = new[] { "count", "record", "tell" }, objects = new[] { "vote" },
            lean = new Vector4(-2f, 7f, 1f, -2f),
            clue = "Every voice is added up, even the woolly ones.",
            text = "There were more votes than voters. The sheep had been counted too, out of habit. The new mayor " +
                   "is patient, eats little, and is up for re-election." },
    };

    public static Secret Find(string id)
    {
        return All.Find(s => s.id == id);
    }

    /// <summary>The secret this sentence is (subject, verb, object), or null.</summary>
    public static Secret Match(List<string> sentence)
    {
        if (sentence.Count != 3)
            return null;
        return All.Find(s => Array.IndexOf(s.subjects, sentence[0]) >= 0 && Array.IndexOf(s.verbs, sentence[1]) >= 0 &&
                             Array.IndexOf(s.objects, sentence[2]) >= 0);
    }

    // ---------------------------------------------------------------- The collection

    [Serializable]
    private class Save
    {
        public List<string> found = new List<string>();
        /// <summary>The sentence that found each, and by which people.</summary>
        public List<string> how = new List<string>();
    }

    private static Save _save;

    private const string FileName = "secrets.json";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget()
    {
        _save = null;
    }

    private static Save Data
    {
        get
        {
            if (_save != null)
                return _save;
            try
            {
                string text = SaveFile.Read(FileName);
                if (!string.IsNullOrEmpty(text))
                    _save = JsonUtility.FromJson<Save>(text);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Secrets] Can't read them: " + e.Message);
            }
            return _save ??= new Save();
        }
    }

    public static int Found => Data.found.Count;

    /// <summary>Adds a secret to the collection: true if it is new.</summary>
    public static bool Collect(Secret secret, string sentence, string people)
    {
        if (Data.found.Contains(secret.id))
            return false;
        Data.found.Add(secret.id);
        Data.how.Add("\"" + sentence + "\", told to " + people);
        SaveFile.Write(FileName, JsonUtility.ToJson(Data));
        Achievements.Reach(Achievements.Whisperer, Data.found.Count);
        return true;
    }

    public static void Delete()
    {
        _save = new Save();
        SaveFile.Delete(FileName);
    }

    // ---------------------------------------------------------------- Window

    private static UiKit.Window _window;

    /// <summary>Opens the collection: the secrets found, and a clue for each of the others.</summary>
    public static void Open()
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "Secrets", new Vector2(0.15f, 0.08f), new Vector2(0.85f, 0.92f));
            UiKit.OnTop(_window.root, 82);
        }
        _window.root.SetActive(true);
        _window.title.text = "Secret sentences";
        RectTransform content = _window.content;
        UiKit.Clear(content);
        UiKit.Text(content, "Intro", "<i>" + Found + " of " + All.Count + " found. Some sentences do more than they " +
                                     "say. The clues tell who, what they do, and to what.</i>", 15f);
        bool help = Achievements.Has(Achievements.Whisperer);
        foreach (Secret secret in All)
        {
            UiKit.Rule(content);
            int index = Data.found.IndexOf(secret.id);
            if (index >= 0)
            {
                UiKit.Text(content, "Title", "<b>" + secret.title + "</b>", 19f);
                UiKit.Text(content, "Text", secret.text, 15f);
                if (index < Data.how.Count)
                    UiKit.Text(content, "How", "<i>" + Data.how[index] + "</i>", 14f);
            }
            else
            {
                UiKit.Text(content, "Title", "<b>? ? ?</b>", 19f);
                UiKit.Text(content, "Clue", "<i>" + secret.clue + "</i>" +
                                            (help ? "  It ends with \"" + secret.objects[0] + "\"." : ""), 15f);
            }
        }
    }
}
