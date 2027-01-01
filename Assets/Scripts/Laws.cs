using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The laws a people can make, and the situations that call for them: too many people for their land, a war, hunger,
/// a plague, few lands or many, an ally, old relics, or leanings that have grown strong, alone or two together, or weak.
/// Some laws are only for a people of a leaning: hungry conquerors have other ideas than hungry scholars. While a situation lasts, a sentence with one of a law's words passes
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
        /// <summary>Only a people with this leaning strong enough can make it (null: anyone).</summary>
        public Leaning? leaning;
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
        /// <summary>How much of the deaths of any disaster remain (1: all).</summary>
        public float shelter = 1f;
        /// <summary>What it adds to their trust in the player when it is passed.</summary>
        public float trust;
        /// <summary>Share of the people that dies when it is passed.</summary>
        public float deaths;
        /// <summary>Free lands around theirs that they settle when it is passed.</summary>
        public int lands;
    }

    /// <summary>In the order of the leanings.</summary>
    public enum Leaning { Religion, Social, Science, Conquest }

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

    /// <summary>The law that keeps sick strangers outside, and their own sick inside (Contagion).</summary>
    public const string Quarantine = "quarantine";

    /// <summary>The situation whose laws are a graveyard. It lasts for as long as they live.</summary>
    public const string Graves = "graves";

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
                new Law { id = "monks", title = "The Law of the Quiet House", leaning = Leaning.Religion, words = new[] { "cave", "temple", "hymn" },
                    with = new[] { "sing", "listen", "mourn", "tell", "gods", "offering", "prophecy", "pray", "meditate", "remember" },
                    text = "send every second child to the monastery",
                    origin = "They promised the second child to the gods, who have plenty of room. The monasteries have asked for smaller gods and bigger kitchens.",
                    lean = new Vector4(5f, -2f, 0f, 0f), growth = -0.003f, preaching = 1.1f },
                new Law { id = "frontier", title = "The Law of the Next Hill", leaning = Leaning.Conquest, words = new[] { "stone", "army", "weapon", "land", "colonise", "attack", "siege", "glory", "banner" },
                    text = "look for room on the other side of the border",
                    origin = "They asked where the neighbours' land began, and were told that this was a matter of opinion.",
                    lean = new Vector4(0f, -2f, 0f, 5f), lands = 2, war = 6f, friendship = -4f },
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
        // Any of these laws is a graveyard: without one, a plague goes on for years (Civilisation.HasGraveyard).
        new Situation { id = Graves, title = "A place for the dead",
            text = "have no graveyard, and a sickness would spread from their dead",
            laws = new[]
            {
                new Law { id = "graveyard", title = "The Law of the Quiet Field", words = new[] { "death", "stone" },
                    with = new[] { "dig", "engrave", "plant" },
                    text = "bury their dead in a graveyard outside the walls",
                    origin = "They gave the dead a field of their own, with a good view. The living complained that it was the best field.",
                    lean = new Vector4(2f, 1f, 2f, 0f), plague = 0.7f },
                new Law { id = "tombs", title = "The Law of the Last House", words = new[] { "tomb", "grave", "mourn", "grieve" },
                    text = "lay their dead in tombs, in a graveyard of their own",
                    origin = "Everyone gets a last house, smaller than the first one and much quieter. The neighbours are said to be excellent.",
                    lean = new Vector4(4f, 2f, 0f, 0f), plague = 0.7f },
            } },
        new Situation { id = "plague", title = "The fear of the plague", crisis = true,
            text = "have seen the plague, at home or among their friends, and fear it",
            laws = new[]
            {
                new Law { id = "procession", title = "The Law of the Long Procession", leaning = Leaning.Religion, words = new[] { "gods", "hymn", "life", "sing", "pray", "temple", "miracle" },
                    text = "walk around the city, praying, at the first cough",
                    origin = "They walk around the city until the sickness gives up. It has sometimes joined them.",
                    lean = new Vector4(6f, 2f, -3f, 0f), plague = 0.85f, preaching = 1.2f, friendship = 3f },
                new Law { id = "counting", title = "The Law of the Careful Count", leaning = Leaning.Science, words = new[] { "record", "observe", "test", "microscope", "cell", "microbe", "result", "census", "vaccine" },
                    text = "write down who falls ill, where and when",
                    origin = "They drew a cross on the map for every sick house. All the crosses stood around the same well, which was very embarrassing for the well.",
                    lean = new Vector4(-3f, 0f, 5f, 0f), plague = 0.35f, research = 1.05f },
                new Law { id = Quarantine, title = "The Closed Door", words = new[] { "death", "cave", "wall", "solitude", "exile", "island", "imprison" },
                    text = "lock their doors as soon as somebody coughs, and open them to no stranger who does",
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
                new Law { id = "rotation", title = "The Law of the Sleeping Field", leaning = Leaning.Science, words = new[] { "record", "know", "read", "stone", "measure", "experiment", "seed" },
                    text = "let each field sleep one year in three",
                    origin = "They wrote down what each field had given, and saw that the tired ones asked for less and less, politely.",
                    lean = new Vector4(-1f, 0f, 4f, 0f), wear = -0.25f, room = 1.08f },
                new Law { id = "tithe", title = "The Law of the Sword's Share", leaning = Leaning.Conquest, words = new[] { "human", "attack", "tribute", "army", "exploit", "weapon", "haul" },
                    text = "take from the neighbours what the fields don't give",
                    origin = "Their fields gave nothing, so they went to see how the fields next door were doing.",
                    lean = new Vector4(0f, -3f, 0f, 5f), war = 8f, friendship = -8f, growth = 0.004f },
                new Law { id = "pot", title = "The Law of the Common Pot", leaning = Leaning.Social, words = new[] { "cook", "water", "create", "feed", "boil", "serve", "adopt" },
                    text = "eat from one great pot in the middle of the town",
                    origin = "Everyone brings what they have. It is always turnips, but it is everyone's turnips.",
                    lean = new Vector4(1f, 5f, 0f, -2f), growth = 0.004f, friendship = 4f, wear = -0.05f },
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
                new Law { id = "blessing", title = "The Law of the Blessed Blade", leaning = Leaning.Religion, words = new[] { "gods", "stone", "sing", "temple", "oath", "prophecy", "martyr", "dogma" },
                    text = "have every weapon blessed before a battle",
                    origin = "No one leaves for war before the priest has spoken to the sword. Some swords take longer than others to be convinced.",
                    lean = new Vector4(5f, 0f, -2f, 3f), weakness = 0.75f, preaching = 1.2f, war = 3f },
                new Law { id = "engines", title = "The Law of the War Engines", leaning = Leaning.Science, words = new[] { "design", "calculate", "record", "read", "lever", "machine", "gunpowder", "system", "forces", "steel" },
                    text = "ask their scholars for better walls and worse surprises",
                    origin = "The scholars had asked for a library. They were given a catapult, and told to be clever with it.",
                    lean = new Vector4(-1f, -2f, 4f, 2f), weakness = 0.65f, research = 0.95f },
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
                new Law { id = "ancestors", title = "The Law of the Lit Window", leaning = Leaning.Religion, words = new[] { "cave", "offering", "tomb", "mourn", "memory", "pray", "child" },
                    text = "keep a lamp in every empty house, for those who will be born",
                    origin = "They light the empty houses every night. Travellers think that the city is full, and some of them stay.",
                    lean = new Vector4(5f, 2f, 0f, 0f), growth = 0.005f, conversion = 0.8f },
                new Law { id = "midwives", title = "The Law of the Wise Midwife", leaning = Leaning.Science, words = new[] { "record", "know", "body", "remedy", "surgeon", "read", "observe" },
                    text = "have a scholar at every birth",
                    origin = "A scholar comes to every birth and takes notes. The mothers have asked for somebody who also boils water.",
                    lean = new Vector4(-1f, 1f, 4f, 0f), growth = 0.007f },
                new Law { id = "strangers", title = "The Law of the Open Gate", words = new[] { "human", "welcome", "person", "exile", "visitor", "embark", "migrate" },
                    text = "give an empty house to any stranger who asks",
                    origin = "Half the houses had no smoke. They hung the keys on the outside of the doors.",
                    lean = new Vector4(-1f, 5f, 0f, -3f), growth = 0.006f, friendship = 8f },
                new Law { id = "cradles", title = "The Law of the Full Cradle", words = new[] { "life", "create", "produce", "child", "celebrate" },
                    text = "honour whoever raises many children",
                    origin = "A fifth child earns a goat, a tenth one a seat on the council. The council has become very noisy.",
                    lean = new Vector4(3f, 3f, 0f, 0f), growth = 0.008f },
            } },
        new Situation { id = "cornered", title = "A small corner of the world", crisis = true,
            text = "have hardly any land left",
            laws = new[]
            {
                new Law { id = "ramparts", title = "The Law of the Thick Wall", words = new[] { "stone", "wall", "dig", "fortress", "shield", "tunnel", "barricade" },
                    text = "give one day in ten to the city wall",
                    origin = "Everyone brings a stone. The wall is not straight, but it is very, very thick.",
                    lean = new Vector4(0f, 2f, 0f, 1f), weakness = 0.45f, travelYears = 1.2f },
                new Law { id = "return", title = "The Law of the Kept Key", words = new[] { "death", "tell", "memory", "homeland", "map", "mourn", "legend", "engrave" },
                    text = "teach their children the names of the lands they lost",
                    origin = "Each child learns the names of the lost lands before its own. Some answer to a river.",
                    lean = new Vector4(1f, 2f, 0f, 5f), war = 8f, lands = 1 },
                new Law { id = "tenants", title = "The Law of the Polite Guest", words = new[] { "human", "life", "nature", "gift", "negotiate", "promise", "ally" },
                    text = "live by being useful to their neighbours",
                    origin = "They had so few lands left that they decided to be loved for something else.",
                    lean = new Vector4(0f, 4f, 3f, -5f), friendship = 12f, war = -8f, research = 1.08f },
            } },
        new Situation { id = "ruined", title = "After the disaster",
            text = "are living among the ruins of a disaster",
            laws = new[]
            {
                new Law { id = "omens", title = "The Law of the Watched Sky", words = new[] { "listen", "hear", "planet", "star", "gods", "prophecy", "omen", "predict", "foresee" },
                    text = "keep one person awake, watching the sky",
                    origin = "Somebody has to watch the sky at every hour. It is the most boring work in the country, and everyone hopes that it stays so.",
                    lean = new Vector4(3f, 0f, 3f, 0f), shelter = 0.7f },
                new Law { id = "rebuild", title = "The Law of the Many Hands", words = new[] { "human", "stone", "create", "building", "help", "wood", "tools", "produce" },
                    text = "rebuild the neighbour's house before their own",
                    origin = "Nobody may mend a roof before the neighbour has one. For a month the whole town stood in the rain, waiting politely.",
                    lean = new Vector4(0f, 5f, 1f, -1f), shelter = 0.8f, friendship = 4f, growth = 0.003f },
                new Law { id = "blame", title = "The Law of the Guilty One", words = new[] { "death", "judge", "heretic", "punish", "offering", "idol" },
                    text = "find who brought the disaster upon them",
                    origin = "A disaster must be somebody's fault. The first one they found was a baker, who had whistled.",
                    lean = new Vector4(5f, -6f, -2f, 2f), deaths = 0.01f, preaching = 1.2f, war = 3f },
            } },
        // From here on, not troubles: chances to make a law. What they are comes before what they have.
        new Situation { id = "doubted", title = "A doubted voice",
            text = "no longer trust the voice that advises them",
            laws = new[]
            {
                new Law { id = "second", title = "The Law of the Second Opinion", words = new[] { "hear", "listen", "question", "doubt", "think", "debate", "argue", "verify" },
                    text = "ask a goat after asking the voice, and see if they agree",
                    origin = "They ask the voice, then a goat. So far the goat has been wrong less often, but it never explains itself.",
                    lean = new Vector4(0f, 1f, 3f, 0f), trust = 8f, research = 1.03f },
                new Law { id = "patience", title = "The Law of the Long Ear", words = new[] { "know", "life", "remember", "forgive", "promise", "accept" },
                    text = "let the voice finish its sentence",
                    origin = "They had complained that the voice makes no sense. Somebody noticed that they always left after the second word.",
                    lean = new Vector4(1f, 4f, 0f, -1f), trust = 6f, patience = 10 },
            } },
        new Situation { id = "vast", title = "A wide country",
            text = "hold more land than one can cross in a season",
            laws = new[]
            {
                new Law { id = "governors", title = "The Law of the Many Chairs", words = new[] { "human", "noble", "governor", "crown", "citizen", "decree", "judge" },
                    text = "let every land choose who rules it",
                    origin = "The capital was too far away to be obeyed, and so it gave permission to be ignored.",
                    lean = new Vector4(0f, 4f, 1f, -3f), weakness = 0.8f, friendship = 4f, patience = 5 },
                new Law { id = "couriers", title = "The Law of the Fast Horse", words = new[] { "tell", "message", "road", "letter", "horseshoe", "write", "bridge", "connection" },
                    text = "keep a fresh horse at the end of every road",
                    origin = "News now crosses the country in six days. Most of it is about the horses.",
                    lean = new Vector4(0f, 1f, 3f, 1f), travelYears = 0.7f, research = 1.05f },
                new Law { id = "garrisons", title = "The Law of the Watchtower", words = new[] { "stone", "tower", "legion", "fortress", "death", "enemy", "scout" },
                    text = "build a tower wherever two roads meet",
                    origin = "From every tower one can see two others. The guards wave to each other all day, which counts as an exercise.",
                    lean = new Vector4(0f, -3f, 0f, 4f), weakness = 0.65f, war = 3f, growth = -0.001f },
            } },
        // Two strong leanings together.
        new Situation { id = "zealous", title = "Faith and iron",
            text = "hold their gods in one hand and a sword in the other",
            laws = new[]
            {
                new Law { id = "holywar", title = "The Law of the Loud God", words = new[] { "stone", "crusade", "weapon", "army", "attack", "banner", "martyr" },
                    text = "fight in the name of their gods",
                    origin = "They asked the gods if they should go to war. The gods said nothing, and that was taken as a yes.",
                    lean = new Vector4(3f, -2f, -1f, 3f), war = 10f, preaching = 1.3f, friendship = -5f },
                new Law { id = "mercy", title = "The Law of the Kneeling Soldier", words = new[] { "mourn", "life", "forgive", "heal", "gods", "pray", "prisoner" },
                    text = "pray for their enemies before they fight them",
                    origin = "They must name every enemy in their prayers. By the time they are done, it is often too dark to fight.",
                    lean = new Vector4(2f, 3f, 0f, -5f), war = -10f, friendship = 5f },
            } },
        new Situation { id = "stargazers", title = "Faith and reason",
            text = "look for their gods with a measuring stick",
            laws = new[]
            {
                new Law { id = "observatory", title = "The Law of the Measured Heaven", words = new[] { "planet", "water", "star", "sun", "moon", "telescope", "calculate", "measure", "cave", "record" },
                    text = "build every temple as an observatory",
                    origin = "Every temple has a hole in its roof, for the stars. The priests have asked for a smaller hole, or for less rain.",
                    lean = new Vector4(2f, 0f, 4f, -1f), research = 1.12f, preaching = 1.1f },
                new Law { id = "forbidden", title = "The Law of the Locked Book", words = new[] { "death", "read", "write", "book", "heretic", "burn", "secret", "dogma" },
                    text = "lock away the books that the gods would not like",
                    origin = "The forbidden books are kept in one room. The queue in front of it is the longest in the city.",
                    lean = new Vector4(4f, -2f, -3f, 0f), research = 0.85f, conversion = 0.4f, preaching = 1.2f },
            } },
        new Situation { id = "parish", title = "Faith and company",
            text = "pray together, and stay for the meal",
            laws = new[]
            {
                new Law { id = "charity", title = "The Law of the Second Plate", words = new[] { "life", "brew", "human", "offering", "help", "share", "feed", "welcome", "serve" },
                    text = "set a second plate for whoever knocks",
                    origin = "There is a second plate on every table, for a god or for a beggar. So far it has always been a beggar, but they are polite to him.",
                    lean = new Vector4(2f, 4f, 0f, -3f), growth = 0.004f, friendship = 6f, preaching = 1.15f },
                new Law { id = "choir", title = "The Law of the Morning Song", words = new[] { "sing", "hymn", "bell", "nature", "chorus", "drum" },
                    text = "sing together every morning, in tune or not",
                    origin = "The whole city sings at dawn. The neighbours have moved the border a little further away.",
                    lean = new Vector4(3f, 3f, -1f, -1f), preaching = 1.35f, conversion = 0.6f },
            } },
        new Situation { id = "commons", title = "Company and reason",
            text = "would rather understand things together",
            laws = new[]
            {
                new Law { id = "workshop", title = "The Law of the Open Workshop", words = new[] { "stone", "tools", "create", "record", "tell", "invention", "experiment", "teacher", "library" },
                    text = "share every invention with everyone",
                    origin = "Nobody may keep an invention for themselves. The door has been invented eleven times since.",
                    lean = new Vector4(-1f, 3f, 4f, -2f), research = 1.12f, friendship = 4f },
                new Law { id = "assembly", title = "The Law of the Long Debate", words = new[] { "human", "debate", "argue", "speech", "assembly", "vote", "question", "listen" },
                    text = "talk about everything until everyone understands",
                    origin = "No decision is taken before everyone has understood it. They are still working on what to have for lunch last spring.",
                    lean = new Vector4(-1f, 4f, 2f, -3f), research = 1.04f, war = -8f, patience = 10 },
            } },
        new Situation { id = "banners", title = "Company and iron",
            text = "love their own, and march in step",
            laws = new[]
            {
                new Law { id = "brothers", title = "The Law of the Shared Tent", words = new[] { "life", "human", "militia", "friendship", "legion", "citizen" },
                    text = "let nobody eat before the last soldier is home",
                    origin = "The last soldier home finds everyone still at the table. He has learned to walk faster.",
                    lean = new Vector4(0f, 4f, 0f, 2f), weakness = 0.65f, growth = 0.002f },
                new Law { id = "strangers2", title = "The Law of the Closed Circle", words = new[] { "stone", "border", "flag", "anthem", "customs", "death", "patriot" },
                    text = "trust only those who know the song",
                    origin = "There is a song that only they know. It has forty verses, so that spies give up.",
                    lean = new Vector4(1f, -2f, -1f, 4f), friendship = -10f, conversion = 0.5f, war = 4f },
            } },
        new Situation { id = "engineers", title = "Reason and iron",
            text = "count well, and strike hard",
            laws = new[]
            {
                new Law { id = "arsenal", title = "The Law of the Sharpened Pencil", words = new[] { "stone", "weapon", "design", "steel", "gunpowder", "calculate", "machine", "forces" },
                    text = "show every invention to the army first",
                    origin = "The army sees every invention first. It has found a use for all of them, even for the teapot.",
                    lean = new Vector4(0f, -3f, 2f, 4f), research = 1.05f, war = 6f, weakness = 0.8f },
                new Law { id = "oathscholar", title = "The Law of the Scholar's Oath", words = new[] { "life", "write", "oath", "promise", "doubt", "think", "question" },
                    text = "swear never to invent what they could not forgive",
                    origin = "Every scholar swears it with one hand on the last thing that exploded.",
                    lean = new Vector4(1f, 3f, 1f, -5f), war = -10f, friendship = 4f, research = 0.97f },
            } },
        // One strong leaning.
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
        // One very weak leaning: they can make do without it, or bring it back.
        new Situation { id = "godless", title = "A people without gods",
            text = "hardly believe in anything any more",
            laws = new[]
            {
                new Law { id = "barns", title = "The Law of the Useful Temple", words = new[] { "stone", "cave", "stock", "temple", "building", "harvest", "library" },
                    text = "store their grain in the old temples",
                    origin = "The gods had not come home for years, and the grain needed a roof.",
                    lean = new Vector4(-2f, 1f, 3f, 0f), research = 1.06f, room = 1.06f, conversion = 0.7f },
                new Law { id = "firstprayer", title = "The Law of the Small Prayer", words = new[] { "sing", "nature", "death", "gods", "hymn", "meditate", "dawn", "offering" },
                    text = "say thank you before they eat, to nobody in particular",
                    origin = "They thank nobody in particular before each meal. Lately nobody has begun to have a face.",
                    lean = new Vector4(8f, 1f, 0f, 0f), preaching = 1.05f, conversion = 1.3f },
            } },
        new Situation { id = "scattered", title = "A people of strangers",
            text = "hardly speak to each other",
            laws = new[]
            {
                new Law { id = "neighbours", title = "The Law of the Borrowed Salt", words = new[] { "tell", "life", "listen", "gift", "help", "share", "welcome" },
                    text = "borrow something from a neighbour every week",
                    origin = "They must borrow something from a neighbour every week, and bring it back the next. Two weddings came of it, and one very long quarrel about a ladder.",
                    lean = new Vector4(0f, 8f, 0f, -1f), friendship = 8f },
                new Law { id = "hedges", title = "The Law of the High Hedge", words = new[] { "stone", "plant", "cave", "wall", "solitude", "silence" },
                    text = "keep a hedge between any two houses",
                    origin = "They planted hedges between the houses. It has never been so quiet, and nobody can say to whom.",
                    lean = new Vector4(1f, -2f, 3f, 0f), friendship = -8f, research = 1.05f, weakness = 0.85f },
            } },
        new Situation { id = "unlearned", title = "A people without questions",
            text = "hardly ask questions any more",
            laws = new[]
            {
                new Law { id = "elderstales", title = "The Law of the Grandmother", words = new[] { "hear", "listen", "human", "tell", "legend", "myth", "ancestor" },
                    text = "settle every question by asking the oldest woman",
                    origin = "She has an answer to everything, and it is usually soup.",
                    lean = new Vector4(3f, 4f, -1f, 0f), patience = 10, conversion = 0.7f },
                new Law { id = "whys", title = "The Law of the Three Whys", words = new[] { "record", "read", "write", "know", "question", "doubt", "nature" },
                    text = "answer any child who asks why, three times",
                    origin = "A child may ask why three times, and must be answered. It has already cost them two beliefs and a tax.",
                    lean = new Vector4(-1f, 1f, 8f, 0f), research = 1.08f },
            } },
        new Situation { id = "gentle", title = "A gentle people",
            text = "would hardly hurt a fly",
            laws = new[]
            {
                new Law { id = "swords", title = "The Law of the Melted Sword", words = new[] { "plant", "harvest", "metal", "life", "create", "alloy", "fire" },
                    text = "melt their swords into tools",
                    origin = "They had more swords than reasons. The new ploughs are excellent, and slightly too pointed.",
                    lean = new Vector4(0f, 2f, 1f, -2f), war = -12f, friendship = 6f, growth = 0.003f, weakness = 1.15f },
                new Law { id = "watch", title = "The Law of the Night Watch", words = new[] { "stone", "hear", "defend", "shield", "weapon", "wall", "dog", "tower" },
                    text = "walk around the walls every night, with a stick",
                    origin = "Two of them walk around the walls each night with one stick. They take turns being the one with the stick.",
                    lean = new Vector4(0f, 1f, 0f, 8f), weakness = 0.7f },
            } },
        // What they have.
        new Situation { id = "allied", title = "Good friends",
            text = "have an ally",
            laws = new[]
            {
                new Law { id = "market", title = "The Law of the Shared Market", words = new[] { "produce", "exchange", "buy", "sell", "coin", "barter", "gift", "haul" },
                    text = "sell to their allies at the price of friends",
                    origin = "Friends pay less. Everyone has suddenly remembered that they are a friend.",
                    lean = new Vector4(0f, 3f, 1f, -2f), friendship = 8f, travelYears = 0.8f, growth = 0.001f },
                new Law { id = "pact", title = "The Law of the Two Shields", words = new[] { "death", "stone", "army", "shield", "defend", "oath", "weapon", "militia" },
                    text = "keep a bed ready for an ally's soldiers",
                    origin = "Each house keeps a bed for an allied soldier. The soldiers have asked if breakfast is part of the treaty.",
                    lean = new Vector4(0f, 1f, 0f, 3f), weakness = 0.7f, friendship = 4f },
                new Law { id = "tongues", title = "The Law of the Two Tongues", words = new[] { "tell", "read", "write", "book", "song", "teacher" },
                    text = "learn one word of their ally's language every day",
                    origin = "After a year they could say three hundred and sixty-five words, and nearly all of them were about cheese.",
                    lean = new Vector4(0f, 3f, 3f, -2f), research = 1.08f, friendship = 6f },
            } },
        new Situation { id = "haunted", title = "Old things in the house",
            text = "keep relics of those who came before",
            laws = new[]
            {
                new Law { id = "glass", title = "The Law of the Untouched Shelf", words = new[] { "record", "read", "know", "gallery", "preserve", "curator", "restore", "document", "index" },
                    text = "study the old things, and touch none",
                    origin = "The relics are behind a rope now. The rope is itself quite old, and there is talk of a second rope.",
                    lean = new Vector4(-3f, 1f, 5f, 0f), research = 1.1f },
                new Law { id = "burial", title = "The Law of the Second Burial", words = new[] { "death", "dig", "mourn", "tomb", "cave", "grave", "offering" },
                    text = "give the old things back to the ground, with a song",
                    origin = "They buried the relics again, one by one, and apologised to each.",
                    lean = new Vector4(5f, 2f, -2f, 0f), preaching = 1.15f, wear = -0.1f },
                new Law { id = "heirs", title = "The Law of the True Heirs", words = new[] { "tell", "human", "legend", "ancestor", "king", "myth", "monument", "glory" },
                    text = "call themselves the children of the ruins",
                    origin = "Nobody could prove that they were not the heirs of the old ones, as the old ones were not there to object.",
                    lean = new Vector4(1f, 2f, -1f, 4f), war = 4f, conversion = 0.7f },
            } },
        new Situation { id = "plenty", title = "More than enough",
            text = "have a kind land and more than they need",
            laws = new[]
            {
                new Law { id = "granary", title = "The Law of the Full Barn", words = new[] { "harvest", "stock", "total", "count", "save", "cave", "ledger", "reservoir" },
                    text = "put one sack in ten away for a bad year",
                    origin = "One sack in ten sleeps in the barn. The mice have voted for it twice.",
                    lean = new Vector4(0f, 1f, 2f, -1f), shelter = 0.65f, room = 1.05f },
                new Law { id = "banquet", title = "The Law of the Open Window", words = new[] { "brew", "human", "cook", "feast", "wine", "serve", "celebrate" },
                    text = "give away whatever is left on the table at night",
                    origin = "What is left at night belongs to whoever passes under the window. Dinner now begins earlier, for safety.",
                    lean = new Vector4(1f, 5f, -1f, -2f), growth = 0.003f, friendship = 6f },
                new Law { id = "plough", title = "The Law of the Deeper Plough", words = new[] { "dig", "produce", "plant", "metal", "machine", "furrow", "steam" },
                    text = "clear a new field every spring",
                    origin = "The land was generous, and they decided to see how generous.",
                    lean = new Vector4(-1f, 0f, 1f, 3f), lands = 2, growth = 0.003f, wear = 0.2f },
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
