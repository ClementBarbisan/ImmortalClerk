using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// The ruins of peoples older than the game. Each hides a few artefacts, and nobody knows what really happened
/// there: a people that finds them tells their story from what it has become (its leanings, discoveries, ideas and trials),
/// so two peoples never read the same ruins the same way, and one that develops changes its mind. The words here are what each of them says.
/// </summary>
public static class Ruins
{
    /// <summary>What one people makes of the ruins.</summary>
    [Serializable]
    public class Reading
    {
        /// <summary>The people's object name.</summary>
        public string people;
        /// <summary>The leaning it reads them with (0 religion, 1 social, 2 science, 3 conquest), and the idea that
        /// tells it how they ended ("" for none).</summary>
        public int leaning;
        public string idea;
        public int year;
        /// <summary>How many artefacts it dug up, and the year of the next one.</summary>
        public int found;
        public int nextYear;
        /// <summary>Its story of the ruins (the chronicler's, when there is a server).</summary>
        public string story;
        /// <summary>What it was when it told it: the discovery it saw the stones with, how many it had made, the
        /// version of the texts, and the year.</summary>
        public string lens;
        public int knew, version, toldYear;
        /// <summary>What it said before it changed its mind, and since when.</summary>
        public string before;
        public int beforeYear;
    }

    /// <summary>One place, and everything said about it.</summary>
    [Serializable]
    public class Site
    {
        public string name;
        /// <summary>Where it is on the map (0..1).</summary>
        public Vector2 at;
        /// <summary>For a people that fell during the game: its object name.</summary>
        public string fallen;
        public List<string> artefacts = new List<string>();
        public List<Reading> readings = new List<Reading>();
    }

    public class Artefact
    {
        public string id, name;
        /// <summary>What it was, as read with each leaning.</summary>
        public string[] meaning;
    }

    public static readonly string[] Kinds = { "a people of priests", "one great family", "a people of scholars", "a people of warriors" };

    /// <summary>What the ruins hide: things that nobody can name, so what a people sees in them says more about it.</summary>
    public static readonly List<Artefact> Artefacts = new List<Artefact>
    {
        new Artefact { id = "dodeca", name = "a bronze thing with twelve faces", meaning = new[] {
            "A god with twelve faces. We turn it every month, so that none of them is jealous.",
            "A game. The rules are lost, and we have been arguing about them ever since.",
            "It measures something. We measured everything with it, and we are not sure what.",
            "It is thrown at the enemy, who stops to wonder what it is." } },
        new Artefact { id = "hum", name = "a stone that hums", meaning = new[] {
            "It is praying. We do not interrupt.",
            "It knows one song, and by the second evening so did we.",
            "It hums the same note day and night. We tuned everything else to it.",
            "It hums louder when strangers come near. It stands at our gate now." } },
        new Artefact { id = "box", name = "a box without an opening", meaning = new[] {
            "Something was locked in here for a good reason. We say good night to it, to be safe.",
            "A present. Nobody ever found out how to open it, and everybody was too polite to say so.",
            "It weighs less on Tuesdays. We have a table of the results.",
            "A prison for one very small and very dangerous prisoner." } },
        new Artefact { id = "disc", name = "a black disc full of holes", meaning = new[] {
            "The night sky, as the gods see it from the other side.",
            "A plate for a soup that nobody should ever cook again.",
            "The holes are not placed at random. We have proved that much, in eleven years.",
            "A map of everything they planned to attack." } },
        new Artefact { id = "knot", name = "a knot of metal", meaning = new[] {
            "It has no beginning and no end. Our priests like that in a thing.",
            "Two families were joined with it, and nobody could ever take them apart.",
            "It cannot be made. We checked twice, and it is still here.",
            "It held a gate shut. They never found the end of it either." } },
        new Artefact { id = "egg", name = "a stone egg, slightly warm", meaning = new[] {
            "The world came out of one of these. We keep this one warm, just in case.",
            "They took turns to sit on it. It is harder than it looks.",
            "It is one degree warmer than the room. Every room.",
            "Whatever is in there, we want it to be on our side." } },
        new Artefact { id = "eye", name = "an eye of glass", meaning = new[] {
            "It sees what we do. We have all become a little better since it is on the shelf.",
            "It winks. Several people have sworn it, all of them after dinner.",
            "It bends the light in a way that light does not like.",
            "It never sleeps. It is the best guard that we have ever had." } },
        new Artefact { id = "spiral", name = "a wheel with three arms", meaning = new[] {
            "Birth, death, and the third one, of which we do not speak.",
            "Three friends made it, and each of them says that it was his idea.",
            "It turns by itself, very slowly, and only when nobody writes it down.",
            "Three armies, one centre. It is a plan, and we are trying it." } },
        new Artefact { id = "ring", name = "a ring too large for any hand", meaning = new[] {
            "It belonged to somebody. We hope that he does not come back for it.",
            "The whole village stood inside it to be married, all at once.",
            "The notches count something. It is going down.",
            "It was the collar of an animal. We have stopped sleeping outside." } },
        new Artefact { id = "stairs", name = "a small stair that leads nowhere", meaning = new[] {
            "It leads somewhere. We are only looking from the wrong side.",
            "It is for the cat. There was surely a cat.",
            "There is one more step going up than going down. We have stopped counting.",
            "The way into a fortress that is not there yet. We took notes." } },
        new Artefact { id = "hand", name = "a bronze hand, open", meaning = new[] {
            "It is waiting for something. We put a coin in it each year, and each year it is gone.",
            "It wants to be shaken. It would be rude not to.",
            "The lines in its palm are a diagram of a machine that we cannot build yet.",
            "It means stop. We did, and we are not proud of it." } },
        new Artefact { id = "smoke", name = "a bottle of smoke", meaning = new[] {
            "A soul lives in it. It is in a better mood in the morning.",
            "The smell of their best feast, kept for later. It is not later yet.",
            "It has not settled in a thousand years, which is against every rule we know.",
            "It is what remains of their enemies, or of their cook." } },
    };

    /// <summary>What they hid in the games saved before: still kept there, no longer found in new worlds.</summary>
    private static readonly List<Artefact> OldArtefacts = new List<Artefact>
    {
        new Artefact { id = "mask", name = "a golden mask", meaning = new[] {
            "The face of their god. Whoever wore it spoke for the sky.",
            "A costume for the great feast. There are crumbs inside.",
            "A model of the human face, measured to the width of a hair.",
            "A war mask. The enemy saw it first, and nothing after." } },
        new Artefact { id = "wheel", name = "a small bronze wheel", meaning = new[] {
            "A prayer wheel. One turn, one prayer; it is very worn.",
            "A child's toy. Someone mended it twice.",
            "Part of a machine that counted the days.",
            "From a war chariot, or from a very small war chariot." } },
        new Artefact { id = "tablet", name = "a clay tablet", meaning = new[] {
            "A sacred law, given from above and copied without a mistake.",
            "A list of guests. Everybody was invited.",
            "A table of numbers. Only the last one is wrong.",
            "The names of the cities they burned." } },
        new Artefact { id = "bell", name = "a cracked bell", meaning = new[] {
            "It called them to prayer, and it cracked on the day the gods stopped answering.",
            "It rang for births, for weddings and when the soup was ready.",
            "It rang the hours. They knew what time it was, even at night.",
            "It rang the alarm. It cracked because it rang too often." } },
        new Artefact { id = "knife", name = "a long black knife", meaning = new[] {
            "For sacrifices. Goats, we hope.",
            "For cutting a cake that fed the whole street.",
            "A surgeon's tool, and a good one.",
            "A captain's blade, buried with its captain." } },
        new Artefact { id = "jar", name = "a sealed jar", meaning = new[] {
            "Holy ashes. We closed it again and apologised.",
            "Seeds and a note, left for whoever came next. For us.",
            "A powder that fizzes in water. Their chemists were ahead of us.",
            "Poison for the wells of their neighbours." } },
        new Artefact { id = "mirror", name = "a silver mirror", meaning = new[] {
            "A window for the souls. We covered it, to be safe.",
            "A wedding gift. Two names are scratched on the back.",
            "It turned sunlight into fire, at the right angle.",
            "It carried signals from fort to fort." } },
        new Artefact { id = "flute", name = "a bone flute", meaning = new[] {
            "It played the hymn that opened the temple each morning.",
            "Everyone here knew how to play it. It still smells of beer.",
            "Its holes follow an exact rule. Music was mathematics to them.",
            "It gave the step to their armies." } },
    };

    /// <summary>Who they were, by leaning, in four versions; {0} is their name.</summary>
    private static readonly string[][] Openings =
    {
        new[] { "The {0} were a people of priests. Every wall faces the sunrise, and every stair climbs to an altar.",
                "The {0} lived for their gods. Half of their city is a temple, and the other half leads to it.",
                "The {0} spoke to the sky, and wrote down its answers. Most of them are about the weather.",
                "The {0} had a god for every door. The city has four hundred doors." },
        new[] { "The {0} were one great family. The houses share their walls, and the largest room is a kitchen.",
                "The {0} did everything together. There is one table, and it is as long as the street.",
                "The {0} loved company. Every bench faces another bench, and not one door has a lock.",
                "The {0} never ate alone. We counted the spoons, and gave up." },
        new[] { "The {0} were scholars. The streets are drawn like a diagram, and the highest tower only looks at the stars.",
                "The {0} wanted to understand everything. Even their drains have numbers on them.",
                "The {0} measured the world before breakfast. Every stone has a label, and every label has a note.",
                "The {0} were teachers. The largest hall is full of very small, very worn chairs." },
        new[] { "The {0} were conquerors. The walls are thicker than the rooms are wide, and all the statues hold spears.",
                "The {0} lived by the sword. Their gate shows a lion eating another lion.",
                "The {0} feared nobody. There are nine gates, and all of them open outwards.",
                "The {0} drilled every morning. The main square is worn flat by boots." },
    };

    /// <summary>How they ended, by leaning, when no idea says it better.</summary>
    private static readonly string[][] Endings =
    {
        new[] { "Then they angered heaven, and the sea came for them.", "One day their god called them, and they all went.",
                "They prayed for silence, and were heard.",
                "They built the altar so high that the last priest never came down." },
        new[] { "Then a quarrel split the family, and nobody cooked again.", "They left to visit a cousin, and liked it there.",
                "They all fell in love with the people next door, and moved in.",
                "The last feast was so good that nobody wanted to clean up." },
        new[] { "Then one experiment worked too well.", "They calculated the day of their end, and were off by one week.",
                "They proved that the city could not stand, and it agreed.",
                "They went to look something up, and are still looking." },
        new[] { "Then they met a stronger army, for the first and last time.", "They won every war but the one against each other.",
                "They conquered everything within reach, and died of boredom.",
                "They marched out to one more victory, and nobody had kept the map." },
    };

    /// <summary>How they ended, told by a people marked by an idea.</summary>
    private static readonly Dictionary<string, string> IdeaEndings = new Dictionary<string, string>
    {
        { "nihilism", "They ended for no reason. Nothing has one." },
        { "stoicism", "The end came, and they met it without a word, standing." },
        { "loneliness", "One after another they left, and the last one locked the door." },
        { "scepticism", "They are said to have vanished in one night. We doubt it." },
        { "greed", "They dug for gold under their own houses, until the houses fell in." },
        { "altruism", "They gave everything away to strangers, and then they gave away the city." },
        { "hope", "They left for a better place, and we think that they found it." },
        { "fanaticism", "They listened to false prophets, and got what they deserved." },
        { "pride", "They would not bend, even to the flood. We respect that." },
        { "curiosity", "They went to see what was behind the horizon, and it must have been wonderful." },
        { "anarchism", "One morning they looked at their king, laughed, and walked away free." },
        { "humanism", "A sickness took them. They stayed to nurse each other until the end." },
        { "hedonism", "The last feast lasted nine years. Nobody remembered the harvest." },
        { "fatalism", "Their end was written on the first stone they laid." },
        { "nationalism", "Foreigners did it. It is always foreigners." },
        { "nostalgia", "They were happier than anyone has been since. Then came new ways." },
        { "justice", "They let one crime go unpunished, then another, and the city came apart." },
    };

    public static Artefact Find(string id)
    {
        return Artefacts.Find(a => a.id == id) ?? OldArtefacts.Find(a => a.id == id);
    }

    /// <summary>What the stones show to a people that made a discovery: it only recognises what it knows.</summary>
    private static readonly Dictionary<string, string> Eyes = new Dictionary<string, string>
    {
        { "numbers", "We counted the rooms, which nobody had done before us. There is one too many." },
        { "cult", "One stone stands apart, and it is clean. They knelt there, as we do." },
        { "mathematics", "Every corner is a perfect right angle. We checked, now that we can." },
        { "calendar", "There are twelve steps before the door, one for each month. They had our calendar, or we have theirs." },
        { "astronomy", "A hole in the roof follows one star, the same one that we follow." },
        { "craftship", "We know good work when we see it: the hinges still turn." },
        { "physics", "The great stone balances on a point. We can explain it now, and we still walk around it." },
        { "electricity", "There are copper threads in the walls. It must have been lit at night, like our own streets." },
        { "electronic", "We found small green plates covered in lines. They look like our circuits, only better made." },
        { "mecanic", "Under the floor are toothed wheels as tall as a man. We oiled them, and something moved." },
        { "computing", "The pebbles on the floor lie in ones and noughts. We are still running them." },
        { "aeronautic", "From the air, the streets draw a bird. Nobody on foot could have known." },
        { "herding", "The largest door is for goats. We recognised the bite marks." },
        { "law", "Rules are carved at every crossing, like ours. The most worn one says not to sit on the rules." },
        { "metallurgy", "The black earth behind the houses is slag. They melted metal, and theirs was purer than ours." },
        { "trade", "We found shells from a far sea and a price on each. They overcharged, as we would." },
        { "medicine", "One skull was opened and closed again, neatly. Our healers took notes." },
        { "architecture", "The arch still stands without mortar. Our builders looked at it for a day and came home quiet." },
        { "money", "There are coins under the threshold. We gave the place a value, and then we doubled it." },
        { "philosophy", "A bench faces a blank wall. Only thinkers would build that, and we sat on it for a while." },
        { "warfare", "The gate can be held by nine men. We know, because we tried." },
        { "navigation", "A stone harbour lies far from the sea. They had ships like ours, and the sea left them." },
        { "democracy", "There is a round hall with equal seats, and scratches where they voted. It was close." },
        { "printing", "The same page is stamped on forty bricks. They printed, and they had the same misprint forty times." },
        { "industry", "The tall towers are chimneys. We know that soot: it is on our own windows." },
        { "chemistry", "The blue stain in the cellar is an acid. It ate a shoe, and the shoe was ours." },
        { "empire", "All the roads leave from one square, as they do at home. They ruled further than they could see." },
        { "biology", "The seeds in the jars are cousins of our wheat. We planted one, and it came up." },
        { "internet", "Every house is tied to every other by a thin glass thread. They talked all night, and mostly about cats." },
        { "robotics", "The statues have joints. We waited a whole night, but none of them moved while we looked." },
        { "irrigation", "The dry ditches are canals like ours. They brought the river to every door." },
        { "music", "The great hall answers a sung note with three others. We stayed until dark." },
        { "cooking", "The oven could roast an ox. We tested it." },
        { "mythology", "The painted giants on the wall are in our own old tales, and there they lose." },
        { "diplomacy", "One table stands exactly on the border, with a chair on each side. One of the chairs is lower." },
        { "cartography", "The floor of the hall is a map. We are on it, under another name." },
        { "theatre", "There are steps in a half circle, with a trapdoor in the middle. Someone made great entrances here." },
        { "art", "The walls are painted, and in the corner someone signed. We would have, too." },
        { "banking", "The thickest door guards a small empty room. They lent, and it did not come back." },
        { "strategy", "The pebbles on the table are armies. We played the game to its end, and they were losing." },
        { "genetics", "All the bones in the vault share one crooked finger. We looked at our own hands." },
        { "ecology", "The oldest beams come from great trees, and the last ones from bushes. They cut everything, and we have started counting ours." },
        { "history", "The dates on the walls agree with our own chronicle, if we move ours by a century." },
        { "archaeology", "We dug slowly, layer under layer. There are three cities here, each built on the kitchen of the last." },
        { "museum", "We left one wall as it was, with a rope in front of it. People come to look at the rope." },
        { "archive", "We compared it with everything written before. Two accounts disagree, and we kept both." },
    };

    /// <summary>What they show to those who discovered nothing yet.</summary>
    private static readonly string[] YoungEyes =
    {
        "There are holes in the walls, of the size of a face. We don't know what they were for.",
        "The stones are square. We have never seen a square stone, and we don't trust it.",
        "There are marks on the walls. They may be writing, or a very patient bear.",
        "The floor is flat. Nobody here can explain it."
    };

    /// <summary>How they ended, told by those who lived through the same (the title in the journal).</summary>
    private static readonly Dictionary<string, string> LivedEndings = new Dictionary<string, string>
    {
        { "The Great Drought", "Then the rain stopped, as it once did for us, and nobody came to help." },
        { "The Plague", "Then came the fever. We know its marks on a door: we had them on ours." },
        { "The Flood", "There is mud up to the second floor. The river took them, as it nearly took us." },
        { "The Famine", "The granary is empty and swept clean. We remember a winter like that." },
        { "The Earthquake", "All the walls lean the same way. The ground shook here too, and longer than at home." },
        { "The Great Storm", "The roofs lie a mile away. We have met that wind." },
        { "The Great Move", "There are no graves and no dust of battle. Their land died, so they packed and left, exactly as we did." },
    };
    private const string WarEnding = "There are arrows in the doors. They had a neighbour, and we know about neighbours.";

    /// <summary>
    /// How a people reads a site, from what it has become: its strongest leaning says who they were, its latest
    /// discovery what the stones show, and its latest idea or trial how they ended. Never with a leaning, a
    /// discovery or an idea that another people already used there. Each is sure of being right.
    /// </summary>
    public static Reading Read(Site site, Civilisation civ, int year)
    {
        Reading reading = new Reading { people = civ.name, year = year };
        Interpret(site, reading, civ, year);
        return reading;
    }

    /// <summary>The same people, years later, tells it again from what it has become since. The old story is kept.</summary>
    public static void ReadAgain(Site site, Reading reading, Civilisation civ, int year)
    {
        reading.before = reading.story;
        reading.beforeYear = reading.toldYear > 0 ? reading.toldYear : reading.year;
        Interpret(site, reading, civ, year);
    }

    private static void Interpret(Site site, Reading reading, Civilisation civ, int year)
    {
        List<Reading> others = site.readings.FindAll(r => r.people != civ.name);
        // What this people says of the other ruins: it doesn't tell the same story twice.
        List<Reading> own = new List<Reading>();
        if (Territory.Instance != null)
            foreach (Site other in Territory.Instance.Sites)
                if (other != site)
                    own.AddRange(other.readings.FindAll(r => r.people == civ.name));

        Vector4 values = civ.Values;
        int leaning = -1, strongest = 0;
        for (int i = 0; i < 4; i++)
        {
            if (values[i] > values[strongest])
                strongest = i;
            if (!others.Exists(r => r.leaning == i) && (leaning < 0 || values[i] > values[leaning]))
                leaning = i;
        }
        if (leaning < 0)
            leaning = strongest;

        // Another version than last time, and than at the other ruins.
        int start = civ.name.Length + civ.DisplayName.Length, version = start % 4;
        for (int i = 0; i < 4; i++)
        {
            int next = (start + i) % 4;
            if ((reading.toldYear > 0 && reading.leaning == leaning && reading.version == next) ||
                own.Exists(r => r.leaning == leaning && r.version == next))
                continue;
            version = next;
            break;
        }

        // The latest discovery that no one has used for these ruins, nor they for others.
        List<string> known = civ.DiscoveriesInOrder();
        string lens = "";
        for (int i = known.Count - 1; i >= 0 && lens == ""; i--)
            if (Eyes.ContainsKey(known[i]) && known[i] != reading.lens && !others.Exists(r => r.lens == known[i]) &&
                !own.Exists(r => r.lens == known[i]))
                lens = known[i];

        // Their latest idea or trial, whichever came last.
        string end = "", ending = null;
        if (civ.data.journal != null)
            for (int i = civ.data.journal.Count - 1; i >= 0 && ending == null; i--)
            {
                JsonParser.JournalEntry entry = civ.data.journal[i];
                string id = entry.kind == "discovery" ? entry.tech : entry.kind == "war" ? "war"
                    : entry.kind == "disaster" || entry.kind == "move" ? entry.title : null;
                if (string.IsNullOrEmpty(id) || others.Exists(r => r.idea == id) || own.Exists(r => r.idea == id))
                    continue;
                if (id == "war")
                    ending = WarEnding;
                else if (!IdeaEndings.TryGetValue(id, out ending) && !LivedEndings.TryGetValue(id, out ending))
                    continue;
                end = id;
            }

        reading.leaning = leaning;
        reading.version = version;
        reading.lens = lens;
        reading.idea = end;
        reading.toldYear = year;
        reading.knew = known.Count;
        reading.story = string.Format(Openings[leaning][version], site.name) + " " +
                        (lens != "" ? Eyes[lens] : known.Count == 0 ? YoungEyes[version] : "") +
                        (lens != "" || known.Count == 0 ? " " : "") + (ending ?? Endings[leaning][version]);
    }

    /// <summary>What a people says of one artefact: "A golden mask: the face of their god..."</summary>
    public static string Meaning(string id, int leaning)
    {
        Artefact artefact = Find(id);
        return artefact == null ? "" : "<b>" + char.ToUpper(artefact.name[0]) + artefact.name.Substring(1) + "</b>. " +
                                       artefact.meaning[leaning];
    }

    /// <summary>"A golden mask", in bold: how its text begins everywhere.</summary>
    public static string Title(string id)
    {
        Artefact artefact = Find(id);
        return artefact == null ? "" : "<b>" + char.ToUpper(artefact.name[0]) + artefact.name.Substring(1) + "</b>. ";
    }

    /// <summary>What a people that made a discovery, or lives by an idea, notices on a relic.</summary>
    private static readonly Dictionary<string, string> Remarks = new Dictionary<string, string>
    {
        { "numbers", "We counted its parts twice, and got two answers." },
        { "cult", "Our own altar has a place of just this size." },
        { "mathematics", "Its proportions are exact. We measured them, now that we can." },
        { "calendar", "It carries twelve small marks, one for each month." },
        { "astronomy", "Held up at night, it points to the star that we follow." },
        { "craftship", "Our craftsmen tried to copy it. The copies are in a drawer." },
        { "physics", "It balances on one finger. We know why, and we still clap." },
        { "electricity", "It tingles when touched. We know that feeling from our own wires." },
        { "electronic", "There is a tiny circuit inside, or a dead beetle." },
        { "mecanic", "One part of it turns. We oiled it, just in case." },
        { "computing", "The scratches on it are ones and noughts. We are still reading them." },
        { "aeronautic", "It is light, for its size. They must have carried it in the air, as we would." },
        { "herding", "There is goat hair on it. We would know it anywhere." },
        { "law", "It was evidence. There is still a number tied to it." },
        { "metallurgy", "Our smiths looked at the metal pins in it, and went quiet." },
        { "trade", "It came from far away: there is an old price on it, and it was too high." },
        { "medicine", "Our healers say that it was washed often, which is a good sign." },
        { "architecture", "The same shape is over their doors, and now over ours." },
        { "money", "We know what it is worth. We will not say it aloud." },
        { "philosophy", "We asked what it is for, and then what anything is for." },
        { "warfare", "It has a dent, and we know what makes a dent like that." },
        { "navigation", "There is salt in the cracks. It crossed a sea, as our ships do." },
        { "democracy", "We voted on what it was. This won by one voice." },
        { "printing", "There is ink in the cracks. They made more than one." },
        { "industry", "It has a serial number. There were thousands of them." },
        { "chemistry", "The stain on it is an acid. We tested it on a glove." },
        { "empire", "It was a gift from a province, given with a smile and a guard." },
        { "biology", "There is pollen in the cracks, from a flower that still grows here." },
        { "internet", "Everybody has an opinion about it. This is the kindest one." },
        { "robotics", "It fits a hand with three fingers. We are building the hand." },
        { "irrigation", "River mud is still stuck to it. They lived by their canals, as we do." },
        { "music", "It hums when the wind is right, slightly flat." },
        { "cooking", "It smells faintly of onions, and we take that as proof." },
        { "mythology", "The same thing is in one of our oldest tales, where a fox steals it." },
        { "diplomacy", "It was a present between two peoples. Neither of them liked it." },
        { "cartography", "The scratches on its back are a map, and we live in the corner." },
        { "theatre", "It is lighter than it looks, so it was used on a stage." },
        { "art", "Somebody took far more care with it than was needed. We understand them." },
        { "banking", "It was left as a guarantee, and nobody came back for it." },
        { "strategy", "It stood on a table of maps, and meant the reserves." },
        { "genetics", "It was handed from parent to child, like their crooked finger." },
        { "ecology", "It was mended nine times. They threw nothing away, and we have stopped too." },
        { "history", "It is in our chronicle now, with its date and a question mark." },
        { "archaeology", "It lay in the third layer, under a kitchen. We noted everything." },
        { "museum", "It has a label, a lamp and a rope. The rope is new." },
        { "archive", "Two old accounts of it disagree. We kept both, and believe this one." },
        { "nihilism", "In the end it means nothing, and it is quite pretty." },
        { "stoicism", "It is broken in two places, and does not complain. We admire that." },
        { "loneliness", "It was made for one person. There is no second one." },
        { "scepticism", "So they say, at least. We have doubts." },
        { "greed", "There must be more of them. We are still digging." },
        { "altruism", "It was surely a gift. We would have given it away too." },
        { "hope", "Whoever left it here meant to come back." },
        { "fanaticism", "Whoever says otherwise may explain it at the temple." },
        { "pride", "Ours are better." },
        { "curiosity", "We took it apart to be sure, and there are two pieces left over." },
        { "anarchism", "It belonged to nobody, and so to everybody." },
        { "humanism", "The edge is worn by a thumb. Somebody was fond of it." },
        { "hedonism", "We used it at our last feast. It works." },
        { "fatalism", "It was always going to be found by us." },
        { "nationalism", "It is clearly one of ours, and they stole it." },
        { "nostalgia", "Nobody makes them like that any more." },
        { "justice", "We looked for the owner's heirs first. There are none." },
    };

    /// <summary>What they notice before they discovered anything.</summary>
    private static readonly string[] YoungRemarks =
    {
        "We have nothing like it, so we keep it away from the fire.",
        "We showed it to the goats, and they were afraid of it too.",
        "The oldest of us says so, and she has seen two winters more than anyone.",
        "Nobody dares to use it, but everybody wants to hold it."
    };

    /// <summary>What a people says of a relic, from its leaning and from what it has discovered; each relic it keeps is
    /// seen through something else (used: what it said of the others).</summary>
    public static string Interpretation(string id, int leaning, List<string> discoveries, List<string> used)
    {
        Artefact artefact = Find(id);
        if (artefact == null)
            return "";
        string remark = null;
        for (int i = discoveries.Count - 1; i >= 0 && remark == null; i--)
            if (Remarks.TryGetValue(discoveries[i], out string seen) && !used.Exists(u => u != null && u.Contains(seen)))
                remark = seen;
        for (int i = 0; i < YoungRemarks.Length && remark == null && discoveries.Count == 0; i++)
        {
            string seen = YoungRemarks[(i + artefact.id.Length + artefact.id[0]) % YoungRemarks.Length];
            if (!used.Exists(u => u != null && u.Contains(seen)))
                remark = seen;
        }
        return artefact.meaning[leaning] + (remark != null ? " " + remark : "");
    }

    // ---------------------------------------------------------------- Window

    private static UiKit.Window _window;

    /// <summary>Everything the peoples say about one site, side by side.</summary>
    public static void Open(Site site, List<Civilisation> civs)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "Old ruins", new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.9f));
            UiKit.OnTop(_window.root, 80);
        }
        _window.root.SetActive(true);
        _window.title.text = "The ruins of " + site.name;
        RectTransform content = _window.content;
        UiKit.Clear(content);
        UiKit.Text(content, "Intro", "<i>" + (site.readings.Count > 1
            ? site.readings.Count + " peoples walked these ruins, and they don't agree on what they saw."
            : "Only one people has told their story so far. Another would tell it differently.") + "</i>", 16f);
        foreach (Reading reading in site.readings)
        {
            Civilisation civ = civs.Find(c => c != null && c.name == reading.people);
            UiKit.Rule(content);
            UiKit.Text(content, "People", "<b>What " + (civ != null ? civ.DisplayName : "a lost people") + " says</b>  <smallcaps>year " +
                                          reading.year + "</smallcaps>", 21f);
            UiKit.Text(content, "Story", "<i>" + reading.story + "</i>", 17f);
            if (!string.IsNullOrEmpty(reading.before))
                UiKit.Text(content, "Before", "<b>In year " + reading.beforeYear + ", they said:</b> <i>" + reading.before + "</i>", 14f);
            for (int i = 0; i < reading.found && i < site.artefacts.Count; i++)
            {
                RectTransform row = UiKit.Row(content);
                RelicPictures.Show(UiKit.Picture(row, RelicPictures.BuiltIn(site.artefacts[i], reading.leaning), 80f), reading.people,
                    RelicPictures.Id(site.artefacts[i], site.name, reading.leaning, reading.toldYear));
                Relics.Relic kept = civ != null ? civ.RelicOf(site.artefacts[i], site.name) : null;
                UiKit.Text(UiKit.Column(row), "Artefact", kept != null && !string.IsNullOrEmpty(kept.said)
                    ? Title(kept.artefact) + kept.said : Meaning(site.artefacts[i], reading.leaning), 16f);
            }
            if (reading.found < site.artefacts.Count && civ != null && !civ.done)
                UiKit.Text(content, "More", "<i>They are still digging.</i>", 14f);
        }
    }
}

/// <summary>Where the ruins are, and who finds them.</summary>
public partial class Territory
{
    [Header("Old ruins")]
    [Tooltip("Ruins of old civilisations hidden in each new world.")]
    [Range(0, 8)] public int oldRuins = 4;
    [Tooltip("Artefacts in each of them (each comes with a word).")]
    [Range(1, 6)] public int artefactsEach = 3;
    [Tooltip("Chance to find ruins each year: on a people's own lands, a walk away from its city, and anywhere else on " +
             "its land (once it knows herding or roads) or over the sea (with ships or flight).")]
    [Range(0f, 1f)] public float findOnOwnLand = 0.15f;
    [Range(0f, 1f)] public float findNearby = 0.02f;
    [Range(0f, 1f)] public float findFarAway = 0.008f;
    [Tooltip("How far a walk goes, as a share of the map's height.")]
    [Range(0f, 1f)] public float ruinsWalk = 0.3f;
    [Tooltip("Years before the same people digs up the next artefact.")]
    public Vector2Int yearsBetweenArtefacts = new Vector2Int(22, 42);
    [Tooltip("The year from which ruins can be found.")]
    [Min(0)] public int firstRuinsYear = 8;
    [Tooltip("A people tells the story of its ruins again after this many new discoveries, and this many years at least.")]
    [Min(1)] public int retellAfterDiscoveries = 3;
    [Min(1)] public int retellAfterYears = 50;

    private List<Ruins.Site> _sites = new List<Ruins.Site>();
    private int _ruinsYear;
    private RectTransform _ruinsLayer;
    private readonly HashSet<string> _marked = new HashSet<string>();
    // Who is on the way to which ruins.
    private readonly HashSet<string> _exploring = new HashSet<string>();

    /// <summary>The old ruins of this world, found or not.</summary>
    public List<Ruins.Site> Sites => _sites;

    private void StartRuins(GameSave.State state)
    {
        _ruinsYear = Player.Instance.turn;
        if (state != null && state.ruins != null && state.ruins.Count > 0)
        {
            _sites = state.ruins;
            foreach (Ruins.Site site in _sites)
                CivilisationNames.Reserve(site.name);
        }
        else
            HideRuins();
        // Games saved before relics were kept: they get what they had dug up.
        foreach (Ruins.Site site in _sites)
            foreach (Ruins.Reading reading in site.readings)
            {
                Civilisation finder = _civs.Find(c => c.name == reading.people);
                if (finder == null || finder.done || (finder.data.relics != null && finder.data.relics.Exists(r => r.site == site.name)))
                    continue;
                for (int i = 0; state != null && !state.keepsRelics && i < reading.found && i < site.artefacts.Count; i++)
                    finder.AddRelic(site.artefacts[i], site.name, reading.leaning, Player.Instance.turn, reading.toldYear);
            }
        // The pictures that were still being painted when the game was left.
        foreach (Civilisation civ in _civs)
            if (civ != null)
                civ.PaintRelics();
        foreach (Ruins.Site site in _sites)
            if (site.readings.Count > 0)
                MarkSite(site);
    }

    /// <summary>The same world always hides its ruins in the same places.</summary>
    private void HideRuins()
    {
        System.Random random = new System.Random(Player.Instance.Seed);
        List<int> places = new List<int>();
        for (int i = 0; i < _owner.Length; i++)
        {
            Vector2 at = Centre(i % _cols, i / _cols);
            if (_isLand[i] && !IsCapital(i) && BiomeMap.CanHoldCity(at) && !BiomeMap.IsWater(_map.BiomeAt(at)))
                places.Add(i);
        }
        List<int> taken = new List<int>();
        for (int attempt = 0; attempt < 400 && taken.Count < oldRuins && places.Count > 0; attempt++)
        {
            int place = places[random.Next(places.Count)];
            bool crowded = taken.Exists(x => Distance(x, place, _map.Aspect) < 0.2f);
            foreach (int city in _capital.Values)
                crowded |= Distance(city, place, _map.Aspect) < 0.14f;
            if (crowded)
                continue;
            taken.Add(place);
            _sites.Add(NewSite(CivilisationNames.Generate(), Centre(place % _cols, place / _cols), random));
        }
        Debug.Log("[Ruins] " + _sites.Count + " old ruins are hidden in this world.");
    }

    private Ruins.Site NewSite(string name, Vector2 at, System.Random random)
    {
        Ruins.Site site = new Ruins.Site { name = name, at = at, fallen = "" };
        // Something new in each ruins, as long as there is.
        List<Ruins.Artefact> left = Ruins.Artefacts.FindAll(a => !_sites.Exists(s => s.artefacts.Contains(a.id)));
        for (int i = 0; i < artefactsEach; i++)
        {
            if (left.Count == 0)
                left = Ruins.Artefacts.FindAll(a => !site.artefacts.Contains(a.id));
            if (left.Count == 0)
                break;
            int pick = random.Next(left.Count);
            site.artefacts.Add(left[pick].id);
            left.RemoveAt(pick);
        }
        return site;
    }

    private void UpdateRuins(int year)
    {
        for (; _ruinsYear < year; _ruinsYear++)
        {
            if (_ruinsYear < firstRuinsYear)
                continue;
            foreach (Civilisation civ in _civs)
                if (civ != null && !civ.done)
                    SearchRuins(civ, _ruinsYear + 1);
        }
    }

    private void SearchRuins(Civilisation civ, int year)
    {
        foreach (Ruins.Site site in _sites)
        {
            if (_exploring.Contains(civ.name + "|" + site.name))
                continue;
            Ruins.Reading reading = site.readings.Find(r => r.people == civ.name);
            if (reading != null)
            {
                if (reading.found < site.artefacts.Count && year >= reading.nextYear && CanGo(civ, site.at))
                    Explore(civ, site, () =>
                    {
                        if (reading.found < site.artefacts.Count)
                            DigUp(civ, site, reading, Player.Instance.turn);
                    });
                // They understand more than they did: they come back, and tell it otherwise.
                else if (year - reading.toldYear >= retellAfterYears &&
                         civ.DiscoveriesInOrder().Count >= reading.knew + retellAfterDiscoveries)
                {
                    int leaning = reading.leaning;
                    Ruins.ReadAgain(site, reading, civ, year);
                    civ.ToldAgain(site, reading, leaning);
                }
                continue;
            }
            // Those of a fallen people are only found by an expedition (see Diplomacy).
            if (!string.IsNullOrEmpty(site.fallen))
                continue;
            // Never across the sea without ships or flight, not even to lands of their own.
            if (!CanGo(civ, site.at))
                continue;
            int cell = CellAt(site.at);
            float chance;
            if (_owner[cell] == civ)
                chance = findOnOwnLand;
            else
            {
                bool walk = CanWalk(CityAt(civ), site.at);
                if (walk && Distance(cell, _capital[civ], _map.Aspect) <= ruinsWalk)
                    chance = findNearby;
                else if ((walk && Diplomacy.WalksFar(civ)) || Learned(civ, "navigation") || Learned(civ, "aeronautic"))
                    chance = findFarAway;
                else
                    continue;
                // The curious travel more, the lonely less.
                chance /= Mathf.Max(0.1f, civ.Nature.travelYears);
            }
            if (Learned(civ, "archaeology"))
                chance *= 2f;
            if (Random.value < chance)
            {
                if (Diplomacy.Instance != null)
                    Notifications.Instance.AddText(civ.DisplayName + " sends explorers into the unknown.");
                Explore(civ, site, () => FindRuins(civ, site, Player.Instance.turn));
            }
        }
    }

    /// <summary>Explorers cross the map to the ruins, on foot when they can; found is what happens there.</summary>
    private void Explore(Civilisation civ, Ruins.Site site, System.Action found)
    {
        if (Diplomacy.Instance == null)
        {
            found();
            return;
        }
        string key = civ.name + "|" + site.name;
        _exploring.Add(key);
        Diplomacy.Instance.Explore(civ, site.at, WayTo(civ, site.at), () =>
        {
            _exploring.Remove(key);
            found();
        });
    }

    /// <summary>
    /// Explorers sent by the player: with some luck they go straight to old ruins their people doesn't know yet,
    /// otherwise they see the world and come home with stories. On foot they stay near home without herds, and on
    /// their own land without ships or flight. False if there is nowhere to go.
    /// </summary>
    public bool SendExplorers(Civilisation civ, float luck)
    {
        if (_owner == null || Diplomacy.Instance == null || !_capital.ContainsKey(civ))
            return false;
        List<Ruins.Site> hidden = _sites.FindAll(s => string.IsNullOrEmpty(s.fallen) && InReach(civ, CellAt(s.at), s.at) &&
            !_exploring.Contains(civ.name + "|" + s.name) && !s.readings.Exists(r => r.people == civ.name));
        if (Learned(civ, "archaeology"))
            luck *= 1.5f;
        if (hidden.Count > 0 && Random.value < luck)
        {
            Ruins.Site site = hidden[Random.Range(0, hidden.Count)];
            Explore(civ, site, () => FindRuins(civ, site, Player.Instance.turn));
            return true;
        }
        List<int> places = PlacesToSee(civ);
        if (places.Count == 0)
            return false;
        int pick = places[Random.Range(0, places.Count)];
        Vector2 place = Centre(pick % _cols, pick / _cols);
        Diplomacy.Instance.Explore(civ, place, WayTo(civ, place), civ.SawTheWorld);
        return true;
    }

    /// <summary>Whether explorers can leave: a people on a small island needs ships.</summary>
    public bool CanExplore(Civilisation civ) => _owner != null && _capital.ContainsKey(civ) && PlacesToSee(civ).Count > 0;

    private List<int> PlacesToSee(Civilisation civ)
    {
        List<int> places = new List<int>();
        for (int i = 0; i < _owner.Length; i++)
        {
            Vector2 at = Centre(i % _cols, i / _cols);
            if (_isLand[i] && Distance(i, _capital[civ], _map.Aspect) > 0.08f && !BiomeMap.IsWater(_map.BiomeAt(at)) &&
                InReach(civ, i, at))
                places.Add(i);
        }
        return places;
    }

    /// <summary>Anywhere with ships or flight; otherwise where they can walk, and not far without herds or roads.</summary>
    private bool InReach(Civilisation civ, int cell, Vector2 at)
    {
        return Diplomacy.Instance.CanSendExpeditions(civ) || (CanWalk(CityAt(civ), at) &&
               (Diplomacy.WalksFar(civ) || Distance(cell, _capital[civ], _map.Aspect) <= ruinsWalk));
    }

    /// <summary>A people finds ruins: it tells their story its own way, digs up a first artefact and learns words.</summary>
    public void FindRuins(Civilisation civ, Ruins.Site site, int year)
    {
        if (site.readings.Exists(r => r.people == civ.name))
            return;
        Ruins.Reading reading = Ruins.Read(site, civ, year);
        reading.found = 1;
        reading.nextYear = year + NextDig(civ);
        Ruins.Reading other = site.readings.Count > 0 ? site.readings[site.readings.Count - 1] : null;
        site.readings.Add(reading);
        MarkSite(site);
        Civilisation rival = other == null ? null : _civs.Find(c => c != null && c.name == other.people);
        civ.FoundRuins(site, reading, rival, other);
        if (rival != null && !rival.done)
            rival.Chronicle("ruins", "A quarrel over old stones",
                "The " + civ.DisplayName + " people found the ruins of the " + site.name + " too, and say they were " +
                Ruins.Kinds[reading.leaning] + ". Ridiculous. Everyone here knows that they were " +
                Ruins.Kinds[other.leaning] + ".");
    }

    /// <summary>Years before they dig up the next artefact; half as many with archaeology.</summary>
    private int NextDig(Civilisation civ)
    {
        int years = Random.Range(yearsBetweenArtefacts.x, yearsBetweenArtefacts.y + 1);
        return Mathf.Max(1, Learned(civ, "archaeology") ? years / 2 : years);
    }

    private void DigUp(Civilisation civ, Ruins.Site site, Ruins.Reading reading, int year)
    {
        string artefact = site.artefacts[reading.found];
        reading.found++;
        reading.nextYear = year + NextDig(civ);
        civ.DugUp(site, reading, artefact);
    }

    /// <summary>An expedition reached the city of a people that fell during the game: it reads those ruins too.</summary>
    public void VisitFallen(Civilisation from, Civilisation fallen)
    {
        if (_owner == null || !_capital.TryGetValue(fallen, out int cell))
            return;
        Ruins.Site site = _sites.Find(s => s.fallen == fallen.name);
        if (site == null)
        {
            site = NewSite(fallen.DisplayName, _cityAt.TryGetValue(fallen, out Vector2 at) ? at : Centre(cell % _cols, cell / _cols), new System.Random(Random.Range(0, int.MaxValue)));
            site.fallen = fallen.name;
            _sites.Add(site);
        }
        FindRuins(from, site, Player.Instance.turn);
        // What the fallen people kept is there for whoever comes.
        from.TakeRelics(fallen, 1);
    }

    /// <summary>Found ruins appear on the map; a click opens what each people says of them.</summary>
    private void MarkSite(Ruins.Site site)
    {
        // A fallen people's city is already there, under its own name: its marker stands beside it.
        if (!_marked.Add(site.name))
            return;
        if (_ruinsLayer == null)
        {
            GameObject layer = new GameObject("Art Nouveau old ruins", typeof(RectTransform));
            _ruinsLayer = (RectTransform)layer.transform;
            _ruinsLayer.SetParent(transform, false);
            UiKit.Stretch(_ruinsLayer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
        bool fallen = !string.IsNullOrEmpty(site.fallen);
        GameObject go = new GameObject("Art Nouveau ruins", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(_ruinsLayer, false);
        OnPlanet.Pin(rect, site.at, fallen ? new Vector2(0f, -34f) : Vector2.zero);
        rect.sizeDelta = new Vector2(30f, 30f);
        Image image = go.GetComponent<Image>();
        image.sprite = LivingMap.Drawing("ruins");
        image.preserveAspect = true;
        go.GetComponent<Button>().onClick.AddListener(() => Ruins.Open(site, _civs));
        if (fallen)
            return;
        TextMeshProUGUI label = UiKit.Text(rect, "Art Nouveau name", site.name, 13f, TextAlignmentOptions.Top);
        label.color = ArtNouveauPainter.Ivory;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UiKit.Stretch(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-60f, -20f), new Vector2(60f, 0f));
        // A plain dark plate, so the name reads on snow as well as on the sea.
        Image plate = new GameObject("Art Nouveau plate", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        plate.transform.SetParent(rect, false);
        plate.transform.SetAsFirstSibling();
        plate.color = new Color(0.1f, 0.12f, 0.12f, 0.6f);
        plate.raycastTarget = false;
        float width = label.GetPreferredValues(site.name).x + 10f;
        UiKit.Stretch(plate.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-width / 2f, -18f), new Vector2(width / 2f, -1f));
    }
}

/// <summary>What finding old ruins does to a people.</summary>
public partial class Civilisation
{
    [Header("Old ruins")]
    [Tooltip("Words learned with the first artefact of old ruins (each other artefact gives one).")]
    [SerializeField, Range(0, 5)] private int _ruinsWords = 2;
    [Tooltip("How much finding ruins feeds the leaning they read them with, and each other artefact.")]
    [SerializeField, Min(0f)] private float _ruinsLean = 3f;
    [SerializeField, Min(0f)] private float _artefactLean = 1f;

    /// <summary>Explorers found no ruins: they come home with stories.</summary>
    public void SawTheWorld()
    {
        string[] stories =
        {
            "They found no ruins, but a very large rock. They talk of nothing else.",
            "They found no ruins, and drew a map of all the places where there is nothing.",
            "They found no ruins, but fruit nobody had seen before. Two of them were brave enough to taste it.",
            "They found no ruins, and learned that the world goes on for longer than their shoes."
        };
        string story = stories[Random.Range(0, stories.Length)];
        Notify(DisplayName + " : the explorers found no ruins this time.");
        Chronicle("expedition", "Into the unknown", story + MovedSentence(Sway(Encounter.Expedition)));
    }

    public void FoundRuins(Ruins.Site site, Ruins.Reading reading, Civilisation rival, Ruins.Reading theirs)
    {
        string moved = SwayTo(reading.leaning, _ruinsLean);
        string artefact = site.artefacts[0];
        Relics.Relic relic = AddRelic(artefact, site.name, reading.leaning, reading.year, reading.toldYear);
        List<string> words = new List<string>();
        for (int i = 0; i < _ruinsWords; i++)
        {
            string word = ReadWord(reading.leaning);
            if (word != null)
                words.Add(word);
        }
        string learned = WordsSentence(words);
        string quarrel = rival == null ? "" : " The " + rival.DisplayName + " people had been there first, and say that they were " +
                                              Ruins.Kinds[theirs.leaning] + ". They saw the same stones and understood nothing.";
        Notify(DisplayName + " : found the ruins of the " + site.name + "! They say they were " + Ruins.Kinds[reading.leaning] +
               (rival == null ? "." : "; " + rival.DisplayName + " says " + Ruins.Kinds[theirs.leaning] + ".") +
               (words.Count > 0 ? " New words: " + string.Join(", ", words) + "." : "") +
               (string.IsNullOrEmpty(site.fallen) ? RuinsLeft() : ""));
        string title = "The ruins of the " + site.name;
        string picture = RelicPictures.Id(artefact, site.name, reading.leaning, reading.toldYear);
        JsonParser.JournalEntry Write()
        {
            _journal?.Add("ruins", title, "", null, words.Count > 0 ? words[0] : null, picture);
            return data.journal != null && data.journal.Count > 0 ? data.journal[data.journal.Count - 1] : null;
        }
        string after = "\n" + Ruins.Title(artefact) + relic.said + quarrel + learned + MovedSentence(moved);
        JsonParser.JournalEntry entry = Write();
        if (entry != null)
            entry.text = "<i>" + reading.story + "</i>" + after;
        EraSummary.Show(DisplayName, Player.Instance.turn, title, reading.story, moved, RelicPictures.BuiltIn(picture),
            () => RelicPictures.Get(name, picture));
        Sfx.Play(Sfx.Kind.Chime);
        Debug.Log("[Ruins] " + DisplayName + " finds the ruins of the " + site.name + ": " + Ruins.Kinds[reading.leaning] +
                  ", idea " + reading.idea + ", words " + string.Join(", ", words) + ".");
        UpdateValueEvents();
        CheckCollapse();
        if (!done)
            AskForStory(site, reading, theirs, entry, after);
    }

    /// <summary>The chronicler may tell it better, in the same spirit, from what they have become.</summary>
    private void AskForStory(Ruins.Site site, Ruins.Reading reading, Ruins.Reading theirs, JsonParser.JournalEntry entry, string after)
    {
        if (!_storyInterpreter.enabled)
        {
            PaintRelics();
            return;
        }
        int told = reading.toldYear;
        List<string> found = new List<string>();
        for (int i = 0; i < reading.found && i < site.artefacts.Count; i++)
            found.Add(Ruins.Find(site.artefacts[i])?.name);
        Player.Instance.StartCoroutine(_storyInterpreter.ReadRuins(BuildStoryContext("", ""), site.name,
            Ruins.Kinds[reading.leaning], reading.story, string.Join(", ", found), DiscoveriesInOrder(), LatestAge(), Trials(),
            reading.before, theirs == null ? null : Ruins.Kinds[theirs.leaning], story =>
            {
                // Told again since: this one is out of date.
                if (this == null || reading.toldYear != told)
                    return;
                if (story != null)
                {
                    reading.story = story;
                    if (entry != null)
                        entry.text = "<i>" + story + "</i>" + after;
                }
                // The pictures follow the story, so they wait for it.
                PaintRelics();
            }));
    }

    /// <summary>The technologies they discovered, the latest last.</summary>
    public List<string> DiscoveriesInOrder()
    {
        List<string> names = new List<string>();
        if (data.journal != null)
            foreach (JsonParser.JournalEntry entry in data.journal)
                if (entry.kind == "discovery" && !string.IsNullOrEmpty(entry.tech) && !names.Contains(entry.tech))
                    names.Add(entry.tech);
        return names;
    }

    /// <summary>The last things that happened to them, for the chronicler.</summary>
    private List<string> Trials()
    {
        List<string> trials = new List<string>();
        for (int i = (data.journal?.Count ?? 0) - 1; i >= 0 && trials.Count < 3; i--)
            if (data.journal[i].kind == "disaster" || data.journal[i].kind == "war" || data.journal[i].kind == "move")
                trials.Add(data.journal[i].title);
        return trials;
    }

    /// <summary>They developed, and changed their mind about ruins they know.</summary>
    public void ToldAgain(Ruins.Site site, Ruins.Reading reading, int leaningBefore)
    {
        // Their relics from there get new labels.
        if (data.relics != null)
            foreach (Relics.Relic relic in data.relics)
                if (relic.site == site.name)
                {
                    relic.leaning = reading.leaning;
                    relic.told = reading.toldYear;
                    relic.said = InterpretRelic(relic);
                }
        bool changed = reading.leaning != leaningBefore;
        string why = "\nIn year " + reading.beforeYear + " they told it otherwise" + (changed
            ? ", and said that they were " + Ruins.Kinds[leaningBefore] + ". Nobody likes to be reminded of it."
            : ". They know more now, and are just as sure.");
        Notify(DisplayName + " : tells the story of the " + site.name + " again" + (changed
            ? ". Now they say they were " + Ruins.Kinds[reading.leaning] + "." : ", with what they have learned since."));
        _journal?.Add("ruins", "The " + site.name + ", second thoughts", "<i>" + reading.story + "</i>" + why, null, null,
            RelicPictures.Id(site.artefacts[0], site.name, reading.leaning, reading.toldYear));
        JsonParser.JournalEntry entry = data.journal != null && data.journal.Count > 0 ? data.journal[data.journal.Count - 1] : null;
        Debug.Log("[Ruins] " + DisplayName + " tells the " + site.name + " again, seen with " + reading.lens + ": " + reading.story);
        AskForStory(site, reading, null, entry, why);
    }

    public void DugUp(Ruins.Site site, Ruins.Reading reading, string artefact)
    {
        string moved = SwayTo(reading.leaning, _artefactLean);
        Relics.Relic relic = AddRelic(artefact, site.name, reading.leaning, Player.Instance.turn, reading.toldYear);
        string word = ReadWord(reading.leaning);
        List<string> words = new List<string>();
        if (word != null)
            words.Add(word);
        string name = Ruins.Find(artefact)?.name ?? "something";
        Notify(DisplayName + " : dug up " + name + " in the ruins of the " + site.name + "." +
               (word != null ? " New word: " + word + "." : ""));
        _journal?.Add("ruins", "Found among the " + site.name,
            Ruins.Title(artefact) + relic.said + " It proves, once more, that the " + site.name + " were " +
            Ruins.Kinds[reading.leaning] + "." + WordsSentence(words) + MovedSentence(moved), null, word,
            relic.Picture);
        // After the entry: the chronicler may tell it better there too.
        PaintRelics();
        Debug.Log("[Ruins] " + DisplayName + " digs up " + name + " (" + site.name + "), word " + word + ".");
        UpdateValueEvents();
        CheckCollapse();
    }

    /// <summary>How far they are from finding every old ruin of the world (see Player.CheckRuins).</summary>
    private string RuinsLeft()
    {
        List<Ruins.Site> sites = Territory.Instance.Sites.FindAll(s => string.IsNullOrEmpty(s.fallen));
        int found = sites.FindAll(s => s.readings.Exists(r => r.people == name)).Count;
        return found < 2 || sites.Count < 2 ? ""
            : found < sites.Count ? " They know " + found + " of the " + sites.Count + " old ruins."
            : " They know all the old ruins! Once they have dug up everything" + (Knows("history") ? "" : " and learned history") +
              ", they will be the keepers of the past.";
    }

    private string SwayTo(int leaning, float amount)
    {
        Vector4 shift = Vector4.zero;
        shift[leaning] = amount;
        return Sway(shift);
    }

    private static string WordsSentence(List<string> words)
    {
        return words.Count == 0 ? " They could not read the writing on the walls."
            : " On the walls they read \"" + string.Join("\" and \"", words) + "\", and made " + (words.Count > 1 ? "them" : "it") + " theirs.";
    }

    /// <summary>
    /// Learns a word written in the ruins, from a category they discovered: one of those that lean the most the way
    /// they read the place. Null when they know them all.
    /// </summary>
    private string ReadWord(int leaning)
    {
        List<KeyValuePair<JsonParser.Technos, JsonParser.Word>> unknown = new List<KeyValuePair<JsonParser.Technos, JsonParser.Word>>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            foreach (List<JsonParser.Word> words in new[] { tech.words.subjects, tech.words.verbs, tech.words.objects })
                foreach (JsonParser.Word word in words)
                    if (!word.useable)
                        unknown.Add(new KeyValuePair<JsonParser.Technos, JsonParser.Word>(tech, word));
        }
        if (unknown.Count == 0)
            return null;
        unknown.Sort((a, b) => b.Value.value[leaning].CompareTo(a.Value.value[leaning]));
        KeyValuePair<JsonParser.Technos, JsonParser.Word> pick = unknown[Random.Range(0, (unknown.Count + 2) / 3)];
        pick.Value.useable = true;
        RefreshWordLists();
        PaintLearnedWord(pick.Value.name, pick.Key.name, new List<string>());
        return pick.Value.name;
    }
}
