using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paints the Art Nouveau UI sprites in code (no image files): parchment panels with gold whiplash
/// corners, leaves and berries, teal buttons edged in gold, gilded frames for pictures and the screen.
/// Every sprite is 9-sliced, so its corners keep their shape at any size.
/// </summary>
public static partial class ArtNouveauPainter
{
    // Palette: parchment and ivory, peacock teal, sage and olive, antique gold, terracotta, ink.
    public static readonly Color Ivory = Hex(0xEFE6CF);
    public static readonly Color Parchment = Hex(0xE8DCBE);
    public static readonly Color ParchmentShade = Hex(0xD9C79A);
    public static readonly Color Gold = Hex(0xB8902F);
    public static readonly Color LightGold = Hex(0xDEBA5C);
    public static readonly Color Teal = Hex(0x1F4E4A);
    public static readonly Color DeepTeal = Hex(0x143432);
    public static readonly Color Sage = Hex(0x8FA67A);
    public static readonly Color Olive = Hex(0x5E6B3A);
    public static readonly Color Terracotta = Hex(0xB5654A);
    public static readonly Color Wine = Hex(0x7A2E34);
    public static readonly Color Ink = Hex(0x3B2A1E);

    private static Sprite _panel, _button, _frame, _screenFrame, _bar;

    /// <summary>
    /// Texture pixels per design pixel. The canvas is designed for 720 pixels high and enlarged on bigger
    /// screens, so the ornaments are painted with enough pixels to stay sharp there (2 to 4).
    /// </summary>
    public static float Resolution => Mathf.Clamp(Mathf.Ceil(Screen.height / 720f * 1.5f), 2f, 4f);

    public static Sprite Panel => _panel != null ? _panel : _panel = MakePanel();
    public static Sprite Button => _button != null ? _button : _button = MakeButton(Teal);
    public static Sprite Frame => _frame != null ? _frame : _frame = MakeFrame(128, 46, 2.4f, false, 0f);
    public static Sprite ScreenFrame => _screenFrame != null ? _screenFrame : _screenFrame = MakeFrame(256, 96, 3.4f, true, 0.35f);
    public static Sprite Bar => _bar != null ? _bar : _bar = MakeBar();

    private static Sprite _blankPicture, _noPicture, _loadingWreath;

    /// <summary>The parchment a picture will be painted on (not an own sprite for the theme: it gets a frame).</summary>
    public static Sprite BlankPicture => _blankPicture != null ? _blankPicture : _blankPicture = MakeBlankPicture(false);
    /// <summary>The same with a pale flower, for a picture that can't be made.</summary>
    public static Sprite NoPicture => _noPicture != null ? _noPicture : _noPicture = MakeBlankPicture(true);
    /// <summary>A ring of leaves fading one after the other: turning, it says a picture is being made.</summary>
    public static Sprite LoadingWreath => _loadingWreath != null ? _loadingWreath : _loadingWreath = MakeLoadingWreath();

    private static Sprite MakeBlankPicture(bool flower)
    {
        const int size = 96;
        Canvas2D c = new Canvas2D(size, size);
        c.FillRoundRect(0, 0, size, size, 6, (u, v) => Color.Lerp(Parchment, ParchmentShade,
            1.6f * ((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f))));
        if (flower)
        {
            Color petal = new Color(Gold.r, Gold.g, Gold.b, 0.4f);
            for (int i = 0; i < 5; i++)
            {
                float a = -Mathf.PI / 2f + i * 2f * Mathf.PI / 5f;
                c.Leaf(48f + 12f * Mathf.Cos(a), 48f + 12f * Mathf.Sin(a), a, 21f, 10f, petal);
            }
            c.Dot(48f, 48f, 4f, new Color(Terracotta.r, Terracotta.g, Terracotta.b, 0.5f));
        }
        return c.ToSprite("Art Nouveau " + (flower ? "no picture" : "blank picture"), 0);
    }

    private static Sprite MakeLoadingWreath()
    {
        const int size = 64, leaves = 9;
        Canvas2D c = new Canvas2D(size, size);
        for (int i = 0; i < leaves; i++)
        {
            float a = i * 2f * Mathf.PI / leaves, strength = (i + 1f) / leaves;
            Color colour = i == leaves - 1 ? Terracotta : Color.Lerp(LightGold, Gold, strength);
            colour.a = Mathf.Lerp(0.15f, 1f, strength);
            c.Leaf(32f + 22f * Mathf.Cos(a), 32f + 22f * Mathf.Sin(a), a + Mathf.PI * 0.36f, 16f, 7f, colour);
        }
        return c.ToSprite("Art Nouveau loading wreath", 0);
    }

    private static Sprite _tube, _liquid, _gauge, _toast, _paperToast;

    /// <summary>A notification's background: deep teal edged in gold, with small curls at its ends.</summary>
    public static Sprite Toast => _toast != null ? _toast : _toast = MakeToast(
        new Color(DeepTeal.r, DeepTeal.g, DeepTeal.b, 0.92f));
    /// <summary>The same in ivory, for dark text.</summary>
    public static Sprite PaperToast => _paperToast != null ? _paperToast : _paperToast = MakeToast(Ivory);

    private static Sprite MakeToast(Color fill)
    {
        const int w = 64, h = 32;
        Canvas2D c = new Canvas2D(w, h);
        c.FillRoundRect(1, 1, w - 1, h - 1, 9, (u, v) => Shade(fill,
            fill.grayscale > 0.5f ? 0.92f + 0.08f * v : 0.9f + 0.25f * (1f - v)));
        c.StrokeRoundRect(1.5f, 1.5f, w - 1.5f, h - 1.5f, 8.5f, 1.6f, Gold);
        c.StrokeRoundRect(4.5f, 4.5f, w - 4.5f, h - 4.5f, 5.5f, 0.6f, new Color(LightGold.r, LightGold.g, LightGold.b, 0.5f));
        return c.ToSprite("Art Nouveau toast", 12);
    }
    private static readonly Dictionary<string, Sprite> Emblems = new Dictionary<string, Sprite>();

    /// <summary>The glass of a gauge (white: tinted by the Image colour).</summary>
    public static Sprite Tube => _tube != null ? _tube : _tube = MakeTube(false);
    /// <summary>The liquid filling a gauge, rounded like a glass cylinder (white: tinted by the Image colour).</summary>
    public static Sprite Liquid => _liquid != null ? _liquid : _liquid = MakeTube(true);
    /// <summary>A gauge's gold frame: a bud on top, the tube's rim, a collar and a medallion bulb below.</summary>
    public static Sprite GaugeFrame => _gauge != null ? _gauge : _gauge = MakeGaugeFrame();

    /// <summary>
    /// The emblem drawn in a gauge's medallion: "religion" (a sun), "social" (linked rings),
    /// "science" (a compass star), "conquest" (crossed swords), "trust" (scales), else a flower.
    /// </summary>
    public static Sprite Emblem(string kind)
    {
        if (Emblems.TryGetValue(kind, out Sprite sprite) && sprite != null)
            return sprite;
        return Emblems[kind] = MakeEmblem(kind);
    }

    private static readonly Sprite[] SpeedIcons = new Sprite[4];

    /// <summary>The speed buttons' logos, white: 0 the pause's two bars, 1 to 3 that many arrows.</summary>
    public static Sprite SpeedIcon(int arrows)
    {
        arrows = Mathf.Clamp(arrows, 0, 3);
        if (SpeedIcons[arrows] != null)
            return SpeedIcons[arrows];
        const int w = 32, h = 16;
        Canvas2D c = new Canvas2D(w, h);
        if (arrows == 0)
        {
            c.FillRoundRect(10f, 2f, 14.5f, 14f, 1f, (u, v) => Color.white);
            c.FillRoundRect(17.5f, 2f, 22f, 14f, 1f, (u, v) => Color.white);
        }
        const float wide = 9f;
        for (int i = 0; i < arrows; i++)
        {
            float x = (w - arrows * wide) / 2f + i * wide;
            c.Arrow(x, 2.5f, x + wide, 13.5f, Color.white);
        }
        return SpeedIcons[arrows] = c.ToSprite("Art Nouveau speed " + arrows, 0);
    }

    public static bool IsOwnSprite(Sprite sprite)
    {
        return sprite != null && (IsPanel(sprite) || IsButton(sprite) || sprite == _frame ||
                                  sprite == _screenFrame || sprite == _bar || sprite == _tube ||
                                  sprite == _liquid || sprite == _gauge || sprite == _toast || sprite == _paperToast ||
                                  Emblems.ContainsValue(sprite));
    }

    /// <summary>The colour made lighter or darker, keeping its alpha.</summary>
    private static Color Shade(Color color, float factor)
    {
        return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
    }

    private static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }

    // ---------------------------------------------------------------- Sprites

    private static Sprite MakePanel()
    {
        const int size = 256;
        Canvas2D c = new Canvas2D(size, size);
        FillPanel(c, size, Parchment, ParchmentShade);
        EdgePanel(c, size, Teal, Sage, Olive, Terracotta);
        return c.ToSprite("Art Nouveau panel", PanelBorder);
    }

    private const int PanelBorder = 92;

    private static void FillPanel(Canvas2D c, int size, Color paper, Color shade)
    {
        c.FillRoundRect(3, 3, size - 3, size - 3, 26, (u, v) =>
        {
            Color baseColor = Color.Lerp(paper, shade, 0.25f * (0.5f + 0.5f * v));
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            return Shade(baseColor, 0.9f + 0.1f * Mathf.Min(1f, edge * 6f));
        });
    }

    /// <summary>A panel's gold edge, inner line and corners, with their leaves and berries.</summary>
    private static void EdgePanel(Canvas2D c, int size, Color line, Color leaves, Color middleLeaf, Color berries)
    {
        c.StrokeRoundRect(4, 4, size - 4, size - 4, 24, 4f, Gold);
        c.StrokeRoundRect(12, 12, size - 12, size - 12, 17, 1.6f, line);
        CornerMotifs(c, size, size, 8, 80f, Gold, 3.2f, true, leaves, middleLeaf, berries);
    }

    private static Sprite MakeButton(Color fill)
    {
        const int w = 160, h = 64;
        Canvas2D c = new Canvas2D(w, h);
        c.FillRoundRect(2, 2, w - 2, h - 2, h / 2f - 4, (u, v) => Shade(fill, 0.85f + 0.3f * (1f - v)));
        c.StrokeRoundRect(3, 3, w - 3, h - 3, h / 2f - 5, 3f, LightGold);
        c.StrokeRoundRect(8, 8, w - 8, h - 8, h / 2f - 10, 1.2f, new Color(LightGold.r, LightGold.g, LightGold.b, 0.55f));
        c.Curve(Spiral(20, h / 2f, 7, 1.5f, Mathf.PI, 1.1f, 1), 2.2f, 1f, LightGold);
        c.Curve(Spiral(w - 20, h / 2f, 7, 1.5f, 0f, 1.1f, -1), 2.2f, 1f, LightGold);
        return c.ToSprite("Art Nouveau button", 30);
    }

    /// <summary>A gilded frame with a transparent centre, for pictures (and, larger, for the whole screen).</summary>
    private static Sprite MakeFrame(int size, float corner, float lineWidth, bool flowers, float shadow)
    {
        Canvas2D c = new Canvas2D(size, size);
        if (shadow > 0f)
        {
            // A soft dark rim that fades inwards, so the frame reads over any map.
            c.FillRoundRect(0, 0, size, size, 0, (u, v) =>
            {
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * size;
                return new Color(DeepTeal.r, DeepTeal.g, DeepTeal.b, shadow * (1f - Mathf.Clamp01(edge / 26f)));
            });
        }
        float inset = size * 0.03f;
        c.StrokeRoundRect(inset, inset, size - inset, size - inset, size * 0.11f, lineWidth * 2f, Gold);
        c.StrokeRoundRect(inset * 2.6f, inset * 2.6f, size - inset * 2.6f, size - inset * 2.6f, size * 0.08f,
            lineWidth * 0.6f, flowers ? Teal : LightGold);
        CornerMotifs(c, size, size, inset * 0.5f, corner, Gold, lineWidth, flowers, Sage, Olive, Terracotta);
        if (!flowers)
        {
            foreach (Vector2 p in CornerPoints(size, size, 2f + corner * 0.18f))
                c.Dot(p.x, p.y, 3.2f, Terracotta);
        }
        return c.ToSprite(flowers ? "Art Nouveau screen frame" : "Art Nouveau frame", Mathf.RoundToInt(corner + inset));
    }

    private static Sprite MakeBar()
    {
        const int w = 32, h = 32;
        Canvas2D c = new Canvas2D(w, h);
        c.FillRoundRect(1, 1, w - 1, h - 1, 9, (u, v) => Shade(Color.white, 0.82f + 0.18f * (1f - v)));
        c.StrokeRoundRect(1.5f, 1.5f, w - 1.5f, h - 1.5f, 8.5f, 1.6f, Gold);
        return c.ToSprite("Art Nouveau bar", 11);
    }

    // ---------------------------------------------------------------- Gauges

    /// <summary>Gauge design size: the slider (10 x 50) sits at x 9..19, y 16..66 of the 28 x 96 frame.</summary>
    public const float GaugeWidth = 28f, GaugeHeight = 96f, GaugeTop = 16f, GaugeBottom = 30f;
    public const float GaugeSide = 9f, MedallionCentre = 15f, MedallionSize = 20f;

    private static Sprite MakeTube(bool liquid)
    {
        const int w = 10, h = 24;
        Canvas2D c = new Canvas2D(w, h);
        c.FillRoundRect(0, 0, w, h, 5, (u, v) =>
        {
            if (!liquid)
                return Color.white;
            // Lit from the left, like liquid in a glass cylinder, with a bright streak.
            float shade = 0.78f + 0.32f * Mathf.Cos((u - 0.35f) * Mathf.PI);
            float streak = Mathf.Max(0f, 1f - Mathf.Abs(u - 0.3f) / 0.12f) * 0.22f;
            return new Color(Mathf.Min(1f, shade * 0.9f + streak), Mathf.Min(1f, shade * 0.9f + streak),
                Mathf.Min(1f, shade * 0.9f + streak), 1f);
        });
        return c.ToSprite(liquid ? "Art Nouveau liquid" : "Art Nouveau tube", new Vector4(5, 5, 5, 5));
    }

    private static Sprite MakeGaugeFrame()
    {
        const float w = GaugeWidth, h = GaugeHeight, cx = w / 2f;
        Canvas2D c = new Canvas2D((int)w, (int)h);
        // Whiplash lines rising on both sides from the medallion to the bud, ending in curls.
        foreach (float f in new[] { 1f, -1f })
        {
            c.Curve(Bezier(new Vector2(cx - f * 10f, 78f), new Vector2(cx - f * 14f, 52f),
                new Vector2(cx - f * 3f, 34f), new Vector2(cx - f * 6f, 12f)), 1f, 0.35f, Gold);
            c.Curve(Spiral(cx - f * 6.8f, 10.2f, 1.8f, 0.4f, f > 0 ? 0f : Mathf.PI, 1f, f), 0.5f, 0.3f, Gold);
        }
        float x0 = GaugeSide, x1 = w - GaugeSide, y0 = GaugeTop, y1 = h - GaugeBottom;
        // The tube's rim and the collar joining it to the medallion.
        c.StrokeRoundRect(x0 - 1.2f, y0 - 1.2f, x1 + 1.2f, y1 + 2f, 6.2f, 1.6f, Gold);
        c.Curve(new List<Vector2> { new Vector2(6f, y1 + 1.5f), new Vector2(22f, y1 + 1.5f) }, 2.2f, 2.2f, Gold);
        // The bud on top.
        c.Leaf(cx, 8f, -Mathf.PI / 2f, 12f, 6.5f, Gold);
        c.Leaf(cx, 9f, -Mathf.PI / 2f, 6f, 2.4f, LightGold);
        // The medallion.
        float my = h - MedallionCentre;
        c.Dot(cx, my, 12f, DeepTeal);
        c.StrokeRoundRect(cx - 12f, my - 12f, cx + 12f, my + 12f, 12f, 2f, Gold);
        c.StrokeRoundRect(cx - 9.6f, my - 9.6f, cx + 9.6f, my + 9.6f, 9.6f, 0.7f, LightGold);
        // Only the tube stretches: the bud and the medallion keep their shape.
        return c.ToSprite("Art Nouveau gauge", new Vector4(0, GaugeBottom, 0, GaugeTop));
    }

    private static Sprite MakeEmblem(string kind)
    {
        Canvas2D c = new Canvas2D((int)MedallionSize, (int)MedallionSize);
        DrawEmblem(c, kind, MedallionSize / 2f, MedallionSize / 2f, LightGold);
        return c.ToSprite("Art Nouveau emblem " + kind, Vector4.zero);
    }

    /// <summary>An emblem of MedallionSize, centred on (cx, cy).</summary>
    private static void DrawEmblem(Canvas2D c, string kind, float cx, float cy, Color g)
    {
        switch (kind)
        {
            case "religion":
                c.Dot(cx, cy, 3.2f, g);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f, r1 = i % 2 == 0 ? 7.6f : 6.4f;
                    c.Curve(Line(cx, cy, a, 4.6f, r1), 1.3f, 0.3f, g);
                }
                break;
            case "social":
                for (int i = 0; i < 3; i++)
                {
                    float a = -Mathf.PI / 2f + i * 2f * Mathf.PI / 3f;
                    Ring(c, cx + 2.6f * Mathf.Cos(a), cy + 2.6f * Mathf.Sin(a), 3.3f, 0.9f, g);
                }
                break;
            case "science":
                Ring(c, cx, cy, 5.2f, 0.6f, g);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f - Mathf.PI / 2f;
                    bool main = i % 2 == 0;
                    c.Curve(Line(cx, cy, a, 0f, main ? 7.6f : 4.4f), main ? 1.8f : 1.2f, 0.2f, g);
                }
                break;
            case "conquest":
                foreach (float f in new[] { 1f, -1f })
                {
                    c.Curve(new List<Vector2> { new Vector2(cx - f * 5.5f, cy + 5.5f), new Vector2(cx + f * 5.5f, cy - 6.5f) },
                        0.6f, 1.3f, g);
                    float gx = cx - f * 3.4f, gy = cy + 3.2f;
                    c.Curve(new List<Vector2> { new Vector2(gx - 1.8f, gy + 1.8f * f), new Vector2(gx + 1.8f, gy - 1.8f * f) },
                        1f, 1f, g);
                    c.Dot(cx - f * 6.2f, cy + 6.2f, 0.9f, g);
                }
                break;
            case "trust":
                c.Curve(new List<Vector2> { new Vector2(cx, cy - 6.5f), new Vector2(cx, cy + 5f) }, 1f, 1f, g);
                c.Curve(new List<Vector2> { new Vector2(cx - 4f, cy + 5.6f), new Vector2(cx + 4f, cy + 5.6f) }, 1f, 1f, g);
                c.Curve(Bezier(new Vector2(cx - 6f, cy - 3.4f), new Vector2(cx - 2f, cy - 5.6f),
                    new Vector2(cx + 2f, cy - 5.6f), new Vector2(cx + 6f, cy - 3.4f)), 0.9f, 0.9f, g);
                foreach (float f in new[] { -1f, 1f })
                {
                    float px = cx + f * 6f;
                    c.Curve(new List<Vector2> { new Vector2(px, cy - 3.4f), new Vector2(px - 2.4f, cy + 1.2f) }, 0.4f, 0.4f, g);
                    c.Curve(new List<Vector2> { new Vector2(px, cy - 3.4f), new Vector2(px + 2.4f, cy + 1.2f) }, 0.4f, 0.4f, g);
                    c.Curve(Bezier(new Vector2(px - 2.8f, cy + 1.2f), new Vector2(px - 1.4f, cy + 3f),
                        new Vector2(px + 1.4f, cy + 3f), new Vector2(px + 2.8f, cy + 1.2f)), 0.9f, 0.9f, g);
                }
                break;
            default:
                for (int i = 0; i < 5; i++)
                {
                    float a = -Mathf.PI / 2f + i * 2f * Mathf.PI / 5f;
                    c.Leaf(cx + 3.6f * Mathf.Cos(a), cy + 3.6f * Mathf.Sin(a), a, 7f, 3.6f, g);
                }
                c.Dot(cx, cy, 1.6f, Terracotta);
                break;
        }
    }

    private static List<Vector2> Line(float cx, float cy, float angle, float r0, float r1)
    {
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        return new List<Vector2> { new Vector2(cx, cy) + dir * r0, new Vector2(cx, cy) + dir * r1 };
    }

    private static void Ring(Canvas2D c, float cx, float cy, float r, float width, Color color)
    {
        c.StrokeRoundRect(cx - r, cy - r, cx + r, cy + r, r, width, color);
    }

    // ---------------------------------------------------------------- Ornaments

    private static IEnumerable<Vector2> CornerPoints(int w, int h, float inset)
    {
        yield return new Vector2(inset, inset);
        yield return new Vector2(w - inset, inset);
        yield return new Vector2(inset, h - inset);
        yield return new Vector2(w - inset, h - inset);
    }

    private static void CornerMotifs(Canvas2D c, int w, int h, float inset, float size, Color color, float width,
        bool flowers, Color leaves, Color middleLeaf, Color berries)
    {
        CornerMotif(c, inset, inset, 1, 1, size, color, width, flowers, leaves, middleLeaf, berries);
        CornerMotif(c, w - inset, inset, -1, 1, size, color, width, flowers, leaves, middleLeaf, berries);
        CornerMotif(c, inset, h - inset, 1, -1, size, color, width, flowers, leaves, middleLeaf, berries);
        CornerMotif(c, w - inset, h - inset, -1, -1, size, color, width, flowers, leaves, middleLeaf, berries);
    }

    /// <summary>
    /// Two whiplash lines running along the edges into a curl, with leaves fanning from the corner and
    /// three berries: drawn in the corner at (ox, oy), fx and fy pointing inwards.
    /// </summary>
    private static void CornerMotif(Canvas2D c, float ox, float oy, float fx, float fy, float s, Color color,
        float width, bool flowers, Color leaves, Color middleLeaf, Color berries)
    {
        Func<Vector2, Vector2> at = p => new Vector2(ox + fx * p.x, oy + fy * p.y);
        List<Vector2> along = Bezier(new Vector2(s, s * 0.16f), new Vector2(s * 0.55f, s * 0.12f),
            new Vector2(s * 0.18f, s * 0.3f), new Vector2(s * 0.34f, s * 0.5f));
        List<Vector2> down = Bezier(new Vector2(s * 0.16f, s), new Vector2(s * 0.12f, s * 0.55f),
            new Vector2(s * 0.3f, s * 0.18f), new Vector2(s * 0.5f, s * 0.34f));
        // The curl turns the same way on screen in every corner.
        float turn = fx * fy > 0 ? -1f : 1f;
        float startAngle = Mathf.Atan2(fy * Mathf.Sin(Mathf.PI * 0.75f), fx * Mathf.Cos(Mathf.PI * 0.75f));
        Vector2 curlCentre = at(new Vector2(s * 0.4f, s * 0.4f));
        List<Vector2> curl = Spiral(curlCentre.x, curlCentre.y, s * 0.11f, s * 0.025f, startAngle, 1.25f, turn);

        c.Curve(along.ConvertAll(p => at(p)), width * 0.5f, width * 1.1f, color);
        c.Curve(down.ConvertAll(p => at(p)), width * 0.5f, width * 1.1f, color);
        c.Curve(curl, width, width * 0.5f, color);
        if (!flowers)
            return;

        float inward = Mathf.Atan2(fy, fx);
        Vector2 stem = at(new Vector2(s * 0.13f, s * 0.13f));
        float[] spread = { -0.62f, 0f, 0.62f };
        for (int i = 0; i < spread.Length; i++)
        {
            float angle = inward + spread[i];
            float length = i == 1 ? s * 0.24f : s * 0.18f;
            Vector2 centre = stem + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * length * 0.5f;
            c.Leaf(centre.x, centre.y, angle, length, s * 0.08f, i == 1 ? middleLeaf : leaves);
        }
        Vector2 b1 = at(new Vector2(s * 0.62f, s * 0.62f));
        Vector2 b2 = at(new Vector2(s * 0.7f, s * 0.52f));
        Vector2 b3 = at(new Vector2(s * 0.52f, s * 0.7f));
        c.Dot(b1.x, b1.y, s * 0.035f, berries);
        c.Dot(b2.x, b2.y, s * 0.022f, berries);
        c.Dot(b3.x, b3.y, s * 0.022f, berries);
    }

    private static List<Vector2> Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int steps = 40)
    {
        List<Vector2> points = new List<Vector2>(steps + 1);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, u = 1f - t;
            points.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
        }
        return points;
    }

    private static List<Vector2> Spiral(float cx, float cy, float r0, float r1, float a0, float turns, float direction,
        int steps = 90)
    {
        List<Vector2> points = new List<Vector2>(steps + 1);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float r = Mathf.Lerp(r0, r1, t);
            float a = a0 + direction * turns * 2f * Mathf.PI * t;
            points.Add(new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a)));
        }
        return points;
    }

    // ---------------------------------------------------------------- Rasteriser

    /// <summary>A small anti-aliased painter on a pixel buffer (y grows downwards, like the sketches).</summary>
    private class Canvas2D
    {
        private readonly int _w, _h;
        private readonly float _s;
        private readonly Color[] _pixels;

        /// <summary>
        /// A w x h canvas in design units, painted with Resolution pixels per unit so that it stays sharp
        /// when the UI is enlarged on big screens.
        /// </summary>
        public Canvas2D(int w, int h)
        {
            _s = Resolution;
            _w = Mathf.RoundToInt(w * _s);
            _h = Mathf.RoundToInt(h * _s);
            _pixels = new Color[_w * _h];
        }

        private void Blend(int x, int y, Color color, float coverage)
        {
            float a = coverage * color.a;
            if (a <= 0f)
                return;
            int i = (_h - 1 - y) * _w + x;
            Color dst = _pixels[i];
            float outA = a + dst.a * (1f - a);
            if (outA <= 0f)
                return;
            Color result = (color * a + dst * dst.a * (1f - a)) / outA;
            result.a = outA;
            _pixels[i] = result;
        }

        private static float RoundRectDistance(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            float qx = Mathf.Abs(px - cx) - ((x1 - x0) * 0.5f - r);
            float qy = Mathf.Abs(py - cy) - ((y1 - y0) * 0.5f - r);
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        public void FillRoundRect(float x0, float y0, float x1, float y1, float r, Func<float, float, Color> color)
        {
            x0 *= _s; y0 *= _s; x1 *= _s; y1 *= _s; r *= _s;
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float coverage = Mathf.Clamp01(0.5f - RoundRectDistance(x + 0.5f, y + 0.5f, x0, y0, x1, y1, r));
                if (coverage > 0f)
                    Blend(x, y, color(x / (float)_w, y / (float)_h), coverage);
            }
        }

        public void StrokeRoundRect(float x0, float y0, float x1, float y1, float r, float width, Color color)
        {
            x0 *= _s; y0 *= _s; x1 *= _s; y1 *= _s; r *= _s; width *= _s;
            // The inside, further from the edges than the corners reach, has nothing to paint: skipped.
            float reach = r + width + 2f;
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                if (y > y0 + reach && y < y1 - reach && x > x0 + reach && x < x1 - reach)
                {
                    x = (int)(x1 - reach);
                    continue;
                }
                float d = Mathf.Abs(RoundRectDistance(x + 0.5f, y + 0.5f, x0, y0, x1, y1, r)) - width * 0.5f;
                float coverage = Mathf.Clamp01(0.5f - d);
                if (coverage > 0f)
                    Blend(x, y, color, coverage);
            }
        }

        /// <summary>A solid triangle pointing right, filling the box.</summary>
        public void Arrow(float x0, float y0, float x1, float y1, Color color)
        {
            x0 *= _s; y0 *= _s; x1 *= _s; y1 *= _s;
            float middle = (y0 + y1) / 2f, half = (y1 - y0) / 2f, length = x1 - x0;
            float slant = Mathf.Sqrt(half * half + length * length);
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float px = x + 0.5f, py = Mathf.Abs(y + 0.5f - middle);
                // The distance outside the slanted edges and the left one.
                float d = Mathf.Max(((px - x0) * half + (py - half) * length) / slant, x0 - px);
                float coverage = Mathf.Clamp01(0.5f - d);
                if (coverage > 0f)
                    Blend(x, y, color, coverage);
            }
        }

        /// <summary>A polyline whose width tapers from w0 to w1 along its length.</summary>
        public void Curve(List<Vector2> points, float w0, float w1, Color color)
        {
            if (points.Count < 2)
                return;
            w0 *= _s;
            w1 *= _s;
            Vector2[] pts = new Vector2[points.Count];
            float[] lengths = new float[points.Count];
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < points.Count; i++)
            {
                pts[i] = points[i] * _s;
                if (i > 0)
                    lengths[i] = lengths[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
                minX = Mathf.Min(minX, pts[i].x); maxX = Mathf.Max(maxX, pts[i].x);
                minY = Mathf.Min(minY, pts[i].y); maxY = Mathf.Max(maxY, pts[i].y);
            }
            float total = Mathf.Max(0.0001f, lengths[pts.Length - 1]);
            float margin = Mathf.Max(w0, w1) * 0.5f + 2f;
            int xa = Mathf.Max(0, (int)(minX - margin)), xb = Mathf.Min(_w - 1, (int)(maxX + margin));
            int ya = Mathf.Max(0, (int)(minY - margin)), yb = Mathf.Min(_h - 1, (int)(maxY + margin));
            if (xa > xb || ya > yb)
                return;
            int bw = xb - xa + 1, bh = yb - ya + 1;
            // The signed distance to the curve's edge, kept per pixel while each segment paints its own box.
            float[] best = new float[bw * bh];
            for (int i = 0; i < best.Length; i++)
                best[i] = float.MaxValue;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector2 a = pts[i - 1], ab = pts[i] - a;
                float lengthSq = ab.sqrMagnitude;
                float segMargin = Mathf.Max(w0, w1) * 0.5f + 2f;
                int sx0 = Mathf.Max(xa, (int)(Mathf.Min(a.x, pts[i].x) - segMargin));
                int sx1 = Mathf.Min(xb, (int)(Mathf.Max(a.x, pts[i].x) + segMargin));
                int sy0 = Mathf.Max(ya, (int)(Mathf.Min(a.y, pts[i].y) - segMargin));
                int sy1 = Mathf.Min(yb, (int)(Mathf.Max(a.y, pts[i].y) + segMargin));
                for (int y = sy0; y <= sy1; y++)
                for (int x = sx0; x <= sx1; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = lengthSq <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq);
                    float width = Mathf.Lerp(w0, w1, (lengths[i - 1] + t * (lengths[i] - lengths[i - 1])) / total);
                    float d = Vector2.Distance(p, a + ab * t) - width * 0.5f;
                    int k = (y - ya) * bw + (x - xa);
                    if (d < best[k])
                        best[k] = d;
                }
            }
            for (int y = ya; y <= yb; y++)
            for (int x = xa; x <= xb; x++)
            {
                float d = best[(y - ya) * bw + (x - xa)];
                if (d == float.MaxValue)
                    continue;
                float coverage = Mathf.Clamp01(0.5f - d);
                if (coverage > 0f)
                    Blend(x, y, color, coverage);
            }
        }

        public void Dot(float cx, float cy, float r, Color color)
        {
            cx *= _s; cy *= _s; r *= _s;
            for (int y = Mathf.Max(0, (int)(cy - r - 2)); y <= Mathf.Min(_h - 1, (int)(cy + r + 2)); y++)
            for (int x = Mathf.Max(0, (int)(cx - r - 2)); x <= Mathf.Min(_w - 1, (int)(cx + r + 2)); x++)
            {
                float coverage = Mathf.Clamp01(0.5f - (new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude - r));
                if (coverage > 0f)
                    Blend(x, y, color, coverage);
            }
        }

        /// <summary>A pointed leaf centred on (cx, cy), pointing along angle.</summary>
        public void Leaf(float cx, float cy, float angle, float length, float width, Color color)
        {
            cx *= _s; cy *= _s; length *= _s; width *= _s;
            float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle), reach = length + 2f;
            for (int y = Mathf.Max(0, (int)(cy - reach)); y <= Mathf.Min(_h - 1, (int)(cy + reach)); y++)
            for (int x = Mathf.Max(0, (int)(cx - reach)); x <= Mathf.Min(_w - 1, (int)(cx + reach)); x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                float t = u / (length * 0.5f);
                if (Mathf.Abs(t) >= 1f)
                    continue;
                float half = width * 0.5f * Mathf.Pow(1f - t * t, 0.8f);
                float coverage = Mathf.Clamp01(0.5f - (Mathf.Abs(v) - half));
                if (coverage > 0f)
                    Blend(x, y, color, coverage);
            }
        }

        public Sprite ToSprite(string name, int border)
        {
            return ToSprite(name, new Vector4(border, border, border, border));
        }

        /// <summary>A 9-sliced sprite; border is left, bottom, right, top, in design units.</summary>
        public Sprite ToSprite(string name, Vector4 border)
        {
            // Mipmaps and trilinear filtering keep thin gold lines smooth when a corner is drawn smaller.
            Texture2D texture = new Texture2D(_w, _h, TextureFormat.RGBA32, true)
            {
                name = name,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels(_pixels);
            texture.Apply(true, true);
            // In texture pixels, each pair of opposite borders leaving at least a pixel between them.
            float left = Mathf.Min(Mathf.Round(border.x * _s), _w / 2 - 1);
            float right = Mathf.Min(Mathf.Round(border.z * _s), _w / 2 - 1);
            float bottom = Mathf.Min(Mathf.Round(border.y * _s), _h - 1 - Mathf.Min(Mathf.Round(border.w * _s), _h / 2 - 1));
            float top = Mathf.Min(Mathf.Round(border.w * _s), _h - 1 - bottom);
            // 100 * scale pixels per unit: the sprite keeps its design size, with more detail.
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, _w, _h), new Vector2(0.5f, 0.5f), 100f * _s, 0,
                SpriteMeshType.FullRect, new Vector4(left, bottom, right, top));
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
