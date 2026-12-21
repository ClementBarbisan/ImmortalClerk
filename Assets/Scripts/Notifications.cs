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
    public float TimeVisible = 0;
    [SerializeField] private GameObject _text;
    public Color textColor = Color.white;
    public float fontSize = 22f;
    [Tooltip("Space between a message's text and the edge of its box (horizontal, vertical).")]
    public Vector2 padding = new Vector2(16f, 12f);
    [Tooltip("Space between two messages.")]
    public float spacing = 6f;
    private List<GameObject> _texts;
    private RectTransform _rectTr;

    public void AddText(string currentText)
    {
        GameObject go = Instantiate(_text, Vector3.zero, Quaternion.identity, gameObject.transform);
        go.transform.localScale = Vector3.one;
        go.tag = "Notifications";
        TextMeshProUGUI text = go.GetComponentInChildren<TextMeshProUGUI>();
        text.text = currentText;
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
        // A thin dark outline keeps white readable over the map and the windows.
        text.outlineColor = new Color32(20, 52, 50, 255);
        text.outlineWidth = 0.2f;

        Image background = go.GetComponent<Image>();
        if (background != null)
        {
            background.raycastTarget = false;
            if (ArtNouveauTheme.AutoApply)
            {
                background.sprite = ArtNouveauPainter.Toast;
                background.type = Image.Type.Sliced;
                background.color = Color.white;
            }
        }
        _texts.Add(go);
        Fit(go);
    }

    private void Awake()
    {
        Instance = this;
        _texts = new List<GameObject>();
        _rectTr = GetComponent<RectTransform>();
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
        if (TimeVisible <= 0)
        {
            for (int i = 0; i < _texts.Count; i++)
                Destroy(_texts[i]);
            _texts.Clear();
            gameObject.SetActive(false);
        }

        if (TimeVisible > 0)
            TimeVisible -= Time.deltaTime;
    }

    /// <summary>
    /// Sizes every box to its text again (the theme may change their font after they appear), and drops the
    /// oldest messages that no longer fit in the log.
    /// </summary>
    private void LateUpdate()
    {
        float used = 0f;
        for (int i = _texts.Count - 1; i >= 0; i--)
        {
            if (_texts[i] == null)
            {
                _texts.RemoveAt(i);
                continue;
            }
            used += Fit(_texts[i]) + spacing;
            if (used > _rectTr.rect.height && i < _texts.Count - 1)
            {
                // Older than what fits: it would be pushed out of the log.
                for (int j = i; j >= 0; j--)
                    Destroy(_texts[j]);
                _texts.RemoveRange(0, i + 1);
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
