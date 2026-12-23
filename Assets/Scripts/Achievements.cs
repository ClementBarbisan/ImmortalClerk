using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Feats the player accomplishes, each unlocking a feature for good: they are kept in their own file, from
/// one game to the next (a finished game wipes its saves and the PlayerPrefs, not this; the start menu's Reset does).
/// </summary>
public static class Achievements
{
    public const string FirstLight = "first", Listener = "listener", Shield = "shield", Friends = "friends",
        Scholars = "scholars", Orator = "orator", Elder = "elder", Mourner = "mourner", Stars = "stars",
        Whisperer = "whisperer";

    public class Achievement
    {
        public string id, title, goal, reward;
        /// <summary>How much of the feat is needed (1: once).</summary>
        public int target = 1;
    }

    public static readonly List<Achievement> All = new List<Achievement>
    {
        new Achievement { id = FirstLight, title = "First Light",
            goal = "A people discovers a category you led it to.",
            reward = "Curiosity: the first hint in each people's tree of knowledge is free." },
        new Achievement { id = Listener, title = "The Good Listener", target = 3,
            goal = "Answer 3 wishes.",
            reward = "Patience: wishes wait 20 years longer for an answer." },
        new Achievement { id = Shield, title = "Forewarned",
            goal = "A disaster or a wonder turns out well for a people thanks to a category it knows.",
            reward = "Omens: you are told 20 years ahead what will strike a people, and what would protect it." },
        new Achievement { id = Friends, title = "The Peacemaker",
            goal = "Two peoples become allies.",
            reward = "Shared tongue: allies teach each other words twice as often." },
        new Achievement { id = Scholars, title = "The Great Library", target = 8,
            goal = "One people makes 8 discoveries.",
            reward = "Whispers: hints in the tree of knowledge cost half the trust." },
        new Achievement { id = Orator, title = "The Orator", target = 30,
            goal = "Tell 30 sentences.",
            reward = "Eloquence: a word can be heard once more before they tire of it." },
        new Achievement { id = Elder, title = "The Immortal Clerk", target = 300,
            goal = "Reach the year 300.",
            reward = "Swift ages: the three arrows go twice as fast." },
        new Achievement { id = Whisperer, title = "The Whisperer", target = 6,
            goal = "Find 6 secret sentences.",
            reward = "Sharp ears: the clues to the other secret sentences also give their last word." },
        new Achievement { id = Mourner, title = "What Silence Teaches",
            goal = "A people turns away from you.",
            reward = "Second chance: once a game, a people about to turn away forgives you." },
        new Achievement { id = Stars, title = "Beyond the Sky",
            goal = "Lead a people to the stars.",
            reward = "A wider world: new games have one more people." },
    };

    [Serializable]
    private class Save
    {
        public List<string> unlocked = new List<string>();
        public List<string> counted = new List<string>();
        public List<int> counts = new List<int>();
    }

    private static Save _save;

    /// <summary>The achievements earned since the current game began, for its summary.</summary>
    public static readonly List<Achievement> EarnedThisGame = new List<Achievement>();

    private const string FileName = "achievements.json";

    // Read again at each launch, also in an editor that keeps statics between two plays.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget()
    {
        _save = null;
        EarnedThisGame.Clear();
    }

    private static Save Data
    {
        get
        {
            if (_save != null)
                return _save;
            try
            {
                string text = SaveFile.Read(FileName);
                if (!string.IsNullOrEmpty(text))
                    _save = JsonUtility.FromJson<Save>(text);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Achievements] Can't read them: " + e.Message);
            }
            return _save ??= new Save();
        }
    }

    /// <summary>True once an achievement is earned or under way: there is something to erase.</summary>
    public static bool Any => Data.unlocked.Count > 0 || Data.counted.Count > 0;

    /// <summary>Erases every achievement and all progress towards them; what they unlocked is locked again.</summary>
    public static void Delete()
    {
        _save = new Save();
        EarnedThisGame.Clear();
        SaveFile.Delete(FileName);
    }

    /// <summary>True once the achievement is earned: its feature is unlocked.</summary>
    public static bool Has(string id)
    {
        return Data.unlocked.Contains(id);
    }

    public static int Progress(string id)
    {
        int index = Data.counted.IndexOf(id);
        return index >= 0 && index < Data.counts.Count ? Data.counts[index] : 0;
    }

    /// <summary>One more step towards an achievement, added up over every game.</summary>
    public static void Add(string id)
    {
        if (!Has(id))
            Reach(id, Progress(id) + 1);
    }

    /// <summary>Progress within one game: the best value reached counts.</summary>
    public static void Reach(string id, int value)
    {
        if (Has(id) || value <= Progress(id))
            return;
        Achievement achievement = All.Find(a => a.id == id);
        if (achievement == null)
            return;
        int index = Data.counted.IndexOf(id);
        if (index < 0)
        {
            Data.counted.Add(id);
            Data.counts.Add(value);
        }
        else
        {
            Data.counts[index] = value;
        }
        if (value >= achievement.target)
        {
            Data.unlocked.Add(id);
            EarnedThisGame.Add(achievement);
            Debug.Log("[Achievements] " + achievement.title + " - " + achievement.reward);
            if (Notifications.Instance != null)
                Notifications.Instance.AddText("Achievement: " + achievement.title + "\n" + achievement.reward);
            Sfx.Play(Sfx.Kind.Chime);
        }
        SaveFile.Write(FileName, JsonUtility.ToJson(Data));
    }

    // ---------------------------------------------------------------- Window

    private static UiKit.Window _window;

    /// <summary>Opens the list of achievements, what each asks and what it unlocks.</summary>
    public static void Open()
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "Achievements", new Vector2(0.15f, 0.08f), new Vector2(0.85f, 0.92f));
            UiKit.OnTop(_window.root, 80);
        }
        _window.root.SetActive(true);
        _window.title.text = "Achievements";
        RectTransform content = _window.content;
        UiKit.Clear(content);
        UiKit.Text(content, "Intro", "<i>" + Data.unlocked.Count + " of " + All.Count +
                                     " earned. What they unlock is yours in every game.</i>", 15f);
        RectTransform links = UiKit.Row(content);
        UnityEngine.UI.Button secrets = UiKit.MakeButton(links,
            "Secret sentences: " + Secrets.Found + " of " + Secrets.All.Count, 15f, Secrets.Open);
        UnityEngine.UI.LayoutElement size = secrets.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        size.minWidth = size.preferredWidth = 240f;
        size.minHeight = size.preferredHeight = 36f;
        foreach (Achievement achievement in All)
        {
            bool earned = Has(achievement.id);
            UiKit.Rule(content);
            RectTransform row = UiKit.Row(content);
            RectTransform column = UiKit.Column(row, 2f);
            UiKit.Text(column, "Title", "<b>" + achievement.title + "</b>", 19f);
            UiKit.Text(column, "Goal", achievement.goal, 15f);
            UiKit.Text(column, "Reward", "<i>Unlocks " + achievement.reward + "</i>", 15f);
            string state = earned ? "<b>Earned</b>"
                : achievement.target > 1 ? Mathf.Min(Progress(achievement.id), achievement.target) + " / " + achievement.target
                : "Not yet";
            TMPro.TextMeshProUGUI label = UiKit.Text(row, "State", state, 17f, TMPro.TextAlignmentOptions.TopRight);
            label.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 100f;
        }
    }
}
