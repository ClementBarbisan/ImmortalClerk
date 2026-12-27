using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A civilisation's buildings one after the other, each fading into the next, as its ages did.</summary>
public class PortraitShow : MonoBehaviour
{
    private const float Stay = 2.4f, Fade = 1.2f, StayOnLast = 5f;

    private Image _under, _over;
    private TextMeshProUGUI _caption;
    private string _folder;
    private List<JsonParser.Portrait> _portraits;
    private readonly List<int> _painted = new List<int>();
    private int _version = -1, _index = -1;
    private float _next;

    public void Play(Image image, TextMeshProUGUI caption, string folder, List<JsonParser.Portrait> portraits)
    {
        _under = image;
        _caption = caption;
        _folder = folder;
        _portraits = portraits;
        // The next one appears over the present one, under the gilded frame.
        GameObject over = new GameObject("Art Nouveau next", typeof(RectTransform), typeof(Image));
        over.transform.SetParent(image.transform, false);
        over.transform.SetAsFirstSibling();
        UiKit.Stretch((RectTransform)over.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _over = over.GetComponent<Image>();
        _over.preserveAspect = true;
        _over.raycastTarget = false;
        _over.color = new Color(1f, 1f, 1f, 0f);
        _under.sprite = ArtNouveauPainter.NoPicture;
        LateUpdate();
    }

    private Sprite Picture(int index) => SelfPortraits.Get(_folder, _portraits[_painted[index]].year);

    private void LateUpdate()
    {
        if (_version != PendingPictures.Version)
        {
            // One of them may just have been painted; the one on show keeps its place.
            _version = PendingPictures.Version;
            int shown = _index >= 0 ? _painted[_index] : -1;
            _painted.Clear();
            for (int i = 0; i < _portraits.Count; i++)
                if (SelfPortraits.Get(_folder, _portraits[i].year) != null)
                    _painted.Add(i);
            _index = _painted.IndexOf(shown);
            if (_index < 0 && _painted.Count > 0)
                Show(0);
            if (_painted.Count == 0)
                _caption.text = _portraits.Count > 0 ? Describe(_portraits[_portraits.Count - 1]) : "They never built anything";
        }
        if (_index < 0 || _painted.Count < 2)
            return;
        float fading = (Time.unscaledTime - _next) / Fade;
        if (fading < 0f)
            return;
        int next = (_index + 1) % _painted.Count;
        if (_over.sprite != Picture(next))
            _over.sprite = Picture(next);
        _over.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fading));
        if (fading >= 1f)
            Show(next);
    }

    private void Show(int index)
    {
        _index = index;
        _under.sprite = Picture(index);
        _over.color = new Color(1f, 1f, 1f, 0f);
        _caption.text = Describe(_portraits[_painted[index]]);
        _next = Time.unscaledTime + (index == _painted.Count - 1 ? StayOnLast : Stay);
    }

    private static string Describe(JsonParser.Portrait portrait)
    {
        return "Year " + portrait.year + ": " + Mind.Names(portrait.themes);
    }
}
