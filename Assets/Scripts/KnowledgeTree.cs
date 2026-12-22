using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A civilisation's tree of knowledge: the categories it discovered, linked to the two each grew out of, those it is researching, and, as "?",
/// those within reach (both their roots are known). Clicking a "?" asks the word keepers which two
/// categories lead to it, which costs some of the civilisation's trust. Categories further away are only
/// counted.
/// </summary>
public class KnowledgeTree : MonoBehaviour
{
    [Tooltip("Trust a hint costs.")]
    public float hintCost = 6f;

    private Civilisation _civ;
    private UiKit.Window _window;

    public void Open(Civilisation civ, RectTransform parent)
    {
        _civ = civ;
        if (_window == null)
            _window = UiKit.MakeWindow(parent, "Tree of knowledge", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f));
        _window.root.SetActive(true);
        _window.root.transform.SetAsLastSibling();
        // Over the log's messages, under the chapter cards.
        UiKit.OnTop(_window.root, 40);
        _window.title.text = "Tree of knowledge of " + civ.DisplayName;
        Build();
    }

    private void Build()
    {
        RectTransform content = _window.content;
        UiKit.Clear(content);
        List<JsonParser.Technos> tree = _civ.data.TechnologyTree;
        Dictionary<string, int> depth = Depths(tree);

        List<JsonParser.Technos> known = new List<JsonParser.Technos>();
        List<JsonParser.Technos> researching = new List<JsonParser.Technos>();
        List<JsonParser.Technos> reachable = new List<JsonParser.Technos>();
        int beyond = 0;
        foreach (JsonParser.Technos tech in tree)
        {
            if (tech.learned)
                known.Add(tech);
            else if (tech.useable)
                researching.Add(tech);
            else if (tech.dependances.TrueForAll(d => tree.Exists(t => t.name == d && t.learned)))
                reachable.Add(tech);
            else
                beyond++;
        }
        known.Sort((a, b) => depth[a.name].CompareTo(depth[b.name]));

        UiKit.Text(content, "Intro",
            "<i>Each category grows out of two others: a sentence with a verb of one and an object of the other " +
            "starts its research. A <b>?</b> is within reach; click it to ask the word keepers which two lead " +
            "to it (they will trust you a little less). Point at a discovery to follow its links.</i>", 15f);

        UiKit.Rule(content);
        UiKit.Text(content, "Heading", "<b><smallcaps>Discovered (" + known.Count + ")</smallcaps></b>", 20f);
        LinkedCards(content, known, depth);
        if (researching.Count > 0)
            Section(content, "Being researched", researching, Card.Researching);
        Section(content, "Within reach (" + reachable.Count + ")", reachable, Card.Reachable);
        UiKit.Text(content, "Beyond",
            beyond > 0
                ? "<i>" + beyond + " more categories lie beyond, out of reach for now.</i>"
                : "<i>Nothing lies beyond: every category is within reach.</i>", 15f);
    }

    private enum Card { Known, Researching, Reachable }

    private const float CardWidth = 112f, CardHeight = 98f, ColumnGap = 10f, RowGap = 46f;

    /// <summary>The discoveries in rows, the oldest roots on top, each linked to the two it grew out of.</summary>
    private void LinkedCards(RectTransform content, List<JsonParser.Technos> known, Dictionary<string, int> depth)
    {
        // The window may have just been made: its width is only known once laid out.
        Canvas.ForceUpdateCanvases();
        float width = content.rect.width;
        int perRow = width > CardWidth ? Mathf.Max(1, Mathf.FloorToInt((width - 16f + ColumnGap) / (CardWidth + ColumnGap))) : 7;

        GameObject area = new GameObject("Linked cards", typeof(RectTransform), typeof(LayoutElement));
        area.transform.SetParent(content, false);
        GameObject linksObject = new GameObject("Links", typeof(RectTransform), typeof(CanvasRenderer));
        linksObject.transform.SetParent(area.transform, false);
        UiKit.Stretch((RectTransform)linksObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TreeLinks links = linksObject.AddComponent<TreeLinks>();
        links.raycastTarget = false;

        Dictionary<string, RectTransform> cards = new Dictionary<string, RectTransform>();
        int row = 0;
        for (int start = 0; start < known.Count;)
        {
            int end = start;
            while (end < known.Count && depth[known[end].name] == depth[known[start].name])
                end++;
            // Each card as close as can be to under its roots, so fewer links cross.
            List<JsonParser.Technos> level = known.GetRange(start, end - start);
            Dictionary<string, float> under = new Dictionary<string, float>();
            for (int i = 0; i < level.Count; i++)
                under[level[i].name] = MiddleOfRoots(level[i], cards) + i * 0.01f;
            level.Sort((a, b) => under[a.name].CompareTo(under[b.name]));
            int rows = Mathf.CeilToInt(level.Count / (float)perRow);
            for (int r = 0; r < rows; r++, row++)
            {
                // A long level is dealt over its rows, so each row still spans the whole width.
                List<JsonParser.Technos> line = new List<JsonParser.Technos>();
                for (int i = r; i < level.Count; i += rows)
                    line.Add(level[i]);
                for (int i = 0; i < line.Count; i++)
                {
                    RectTransform card = BuildCard(area.transform, line[i], Card.Known);
                    card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
                    card.pivot = new Vector2(0.5f, 1f);
                    card.sizeDelta = new Vector2(CardWidth, CardHeight);
                    card.anchoredPosition = new Vector2((i - (line.Count - 1) / 2f) * (CardWidth + ColumnGap),
                        -6f - row * (CardHeight + RowGap));
                    foreach (string root in new HashSet<string>(line[i].dependances))
                        if (cards.TryGetValue(root, out RectTransform rootCard))
                            links.Add(rootCard, card);
                    cards[line[i].name] = card;
                    TreeCard pointed = card.GetComponentInChildren<Image>().gameObject.AddComponent<TreeCard>();
                    pointed.GetComponent<Image>().raycastTarget = true;
                    pointed.links = links;
                    pointed.card = card;
                }
            }
            start = end;
        }
        LayoutElement size = area.GetComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 12f + row * (CardHeight + RowGap) - RowGap;
    }

    private static float MiddleOfRoots(JsonParser.Technos tech, Dictionary<string, RectTransform> cards)
    {
        float sum = 0f;
        int count = 0;
        foreach (string root in tech.dependances)
        {
            if (!cards.TryGetValue(root, out RectTransform card))
                continue;
            sum += card.anchoredPosition.x;
            count++;
        }
        return count > 0 ? sum / count : 0f;
    }

    private void Section(RectTransform content, string heading, List<JsonParser.Technos> techs, Card kind)
    {
        UiKit.Rule(content);
        UiKit.Text(content, "Heading", "<b><smallcaps>" + heading + "</smallcaps></b>", 20f);
        if (techs.Count == 0)
        {
            UiKit.Text(content, "None", "<i>None.</i>", 15f);
            return;
        }
        GameObject gridObject = new GameObject("Cards", typeof(RectTransform), typeof(GridLayoutGroup));
        gridObject.transform.SetParent(content, false);
        GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(112f, 128f);
        grid.spacing = new Vector2(10f, 10f);
        grid.childAlignment = TextAnchor.UpperLeft;
        foreach (JsonParser.Technos tech in techs)
            BuildCard(gridObject.transform, tech, kind);
    }

    private RectTransform BuildCard(Transform parent, JsonParser.Technos tech, Card kind)
    {
        GameObject card = new GameObject(tech.name, typeof(RectTransform), typeof(VerticalLayoutGroup));
        card.transform.SetParent(parent, false);
        VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        bool hinted = _civ.data.hints != null && _civ.data.hints.Contains(tech.name);
        if (kind == Card.Reachable)
        {
            // A question mark; clicking it buys the hint.
            Button button = UiKit.MakeButton(card.transform, "?", 34f, hinted ? null : (UnityEngine.Events.UnityAction)(() => Hint(tech)));
            LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 72f;
            size.minHeight = size.preferredHeight = 72f;
            button.interactable = !hinted;
        }
        else
        {
            Image picture = UiKit.Picture(card.transform, null, 72f);
            _civ.ShowTech(picture, tech.name);
            if (kind == Card.Researching)
                picture.color = new Color(1f, 1f, 1f, 0.45f);
        }

        string label = kind == Card.Known ? tech.name
            : kind == Card.Researching ? tech.name + "\n" + Mathf.Max(0, Mathf.CeilToInt(tech.time)) + " years"
            : hinted ? CivilisationJournal.JoinAnd(tech.dependances) : "?";
        TextMeshProUGUI text = UiKit.Text(card.transform, "Name", label, 14f, TextAlignmentOptions.Top);
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = 14f;
        return (RectTransform)card.transform;
    }

    private void Hint(JsonParser.Technos tech)
    {
        // Half the trust with the Great Library achievement.
        float cost = Achievements.Has(Achievements.Scholars) ? hintCost / 2f : hintCost;
        // The first one is free with the First Light achievement.
        if (Achievements.Has(Achievements.FirstLight) && (_civ.data.hints == null || _civ.data.hints.Count == 0))
            cost = 0f;
        _civ.BuyHint(tech.name, cost);
        Concepts.Concept concept = Concepts.Find(tech.name);
        if (Notifications.Instance != null)
            Notifications.Instance.AddText("The word keepers whisper: try " +
                                           CivilisationJournal.JoinAnd(tech.dependances) +
                                           (concept != null ? " - " + concept.clue + "." : "."));
        if (_window.root.activeInHierarchy)
            Build();
    }

    /// <summary>How deep each category lies: 0 for the starting ones, then one more than its deepest root.</summary>
    private static Dictionary<string, int> Depths(List<JsonParser.Technos> tree)
    {
        Dictionary<string, int> depth = new Dictionary<string, int>();
        for (int pass = 0; pass < tree.Count && depth.Count < tree.Count; pass++)
        {
            foreach (JsonParser.Technos tech in tree)
            {
                if (depth.ContainsKey(tech.name))
                    continue;
                int deepest = -1;
                bool ready = true;
                foreach (string root in tech.dependances)
                {
                    if (!depth.TryGetValue(root, out int d))
                    {
                        ready = false;
                        break;
                    }
                    deepest = Mathf.Max(deepest, d);
                }
                if (ready)
                    depth[tech.name] = deepest + 1;
            }
        }
        foreach (JsonParser.Technos tech in tree)
            if (!depth.ContainsKey(tech.name))
                depth[tech.name] = 99;
        return depth;
    }
}
