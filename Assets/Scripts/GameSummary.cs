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
        /// <summary>What became of them (Civilisation.Fate), or null.</summary>
        public string fate;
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
        Achievements.Add(Achievements.Stars);
    }

    /// <summary>One people conquered all the others.</summary>
    public static void Conquest(Civilisation winner)
    {
        Capture();
        Won = true;
        Title = "One Crown";
        Text = "The last free city opened its gates to the " + winner.DisplayName + " people. One banner flies over " +
               "every land now, and only one people is left to hear your words.";
        PicturePath = winner.LatestDiscoveryFile();
    }

    /// <summary>One people converted all the others.</summary>
    public static void Faith(Civilisation winner)
    {
        Capture();
        Won = true;
        Title = "One Faith";
        Text = "From shore to shore, the peoples pray as the " + winner.DisplayName + " people taught them. The wars " +
               "of belief are over, and your words have become scripture.";
        PicturePath = winner.LatestDiscoveryFile();
    }

    /// <summary>All the living peoples stayed allied long enough.</summary>
    public static void Peace(int years)
    {
        Capture();
        Won = true;
        Title = "The Great Peace";
        Text = "For " + years + " years no people raised a hand against another. The children no longer know the word " +
               "for war, and nobody thinks of teaching it to them.";
        PicturePath = null;
    }

    /// <summary>Together, the peoples discovered every technology.</summary>
    public static void Library(string picturePath)
    {
        Capture();
        Won = true;
        Title = "The Library";
        Text = "Every art and every science has been found by one people or another, and written down. The library " +
               "is complete, and your words stand on its first shelf.";
        PicturePath = picturePath;
    }

    /// <summary>Most of the world was at war for too long.</summary>
    public static void Ashes()
    {
        Capture();
        Won = false;
        Title = "Ashes";
        Text = "The war went on until no one remembered how it began. The fields burned, then the cities, and with " +
               "them every page on which your words were written.";
        PicturePath = null;
    }

    /// <summary>Every civilisation is gone.</summary>
    public static void Fail()
    {
        Capture();
        Won = false;
        Title = "Silence";
        Text = "One after another, the peoples were lost. Their ruins keep the words you taught them.";
        PicturePath = null;
    }

    /// <summary>The peoples live on, but none of them trusts the player enough to listen.</summary>
    public static void Unheard()
    {
        Capture();
        Won = false;
        Title = "Unheard";
        Text = "The peoples live on, but none of them trusts you any more. Your words fall on closed doors, and in " +
               "time they forget that someone once spoke to them.";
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
                age = civ.LatestAge(),
                fate = civ.Fate()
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
            UiKit.Text(text, "Name", "<b>" + score.name + "</b>" + (score.fate != null ? "  <i>(" + score.fate + ")</i>" : "") +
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

        if (Achievements.EarnedThisGame.Count > 0)
        {
            UiKit.Rule(content);
            UiKit.Text(content, "Earned", "<b><smallcaps>Achievements earned</smallcaps></b>", 22f);
            foreach (Achievements.Achievement earned in Achievements.EarnedThisGame)
                UiKit.Text(content, "Achievement", "<b>" + earned.title + "</b> - <i>unlocks " + earned.reward + "</i>", 16f);
        }

        Button again = UiKit.MakeButton(content, "Play again", 18f, () =>
        {
            HasSummary = false;
            SceneManager.LoadScene(0);
        });
        LayoutElement againSize = again.gameObject.AddComponent<LayoutElement>();
        againSize.preferredHeight = 40f;
    }
}
