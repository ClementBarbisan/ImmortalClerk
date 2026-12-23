using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shrinks the ornate corners of a small panel, button or frame so they never overlap. Added by ArtNouveauTheme;
/// it only acts when the element is enabled or changes size.
/// </summary>
[RequireComponent(typeof(Image))]
public class ArtNouveauBorder : UIBehaviour
{
    private Image _image;

    /// <summary>Fits the border of an image now, and each time its size changes.</summary>
    public static void Attach(Image image)
    {
        ArtNouveauBorder border = image.GetComponent<ArtNouveauBorder>();
        if (border == null)
            border = image.gameObject.AddComponent<ArtNouveauBorder>();
        border.Fit();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Fit();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        Fit();
    }

    private void Fit()
    {
        if (_image == null)
            _image = GetComponent<Image>();
        Sprite sprite = _image != null ? _image.sprite : null;
        if (sprite == null)
            return;
        Vector2 size = _image.rectTransform.rect.size;
        // The border in UI units (the sprites are painted with more pixels than units).
        float units = 100f / sprite.pixelsPerUnit;
        float border = Mathf.Max(sprite.border.x, sprite.border.y) * units;
        float multiplier = Mathf.Max(1f, border * 2.1f / Mathf.Max(1f, Mathf.Min(size.x, size.y)));
        // Around a picture, the strip between two corners is never squeezed more than they are: drawn from a
        // blurred copy of the texture, it would leave a grey mark in the middle of each side.
        if (sprite == ArtNouveauPainter.Frame)
            multiplier = Mathf.Max(multiplier, sprite.rect.width * units / Mathf.Max(1f, size.x),
                sprite.rect.height * units / Mathf.Max(1f, size.y));
        // Setting it redraws the image, even to the same value.
        if (!Mathf.Approximately(_image.pixelsPerUnitMultiplier, multiplier))
            _image.pixelsPerUnitMultiplier = multiplier;
    }
}
