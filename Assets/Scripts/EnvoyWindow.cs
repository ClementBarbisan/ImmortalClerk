using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Three words for an envoy to carry to another people (see Diplomacy.SendEnvoy), chosen among those its own
/// people knows. The window tells how the message sounds before it leaves.
/// </summary>
public class EnvoyWindow : MonoBehaviour
{
    private Civilisation _from, _to;
    private UiKit.Window _window;
    private readonly JsonParser.Word[] _chosen = new JsonParser.Word[3];

    public void Open(Civilisation from, Civilisation to, RectTransform parent)
    {
        _from = from;
        _to = to;
        for (int i = 0; i < 3; i++)
            _chosen[i] = null;
        if (_window == null)
            _window = UiKit.MakeWindow(parent, "Envoy window", new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.92f));
        _window.root.SetActive(true);
        _window.root.transform.SetAsLastSibling();
        // Over the relations it was opened from.
        UiKit.OnTop(_window.root, 42);
        _window.title.text = "An envoy to " + to.DisplayName;
        Build();
        _window.content.anchoredPosition = Vector2.zero;
    }

    private void Build()
    {
        Vector2 scrolled = _window.content.anchoredPosition;
        RectTransform content = _window.content;
        UiKit.Clear(content);
        bool ready = _chosen[0] != null && _chosen[1] != null && _chosen[2] != null;
        RectTransform top = UiKit.Row(content);
        top.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        RectTransform column = UiKit.Column(top);
        UiKit.Text(column, "Message", "<b>\"" + Name(0) + " " + Name(1) + " " + Name(2) + "\"</b>", 22f);
        UiKit.Text(column, "Tone", ready
            ? "<i>" + Diplomacy.DescribeTone(Diplomacy.Tone(Diplomacy.MessageOf(_chosen))) + "</i>"
            : "<i>Choose who, what they do, and to what. Kind words can end a war or bring friends; harsh ones can " +
              "start a war or end a friendship.</i>", 15f);
        Button send = UiKit.MakeButton(top, "Send", 18f, Send);
        LayoutElement size = send.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = 120f;
        size.minHeight = size.preferredHeight = 42f;
        send.interactable = ready;

        string[] headings = { "Who", "Does", "What" };
        for (int kind = 0; kind < 3; kind++)
        {
            UiKit.Rule(content);
            UiKit.Text(content, "Heading", "<b><smallcaps>" + headings[kind] + "</smallcaps></b>", 18f);
            GameObject gridObject = new GameObject("Words", typeof(RectTransform), typeof(GridLayoutGroup));
            gridObject.transform.SetParent(content, false);
            GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(108f, 32f);
            grid.spacing = new Vector2(8f, 6f);
            foreach (JsonParser.Word word in Words(kind))
            {
                JsonParser.Word choice = word;
                int place = kind;
                string label = _chosen[kind] == word ? "<color=#DEBA5C><u>" + word.name + "</u></color>" : word.name;
                UiKit.MakeButton(gridObject.transform, label, 15f, () =>
                {
                    _chosen[place] = choice;
                    Build();
                });
            }
        }
        content.anchoredPosition = scrolled;
    }

    private string Name(int kind)
    {
        return _chosen[kind] != null ? _chosen[kind].name : "...";
    }

    /// <summary>The words of a kind (0 subjects, 1 verbs, 2 objects) the envoy's people can use now.</summary>
    private List<JsonParser.Word> Words(int kind)
    {
        List<JsonParser.Word> words = new List<JsonParser.Word>();
        foreach (JsonParser.Technos tech in _from.data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            List<JsonParser.Word> list = kind == 0 ? tech.words.subjects : kind == 1 ? tech.words.verbs : tech.words.objects;
            words.AddRange(list.FindAll(w => w.useable && _from.ForbiddenBy(w) == null));
        }
        return words;
    }

    private void Send()
    {
        if (Diplomacy.Instance != null && Diplomacy.Instance.SendEnvoy(_from, _to, _chosen))
            _window.root.SetActive(false);
    }
}
