using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The laws a people can make, and the situations that call for them: too many people for their land, a war, hunger,
/// a plague, or a leaning that has grown strong. While a situation lasts, a sentence with one of a law's words passes
/// it: "death" on a crowded land becomes the execution of criminals or a limit on births, depending on the verb.
/// The same words do nothing special to a people that isn't in that situation. A people with a strong social life
/// votes: the sentence only proposes the law. What they do to a people is in CivilisationLaws.cs.
/// </summary>
public static class Laws
{
    /// <summary>What a law does while it is in force, on top of what an idea can do (Concepts.Nature).</summary>
    public class Law : Concepts.Nature
    {
        public string id, title;
        /// <summary>What it has them do, for the messages, the window and the chronicler ("they ...").</summary>
        public string text;
        /// <summary>How it was made, for the journal.</summary>
        public string origin;
        /// <summary>One of these must be the sentence's verb or object.</summary>
        public string[] words;
        /// <summary>If set, one of these must be there too.</summary>
        public string[] with;
        /// <summary>What it moves when passed: religion, social, science, conquest.</summary>
        public Vector4 lean;
        /// <summary>Share of the people added each year. Under 0, only while their land is rather full.</summary>
        public float growth;
        /// <summary>How many more their lands can feed (1: as many).</summary>
        public float room = 1f;
        /// <summary>What it takes from the land each year; under 0, it heals it (as Territory's Wear).</summary>
        public float wear;
        /// <summary>How much of the deaths of a plague remain (1: all).</summary>
        public float plague = 1f;
        /// <summary>Share of the people that dies when it is passed.</summary>
        public float deaths;
        /// <summary>Free lands around theirs that they settle when it is passed.</summary>
        public int lands;
    }

    public class Situation
    {
        public string id, title;
        /// <summary>What is happening, for the messages ("they ...").</summary>
        public string text;
        /// <summary>True for a trouble that needs a law, false for a chance to make one.</summary>
        public bool crisis;
        /// <summary>What happens now and then while a crisis has no law (null: nothing), and what it moves.</summary>
        public string unanswered;
        public Vector4 lean;
        /// <summary>The first that fits the sentence is passed.</summary>
        public Law[] laws;
    }

    /// <summary>In a sentence with this subject, the words repeal a law instead of making one.</summary>
    public const string Repeal = "none";

    /// <summary>Crises come first: a sentence makes one law at most.</summary>
    public static readonly List<Situation> All = new List<Situation>
    {
        new Situation { id = "crowded", title = "Too many people", crisis = true,
            text = "are too many for their little land",
            unanswered = "Nobody decided anything about the crowd. Neighbours fought over a bed, then over a doorstep, and some did not get up again.",
            lean = new Vector4(0f, -3f, 0f, 2f),
            laws = new[]
            {
                new Law { id = "execution", title = "The Law of the Rope", words = new[] { "death" },
                    with = new[] { "harvest", "dig", "judge", "punish", "obey", "decree", "imprison", "attack", "defend", "ambush", "besiege", "hoard", "steal", "exploit" },
                    text = "execute their criminals",
                    origin = "There was not enough bread for the honest, so they stopped feeding the others. The judges work quickly, and the list of crimes grows every year.",
                    lean = new Vector4(0f, -5f, 0f, 4f), growth = -0.006f, deaths = 0.04f, friendship = -5f, weakness = 0.9f },
                new Law { id = "births", title = "One Cradle a House", words = new[] { "death" },
                    text = "allow only one child in each house",
                    origin = "They counted the graves, then the cradles, and decided that the two numbers should match. A carpenter who made cradles now makes chairs.",
                    lean = new Vector4(-2f, -3f, 4f, 0f), growth = -0.004f },
                new Law { id = "settlers", title = "The Law of the Empty Chair", words = new[] { "explore", "sail", "embark", "migrate", "colony", "outpost", "route", "horizon" },
                    text = "send a child of each family to settle new lands",
                    origin = "Each family sets one chair aside, and whoever sits on it leaves in spring to live somewhere emptier.",
                    lean = new Vector4(0f, 0f, 2f, 4f), lands = 3, travelYears = 0.7f },
                new Law { id = "housing", title = "The Law of the Upper Floor", words = new[] { "building", "city", "tunnel", "cave", "bridge" },
                    text = "live above and below one another",
                    origin = "As they could not have more land, they used the same land several times. Everyone knows what the neighbours had for dinner.",
                    lean = new Vector4(0f, 3f, 2f, -2f), room = 1.3f },
            } },
        new Situation { id = "plague", title = "After the plague", crisis = true,
            text = "have seen the plague, and fear its return",
            laws = new[]
            {
                new Law { id = "quarantine", title = "The Closed Door", words = new[] { "death", "cave", "wall", "solitude", "exile", "island", "imprison" },
                    text = "lock their doors as soon as somebody coughs",
                    origin = "Whoever coughs stays in for forty days, and so does whoever asks how they are.",
                    lean = new Vector4(0f, -4f, 3f, 0f), plague = 0.4f, friendship = -5f, travelYears = 1.3f },
                new Law { id = "washing", title = "The Law of Clean Hands", words = new[] { "water", "well", "soap", "lye", "body", "remedy", "disease", "heal" },
                    text = "wash their hands before every meal",
                    origin = "No one could say why it worked. The children thought it was the worst part of the plague.",
                    lean = new Vector4(-1f, 2f, 4f, 0f), plague = 0.55f, growth = 0.002f },
            } },
        new Situation { id = "hunger", title = "An empty table", crisis = true,
            text = "live on a land that feeds them badly",
            unanswered = "Nobody decided who should eat first, so the strongest did.",
            lean = new Vector4(0f, -3f, 0f, 2f),
            laws = new[]
            {
                new Law { id = "elders", title = "The Last Walk", words = new[] { "death" },
                    text = "let their oldest walk away in winter",
                    origin = "The oldest leave the table by themselves, before the snow. No one says a word about it, and no one looks at the empty places.",
                    lean = new Vector4(4f, -6f, 0f, 1f), deaths = 0.05f, room = 1.1f },
                new Law { id = "groves", title = "The Sacred Groves", words = new[] { "nature", "plant", "species", "balance", "harmony", "climate", "garden" },
                    text = "leave part of their land alone",
                    origin = "One field in three now belongs to nobody, not even to the goats. The goats were not told.",
                    lean = new Vector4(4f, 0f, 0f, -3f), wear = -0.35f },
                new Law { id = "rations", title = "The Law of the Spoon", words = new[] { "life", "harvest", "share", "save", "count", "stock", "ledger", "counting", "total" },
                    text = "share the harvest by the spoon",
                    origin = "Everyone eats with the same size of spoon, the chief included. His was measured twice.",
                    lean = new Vector4(0f, 4f, 2f, -2f), growth = 0.005f },
            } },
        new Situation { id = "war", title = "At war", crisis = true,
            text = "are at war",
            laws = new[]
            {
                new Law { id = "truce", title = "The Law of the Open Hand", words = new[] { "life", "negotiate", "reconcile", "forgive", "promise", "sign", "mourn", "freedom" },
                    text = "spare whoever lays down a weapon",
                    origin = "They wrote that an enemy who drops a sword is only a tired person far from home.",
                    lean = new Vector4(0f, 4f, 0f, -6f), war = -12f, friendship = 8f },
                new Law { id = "levy", title = "The Law of the Levy", words = new[] { "death", "human", "army", "militia", "weapon", "enemy", "siege", "citizen", "defend" },
                    text = "send one of each house to war",
                    origin = "One of each house has to go. Large families say it is unfair, and small ones say it is worse for them.",
                    lean = new Vector4(0f, -3f, 0f, 5f), war = 5f, weakness = 0.6f, growth = -0.002f },
            } },
        new Situation { id = "dwindling", title = "Empty houses", crisis = true,
            text = "are far fewer than they once were",
            laws = new[]
            {
                new Law { id = "strangers", title = "The Law of the Open Gate", words = new[] { "human", "welcome", "person", "exile", "visitor", "embark", "migrate" },
                    text = "give an empty house to any stranger who asks",
                    origin = "Half the houses had no smoke. They hung the keys on the outside of the doors.",
                    lean = new Vector4(-1f, 5f, 0f, -3f), growth = 0.006f, friendship = 8f },
                new Law { id = "cradles", title = "The Law of the Full Cradle", words = new[] { "life", "create", "produce", "child", "celebrate" },
                    text = "honour whoever raises many children",
                    origin = "A fifth child earns a goat, a tenth one a seat on the council. The council has become very noisy.",
                    lean = new Vector4(3f, 3f, 0f, 0f), growth = 0.008f },
            } },
        // From here on, not troubles: what a people of a strong leaning can make into law.
        new Situation { id = "devout", title = "A devout people",
            text = "are ready to make their faith into law",
            laws = new[]
            {
                new Law { id = "holylaw", title = "The Holy Law", words = new[] { "death", "gods", "temple", "offering", "superior", "obey", "dogma", "heretic", "crusade" },
                    text = "punish whoever mocks the gods",
                    origin = "The priests read the law aloud, and nobody dared to yawn.",
                    lean = new Vector4(5f, -3f, -4f, 1f), preaching = 1.4f, conversion = 0.5f, research = 0.9f },
                new Law { id = "tolerance", title = "The Law of Many Prayers", words = new[] { "listen", "hear", "doubt", "freedom", "question", "human", "debate" },
                    text = "let everyone pray as they please",
                    origin = "They decided that a god who minds a different prayer has too little to do.",
                    lean = new Vector4(-6f, 4f, 3f, 0f), preaching = 0.7f, friendship = 8f, research = 1.1f },
            } },
        new Situation { id = "close", title = "A close people",
            text = "are ready to make living together into law",
            laws = new[]
            {
                new Law { id = "equality", title = "The Law of One Table", words = new[] { "human", "equality", "vote", "citizen", "share", "dignity" },
                    text = "sit everyone at the same table",
                    origin = "The table was so long that those at the two ends had to write to each other.",
                    lean = new Vector4(0f, 3f, 2f, -4f), growth = 0.002f, patience = 10, friendship = 5f },
                new Law { id = "holidays", title = "The Law of the Seventh Day", words = new[] { "life", "sing", "brew", "celebrate", "feast", "dance", "wine", "pleasure" },
                    text = "rest every seventh day",
                    origin = "Work is forbidden one day in seven. Several people have been fined for sweeping.",
                    lean = new Vector4(2f, 4f, -2f, -2f), friendship = 6f, research = 0.95f, wear = -0.05f },
            } },
        new Situation { id = "learned", title = "A learned people",
            text = "are ready to make knowledge into law",
            laws = new[]
            {
                new Law { id = "dissection", title = "The Law of the Open Body", words = new[] { "death", "body", "cell", "gene", "genome", "clone" },
                    text = "give their dead to the scholars",
                    origin = "The dead now teach for a year before they are buried. The scholars say that they are patient teachers.",
                    lean = new Vector4(-5f, -2f, 5f, 0f), research = 1.2f, plague = 0.8f },
                new Law { id = "schools", title = "The Law of the School", words = new[] { "read", "write", "know", "record", "book", "page", "calculate", "scholar" },
                    text = "teach every child to read",
                    origin = "Every child goes to school, and comes home to correct its parents.",
                    lean = new Vector4(-2f, 3f, 4f, -1f), research = 1.12f },
            } },
        new Situation { id = "conquering", title = "A conquering people",
            text = "are ready to make strength into law",
            laws = new[]
            {
                new Law { id = "road", title = "The Law of the Road", words = new[] { "death", "stone", "dig", "explore", "sail", "embark", "route", "map", "crown", "tribute", "colony", "glory" },
                    text = "owe a year of their life to the road",
                    origin = "Everyone spends a year of their youth on the road, and is asked to come back with something. Nobody asks where it was found.",
                    lean = new Vector4(0f, -2f, 0f, 4f), war = 4f, travelYears = 0.6f },
                new Law { id = "code", title = "The Code of the Sword", words = new[] { "life", "judge", "honour", "oath", "write", "engrave" },
                    text = "never strike first, nor from behind",
                    origin = "They wrote down when a sword may be drawn. It took three pages, and most quarrels are over by the second.",
                    lean = new Vector4(1f, 3f, 0f, -5f), war = -8f, weakness = 0.85f },
            } },
    };

    public static Law Find(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        foreach (Situation situation in All)
            foreach (Law law in situation.laws)
                if (law.id == id)
                    return law;
        return null;
    }

    /// <summary>True if a sentence's verb and object make this law.</summary>
    public static bool Fits(Law law, string verb, string obj)
    {
        return Has(law.words, verb, obj) && (law.with == null || Has(law.with, verb, obj));
    }

    private static bool Has(string[] words, string verb, string obj)
    {
        return System.Array.IndexOf(words, verb) >= 0 || System.Array.IndexOf(words, obj) >= 0;
    }
}
