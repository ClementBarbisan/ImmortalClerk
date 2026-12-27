using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// How the game ended, kept across the scene change: the ending of the civilisation that reached the stars
/// (by its strongest leaning), or the failure. The Finish and Fail scenes show it on a parchment page.
/// </summary>
public static class GameSummary
{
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

    /// <summary>A civilisation reached the stars: its ending follows its strongest leaning.</summary>
    public static void Finish(Civilisation winner)
    {
        HasSummary = true;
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
        HasSummary = true;
        Won = true;
        Title = "One Crown";
        Text = "The last free city opened its gates to the " + winner.DisplayName + " people. One banner flies over " +
               "every land now, and only one people is left to hear your words.";
        PicturePath = winner.LatestDiscoveryFile();
    }

    /// <summary>One people converted all the others.</summary>
    public static void Faith(Civilisation winner)
    {
        HasSummary = true;
        Won = true;
        Title = "One Faith";
        Text = "From shore to shore, the peoples pray as the " + winner.DisplayName + " people taught them. The wars " +
               "of belief are over, and your words have become scripture.";
        PicturePath = winner.LatestDiscoveryFile();
    }

    /// <summary>All the living peoples stayed allied long enough.</summary>
    public static void Peace(int years)
    {
        HasSummary = true;
        Won = true;
        Title = "The Great Peace";
        Text = "For " + years + " years no people raised a hand against another. The children no longer know the word " +
               "for war, and nobody thinks of teaching it to them.";
        PicturePath = null;
    }

    /// <summary>Together, the peoples discovered every technology.</summary>
    public static void Library(string picturePath)
    {
        HasSummary = true;
        Won = true;
        Title = "The Library";
        Text = "Every art and every science has been found by one people or another, and written down. The library " +
               "is complete, and your words stand on its first shelf.";
        PicturePath = picturePath;
    }

    /// <summary>One people found all the old ruins and everything they hid.</summary>
    public static void Past(Civilisation winner, System.Collections.Generic.List<string> ruins)
    {
        HasSummary = true;
        Won = true;
        Title = "The Keepers of the Past";
        Text = "The " + winner.DisplayName + " people found them all: the " + string.Join(", the ", ruins.GetRange(0, ruins.Count - 1)) +
               " and the " + ruins[ruins.Count - 1] + ". They know at last who lived here before them. They are wrong about " +
               "nearly everything, but it is a beautiful story, and your words are in it.";
        PicturePath = winner.LatestDiscoveryFile();
    }

    /// <summary>Most of the world was at war for too long.</summary>
    public static void Ashes()
    {
        HasSummary = true;
        Won = false;
        Title = "Ashes";
        Text = "The war went on until no one remembered how it began. The fields burned, then the cities, and with " +
               "them every page on which your words were written.";
        PicturePath = null;
    }

    /// <summary>Every civilisation is gone.</summary>
    public static void Fail()
    {
        HasSummary = true;
        Won = false;
        Title = "Silence";
        Text = "One after another, the peoples were lost. Their ruins keep the words you taught them.";
        PicturePath = null;
    }

    /// <summary>The peoples live on, but none of them trusts the player enough to listen.</summary>
    public static void Unheard()
    {
        HasSummary = true;
        Won = false;
        Title = "Unheard";
        Text = "The peoples live on, but none of them trusts you any more. Your words fall on closed doors, and in " +
               "time they forget that someone once spoke to them.";
        PicturePath = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Finish" && scene.name != "Fail")
            return;
        if (!HasSummary)
        {
            // The scene opened on its own, in the editor: something to look at.
            Won = scene.name == "Finish";
            Title = Won ? "The Great Peace" : "Silence";
            Text = "The story of a finished game is told here.";
            PicturePath = null;
        }
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        // Laid out as the start menu: the title on the plaque, the page under it, and the buttons along the bottom.
        BuildPlaque(canvas);
        UiKit.Window window = UiKit.MakeWindow(canvas, "Summary", Vector2.zero, Vector2.one, false);
        UiKit.Stretch((RectTransform)window.root.transform, new Vector2(0.14f, 0f), new Vector2(0.86f, 1f),
            new Vector2(0f, 150f), new Vector2(0f, -164f));
        // Nothing lies behind the page: it can't be closed. Its title is on the plaque.
        window.close.SetActive(false);
        window.title.gameObject.SetActive(false);
        RectTransform rows = (RectTransform)window.content.parent.parent;
        rows.offsetMax = new Vector2(-48f, -40f);
        RectTransform content = window.content;
        // A short story stands in the middle of the page; a long one scrolls.
        content.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        content.gameObject.AddComponent<LayoutElement>().minHeight = 316f;

        RectTransform top = UiKit.Row(content, 20f);
        Sprite picture = UiKit.LoadSprite(PicturePath);
        if (picture != null)
            UiKit.Picture(top, picture, 180f);
        RectTransform column = UiKit.Column(top, 8f);
        UiKit.Text(column, "Text", "<i>" + Text + "</i>", 24f,
            picture != null ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center);
        BuildButtons(canvas);
        ClerkMirror.Build(content);

        if (Achievements.EarnedThisGame.Count > 0)
        {
            UiKit.Rule(content);
            UiKit.Text(content, "Earned", "<b><smallcaps>Achievements earned</smallcaps></b>", 22f);
            foreach (Achievements.Achievement earned in Achievements.EarnedThisGame)
                UiKit.Text(content, "Achievement", "<b>" + earned.title + "</b> - <i>unlocks " + earned.reward + "</i>", 16f);
        }
    }

    /// <summary>The ending's name, on a plaque like the start menu's.</summary>
    private static void BuildPlaque(Transform canvas)
    {
        Button plaque = UiKit.MakeButton(canvas, Title, 44f, null);
        // Drawn as a button, but there is nothing to click.
        plaque.transition = Selectable.Transition.None;
        plaque.navigation = new Navigation { mode = Navigation.Mode.None };
        plaque.GetComponent<Image>().raycastTarget = false;
        RectTransform rect = (RectTransform)plaque.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(620f, 84f);
        rect.anchoredPosition = new Vector2(0f, -42f);
    }

    private static void BuildButtons(Transform canvas)
    {
        Button again = UiKit.MakeButton(canvas, "Play again", 28f, () =>
        {
            HasSummary = false;
            SceneManager.LoadScene(0);
        });
        RectTransform rect = (RectTransform)again.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(280f, 60f);
        rect.anchoredPosition = new Vector2(0f, 52f);

        // The world on one page; there is none when the scene is opened on its own, in the editor.
        if (WorldHistory.Ready)
        {
            Button history = UiKit.MakeButton(canvas, "World history", 18f, WorldHistory.Open);
            RectTransform historyRect = (RectTransform)history.transform;
            historyRect.anchorMin = historyRect.anchorMax = historyRect.pivot = Vector2.zero;
            historyRect.sizeDelta = new Vector2(170f, 44f);
            historyRect.anchoredPosition = new Vector2(70f, 60f);
        }

        // Where the start menu has it.
        Button deeds = UiKit.MakeButton(canvas, "Achievements", 18f, Achievements.Open);
        RectTransform deedsRect = (RectTransform)deeds.transform;
        deedsRect.anchorMin = deedsRect.anchorMax = deedsRect.pivot = new Vector2(1f, 0f);
        deedsRect.sizeDelta = new Vector2(170f, 44f);
        deedsRect.anchoredPosition = new Vector2(-70f, 60f);
    }
}
