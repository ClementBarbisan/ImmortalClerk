using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A chapter card when a civilisation's age ends: its title, the chronicler's story, the picture of its
/// latest discovery and how its leanings moved. It shows over the map for a while, one at a time, or until its
/// Close button is clicked.
/// </summary>
public class EraSummary : MonoBehaviour
{
    [Tooltip("Seconds a chapter card stays, unless the pointer is on it.")]
    public static float SecondsShown = 25f;

    private static EraSummary _instance;
    private readonly Queue<System.Action> _waiting = new Queue<System.Action>();
    private GameObject _card;
    private Image _picture;
    private TextMeshProUGUI _heading, _story, _shift;
    private float _hideAt;

    public static void Show(string civName, int year, string title, string story, string shift, Sprite picture,
        System.Func<Sprite> better = null)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_instance == null)
            _instance = new GameObject("Era summaries").AddComponent<EraSummary>();
        _instance._waiting.Enqueue(() => _instance.Display(canvas, civName, year, title, story, shift, picture, better));
    }

    private void Update()
    {
        bool showing = _card != null && _card.activeSelf;
        if (showing && Time.unscaledTime >= _hideAt && !Hovered())
            _card.SetActive(false);
        else if (!showing && _waiting.Count > 0)
            _waiting.Dequeue()();
    }

    private bool Hovered()
    {
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_card.transform,
            UiKit.PointerPosition, null);
    }

    private void Display(Transform canvas, string civName, int year, string title, string story, string shift,
        Sprite picture, System.Func<Sprite> better)
    {
        if (_card == null)
            Build(canvas);
        _card.SetActive(true);
        _card.transform.SetAsLastSibling();
        _heading.text = "<smallcaps>" + civName + ", year " + year + "</smallcaps>\n<b>" + title + "</b>";
        _story.text = "<i>" + Shorten(story, 360) + "</i>";
        _shift.text = string.IsNullOrEmpty(shift) ? "Their leanings held steady." : "Their leanings moved: " + shift + ".";
        // A better picture may arrive while the card is up.
        PictureSlot.Show(_picture, () => better?.Invoke(), () => picture);
        _picture.transform.parent.gameObject.SetActive(picture != null);
        _hideAt = Time.unscaledTime + SecondsShown;
    }

    /// <summary>The story cut after its last whole sentence that fits, so it stays on the card.</summary>
    private static string Shorten(string story, int max)
    {
        if (story.Length <= max)
            return story;
        int end = story.LastIndexOf(". ", max, System.StringComparison.Ordinal);
        return end > 40 ? story.Substring(0, end + 1) : story.Substring(0, max) + "\u2026";
    }

    private void Build(Transform canvas)
    {
        _card = new GameObject("Chapter card", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)_card.transform;
        rect.SetParent(canvas, false);
        UiKit.Stretch(rect, new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.54f), Vector2.zero, Vector2.zero);
        _card.GetComponent<Image>().color = Color.white;
        UiKit.OnTop(_card, 60);
        // Closed by its own button only, so a click meant for the window behind isn't lost on it.
        Button close = UiKit.MakeButton(rect, "X", 17f, () => _card.SetActive(false));
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(32f, 32f);
        closeRect.anchoredPosition = new Vector2(-54f, -42f);

        RectTransform row = UiKit.Row(rect, 20f);
        UiKit.Stretch(row, Vector2.zero, Vector2.one, new Vector2(44f, 36f), new Vector2(-44f, -36f));
        row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

        GameObject holder = new GameObject("Picture", typeof(RectTransform), typeof(LayoutElement));
        holder.transform.SetParent(row, false);
        LayoutElement holderSize = holder.GetComponent<LayoutElement>();
        holderSize.minWidth = holderSize.preferredWidth = 150f;
        holderSize.minHeight = holderSize.preferredHeight = 150f;
        _picture = UiKit.Picture(holder.transform, null, 150f);
        UiKit.Stretch((RectTransform)_picture.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        RectTransform column = UiKit.Column(row, 8f);
        _heading = UiKit.Text(column, "Heading", "", 22f);
        // Clear of the Close button in the corner.
        _heading.margin = new Vector4(0f, 0f, 44f, 0f);
        _story = UiKit.Text(column, "Story", "", 15f);
        _shift = UiKit.Text(column, "Shift", "", 14f);
    }
}
