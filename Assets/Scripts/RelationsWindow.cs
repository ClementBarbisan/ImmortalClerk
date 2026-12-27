using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A civilisation's relations with the others, opened from its window: who it is at war or allied with, and a
/// button to have it ask for peace or leave the alliance (see Diplomacy). When someone would refuse, the button
/// is off and the row says why. An envoy can be sent to anyone (EnvoyWindow), and an expedition to anyone in reach,
/// to the ruins of the fallen peoples, or into the unknown.
/// </summary>
public class RelationsWindow : MonoBehaviour
{
    private Civilisation _civ;
    private UiKit.Window _window;
    /// <summary>The rows and buttons shown, and everything they say.</summary>
    private string _shape, _shown;
    /// <summary>What can change without rebuilding the rows: their texts, and which buttons are allowed.</summary>
    private readonly List<TMPro.TextMeshProUGUI> _texts = new List<TMPro.TextMeshProUGUI>();
    private readonly List<Button> _actions = new List<Button>(), _envoys = new List<Button>(),
        _expeditions = new List<Button>();
    private TMPro.TextMeshProUGUI _envoyText, _expeditionText;

    public void Open(Civilisation civ, RectTransform parent)
    {
        _civ = civ;
        if (_window == null)
            _window = UiKit.MakeWindow(parent, "Relations window", new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f));
        _window.root.SetActive(true);
        _window.root.transform.SetAsLastSibling();
        // Over the log's messages, under the chapter cards.
        UiKit.OnTop(_window.root, 40);
        _window.title.text = "Relations of " + civ.DisplayName;
        _shape = _shown = null;
        Refresh();
    }

    // The years go on while the window is open: wars start and end, and trust moves.
    private void Update()
    {
        if (_window != null && _window.root.activeInHierarchy)
            Refresh();
    }

    private class Row
    {
        public string title, text, action;
        public bool allowed;
        /// <summary>Who an envoy can be sent to from this row.</summary>
        public Civilisation envoyTo;
        /// <summary>Who an expedition can visit from this row, and whether they know the way.</summary>
        public Civilisation visit;
        public bool reach;
        public UnityEngine.Events.UnityAction act;
    }

    /// <summary>
    /// Brings the rows up to date. A text that changes (the years go on) is written in place; the rows are only
    /// rebuilt when there are others, or other buttons: they would flash, and a button must survive a click.
    /// </summary>
    private void Refresh()
    {
        List<Row> rows = Rows();
        Diplomacy diplomacy = Diplomacy.Instance;
        string noEnvoy = diplomacy != null ? diplomacy.WhyNoEnvoy(_civ) : null;
        string noExpedition = diplomacy != null ? diplomacy.WhyNoExpedition(_civ) : null;
        StringBuilder says = new StringBuilder(noEnvoy).Append(noExpedition), shape = new StringBuilder();
        foreach (Row row in rows)
        {
            shape.Append(row.title).Append('|').Append(string.IsNullOrEmpty(row.text)).Append('|').Append(row.action).Append('\n');
            says.Append(row.title).Append('|').Append(row.text).Append('|').Append(row.action).Append(row.allowed).Append(row.reach).Append('\n');
        }
        if (says.ToString() == _shown)
            return;
        _shown = says.ToString();
        string envoyText = "<i>" + (noEnvoy ?? "An envoy can carry three words of your choice to any civilisation.") + "</i>";
        string expeditionText = "<i>" + (noExpedition ?? "An expedition can leave now. Visitors make friends, or start a war if their " +
                                                         "people is warlike.") + "</i>";
        if (shape.ToString() == _shape)
        {
            if (_expeditionText != null)
                _expeditionText.text = expeditionText;
            if (_envoyText != null)
                _envoyText.text = envoyText;
            for (int i = 0; i < rows.Count; i++)
            {
                if (_texts[i] != null)
                    _texts[i].text = rows[i].text;
                if (_actions[i] != null)
                    UiKit.Allow(_actions[i], rows[i].allowed);
                if (_envoys[i] != null)
                    UiKit.Allow(_envoys[i], noEnvoy == null);
                if (_expeditions[i] != null)
                    UiKit.Allow(_expeditions[i], noExpedition == null && rows[i].reach);
            }
            return;
        }
        _shape = shape.ToString();
        _texts.Clear();
        _actions.Clear();
        _envoys.Clear();
        _expeditions.Clear();
        _envoyText = _expeditionText = null;

        Vector2 scrolled = _window.content.anchoredPosition;
        UiKit.Clear(_window.content);
        if (diplomacy != null)
            UiKit.Text(_window.content, "Intro",
                "<i>If they trust you at " + Mathf.RoundToInt(diplomacy.trustToAsk) + " or more, they will ask for peace or " +
                "leave an alliance on your advice. Peace costs " + Mathf.RoundToInt(diplomacy.peaceCost) +
                " trust and brings a truce of " + diplomacy.truceYears + " years; leaving an alliance costs " +
                Mathf.RoundToInt(diplomacy.breakCost) + " trust.</i>", 15f);
        if (diplomacy != null)
        {
            _envoyText = UiKit.Text(_window.content, "Envoys", envoyText, 15f);
            _expeditionText = UiKit.Text(_window.content, "Expeditions", expeditionText, 15f);
        }
        foreach (Row row in rows)
        {
            UiKit.Rule(_window.content);
            RectTransform line = UiKit.Row(_window.content);
            line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            RectTransform column = UiKit.Column(line);
            UiKit.Text(column, "Title", "<b>" + row.title + "</b>", 19f);
            _texts.Add(string.IsNullOrEmpty(row.text) ? null : UiKit.Text(column, "Text", row.text, 15f));
            RectTransform buttons = UiKit.Column(line, 6f);
            buttons.GetComponent<LayoutElement>().flexibleWidth = 0f;
            _actions.Add(row.action == null ? null : AddButton(buttons, row.action, row.act, row.allowed));
            Civilisation to = row.envoyTo;
            _envoys.Add(to == null ? null : AddButton(buttons, "Send an envoy", () => OpenEnvoy(to), noEnvoy == null));
            Civilisation visit = row.visit;
            _expeditions.Add(visit == null ? null : AddButton(buttons, "Send an expedition",
                () => { diplomacy.SendExpedition(_civ, visit); }, noExpedition == null && row.reach));
        }
        _window.content.anchoredPosition = scrolled;
    }

    private static Button AddButton(Transform parent, string label, UnityEngine.Events.UnityAction act, bool allowed)
    {
        Button button = UiKit.MakeButton(parent, label, 15f, act);
        LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = 170f;
        size.minHeight = size.preferredHeight = 34f;
        UiKit.Allow(button, allowed);
        return button;
    }

    private void OpenEnvoy(Civilisation to)
    {
        EnvoyWindow envoy = GetComponent<EnvoyWindow>();
        if (envoy == null)
            envoy = gameObject.AddComponent<EnvoyWindow>();
        envoy.Open(_civ, to, (RectTransform)_window.root.transform.parent);
    }

    private const string NoWay = "They don't know the way: it takes ships or flight, or herding or the word \"road\" on the same land.";

    private List<Row> Rows()
    {
        List<Row> wars = new List<Row>(), alliances = new List<Row>(), others = new List<Row>(), fallen = new List<Row>();
        Diplomacy diplomacy = Diplomacy.Instance;
        if (diplomacy != null)
        {
            Civilisation[] civs = FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            System.Array.Sort(civs, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (Civilisation civ in civs)
            {
                if (civ == _civ)
                    continue;
                Civilisation other = civ;
                if (civ.done)
                {
                    bool way = diplomacy.CanReach(_civ, other);
                    fallen.Add(new Row
                    {
                        title = "The ruins of " + other.DisplayName,
                        visit = other,
                        reach = way,
                        text = way ? "Nobody lives there any more. Something may be left." : NoWay
                    });
                    continue;
                }
                if (Diplomacy.AtWar(_civ, other))
                {
                    string refusal = diplomacy.WhyNoPeace(_civ, other);
                    int years = diplomacy.WarYears(_civ, other), dead = diplomacy.WarDead(_civ, other);
                    wars.Add(new Row
                    {
                        title = "At war with " + other.DisplayName,
                        envoyTo = other,
                        text = "For " + years + (years == 1 ? " year. " : " years. ") +
                               (dead > 0 ? "It took about " + Civilisation.CountPeople(dead) + " of their people. " : "") + (refusal ?? "They would accept peace."),
                        action = "Ask for peace",
                        allowed = refusal == null,
                        act = () => { diplomacy.AskPeace(_civ, other); }
                    });
                }
                else if (Diplomacy.AreAllies(_civ, other))
                {
                    string refusal = diplomacy.WhyNoBreak(_civ);
                    alliances.Add(new Row
                    {
                        title = "Allied with " + other.DisplayName,
                        envoyTo = other,
                        text = refusal ?? "They teach each other words, and never take each other's lands.",
                        action = "Break alliance",
                        allowed = refusal == null,
                        act = () => { diplomacy.BreakAlliance(_civ, other); }
                    });
                }
                else if (diplomacy.TruceLeft(_civ, other) > 0)
                {
                    int years = diplomacy.TruceLeft(_civ, other);
                    others.Insert(0, new Row
                    {
                        title = "Truce with " + other.DisplayName,
                        envoyTo = other,
                        text = years + (years == 1 ? " more year" : " more years") + " without war."
                    });
                }
                else
                {
                    others.Add(new Row
                    {
                        title = other.DisplayName,
                        envoyTo = other,
                        text = "Neither friend nor enemy."
                    });
                }
            }
        }
        wars.AddRange(alliances);
        wars.AddRange(others);
        if (wars.Count == 0)
            wars.Add(new Row { title = "No one is left", text = "The other peoples are gone." });
        foreach (Row row in wars)
        {
            row.visit = row.envoyTo;
            row.reach = row.visit != null && diplomacy.CanReach(_civ, row.visit);
            if (row.visit != null && !row.reach)
                row.text += " " + NoWay;
        }
        wars.AddRange(fallen);
        bool canExplore = Territory.Instance != null && Territory.Instance.CanExplore(_civ);
        if (diplomacy != null)
            wars.Insert(0, new Row
            {
                title = "The unknown",
                text = canExplore ? "Explorers may find old ruins, or only stories. They go further with herding or roads, and across the sea with ships or flight."
                    : "There is nothing but the sea around them: it takes ships or flight to explore.",
                action = "Send explorers",
                allowed = canExplore && diplomacy.WhyNoExpedition(_civ) == null,
                act = () => { diplomacy.SendExplorers(_civ); }
            });
        return wars;
    }
}
