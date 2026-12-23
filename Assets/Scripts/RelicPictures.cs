using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pictures of the artefacts dug up in old ruins (see Ruins, Relics): one single object each, alone on a plain
/// background of the colour of its people's leaning. The story its people tells of those ruins decorates it, so the
/// same mask bears suns for one and spears for the other; when the story is told again, it is painted again.
/// Until a picture arrives from the generation server, the artefact's small drawing stands in for it.
/// </summary>
public static class RelicPictures
{
    /// <summary>The object itself.</summary>
    private static readonly Dictionary<string, string> Objects = new Dictionary<string, string>
    {
        { "mask", "ancient golden mask of a human face" },
        { "wheel", "ancient bronze wheel with spokes" },
        { "tablet", "ancient rectangular clay tablet" },
        { "bell", "ancient bronze bell with a crack" },
        { "knife", "ancient black stone dagger with a golden handle" },
        { "jar", "ancient round red clay jar with a lid" },
        { "mirror", "ancient round silver hand mirror with a handle" },
        { "flute", "ancient straight wooden flute with a row of finger holes" },
    };

    /// <summary>What decorates it, by leaning, when the storyteller can't say it from the story.</summary>
    private static readonly string[] Motifs = { "a sun and an altar", "dancing people and fruit", "stars and circles", "spears and a lion" };

    /// <summary>The plain background, by leaning.</summary>
    private static readonly string[] Backgrounds = { "golden yellow", "soft green", "pale blue", "dark red" };
    private static readonly Color[] BackgroundColours =
    {
        new Color(0.87f, 0.72f, 0.35f), new Color(0.59f, 0.73f, 0.51f), new Color(0.51f, 0.65f, 0.8f), new Color(0.75f, 0.37f, 0.33f)
    };

    private const string Style = "Hand-painted storybook illustration, dark ink outlines, simplified shapes, bold colours, visible brush strokes.";
    /// <summary>How far the painting moves away from the small drawing: enough to paint it, not to add anything.</summary>
    private const float Freedom = 0.75f;
    /// <summary>Thin objects have no room for pictures, which would stand beside them: one engraving, and less freedom.</summary>
    private const float ThinFreedom = 0.65f;
    private static bool Thin(string artefact) => artefact == "knife" || artefact == "flute";

    private static readonly Dictionary<string, Sprite> Loaded = new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Loaded.Clear();
    }

    /// <summary>The name of a picture, for the journal: the artefact, its ruins, how it is read, and the year
    /// of the story it illustrates.</summary>
    public static string Id(string artefact, string site, int leaning, int told)
    {
        return artefact + "_" + site + "_" + leaning + "_" + told;
    }

    public static string PathOf(string people, string id)
    {
        return Path.Combine(TechImageGenerator.ImageFolder(people), "_relics", id + ".png");
    }

    /// <summary>What to paint: the object alone, decorated with what its people's story names.</summary>
    public static string Prompt(string artefact, int leaning, string motifs)
    {
        if (string.IsNullOrWhiteSpace(motifs))
            motifs = Motifs[leaning];
        return "One single " + Objects[artefact] + (Thin(artefact)
                   ? ", its handle carved with a tiny pattern of " + motifs.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)[0]
                   : ", decorated all over with painted " + motifs) +
               ". The whole object alone in the centre, isolated on a plain empty " + Backgrounds[leaning] + " background. " + Style;
    }

    /// <summary>The first two things the storyteller named, without the ruins' name, which can't be painted.</summary>
    private static string Clean(string motifs, string site)
    {
        if (motifs == null)
            return null;
        List<string> kept = new List<string>();
        foreach (string part in motifs.Split(',', ';'))
        {
            string motif = part.Replace(site, "", StringComparison.OrdinalIgnoreCase).Trim(' ', '.', '\'').ToLowerInvariant();
            if (motif.Length > 2 && kept.Count < 2 && !kept.Contains(motif))
                kept.Add(motif);
        }
        return kept.Count > 0 ? string.Join(" and ", kept) : null;
    }

    /// <summary>The small drawing, enlarged and softened on the background: it keeps the painting to one whole object.</summary>
    private static Sprite Sketch(string artefact, int leaning)
    {
        const int margin = 2, small = 16, size = 256;
        Texture2D drawing = LivingMap.Drawing(artefact).texture;
        Texture2D base16 = new Texture2D(small, small, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < small; y++)
            for (int x = 0; x < small; x++)
            {
                int dx = x - margin, dy = y - margin;
                Color colour = dx >= 0 && dy >= 0 && dx < drawing.width && dy < drawing.height ? drawing.GetPixel(dx, dy) : Color.clear;
                Color mixed = Color.Lerp(BackgroundColours[leaning], colour, colour.a);
                mixed.a = 1f;
                base16.SetPixel(x, y, mixed);
            }
        base16.Apply();
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = base16.GetPixelBilinear(x / (float)size, y / (float)size);
        UnityEngine.Object.Destroy(base16);
        Texture2D sketch = new Texture2D(size, size, TextureFormat.RGBA32, false);
        sketch.SetPixels(pixels);
        sketch.Apply();
        return TechImageLibrary.ToSprite(sketch);
    }

    /// <summary>The picture a people painted, or null when it isn't made yet.</summary>
    public static Sprite Get(string people, string id)
    {
        string path = PathOf(people, id);
        if (Loaded.TryGetValue(path, out Sprite sprite) && sprite != null)
            return sprite;
        if (!File.Exists(path))
            return null;
        Texture2D texture = new Texture2D(2, 2);
        if (!texture.LoadImage(File.ReadAllBytes(path)))
        {
            UnityEngine.Object.Destroy(texture);
            return null;
        }
        return Loaded[path] = TechImageLibrary.ToSprite(texture);
    }

    /// <summary>A new game: its peoples have the same folders as the last one's.</summary>
    public static void Forget(string people)
    {
        string folder = TechImageGenerator.ImageFolder(people);
        foreach (string path in new List<string>(Loaded.Keys))
            if (path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                Loaded.Remove(path);
    }

    /// <summary>Shows it in a card; the small drawing is there until it arrives.</summary>
    public static void Show(Image image, string people, string id)
    {
        string artefact = id.Substring(0, id.IndexOf('_'));
        PictureSlot.Show(image, () => Get(people, id), () => LivingMap.Drawing(artefact));
    }

    /// <summary>Asks for the picture, once: the storyteller says what the story puts on the relic, then it is painted.</summary>
    public static IEnumerator Paint(TechImageGenerator generator, StoryInterpreter teller, StoryInterpreter.Context context,
        string people, string artefact, string id, int leaning, string story)
    {
        string path = PathOf(people, id), name = Ruins.Find(artefact)?.name, label = name + " of " + context.civilisation;
        if (name == null || !generator.enabled || PendingPictures.IsPending(path) || Get(people, id) != null)
            yield break;
        PendingPictures.Begin(path);
        string motifs = null;
        if (teller.enabled)
            yield return teller.DescribeRelic(context, name, Ruins.Find(artefact).meaning[leaning], story, text => motifs = Clean(text, id.Split('_')[1]));
        string prompt = Prompt(artefact, leaning, motifs);
        Debug.Log("[Relics] Painting " + label + ": " + prompt);
        Sprite sketch = Sketch(artefact, leaning);
        yield return generator.Generate(label, prompt, new List<Sprite> { sketch }, path,
            texture => Loaded[path] = TechImageLibrary.ToSprite(texture), default, Thin(artefact) ? ThinFreedom : Freedom);
        UnityEngine.Object.Destroy(sketch.texture);
        UnityEngine.Object.Destroy(sketch);
        PendingPictures.End(path);
    }
}
