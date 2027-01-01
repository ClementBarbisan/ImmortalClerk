using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// The clerk's personal task: something odd to bring about in this world, drawn at random and written in the
/// player's own data. Reaching it earns trust and words, and another one is drawn. It can be changed for another.
/// </summary>
public static class Goals
{
    public class Goal
    {
        public string id, title, text;
        /// <summary>True once it is done, from all the peoples of the world.</summary>
        public Func<Civilisation[], bool> reached;
    }

    /// <summary>Trust every living people gains when a task is done.</summary>
    public const float Trust = 5f;

    public static readonly List<Goal> All = new List<Goal>
    {
        new Goal { id = "softheart", title = "The Soft-Hearted Warriors",
            text = "Have a people with 50 or more in conquest discover altruism.",
            reached = civs => Array.Exists(civs, c => !c.done && c.Values.w >= 50f && Knows(c, "altruism")) },
        new Goal { id = "enemies", title = "Best of Enemies",
            text = "Have two peoples who were once at war with each other become allies.",
            reached = civs => Array.Exists(civs, a => Array.Exists(civs, b => a != b && Diplomacy.AreAllies(a, b) &&
                (Wrote(a, "war", "War with " + b.DisplayName) || Wrote(b, "war", "War with " + a.DisplayName)))) },
        new Goal { id = "whispers", title = "The Whisperer",
            text = "Have a people hear three secret sentences.",
            reached = civs => Array.Exists(civs, c => c.data.secrets != null && c.data.secrets.Count >= 3) },
        new Goal { id = "nobody", title = "Nobody Left Behind",
            text = "Reach the year 200 with every people still alive.",
            reached = civs => Player.Instance.turn >= 200 && !Array.Exists(civs, c => c.done) },
        new Goal { id = "quiet", title = "The Quiet Scholars",
            text = "Lead a people to 8 discoveries without a single war.",
            reached = civs => Array.Exists(civs, c => !c.done && c.DiscoveryCount() >= 8 && !Wrote(c, "war", null) &&
                // A people born of another has its discoveries, not its wars.
                string.IsNullOrEmpty(c.data.parent)) },
        new Goal { id = "torn", title = "Torn in Two",
            text = "Have one people know both nihilism and hope.",
            reached = civs => Array.Exists(civs, c => Knows(c, "nihilism") && Knows(c, "hope")) },
        new Goal { id = "listener", title = "Three Prayers",
            text = "Answer three wishes in this world.",
            reached = civs => Count(civs, "wish", "A plea answered") >= 3 },
        new Goal { id = "beloved", title = "Beloved by All",
            text = "After the year 60, have every living people (two at least) trust you at 85 or more.",
            reached = civs => Player.Instance.turn >= 60 && Array.FindAll(civs, c => !c.done).Length >= 2 &&
                              Array.TrueForAll(civs, c => c.done || c.Trust >= 85f) },
        new Goal { id = "party", title = "The Endless Party",
            text = "Have a people discover hedonism and keep its trust at 60 or more.",
            reached = civs => Array.Exists(civs, c => !c.done && Knows(c, "hedonism") && c.Trust >= 60f) },
        new Goal { id = "postman", title = "The Good Postman",
            text = "Have four envoys deliver their message.",
            reached = civs => Count(civs, "envoy", "Envoy to ") >= 4 },
        new Goal { id = "builders", title = "A World Worth Visiting",
            text = "Have three monuments stand on the map. Some secret sentences raise one.",
            reached = civs => Monuments(civs) >= 3 },
        new Goal { id = "curator", title = "Please Do Not Touch",
            text = "Have a people with a museum keep four relics from old ruins.",
            reached = civs => Array.Exists(civs, c => !c.done && Knows(c, "museum") && c.data.relics != null &&
                                                      c.data.relics.FindAll(r => !r.lost).Count >= 4) },
        new Goal { id = "philosophers", title = "Too Many Ideas",
            text = "Have one people hold four different ideas (greed, hope, stoicism...).",
            reached = civs => Array.Exists(civs, c => Concepts.Of(c.data).Count >= 4) },
    };

    private static bool Knows(Civilisation civ, string tech)
    {
        return civ.data.TechnologyTree.Exists(t => t.name == tech && t.learned);
    }

    /// <summary>True if the people's journal has an entry of this kind (starting with this title, if any).</summary>
    private static bool Wrote(Civilisation civ, string kind, string title)
    {
        return civ.data.journal != null &&
               civ.data.journal.Exists(e => e.kind == kind && (title == null || e.title == title));
    }

    private static int Count(Civilisation[] civs, string kind, string title)
    {
        int count = 0;
        foreach (Civilisation civ in civs)
            if (civ.data.journal != null)
                count += civ.data.journal.FindAll(e => e.kind == kind && e.title.StartsWith(title)).Count;
        return count;
    }

    private static int Monuments(Civilisation[] civs)
    {
        int count = 0;
        foreach (Civilisation civ in civs)
            if (civ.data.secrets != null)
                count += civ.data.secrets.FindAll(id => Secrets.Find(id)?.monument == true).Count;
        return count;
    }

    public static Goal Current => All.Find(g => g.id == Player.Instance.data.goal);

    /// <summary>How many tasks were done in this world.</summary>
    public static int Done => Player.Instance.data.goalsDone != null ? Player.Instance.data.goalsDone.Count : 0;

    /// <summary>Each year: draws the first task, and rewards the current one once it is done.</summary>
    public static void Check(Civilisation[] civs)
    {
        Goal goal = Current;
        if (goal == null)
        {
            // Once the game has begun, and only if one is left.
            if (Player.Instance.turn >= 3)
                Draw(civs);
            return;
        }
        if (!goal.reached(civs))
            return;
        if (Player.Instance.data.goalsDone == null)
            Player.Instance.data.goalsDone = new List<string>();
        Player.Instance.data.goalsDone.Add(goal.id);
        Player.Instance.data.goal = "";
        foreach (Civilisation civ in civs)
        {
            if (civ.done)
                continue;
            civ.data.extraWords++;
            civ.AddTrustBonus(Trust, 30f);
        }
        Debug.Log("[Goals] Done: " + goal.title + ".");
        Notifications.Instance.AddText("Task done: " + goal.title + "! Every people trusts you more, and will learn " +
                                       "one more word at its next discovery.");
        Sfx.Play(Sfx.Kind.Chime);
        Draw(civs);
    }

    /// <summary>A task not done yet in this world, other than the current one, that isn't already true.</summary>
    private static void Draw(Civilisation[] civs)
    {
        List<string> done = Player.Instance.data.goalsDone;
        List<Goal> pool = All.FindAll(g => g.id != Player.Instance.data.goal && (done == null || !done.Contains(g.id)) &&
                                           !g.reached(civs));
        // A people already fell: this one can't be done any more.
        if (Array.Exists(civs, c => c.done))
            pool.RemoveAll(g => g.id == "nobody");
        if (pool.Count == 0)
            return;
        Goal goal = pool[Random.Range(0, pool.Count)];
        Player.Instance.data.goal = goal.id;
        Debug.Log("[Goals] New: " + goal.title + ".");
        Notifications.Instance.AddText("Your secret task: " + goal.title + "\n" + goal.text);
        if (_window != null && _window.root != null && _window.root.activeSelf)
            Build(civs);
    }

    // ---------------------------------------------------------------- Window

    private static UiKit.Window _window;

    public static void Open(Civilisation[] civs)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "Task", new Vector2(0.24f, 0.2f), new Vector2(0.76f, 0.8f));
            UiKit.OnTop(_window.root, 80);
            _window.title.text = "Your secret task";
        }
        _window.root.SetActive(true);
        Build(civs);
    }

    private static void Build(Civilisation[] civs)
    {
        RectTransform content = _window.content;
        UiKit.Clear(content);
        Goal goal = Current;
        if (goal == null)
        {
            UiKit.Text(content, "None", Player.Instance.turn < 3
                ? "<i>The world is still young. Your task will come in a moment.</i>"
                : "<i>There is nothing more to ask of you.</i>", 18f);
        }
        else
        {
            UiKit.Text(content, "Title", "<b>" + goal.title + "</b>", 24f);
            UiKit.Text(content, "Text", goal.text, 18f);
            UiKit.Text(content, "Reward", "<i>Every people will trust you more, and learn one more word at its next " +
                                          "discovery.</i>", 15f);
            RectTransform row = UiKit.Row(content);
            Button other = UiKit.MakeButton(row, "Another task", 16f, () => Draw(civs));
            LayoutElement size = other.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 150f;
            size.minHeight = size.preferredHeight = 38f;
        }
        List<string> done = Player.Instance.data.goalsDone;
        if (done == null || done.Count == 0)
            return;
        UiKit.Rule(content);
        UiKit.Text(content, "Heading", "<b><smallcaps>Done in this world</smallcaps></b>", 18f);
        foreach (string id in done)
            UiKit.Text(content, "Done", All.Find(g => g.id == id)?.title ?? id, 16f);
    }
}
