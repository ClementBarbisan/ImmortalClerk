using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// A civilisation's laws, opened from its window: those in force, and the situations it is in, each with the laws it
/// could make and the words it knows for them (see Laws).
/// </summary>
public class LawsWindow : MonoBehaviour
{
    private Civilisation _civ;
    private UiKit.Window _window;
    private string _shown;

    public void Open(Civilisation civ, RectTransform parent)
    {
        _civ = civ;
        if (_window == null)
            _window = UiKit.MakeWindow(parent, "Laws window", new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f));
        _window.root.SetActive(true);
        _window.root.transform.SetAsLastSibling();
        // Over the log's messages, under the chapter cards.
        UiKit.OnTop(_window.root, 40);
        _window.title.text = "Laws of " + civ.DisplayName;
        _shown = null;
        Refresh();
    }

    // The years go on while the window is open.
    private void Update()
    {
        if (_window != null && _window.root.activeInHierarchy)
            Refresh();
    }

    private void Refresh()
    {
        List<KeyValuePair<string, string>> rows = Rows();
        StringBuilder all = new StringBuilder();
        foreach (KeyValuePair<string, string> row in rows)
            all.Append(row.Key).Append('|').Append(row.Value).Append('\n');
        if (all.ToString() == _shown)
            return;
        _shown = all.ToString();
        Vector2 scrolled = _window.content.anchoredPosition;
        UiKit.Clear(_window.content);
        for (int i = 0; i < rows.Count; i++)
        {
            if (i > 0)
                UiKit.Rule(_window.content);
            if (rows[i].Key.Length > 0)
                UiKit.Text(_window.content, "Title", "<b>" + rows[i].Key + "</b>", 19f);
            UiKit.Text(_window.content, "Text", rows[i].Value, 15f);
        }
        _window.content.anchoredPosition = scrolled;
    }

    private List<KeyValuePair<string, string>> Rows()
    {
        List<KeyValuePair<string, string>> rows = new List<KeyValuePair<string, string>>();
        void Add(string title, string text) => rows.Add(new KeyValuePair<string, string>(title, text));

        Add("", "<i>When a sentence has the right words for what they are going through, it becomes a law. With the subject \"" +
                Laws.Repeal + "\", the same words repeal it. " + (_civ.Votes
                    ? "Their social life is strong: they vote on every law. They follow you more if they trust you, and if the law suits them."
                    : "Their chiefs decide. With a stronger social life, they would vote.") + "</i>");
        HashSet<string> known = _civ.UsableWords();
        bool any = false;
        foreach (Laws.Situation situation in Laws.All)
        {
            JsonParser.SituationState state = _civ.StateOf(situation.id);
            Laws.Law law = state != null ? Laws.Find(state.law) : null;
            if (state == null || (!state.active && law == null))
                continue;
            any = true;
            StringBuilder text = new StringBuilder();
            if (law != null)
                text.Append("In force since year ").Append(state.lawYear).Append(": <b>").Append(law.title).Append("</b>. They ")
                    .Append(law.text).Append(".\n");
            if (state.active)
            {
                text.Append("They ").Append(situation.text).Append(". ")
                    .Append(law != null ? "They could change the law:" : situation.crisis ? "They need a law:" : "They could make a law:");
                bool others = false;
                foreach (Laws.Law other in situation.laws)
                {
                    if (!_civ.CanMake(other))
                        others = true;
                    else if (other != law)
                        text.Append("\n- to ").Append(other.text).Append(other.leaning != null ? " (" + Why(other.leaning.Value) + ")" : "")
                            .Append(": ").Append(Words(other, known));
                }
                if (others)
                    text.Append("\n<i>With other leanings, they would have other ideas too.</i>");
            }
            else
                text.Append("What it was made for is over, and it will be forgotten one day.");
            Add(situation.title, text.ToString());
        }
        if (!any)
            Add("No laws", "They have no laws, and nothing calls for one yet.");
        List<JsonParser.Saying> legends = _civ.Legends;
        if (legends.Count > 0)
        {
            StringBuilder text = new StringBuilder();
            foreach (JsonParser.Saying legend in legends)
                text.Append("- <b>").Append(legend.told).Append("</b>, ").Append(legend.kind).Append(" since year ").Append(legend.since)
                    .Append(legend.told == legend.said ? ". It is what you said." : ". You said \"" + legend.said + "\".").Append('\n');
            Add("What they say that you said", text.Append("<i>").Append(_civ.LegendHelp()).Append("</i>").ToString());
        }
        return rows;
    }

    /// <summary>The leaning that gives them the idea of a law.</summary>
    private static string Why(Laws.Leaning leaning)
    {
        return leaning == Laws.Leaning.Religion ? "as they are devout" : leaning == Laws.Leaning.Social ? "as they are close"
            : leaning == Laws.Leaning.Science ? "as they are learned" : "as they are conquerors";
    }

    private static string Words(Laws.Law law, HashSet<string> known)
    {
        string words = Known(law.words, known);
        if (words == null)
            return "they don't know the words for it yet";
        if (law.with == null)
            return words;
        string with = Known(law.with, known);
        return with == null ? "they don't know the words for it yet" : words + " with " + with;
    }

    private static string Known(string[] words, HashSet<string> known)
    {
        List<string> mine = new List<string>(System.Array.FindAll(words, known.Contains));
        return mine.Count == 0 ? null : "<b>" + string.Join("</b>, <b>", mine) + "</b>";
    }
}
