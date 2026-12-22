using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// How the game ended, kept across the scene change: the ending of the civilisation that reached the stars
/// (by its strongest leaning), or the failure, and every civilisation's score. The Finish and Fail scenes
/// show it in a parchment window.
/// </summary>
public static class GameSummary
{
    public class Score
    {
        public string name;
        public int discoveries, lands, allies, words, years;
        public bool fell;
        public string age;
        public int Total => discoveries * 10 + lands * 3 + allies * 15 + words + years / 10;
    }

    private static readonly string[] EndingTitles =
    {
        "The Holy Ascent", "The Republic of the Stars", "The Age of Knowledge", "The Empire Beyond the Sky"
    };

    private static readonly string[] EndingTexts =
    {
        "The {0} people rose to the heavens as pilgrims. Their priests blessed the first ship that left the " +
        "world, and from then on the stars were their temples.",
        "The {0} people reached the stars together. Every citizen had a say in the voyage, and the first ship " +
        "carried the names of all of them.",
        "The {0} people left the world because they wanted to understand it. Their scholars measured every " +
        "star before they set out, and the voyage was one more experiment.",
        "The {0} people took the sky as they had taken the land. Their banners flew on the first ship, and " +
        "their crown claimed every world it reached."
    };

    public static bool HasSummary { get; private set; }
    public static bool Won { get; private set; }
    public static string Title { get; private set; }
    public static string Text { get; private set; }
    public static string PicturePath { get; private set; }
    public static readonly List<Score> Scores = new List<Score>();

    /// <summary>A civilisation reached the stars: its ending follows its strongest leaning.</summary>
    public static void Finish(Civilisation winner)
    {
        Capture();
        Won = true;
        int value = winner.DominantValue();
        Title = EndingTitles[value];
        string age = winner.LatestAge();
        Text = string.Format(EndingTexts[value], winner.DisplayName) +
               (age != null ? " Their last age was remembered as " + age + "." : "");
        PicturePath = winner.TechImageFile("aerospatial");
    }

    /// <summary>Every civilisation turned away.</summary>
    public static void Fail()
    {
        Capture();
        Won = false;
        Title = "Silence";
        Text = "One after another, the peoples stopped listening. Their ruins keep the words you taught them.";
        PicturePath = null;
    }

    private static void Capture()
    {
        HasSummary = true;
        Scores.Clear();
        int year = Player.Instance != null ? Player.Instance.turn : 0;
        foreach (Civilisation civ in Object.FindObjectsByType<Civilisation>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            Scores.Add(new Score
            {
                name = civ.DisplayName,
                discoveries = civ.DiscoveryCount(),
                lands = civ.Lands,
                allies = civ.data.allies != null ? civ.data.allies.Count : 0,
                words = civ.UsableWords().Count,
                years = civ.data.fallenYear > 0 ? civ.data.fallenYear : year,
                fell = civ.data.fallenYear > 0 || civ.done,
                age = civ.LatestAge()
            });
        }
        Scores.Sort((a, b) => b.Total.CompareTo(a.Total));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!HasSummary || (scene.name != "Finish" && scene.name != "Fail"))
            return;
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        UiKit.Window window = UiKit.MakeWindow(canvas, "Summary", new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.94f),
            false);
        window.title.text = Title;
        RectTransform content = window.content;

        RectTransform top = UiKit.Row(content, 20f);
        Sprite picture = UiKit.LoadSprite(PicturePath);
        if (picture != null)
            UiKit.Picture(top, picture, 180f);
        RectTransform column = UiKit.Column(top, 8f);
        UiKit.Text(column, "Text", "<i>" + Text + "</i>", 18f);

        UiKit.Rule(content);
        UiKit.Text(content, "Heading", "<b><smallcaps>The peoples</smallcaps></b>", 22f);
        foreach (Score score in Scores)
        {
            RectTransform row = UiKit.Row(content, 12f);
            RectTransform text = UiKit.Column(row, 2f);
            UiKit.Text(text, "Name", "<b>" + score.name + "</b>" + (score.fell ? "  <i>(fell in year " + score.years + ")</i>" : "") +
                                     (score.age != null ? "  - " + score.age : ""), 18f);
            UiKit.Text(text, "Numbers", score.discoveries + " discoveries, " + score.lands + " lands, " +
                                        score.allies + " allies, " + score.words + " words, " + score.years +
                                        " years", 15f);
            TextMeshProUGUI total = UiKit.Text(row, "Score", "<b>" + score.Total + "</b>", 26f,
                TextAlignmentOptions.Right);
            LayoutElement size = total.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 90f;
        }
        UiKit.Text(content, "How", "<i>Score: 10 a discovery, 3 a land, 15 an ally, 1 a word, 1 every ten years.</i>",
            13f);

        Button again = UiKit.MakeButton(content, "Play again", 18f, () =>
        {
            HasSummary = false;
            SceneManager.LoadScene(0);
        });
        LayoutElement againSize = again.gameObject.AddComponent<LayoutElement>();
        againSize.preferredHeight = 40f;
    }
}
