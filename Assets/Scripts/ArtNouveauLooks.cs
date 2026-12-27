using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The looks of a civilisation's window: the parchment and the buttons in the colours of a leaning, tinted by a second
/// one (or by none, when it is the same), more and more ornate from stage 1 to 3 (see SentenceLook). Their borders are those of the plain ones, so nothing moves.
/// </summary>
public static partial class ArtNouveauPainter
{
    /// <summary>The leanings, in the order of the value vectors; also the names of their emblems.</summary>
    private static readonly string[] Leanings = { "religion", "social", "science", "conquest" };

    // Of each leaning: its strong colour (lines, berries, buttons), its leaves, and its parchment.
    private static readonly Color[] Accents = { Hex(0x7A5312), Hex(0x8E4630), Hex(0x1F4A6B), Hex(0x651F29) };
    private static readonly Color[] Leaves = { Hex(0xD9A93C), Hex(0xCB7D5E), Hex(0x6FA3B0), Hex(0x8C5A55) };
    private static readonly Color[] Papers = { Hex(0xF3DB98), Hex(0xEFC9AC), Hex(0xC6D9DA), Hex(0xC2B5AA) };

    public const int LookStages = 3;

    private static readonly Sprite[] LookPanels = new Sprite[16 * LookStages], LookButtons = new Sprite[16 * LookStages];

    private static int LookIndex(int leaning, int second, int stage)
    {
        return (leaning * 4 + second) * LookStages + stage - 1;
    }

    /// <summary>A leaning's colour, tinted by the second one's.</summary>
    private static Color Mix(Color[] colors, int leaning, int second)
    {
        return Color.Lerp(colors[leaning], colors[second], 0.4f);
    }

    /// <summary>The parchment of two leanings (0 to 3) at a stage; the plain one at stage 0.</summary>
    public static Sprite PanelOf(int leaning, int second, int stage)
    {
        if (stage <= 0)
            return Panel;
        int i = LookIndex(leaning, second, stage);
        return LookPanels[i] != null ? LookPanels[i] : LookPanels[i] = MakePanel(leaning, second, stage);
    }

    /// <summary>The button of two leanings (0 to 3) at a stage; the plain one at stage 0.</summary>
    public static Sprite ButtonOf(int leaning, int second, int stage)
    {
        if (stage <= 0)
            return Button;
        int i = LookIndex(leaning, second, stage);
        return LookButtons[i] != null ? LookButtons[i] : LookButtons[i] =
            MakeButton(Color.Lerp(Teal, Mix(Accents, leaning, second), stage / (float)LookStages));
    }

    /// <summary>A parchment panel, plain or in any look.</summary>
    public static bool IsPanel(Sprite sprite)
    {
        return sprite != null && (sprite == _panel || System.Array.IndexOf(LookPanels, sprite) >= 0);
    }

    /// <summary>A button, plain or in any look.</summary>
    public static bool IsButton(Sprite sprite)
    {
        return sprite != null && (sprite == _button || System.Array.IndexOf(LookButtons, sprite) >= 0);
    }

    private static Sprite MakePanel(int leaning, int second, int stage)
    {
        const int size = 256;
        float strength = stage / (float)LookStages;
        Color accent = Mix(Accents, leaning, second), full = Mix(Papers, leaning, second);
        Color paper = Color.Lerp(Parchment, full, strength);
        Color shade = Color.Lerp(ParchmentShade, Shade(full, 0.85f), strength);
        Canvas2D c = new Canvas2D(size, size);
        FillPanel(c, size, paper, shade);
        // The last stage's ornaments are pale: texts are written over them. The second leaning's are at the bottom.
        if (stage >= 3)
            for (int i = 0; i < 4; i++)
                Watermark(c, i < 2 ? leaning : second, i % 2 == 0 ? 12f : size - 12f, i < 2 ? 12f : size - 12f, i % 2 == 0 ? 1f : -1f,
                    i < 2 ? 1f : -1f, new Color(accent.r, accent.g, accent.b, 0.2f));
        EdgePanel(c, size, Color.Lerp(Teal, accent, 0.4f + 0.6f * strength), Leaves[second],
            Color.Lerp(Olive, accent, strength), accent);
        // From the second stage, the leanings' emblems in the two top corners.
        if (stage >= 2)
        {
            foreach (float x in new[] { 24f, size - 24f })
            {
                c.Dot(x, 24f, 13f, Gold);
                int shown = x < size / 2f ? leaning : second;
                c.Dot(x, 24f, 11.4f, Accents[shown]);
                DrawEmblem(c, Leanings[shown], x, 24f, LightGold);
            }
        }
        return c.ToSprite("Art Nouveau panel " + Leanings[leaning] + " " + Leanings[second] + " " + stage, PanelBorder);
    }

    /// <summary>
    /// A leaning's large pale ornament around the corner at (ox, oy), fx and fy pointing inwards: the rays of a
    /// sun, linked rings, the arcs of an instrument, or thorns.
    /// </summary>
    private static void Watermark(Canvas2D c, int leaning, float ox, float oy, float fx, float fy, Color color)
    {
        System.Func<float, float, Vector2> at = (angle, r) =>
            new Vector2(ox + fx * r * Mathf.Cos(angle), oy + fy * r * Mathf.Sin(angle));
        const float quarter = Mathf.PI / 2f;
        switch (leaning)
        {
            case 0:
                for (int i = 0; i < 9; i++)
                {
                    float a = quarter * (i + 0.5f) / 9f;
                    c.Curve(new List<Vector2> { at(a, 32f), at(a, i % 2 == 0 ? 76f : 60f) }, 3f, 0.4f, color);
                }
                break;
            case 1:
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = at(quarter * (i + 0.5f) / 3f, 58f);
                    Ring(c, p.x, p.y, 17f, 2f, color);
                }
                break;
            case 2:
                foreach (float r in new[] { 48f, 72f })
                {
                    List<Vector2> arc = new List<Vector2>();
                    for (int i = 0; i <= 24; i++)
                        arc.Add(at(quarter * i / 24f, r));
                    c.Curve(arc, 1.4f, 1.4f, color);
                }
                for (int i = 1; i < 12; i++)
                {
                    float a = quarter * i / 12f;
                    c.Curve(new List<Vector2> { at(a, i % 3 == 0 ? 56f : 64f), at(a, 71f) }, 1.2f, 1.2f, color);
                }
                break;
            default:
                for (int i = 0; i < 5; i++)
                {
                    float a = quarter * (i + 0.5f) / 5f;
                    c.Curve(new List<Vector2> { at(a - 0.13f, 44f), at(a, 56f), at(a + 0.05f, 76f) }, 7f, 0.2f, color);
                }
                break;
        }
    }
}
