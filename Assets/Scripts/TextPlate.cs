using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A plain dark plate just behind a text, so it reads on snow as well as on the sea. It takes the size of what is
/// written, and only moves when the text does.
/// </summary>
public class TextPlate : MonoBehaviour
{
    private static readonly Color Dark = new Color(0.1f, 0.12f, 0.12f, 0.6f);
    /// <summary>Room left on each side of the text, and how high the plate is for its letters.</summary>
    private const float Side = 8f, Height = 1.1f;

    private TMP_Text _label;
    private RectTransform _rect;

    /// <summary>Puts a plate behind this text, unless it has one.</summary>
    public static void Behind(TMP_Text label)
    {
        Transform parent = label.transform.parent;
        foreach (TextPlate other in parent.GetComponentsInChildren<TextPlate>(true))
            if (other._label == label)
                return;
        // Named "Art Nouveau ..." so the theme leaves it as it is.
        GameObject go = new GameObject("Art Nouveau plate", typeof(RectTransform), typeof(Image));
        go.layer = label.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
        Image image = go.GetComponent<Image>();
        image.color = Dark;
        image.raycastTarget = false;
        TextPlate plate = go.AddComponent<TextPlate>();
        plate._label = label;
        plate._rect = (RectTransform)go.transform;
        plate._rect.sizeDelta = Vector2.zero;
    }

    private void LateUpdate()
    {
        if (_label == null)
            return;
        bool written = _label.textInfo != null && _label.textInfo.characterCount > 0;
        Bounds text = _label.textBounds;
        Vector2 size = written ? new Vector2(text.size.x + 2f * Side, _label.fontSize * Height) : Vector2.zero;
        Vector3 centre = _label.rectTransform.localPosition + (written ? text.center : Vector3.zero);
        if ((_rect.sizeDelta - size).sqrMagnitude > 0.01f)
            _rect.sizeDelta = size;
        if ((_rect.localPosition - centre).sqrMagnitude > 0.01f)
            _rect.localPosition = centre;
    }
}
