using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// The art of real civilisations: each people of the game paints in the manner of one of them. The first words' and
/// technologies' pictures come with the game in every manner (Resources/SharedPictures/Cultures), and what is learned
/// later is painted by the generation server in the same one (Dress).
/// </summary>
public static class ArtCultures
{
    public class Culture
    {
        /// <summary>Its folder in Resources/SharedPictures/Cultures, and its name in the saves: never change it.</summary>
        public string id;
        /// <summary>What kind of picture it is, first in the prompt: the model listens most to what comes first.</summary>
        public string art;
        /// <summary>How it looks.</summary>
        public string look;
        /// <summary>The lands it suits.</summary>
        public BiomeMap.Biome[] lands;
    }

    public static readonly Culture[] All =
    {
        new Culture
        {
            id = "maya",
            art = "Ancient Maya mural painting from Mexico",
            look = "feather headdresses, thick black outlines, flat red ochre, jade green and Maya blue on cream plaster, stepped border",
            lands = new[] { BiomeMap.Biome.Jungle, BiomeMap.Biome.Swamp }
        },
        new Culture
        {
            id = "inca",
            art = "Peruvian Andean folk painting of the ancient Inca world",
            look = "clear simple drawn figure with thick outlines, colourful striped wool clothes, bright red, gold yellow and brown, plain background, thin stepped Andean border around the edge",
            lands = new[] { BiomeMap.Biome.Mountains, BiomeMap.Biome.SnowPeaks, BiomeMap.Biome.Hills }
        },
        new Culture
        {
            id = "egypt",
            art = "Ancient Egyptian tomb wall painting",
            look = "flat figures in profile, linen white, lapis blue, ochre and gold on pale sandstone plaster",
            lands = new[] { BiomeMap.Biome.Desert }
        },
        new Culture
        {
            id = "greek",
            art = "Ancient Greek black-figure vase painting",
            look = "black silhouettes with fine incised lines on orange terracotta, meander key border",
            lands = new[] { BiomeMap.Biome.Beach, BiomeMap.Biome.Hills }
        },
        new Culture
        {
            id = "india",
            art = "Indian Rajput miniature painting",
            look = "rich saffron, crimson and deep green, fine outlines, ornate gold floral border, Hindu temple art",
            lands = new[] { BiomeMap.Biome.Jungle, BiomeMap.Biome.Savanna }
        },
        new Culture
        {
            id = "china",
            art = "Traditional Chinese brush painting on silk",
            look = "flowing brush strokes, black ink with jade green and vermilion touches, misty pale background",
            lands = new[] { BiomeMap.Biome.Forest, BiomeMap.Biome.Hills, BiomeMap.Biome.Grassland }
        },
        new Culture
        {
            id = "japan",
            art = "Japanese ukiyo-e woodblock print",
            look = "bold flowing outlines, flat areas of indigo, cream and vermilion, washi paper",
            lands = new[] { BiomeMap.Biome.Forest, BiomeMap.Biome.Beach }
        },
        new Culture
        {
            id = "persia",
            art = "Persian miniature painting",
            look = "delicate figures, turquoise, lapis blue and gold, arabesque flower border",
            lands = new[] { BiomeMap.Biome.Desert, BiomeMap.Biome.Grassland }
        },
        new Culture
        {
            id = "celtic",
            art = "Celtic illuminated manuscript painting",
            look = "interlaced knotwork border, spirals, deep green, red and gold on vellum",
            lands = new[] { BiomeMap.Biome.Grassland, BiomeMap.Biome.Taiga, BiomeMap.Biome.Tundra, BiomeMap.Biome.Forest }
        },
        new Culture
        {
            id = "benin",
            art = "West African folk painting from Benin",
            look = "clear simple drawn figure with thick black outlines, warm orange, ochre, indigo and white, plain ochre background, thin zigzag border around the edge",
            lands = new[] { BiomeMap.Biome.Savanna }
        },
    };

    public static Culture Find(string id) => Array.Find(All, c => c.id == id);

    /// <summary>
    /// An art for a people, by its land when it can, and one that no other people has while there are some left.
    /// The same world always gives the same ones.
    /// </summary>
    public static string Choose(BiomeMap.Biome land, ICollection<string> taken, System.Random random)
    {
        List<Culture> free = new List<Culture>(Array.FindAll(All, c => !taken.Contains(c.id)));
        if (free.Count == 0)
            free.AddRange(All);
        List<Culture> suited = free.FindAll(c => Array.IndexOf(c.lands, land) >= 0);
        List<Culture> from = suited.Count > 0 ? suited : free;
        return from[random.Next(from.Count)].id;
    }

    private static readonly Regex StylePart = new Regex(@"\s*Style: .*$", RegexOptions.Singleline);
    private static readonly Regex Opening = new Regex(@"^A stylised painting (of|showing) ", RegexOptions.IgnoreCase);

    /// <summary>A picture's prompt in the manner of a culture, in place of the game's own style.</summary>
    public static string Dress(string id, string prompt)
    {
        Culture culture = Find(id);
        if (culture == null || string.IsNullOrEmpty(prompt))
            return prompt;
        string scene = Opening.Replace(StylePart.Replace(prompt, ""), "").Trim();
        return culture.art + " of " + char.ToLowerInvariant(scene[0]) + scene.Substring(1) + " " + culture.look +
               ". One clear simple subject, no text or letters.";
    }

    /// <summary>The pictures that come with the game, or null.</summary>
    public static Sprite Word(string id, string word) => Load(id, "Words/" + word);
    public static Sprite Tech(string id, string tech) => Load(id, "Techs/" + tech);

    private static Sprite Load(string id, string name)
    {
        return string.IsNullOrEmpty(id) ? null : Resources.Load<Sprite>("SharedPictures/Cultures/" + id + "/" + name);
    }
}
