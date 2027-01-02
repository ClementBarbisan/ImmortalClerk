using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// The pictures the civilisations make of themselves: the one building that holds all they know. What they know best
/// (Mind) shows on it, and their strongest leaning makes it a temple, a hall, an observatory or a fortress. Each is
/// painted over the one before, so they keep building on what they learned first. Painted by the generation server;
/// kept with the civilisation's pictures.
/// </summary>
public static class SelfPortraits
{
    /// <summary>How far a picture may move away from the one before (0: the same, 1: another building), and the first
    /// one from the plain house it starts from.</summary>
    private const float Change = 0.72f, FirstChange = 0.75f;

    /// <summary>Seconds before asking again for a picture that couldn't be made, one per new try.</summary>
    private static readonly float[] Retries = { 15f, 60f, 180f, 600f };

    private static readonly string[] Kinds = { "temple", "village hall", "observatory", "fortress" };
    private static readonly string[] Lights = { "golden", "green", "blue", "red" };
    private static readonly Color[] Skies =
    {
        new Color(0.93f, 0.84f, 0.63f), new Color(0.75f, 0.82f, 0.63f), new Color(0.67f, 0.76f, 0.84f),
        new Color(0.8f, 0.59f, 0.51f)
    };

    /// <summary>How each art's people build (ArtCultures ids).</summary>
    private static readonly Dictionary<string, string> Architectures = new Dictionary<string, string>
    {
        { "maya", "Maya stepped stone" }, { "inca", "Inca stone" }, { "egypt", "ancient Egyptian sandstone" },
        { "greek", "ancient Greek marble" }, { "india", "Indian carved red stone" }, { "china", "Chinese pagoda" },
        { "japan", "Japanese wooden" }, { "persia", "Persian blue-tiled" }, { "celtic", "Celtic round stone and timber" },
        { "benin", "West African red clay" }
    };

    private static readonly Dictionary<string, Sprite> Loaded = new Dictionary<string, Sprite>();

    public static string PathOf(string people, int year)
    {
        return Path.Combine(TechImageGenerator.ImageFolder(people), "_self", year + ".png");
    }

    /// <summary>The building of a year, or null while there is none.</summary>
    public static Sprite Get(string people, int year)
    {
        string path = PathOf(people, year);
        if (Loaded.TryGetValue(path, out Sprite sprite) && sprite != null)
            return sprite;
        sprite = UiKit.LoadSprite(path);
        if (sprite != null)
            Loaded[path] = sprite;
        return sprite;
    }

    /// <summary>A new game: its peoples have the same folders as the last one's.</summary>
    public static void Forget(string people)
    {
        string folder = TechImageGenerator.ImageFolder(people) + Path.DirectorySeparatorChar;
        foreach (string path in new List<string>(Loaded.Keys))
            if (path.StartsWith(folder, StringComparison.Ordinal))
                Loaded.Remove(path);
    }

    /// <summary>What to paint: what they know best comes first, as the model listens most to what comes first.</summary>
    private static string Prompt(string building, List<string> themes, int leaning)
    {
        List<string> parts = new List<string>();
        foreach (string theme in themes)
            if (parts.Count < 2 && Mind.Builds(theme) != null)
                parts.Add(Mind.Builds(theme));
        string on = parts.Count > 0 ? string.Join(", and ", parts) + ", on one single " : "One single ";
        return char.ToUpperInvariant(on[0]) + on.Substring(1) + building + ". Exterior, the whole building stands alone on a plain pale " +
               Lights[leaning] + " background, stylised painting, bold simple shapes, no text.";
    }

    /// <summary>A plain house on plain ground: what the first building is painted over, so that it is seen whole.</summary>
    private static Sprite PlainHouse(int leaning)
    {
        const int size = 256;
        Color sky = Skies[leaning], ground = sky * 0.8f, wall = new Color(0.59f, 0.49f, 0.39f),
            roof = new Color(0.43f, 0.31f, 0.25f), door = new Color(0.24f, 0.18f, 0.16f);
        ground.a = 1f;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int side = Mathf.Abs(x - 128);
                pixels[y * size + x] = side < 16 && y >= 44 && y < 96 ? door
                    : side < 62 && y >= 44 && y < 146 ? wall
                    : y >= 146 && y < 208 && side < (208 - y) * 76 / 62 ? roof
                    : y < 50 ? ground : sky;
            }
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }

    /// <summary>Paints a building, over the one before when there is one.</summary>
    public static IEnumerator Paint(TechImageGenerator generator, string people, string name, string culture,
        JsonParser.Portrait portrait, JsonParser.Portrait before)
    {
        string path = PathOf(people, portrait.year);
        if (generator == null || !generator.enabled || PendingPictures.IsPending(path) || Get(people, portrait.year) != null)
            yield break;
        PendingPictures.Begin(path);
        // The one before may still be on its way.
        float giveUp = Time.realtimeSinceStartup + 60f;
        while (before != null && PendingPictures.IsPending(PathOf(people, before.year)) && Time.realtimeSinceStartup < giveUp)
            yield return null;
        List<Sprite> parents = new List<Sprite>();
        Sprite last = before != null ? Get(people, before.year) : null;
        if (last != null)
            parents.Add(last);
        Sprite house = last == null ? PlainHouse(portrait.leaning) : null;
        if (house != null)
            parents.Add(house);
        string prompt = Prompt((Architectures.TryGetValue(culture ?? "", out string built) ? built + " " : "") + Kinds[portrait.leaning],
            portrait.themes, portrait.leaning);
        Debug.Log("[Self] " + name + ", year " + portrait.year + ": " + prompt);
        yield return generator.Generate("the house of " + name, prompt, parents, path,
            texture => Loaded[path] = TechImageLibrary.ToSprite(texture), default, last != null ? Change : FirstChange);
        if (house != null)
        {
            UnityEngine.Object.Destroy(house.texture);
            UnityEngine.Object.Destroy(house);
        }
        PendingPictures.End(path);
    }

    /// <summary>Paints a building, and asks again a few times when it can't be made (the server was down, refused or
    /// was too busy). Takes up to a quarter of an hour: not for what waits for the picture.</summary>
    public static IEnumerator PaintWithRetries(TechImageGenerator generator, string people, string name, string culture,
        JsonParser.Portrait portrait, JsonParser.Portrait before)
    {
        for (int i = 0; ; i++)
        {
            yield return Paint(generator, people, name, culture, portrait, before);
            if (generator == null || !generator.enabled || i >= Retries.Length || Get(people, portrait.year) != null)
                yield break;
            Debug.Log("[Self] " + name + ", year " + portrait.year + ": no picture, asking again in " + Retries[i] + " s.");
            yield return new WaitForSecondsRealtime(Retries[i]);
        }
    }

    public static string ClerkPath => Path.Combine(TechImageGenerator.ImageFolder("_clerk"), "mirror.png");

    /// <summary>The clerk's own house: made from the words the player said, over the houses of those who heard them.</summary>
    public static IEnumerator PaintClerk(TechImageGenerator generator, List<string> themes, int leaning,
        List<Sprite> houses, Action<Sprite> onDone)
    {
        if (generator == null || !generator.enabled)
        {
            PendingPictures.End(ClerkPath);
            yield break;
        }
        string prompt = Prompt("tall crooked old scribe's tower", themes, leaning);
        Debug.Log("[Self] The clerk: " + prompt);
        yield return generator.Generate("the clerk's house", prompt, houses, ClerkPath,
            texture => onDone(TechImageLibrary.ToSprite(texture)), default, 0.75f);
        PendingPictures.End(ClerkPath);
    }
}
