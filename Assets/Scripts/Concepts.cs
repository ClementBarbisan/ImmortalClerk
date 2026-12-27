using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ideas that change a people once discovered (technologies of the tree, like any other): each moves its
/// leanings at once, keeps pulling them year after year, and sways what it decides: wars and peace, alliances,
/// expeditions, faith, research and patience.
/// </summary>
public static class Concepts
{
    /// <summary>What a people's ideas do to its decisions, all added up.</summary>
    public class Nature
    {
        /// <summary>Points added to its conquest when it chooses war, peace, or a neighbour's land.</summary>
        public float war;
        /// <summary>Points added to its social life when it chooses to offer or accept an alliance.</summary>
        public float friendship;
        /// <summary>How well it converts others, and how easily it takes another faith (1: as anyone).</summary>
        public float preaching = 1f, conversion = 1f;
        /// <summary>How easily its lands are conquered.</summary>
        public float weakness = 1f;
        /// <summary>The years between its expeditions.</summary>
        public float travelYears = 1f;
        /// <summary>How fast it researches.</summary>
        public float research = 1f;
        /// <summary>Years added to how long its wishes wait for an answer.</summary>
        public int patience;
        /// <summary>True when no age (Dogma, Martial Law...) can forbid them words.</summary>
        public bool unruly;
    }

    public class Concept : Nature
    {
        /// <summary>The technology's name.</summary>
        public string id;
        /// <summary>What it moves when discovered: religion, social, science, conquest.</summary>
        public Vector4 lean;
        /// <summary>What it makes of them, for the messages, the journal and the chronicler ("they ...").</summary>
        public string text;
        /// <summary>What a sentence must be about to lead to it, for the hint ("try to ...").</summary>
        public string clue;
        /// <summary>How they came to it, for the journal.</summary>
        public string origin;
    }

    /// <summary>What a concept keeps moving each century, as a share of its lean.</summary>
    public const float PullPerCentury = 0.3f;
    /// <summary>The yearly pull never takes a leaning under or over these.</summary>
    public static readonly Vector2 PullLimits = new Vector2(25f, 65f);

    public static readonly List<Concept> All = new List<Concept>
    {
        new Concept { id = "nihilism", lean = new Vector4(-8f, -5f, 0f, -3f), war = -5f, friendship = -8f,
            preaching = 0.5f, conversion = 0.6f, weakness = 1.4f, research = 0.8f,
            text = "believe in nothing, defend their lands poorly and see little reason to learn",
            clue = "deny even the gods",
            origin = "They had doubted everything else; now they denied the gods themselves." },
        new Concept { id = "stoicism", lean = new Vector4(3f, 0f, 3f, -5f), war = -8f, weakness = 0.6f, patience = 15,
            text = "bear everything calmly, are slow to anger and hard to conquer",
            clue = "meditate on what the body suffers",
            origin = "They thought long about pain and sickness, and learned to bear them." },
        new Concept { id = "loneliness", lean = new Vector4(3f, -8f, 2f, 0f), friendship = -15f, conversion = 1.5f,
            travelYears = 1.5f,
            text = "keep to themselves, seldom make allies, and cling to any faith that comforts them",
            clue = "let one alone meditate, far from the others, in a cave",
            origin = "Some went away to think alone, and felt how far they were from the others." },
        new Concept { id = "scepticism", lean = new Vector4(-8f, 0f, 7f, 0f), preaching = 0.7f, conversion = 0.4f,
            research = 1.1f,
            text = "doubt everything, and are hard to convert",
            clue = "doubt the old myths",
            origin = "They dared to doubt the myths they were raised on." },
        new Concept { id = "greed", lean = new Vector4(-2f, -6f, 0f, 7f), war = 10f, friendship = -8f, travelYears = 0.8f,
            text = "want what others have, and go to war for it",
            clue = "buy, sell and pile up wealth",
            origin = "They bought and sold until wealth was all they wanted." },
        new Concept { id = "altruism", lean = new Vector4(2f, 8f, 0f, -7f), war = -15f, friendship = 15f,
            text = "care for others, seek allies and shun war",
            clue = "listen to those who are sick",
            origin = "They listened to the sick, and began to care for people they did not know." },
        new Concept { id = "hope", lean = new Vector4(4f, 5f, 0f, -2f), friendship = 8f, patience = 10,
            text = "believe in better days, make friends easily and wait patiently",
            clue = "foresee a remedy",
            origin = "They foresaw a day when every sickness would have its remedy." },
        new Concept { id = "fanaticism", lean = new Vector4(9f, -4f, -6f, 4f), war = 8f, friendship = -5f,
            preaching = 1.5f, conversion = 0.3f,
            text = "will hear of no faith but theirs, and spread it eagerly",
            clue = "obey the gods, and punish those who do not",
            origin = "They made the will of the gods into law, and punished whoever broke it." },
        new Concept { id = "pride", lean = new Vector4(0f, -4f, 0f, 6f), war = 8f, friendship = -8f, conversion = 0.7f,
            weakness = 0.75f, patience = -10,
            text = "bow to no one, take offence quickly and wait for nobody",
            clue = "celebrate their armies",
            origin = "They held feasts for their armies and their victories." },
        new Concept { id = "curiosity", lean = new Vector4(-2f, 2f, 7f, 0f), friendship = 5f, travelYears = 0.6f,
            research = 1.25f,
            text = "want to see and understand everything, travel often and learn fast",
            clue = "research the stars",
            origin = "They measured the stars, and each answer brought another question." },
        new Concept { id = "anarchism", lean = new Vector4(-5f, 4f, 0f, -7f),
            war = -6f, friendship = 5f, weakness = 1.3f, conversion = 0.6f, unruly = true,
            text = "obey no one: no age can forbid them words, but no army stands guard over their lands",
            clue = "deny the crown its power",
            origin = "They asked why anyone should wear a crown, and found no answer." },
        new Concept { id = "humanism", lean = new Vector4(-3f, 5f, 6f, -5f),
            war = -8f, friendship = 8f, research = 1.1f,
            text = "put human life above all else, learn gladly and dislike war",
            clue = "help every human",
            origin = "They had cared for the sick; now they held every human life to be precious." },
        new Concept { id = "hedonism", lean = new Vector4(-3f, 7f, -3f, -2f),
            friendship = 8f, weakness = 1.2f, research = 0.85f, patience = -10,
            text = "live for pleasure, welcome every guest, and leave work and walls for tomorrow",
            clue = "celebrate with dance and music",
            origin = "One feast followed another, until the feast was all they lived for." },
        new Concept { id = "fatalism", lean = new Vector4(6f, -2f, -5f, 0f),
            weakness = 1.15f, conversion = 1.2f, research = 0.85f, patience = 20,
            text = "hold that everything is already written, wait without complaint and seldom try to change things",
            clue = "accept death",
            origin = "They had learned to bear everything, even death, and stopped fighting what was to come." },
        new Concept { id = "nationalism", lean = new Vector4(0f, 3f, -3f, 8f),
            war = 8f, friendship = -10f, weakness = 0.6f, conversion = 0.6f,
            text = "put their homeland before all others, defend it fiercely and distrust strangers",
            clue = "defend their banner",
            origin = "They had been proud of their armies; now each of them would die for the banner." },
        new Concept { id = "nostalgia", lean = new Vector4(5f, 3f, -5f, -1f),
            conversion = 0.6f, research = 0.85f, travelYears = 1.3f,
            text = "look back to better days, hold on to their old faith and care little for new things",
            clue = "remember the old hymns",
            origin = "An old hymn made them weep, and they began to miss the days when it was sung." },
        new Concept { id = "justice", lean = new Vector4(0f, 6f, 3f, -4f),
            war = -8f, friendship = 5f, patience = 10,
            text = "want what is fair, settle quarrels by law and wait for their turn",
            clue = "judge every citizen alike",
            origin = "They decided that the same law should judge the weakest citizen and the strongest." },
    };

    public static Concept Find(string tech)
    {
        return All.Find(c => c.id == tech);
    }

    /// <summary>The concepts a people has discovered.</summary>
    public static List<Concept> Of(JsonParser.Data data)
    {
        List<Concept> known = new List<Concept>();
        if (data.TechnologyTree != null)
            foreach (JsonParser.Technos tech in data.TechnologyTree)
                if (tech.learned && Find(tech.name) is Concept concept)
                    known.Add(concept);
        return known;
    }

    /// <summary>What ideas (and laws) do to a people, all added up.</summary>
    public static Nature Sum(IEnumerable<Nature> natures)
    {
        Nature sum = new Nature();
        foreach (Nature c in natures)
        {
            sum.war += c.war;
            sum.friendship += c.friendship;
            sum.preaching *= c.preaching;
            sum.conversion *= c.conversion;
            sum.weakness *= c.weakness;
            sum.travelYears *= c.travelYears;
            sum.research *= c.research;
            sum.patience += c.patience;
            sum.unruly |= c.unruly;
        }
        return sum;
    }

    /// <summary>For the chronicler: what the concepts make of them, or null.</summary>
    public static string Describe(List<Concept> concepts)
    {
        if (concepts.Count == 0)
            return null;
        List<string> parts = new List<string>();
        foreach (Concept c in concepts)
            parts.Add("Marked by " + c.id + ", they " + c.text + ".");
        return string.Join(" ", parts);
    }
}
