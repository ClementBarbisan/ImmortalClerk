using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The style a civilisation's window takes from the sentences that taught it new words. Each of them counts for the
/// leanings it speaks for (religion, social life, science, conquest), and older ones count less and less. The leaning
/// they speak of most gives its colours and ornaments, the next one tints them and adds its own, and the style gets
/// richer with the discoveries. The counts are saved with the civilisation (JsonParser.Data.wordStyle).
/// </summary>
public class SentenceLook : MonoBehaviour
{
    /// <summary>What is left of the older sentences when a new one teaches a word.</summary>
    private const float Fade = 0.88f;
    /// <summary>The total of the counts for each stage: the first sentence that taught a word, the third, the sixth.</summary>
    private static readonly float[] Levels = { 0.5f, 2.5f, 4.2f };
    /// <summary>How far another leaning must pass the current one to take its place, so the look doesn't flicker.</summary>
    private const float Lead = 0.15f;
    /// <summary>The part of the strongest count from which the next leaning shows too.</summary>
    private const float Mixed = 0.35f;

    private static readonly string[] Names = { "faith", "fellowship", "science", "conquest" };

    public int Leaning { get; private set; }
    /// <summary>The leaning mixed with the first one, or the same when there is none.</summary>
    public int Second { get; private set; }
    public int Stage { get; private set; }

    /// <summary>The style's name, for the announcement of a new one.</summary>
    public string StyleName => Second == Leaning ? Names[Leaning] : Names[Leaning] + " and " + Names[Second];

    /// <summary>What a sentence speaks for: one voice, shared between the leanings it raises.</summary>
    public static Vector4 Voice(Vector4 subject, Vector4 verb, Vector4 obj)
    {
        Vector4 voice = Share(Vector4.Scale(verb + obj, subject));
        // A sentence that only lowers leanings still speaks of what its verb and object are about.
        return voice != Vector4.zero ? voice : Share(verb + obj);
    }

    private static Vector4 Share(Vector4 moved)
    {
        Vector4 raised = Vector4.Max(Vector4.zero, moved);
        float total = raised.x + raised.y + raised.z + raised.w;
        return total > 0f ? raised / total : Vector4.zero;
    }

    /// <summary>The counts after one more sentence.</summary>
    public static Vector4 Add(Vector4 counts, Vector4 voice)
    {
        return voice == Vector4.zero ? counts : counts * Fade + voice;
    }

    /// <summary>Takes the look of these counts. True if it changed.</summary>
    public bool Show(Vector4 counts)
    {
        int leaning = Strongest(counts, -1);
        if (Stage > 0 && counts[leaning] < counts[Leaning] + Lead)
            leaning = Leaning;
        int second = Strongest(counts, leaning);
        if (counts[second] < counts[leaning] * Mixed)
            second = leaning;
        float total = counts.x + counts.y + counts.z + counts.w;
        int stage = 0;
        while (stage < Levels.Length && total >= Levels[stage])
            stage++;
        if (stage == Stage && (stage == 0 || (leaning == Leaning && second == Second)))
            return false;
        Leaning = leaning;
        Second = second;
        Stage = stage;
        // With the default UI there is nothing to repaint.
        if (ArtNouveauTheme.AutoApply)
            Repaint();
        return true;
    }

    private static int Strongest(Vector4 counts, int except)
    {
        int strongest = except == 0 ? 1 : 0;
        for (int i = 0; i < 4; i++)
            if (i != except && counts[i] > counts[strongest])
                strongest = i;
        return strongest;
    }

    /// <summary>What is dressed already; what is made later asks for its sprite below.</summary>
    private void Repaint()
    {
        foreach (Image image in GetComponentsInChildren<Image>(true))
        {
            if (ArtNouveauPainter.IsPanel(image.sprite))
                image.sprite = ArtNouveauPainter.PanelOf(Leaning, Second, Stage);
            else if (ArtNouveauPainter.IsButton(image.sprite))
                image.sprite = ArtNouveauPainter.ButtonOf(Leaning, Second, Stage);
        }
    }

    /// <summary>The parchment for a part of the UI: its civilisation's, or the plain one.</summary>
    public static Sprite PanelFor(Component part)
    {
        SentenceLook look = part.GetComponentInParent<SentenceLook>(true);
        return look != null ? ArtNouveauPainter.PanelOf(look.Leaning, look.Second, look.Stage) : ArtNouveauPainter.Panel;
    }

    /// <summary>The button for a part of the UI: its civilisation's, or the plain one.</summary>
    public static Sprite ButtonFor(Component part)
    {
        SentenceLook look = part.GetComponentInParent<SentenceLook>(true);
        return look != null ? ArtNouveauPainter.ButtonOf(look.Leaning, look.Second, look.Stage) : ArtNouveauPainter.Button;
    }
}
