using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A card's picture. While it is being made, a wreath of gold leaves turns on parchment; the picture takes its
/// place as soon as it arrives. When it can't be made, the card shows its fallback, or a quiet flower.
/// </summary>
public class PictureSlot : MonoBehaviour
{
    private const float DegreesPerSecond = -110f;

    private Image _image;
    private Func<Sprite> _picture;
    private Func<Sprite> _fallback;
    private string[] _keys;
    private int _version = -1;
    private Sprite _shown;
    private RectTransform _wreath;

    /// <summary>
    /// Shows a picture in image: picture gives it, or null while there is none; keys are its names in
    /// PendingPictures; fallback (optional) is shown when it isn't being made.
    /// </summary>
    public static void Show(Image image, Func<Sprite> picture, Func<Sprite> fallback, params string[] keys)
    {
        if (image == null)
            return;
        PictureSlot slot = image.GetComponent<PictureSlot>();
        if (slot == null)
            slot = image.gameObject.AddComponent<PictureSlot>();
        slot._image = image;
        slot._picture = picture;
        slot._fallback = fallback;
        slot._keys = keys;
        slot.Look();
    }

    private void LateUpdate()
    {
        if (_version != PendingPictures.Version)
            Look();
        // The theme styles new images after they appear: the picture stays the one chosen here.
        if (_image.sprite != _shown)
            _image.sprite = _shown;
        if (_wreath != null && _wreath.gameObject.activeSelf)
            _wreath.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * DegreesPerSecond % 360f);
    }

    private void Look()
    {
        _version = PendingPictures.Version;
        Sprite picture = _picture();
        bool loading = picture == null && !PendingPictures.ServerUnreachable && PendingPictures.IsPending(_keys);
        if (picture == null)
            picture = loading ? ArtNouveauPainter.BlankPicture : _fallback?.Invoke();
        _shown = picture != null ? picture : ArtNouveauPainter.NoPicture;
        _image.sprite = _shown;
        if (loading && _wreath == null)
            MakeWreath();
        if (_wreath != null)
            _wreath.gameObject.SetActive(loading);
    }

    private void MakeWreath()
    {
        GameObject go = new GameObject("Art Nouveau loading", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        _wreath = (RectTransform)go.transform;
        _wreath.SetParent(transform, false);
        // Under the gilded frame and the name.
        _wreath.SetAsFirstSibling();
        _wreath.anchorMin = new Vector2(0.24f, 0.24f);
        _wreath.anchorMax = new Vector2(0.76f, 0.76f);
        _wreath.offsetMin = _wreath.offsetMax = Vector2.zero;
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        Image image = go.GetComponent<Image>();
        image.sprite = ArtNouveauPainter.LoadingWreath;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }
}
