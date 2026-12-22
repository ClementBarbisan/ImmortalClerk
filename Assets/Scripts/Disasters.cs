using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Disasters and wonders that strike a civilisation now and then. A category it has discovered protects it
/// from a disaster (irrigation against drought, medicine against plague...); unprotected, it loses a land,
/// its research slows and its leanings move, and it asks the player for help.
/// </summary>
public static class Disasters
{
    public class Disaster
    {
        public string id;
        public string title;
        /// <summary>What happens to them when nothing protects them.</summary>
        public string struck;
        /// <summary>What happens when a category they know protects them ({0} is that category).</summary>
        public string spared;
        /// <summary>Any of these categories, discovered, protects them.</summary>
        public string[] protectors = new string[0];
        /// <summary>How their leanings move (religion, social, science, conquest), struck or spared.</summary>
        public Vector4 struckShift;
        public Vector4 sparedShift;
        /// <summary>Struck, they lose a land (back to the wild), and their research takes this many more years.</summary>
        public bool losesLand;
        public int delayYears;
        /// <summary>The wish they make when struck (Wishes id), if any.</summary>
        public string wish;
        /// <summary>A wonder does no harm: it is only struck or spared in how they read it.</summary>
        public bool wonder;
    }

    public static readonly List<Disaster> All = new List<Disaster>
    {
        new Disaster
        {
            id = "drought", title = "The Great Drought",
            struck = "The rains did not come. Fields turned to dust and a land was abandoned.",
            spared = "The rains did not come, but their {0} kept the fields green.",
            protectors = new[] { "irrigation" },
            struckShift = new Vector4(4f, -4f, 0f, 2f), sparedShift = new Vector4(0f, 2f, 2f, 0f),
            losesLand = true, delayYears = 5, wish = "hunger"
        },
        new Disaster
        {
            id = "plague", title = "The Plague",
            struck = "A sickness swept through the towns. Many died, and a land was left empty.",
            spared = "A sickness came, but their {0} stopped it before it spread.",
            protectors = new[] { "medicine", "biology" },
            struckShift = new Vector4(5f, -6f, 0f, 0f), sparedShift = new Vector4(0f, 0f, 3f, 0f),
            losesLand = true, delayYears = 6, wish = "sickness"
        },
        new Disaster
        {
            id = "flood", title = "The Flood",
            struck = "The rivers burst their banks and swept a land away.",
            spared = "The rivers rose, but their {0} held the water back.",
            protectors = new[] { "irrigation", "architecture" },
            struckShift = new Vector4(3f, -2f, 0f, 0f), sparedShift = new Vector4(0f, 1f, 2f, 0f),
            losesLand = true, delayYears = 4, wish = "legacy"
        },
        new Disaster
        {
            id = "famine", title = "The Famine",
            struck = "The harvests failed year after year, and the hungry turned on each other.",
            spared = "The harvests failed, but their {0} fed everyone.",
            protectors = new[] { "herding", "cooking" },
            struckShift = new Vector4(0f, -5f, 0f, 4f), sparedShift = new Vector4(0f, 2f, 0f, 0f),
            losesLand = false, delayYears = 5, wish = "hunger"
        },
        new Disaster
        {
            id = "earthquake", title = "The Earthquake",
            struck = "The ground shook and their cities fell. They prayed among the ruins.",
            spared = "The ground shook, but their {0} stood firm.",
            protectors = new[] { "architecture" },
            struckShift = new Vector4(6f, 0f, -2f, 0f), sparedShift = new Vector4(0f, 0f, 2f, 0f),
            losesLand = true, delayYears = 4, wish = "gods"
        },
        new Disaster
        {
            id = "storm", title = "The Great Storm",
            struck = "A storm wrecked their boats and their coasts; they no longer dared to sail.",
            spared = "A great storm came, but their {0} read the skies and the ships stayed in port.",
            protectors = new[] { "cartography", "astronomy" },
            struckShift = new Vector4(3f, 0f, 0f, -3f), sparedShift = new Vector4(0f, 0f, 2f, 0f),
            losesLand = false, delayYears = 3, wish = "sea"
        },
        new Disaster
        {
            id = "comet", title = "The Comet", wonder = true,
            struck = "A burning star crossed the sky. They saw it as a sign from the gods.",
            spared = "A burning star crossed the sky, and their {0} had foretold it to the day.",
            protectors = new[] { "astronomy", "calendar" },
            struckShift = new Vector4(6f, 0f, 0f, 0f), sparedShift = new Vector4(0f, 0f, 5f, 0f)
        },
        new Disaster
        {
            id = "harvest", title = "The Golden Harvest", wonder = true,
            struck = "The harvest was the richest anyone remembered, and they feasted for a season.",
            spared = "The harvest was the richest anyone remembered, and their {0} filled the stores for years.",
            protectors = new[] { "irrigation", "money" },
            struckShift = new Vector4(0f, 5f, 0f, 0f), sparedShift = new Vector4(0f, 4f, 0f, 2f)
        },
    };

    /// <summary>The first protecting category the civilisation has discovered, or null.</summary>
    public static string Protector(Disaster disaster, JsonParser.Data data)
    {
        foreach (string name in disaster.protectors)
        {
            JsonParser.Technos tech = data.TechnologyTree.Find(x => x.name == name);
            if (tech != null && tech.learned)
                return name;
        }
        return null;
    }
}
