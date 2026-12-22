using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design.Serialization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The log of what happens (new technologies, research, words): each message in its own box, sized to its
/// text, the boxes stacked one above another (newest at the bottom), shown while they're visible.
/// </summary>
public class Notifications : MonoBehaviour
{
    public static Notifications Instance;
    [Tooltip("Seconds each message stays on screen.")]
    [Min(0.5f)] public float secondsPerMessage = 10f;
    [SerializeField] private GameObject _text;
    public Color textColor = Color.white;
    public float fontSize = 22f;
    [Tooltip("Space between a message's text and the edge of its box (horizontal, vertical).")]
    public Vector2 padding = new Vector2(16f, 12f);
    [Tooltip("Space between two messages.")]
    public float spacing = 6f;
    [Tooltip("Space kept between the log and the edges of the screen, clear of the gold frame and its corner curls " +
             "(horizontal, vertical).")]
    public Vector2 borderMargin = new Vector2(60f, 70f);
    [Tooltip("Height of the log: when its messages need more, the oldest go early.")]
    public float logHeight = 340f;
    private List<GameObject> _texts;
    /// <summary>When each message of _texts goes away (Time.time).</summary>
    private readonly Dictionary<GameObject, float> _until = new Dictionary<GameObject, float>();
    private RectTransform _rectTr;

    public void AddText(string currentText)
    {
        // The log hides when it's empty.
        gameObject.SetActive(true);
        GameObject go = Instantiate(_text, Vector3.zero, Quaternion.identity, gameObject.transform);
        go.transform.localScale = Vector3.one;
        go.tag = "Notifications";
        // The theme leaves "Art Nouveau" objects alone: it would turn the box into a large panel, whose corner
        // curls run under the text.
        go.name = "Art Nouveau notification";
        TextMeshProUGUI text = go.GetComponentInChildren<TextMeshProUGUI>();
        text.text = currentText;
        // Dressed at once, rather than at the theme's next scan.
        if (ArtNouveauTheme.AutoApply && ArtNouveauTheme.BodyFont != null)
            text.font = ArtNouveauTheme.BodyFont;
        text.color = textColor;
        text.fontSize = fontSize;
        bool darkText = textColor.grayscale < 0.5f;
        // Centred in its box, clear of the gold edge (the font reaches above its measured lines).
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        // The text fills its box, inside the padding; the box is sized to the text below.
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = padding;
        textRect.offsetMax = -padding;
        // A thin dark outline keeps white readable over the map and the windows; dark text needs none.
        text.outlineColor = new Color32(20, 52, 50, 255);
        text.outlineWidth = darkText ? 0f : 0.2f;

        Image background = go.GetComponent<Image>();
        if (background != null)
        {
            background.raycastTarget = false;
            if (ArtNouveauTheme.AutoApply)
            {
                background.sprite = darkText ? ArtNouveauPainter.PaperToast : ArtNouveauPainter.Toast;
                background.type = Image.Type.Sliced;
                background.color = Color.white;
            }
        }
        _texts.Add(go);
        _until[go] = Time.time + secondsPerMessage;
        Fit(go);
    }

    private void Awake()
    {
        Instance = this;
        _texts = new List<GameObject>();
        _rectTr = GetComponent<RectTransform>();
        _rectTr.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, logHeight);
        // Each box keeps the size of its text: the layout only stacks them.
        VerticalLayoutGroup layout = GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = spacing;
        }
    }

    // Update is called once per frame
    void Update()
    {
        for (int i = _texts.Count - 1; i >= 0; i--)
        {
            if (_texts[i] != null && _until.TryGetValue(_texts[i], out float until) && Time.time < until)
                continue;
            Remove(i);
        }
        if (_texts.Count == 0)
            gameObject.SetActive(false);
    }

    private void Remove(int index)
    {
        GameObject message = _texts[index];
        _texts.RemoveAt(index);
        if (ReferenceEquals(message, null))
            return;
        _until.Remove(message);
        if (message != null)
            Destroy(message);
    }

    /// <summary>Moves the log, and shrinks it if it must, to stay borderMargin away from the screen's edges.</summary>
    private void KeepOffBorders()
    {
        RectTransform canvas = _rectTr.parent as RectTransform;
        if (canvas == null)
            return;
        Rect area = canvas.rect;
        Vector2 low = area.min + borderMargin, high = area.max - borderMargin;
        // The log's rectangle in its parent.
        Vector2 corner = (Vector2)_rectTr.localPosition + _rectTr.rect.min;
        Vector2 size = Vector2.Min(_rectTr.rect.size, high - low);
        Vector2 wanted = Vector2.Max(low, Vector2.Min(corner, high - size));
        if (size.x < _rectTr.rect.width - 0.5f)
            _rectTr.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
        if (size.y < _rectTr.rect.height - 0.5f)
            _rectTr.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        Vector2 shift = wanted - ((Vector2)_rectTr.localPosition + _rectTr.rect.min);
        if (shift.sqrMagnitude > 0.25f)
            _rectTr.localPosition += (Vector3)shift;
    }

    /// <summary>
    /// Sizes every box to its text again (the theme may change their font after they appear), and drops the
    /// oldest messages that no longer fit in the log.
    /// </summary>
    private void LateUpdate()
    {
        KeepOffBorders();
        float used = 0f;
        for (int i = _texts.Count - 1; i >= 0; i--)
        {
            if (_texts[i] == null)
            {
                Remove(i);
                continue;
            }
            used += Fit(_texts[i]) + spacing;
            if (used > _rectTr.rect.height && i < _texts.Count - 1)
            {
                // Older than what fits: it would be pushed out of the log.
                for (int j = i; j >= 0; j--)
                    Remove(j);
                break;
            }
        }
    }

    /// <summary>Sizes a message's box to its text, no wider than the log; returns its height.</summary>
    private float Fit(GameObject box)
    {
        TextMeshProUGUI text = box.GetComponentInChildren<TextMeshProUGUI>();
        RectTransform rect = (RectTransform)box.transform;
        if (text == null)
            return rect.rect.height;
        float maxWidth = Mathf.Max(40f, _rectTr.rect.width - 2f * padding.x);
        float width = Mathf.Min(text.GetPreferredValues(text.text).x, maxWidth);
        float height = text.GetPreferredValues(text.text, width, 0f).y;
        Vector2 size = new Vector2(Mathf.Ceil(width) + 2f * padding.x, Mathf.Ceil(height) + 2f * padding.y);
        if (rect.sizeDelta != size)
            rect.sizeDelta = size;
        return size.y;
    }
}
