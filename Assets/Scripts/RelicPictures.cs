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
/// It is painted in the style of the game's other pictures, over the one that comes with the game
/// (Resources/SharedPictures/Relics), which stands in for it until it arrives from the generation server.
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
        { "flute", "ancient straight wooden flute with a row of round finger holes" },
        { "dodeca", "mysterious ancient hollow bronze dodecahedron with a round hole in each face" },
        { "hum", "mysterious ancient smooth standing stone carved with concentric rings" },
        { "box", "mysterious ancient sealed stone cube without any lid, covered in fine geometric grooves" },
        { "disc", "mysterious ancient round black stone disc pierced with many small holes" },
        { "knot", "mysterious ancient bronze interlaced endless knot sculpture" },
        { "egg", "mysterious ancient large stone egg with a thin glowing crack" },
        { "eye", "mysterious ancient glass eye in a bronze socket" },
        { "spiral", "mysterious ancient bronze triskelion, a spiral with three curling arms" },
        { "ring", "mysterious ancient large thick metal ring covered in strange notches" },
        { "stairs", "mysterious ancient miniature stone staircase that leads nowhere" },
        { "hand", "mysterious ancient open bronze hand sculpture" },
        { "smoke", "mysterious ancient sealed glass bottle filled with dark swirling smoke" },
    };

    /// <summary>What decorates it, by leaning, when the storyteller can't say it from the story.</summary>
    private static readonly string[] Motifs = { "a sun and an altar", "dancing people and fruit", "stars and circles", "spears and a lion" };

    /// <summary>The plain background, by leaning.</summary>
    private static readonly string[] Backgrounds = { "dark ochre", "dark olive green", "slate blue", "dark brick red" };

    /// <summary>How far the painting moves away from the one that comes with the game: enough for the story's motifs.</summary>
    private const float Freedom = 0.5f;
    /// <summary>The game's style, in old, quiet colours, with light and shadow on the object.</summary>
    private static string Aged(string style) => style.Replace("bold colours", "muted earthy colours, soft light from the left and deep shadows");
    /// <summary>Thin objects lose their shape sooner.</summary>
    private static float FreedomOf(string artefact) => artefact == "flute" ? 0.35f : Freedom;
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
    public static string Prompt(string artefact, int leaning, string motifs, string style)
    {
        if (string.IsNullOrWhiteSpace(motifs))
            motifs = Motifs[leaning];
        return "One single " + Objects[artefact] + (Thin(artefact)
                   ? ", carved with " + motifs.Split(new[] { " and " }, StringSplitOptions.RemoveEmptyEntries)[0]
                   : ", decorated with " + motifs + " painted on it") +
               ", large in the centre, nothing else, on a plain " + Backgrounds[leaning] + " background. Style: " + Aged(style) + ".";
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

    /// <summary>The artefact's picture that comes with the game, in the colours of a leaning.</summary>
    public static Sprite BuiltIn(string artefact, int leaning)
    {
        return Resources.Load<Sprite>("SharedPictures/Relics/" + artefact + "_" + leaning);
    }

    /// <summary>The same, for a picture's name.</summary>
    public static Sprite BuiltIn(string id)
    {
        string[] parts = id.Split('_');
        return BuiltIn(parts[0], int.Parse(parts[parts.Length - 2]));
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

    /// <summary>Shows it in a card; the one that comes with the game is there until it arrives.</summary>
    public static void Show(Image image, string people, string id)
    {
        PictureSlot.Show(image, () => Get(people, id), () => BuiltIn(id));
    }

    /// <summary>Asks for the picture, once: the storyteller says what the story puts on the relic, then it is painted.
    /// It also says what its people thinks it is (onSaid, null if that is written already).</summary>
    public static IEnumerator Paint(TechImageGenerator generator, StoryInterpreter teller, StoryInterpreter.Context context,
        string people, string artefact, string id, int leaning, string story, List<string> discoveries,
        string belief, Action<string> onSaid)
    {
        string path = PathOf(people, id), name = Ruins.Find(artefact)?.name, label = name + " of " + context.civilisation;
        bool paint = generator.enabled && Get(people, id) == null;
        if (name == null || PendingPictures.IsPending(path) || (!paint && (onSaid == null || !teller.enabled)))
            yield break;
        PendingPictures.Begin(path);
        string motifs = null;
        if (teller.enabled)
            yield return teller.DescribeRelic(context, name, belief, story, discoveries, (text, said) =>
            {
                motifs = Clean(text, id.Split('_')[1]);
                if (said != null)
                    onSaid?.Invoke(said);
            });
        if (!paint)
        {
            PendingPictures.End(path);
            yield break;
        }
        string prompt = Prompt(artefact, leaning, motifs, generator.styleDescription);
        Debug.Log("[Relics] Painting " + label + ": " + prompt);
        yield return generator.Generate(label, prompt, new List<Sprite> { BuiltIn(artefact, leaning) }, path,
            texture => Loaded[path] = TechImageLibrary.ToSprite(texture), default, FreedomOf(artefact));
        PendingPictures.End(path);
    }
}
