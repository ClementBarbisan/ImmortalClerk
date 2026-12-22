using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hovering a word in a word picker shows how it would move the civilisation's leanings (before the subject
/// and trust scale it), and whether they have heard it too often lately.
/// </summary>
public class WordTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private JsonParser.Word _word;
    private Civilisation _civ;

    private static GameObject _box;
    private static TextMeshProUGUI _text;
    private static WordTooltip _shown;

    public static void Attach(GameObject card, JsonParser.Word word, Civilisation civ)
    {
        if (card == null || word == null)
            return;
        WordTooltip tip = card.GetComponent<WordTooltip>();
        if (tip == null)
            tip = card.AddComponent<WordTooltip>();
        tip._word = word;
        tip._civ = civ;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null || _word == null)
            return;
        if (_box == null)
            Build(canvas);
        _shown = this;
        _box.SetActive(true);
        _box.transform.SetAsLastSibling();
        _text.text = Describe();
        Place();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_shown == this && _box != null)
            _box.SetActive(false);
    }

    private void OnDisable()
    {
        if (_shown == this && _box != null)
            _box.SetActive(false);
    }

    private void Update()
    {
        if (_shown == this && _box != null && _box.activeSelf)
        {
            // In ink: the theme writes text that isn't on a parchment panel in ivory.
            _text.color = ArtNouveauPainter.Ink;
            _text.outlineWidth = 0f;
            Place();
        }
    }

    private string Describe()
    {
        string[] names = { "Religion", "Social", "Science", "Conquest" };
        System.Text.StringBuilder text = new System.Text.StringBuilder();
        text.Append("<b>").Append(Player.Instance != null && Player.Instance.debug ? _word.name : "This word").Append("</b>");
        for (int i = 0; i < 4; i++)
        {
            float value = _word.value[i];
            if (Mathf.Approximately(value, 0f))
                continue;
            string colour = value > 0f ? "#2E6B3A" : "#8A2A2A";
            text.Append("\n").Append(names[i]).Append("  <color=").Append(colour).Append("><b>")
                .Append(value > 0f ? "+" : "\u2212").Append(Mathf.Abs(value).ToString("0.#")).Append("</b></color>");
        }
        if (_civ != null && _civ.Freshness(_word.name) < 1f)
            text.Append("\n<i>Heard often lately: it moves them less.</i>");
        return text.ToString();
    }

    private static void Build(Transform canvas)
    {
        _box = new GameObject("Word tooltip", typeof(RectTransform), typeof(Image), typeof(ContentSizeFitter),
            typeof(VerticalLayoutGroup));
        RectTransform rect = (RectTransform)_box.transform;
        rect.SetParent(canvas, false);
        rect.pivot = new Vector2(0f, 1f);
        Image image = _box.GetComponent<Image>();
        // A plain ivory box with a thin gold border.
        image.color = ArtNouveauPainter.Ivory;
        Outline border = _box.AddComponent<Outline>();
        border.effectColor = ArtNouveauPainter.Gold;
        border.effectDistance = new Vector2(2f, -2f);
        image.raycastTarget = false;
        UiKit.OnTop(_box, 70);
        VerticalLayoutGroup layout = _box.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        ContentSizeFitter fitter = _box.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // Named for the theme to leave it as it is (it would turn it into a parchment panel).
        _box.name = "Art Nouveau tooltip";
        _text = UiKit.Text(rect, "Text", "", 15f);
        _text.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// <summary>Just right of and below the pointer, kept on screen.</summary>
    private static void Place()
    {
        RectTransform rect = (RectTransform)_box.transform;
        RectTransform canvas = (RectTransform)rect.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, Input.mousePosition, null, out Vector2 local);
        Vector2 size = rect.rect.size;
        Rect bounds = canvas.rect;
        Vector2 position = local + new Vector2(18f, -18f);
        position.x = Mathf.Min(position.x, bounds.xMax - size.x - 8f);
        position.y = Mathf.Max(position.y, bounds.yMin + size.y + 8f);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
    }
}
