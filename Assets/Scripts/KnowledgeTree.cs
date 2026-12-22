using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A civilisation's tree of knowledge: the categories it discovered, those it is researching, and, as "?",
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
            "to it (they will trust you a little less).</i>", 15f);

        Section(content, "Discovered (" + known.Count + ")", known, Card.Known);
        if (researching.Count > 0)
            Section(content, "Being researched", researching, Card.Researching);
        Section(content, "Within reach (" + reachable.Count + ")", reachable, Card.Reachable);
        UiKit.Text(content, "Beyond",
            beyond > 0
                ? "<i>" + beyond + " more categories lie beyond, out of reach for now.</i>"
                : "<i>Nothing lies beyond: every category is within reach.</i>", 15f);
    }

    private enum Card { Known, Researching, Reachable }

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

    private void BuildCard(Transform parent, JsonParser.Technos tech, Card kind)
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
            Image picture = UiKit.Picture(card.transform, _civ.GetTechSprite(tech.name), 72f);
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
