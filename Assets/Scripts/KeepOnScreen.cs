using UnityEngine;

/// <summary>
/// Keeps a UI element (with its children) fully inside its canvas: when it is placed and whenever
/// the screen size changes.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class KeepOnScreen : MonoBehaviour
{
    [Tooltip("Space kept between the element and the screen edges, in screen pixels.")]
    public float marginPixels = 8f;

    /// <summary>
    /// Space every element keeps from the screen edges, in canvas units (scaled like the UI): the width of
    /// the ornate screen frame, set by ArtNouveauTheme. 0 when there's no frame.
    /// </summary>
    public static float ScreenInset;

    private Vector2Int _screenSize;
    private bool _dirty = true;

    private void OnEnable()
    {
        _dirty = true;
    }

    /// <summary>Checks the position again on the next frame (after the screen inset changed).</summary>
    public void Refresh()
    {
        _dirty = true;
    }

    /// <summary>The margin used: at least the screen inset, converted to screen pixels.</summary>
    private static float Margin(RectTransform target, float marginPixels)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        float scale = canvas != null ? canvas.rootCanvas.transform.lossyScale.x : 1f;
        return Mathf.Max(marginPixels, ScreenInset * scale);
    }

    private void LateUpdate()
    {
        Vector2Int size = new Vector2Int(Screen.width, Screen.height);
        if (!_dirty && size == _screenSize)
            return;
        _screenSize = size;
        _dirty = false;
        Clamp((RectTransform)transform, marginPixels);
    }

    /// <summary>For what the planet places (OnPlanet): it may leave the screen, and the theme still doesn't move it.</summary>
    public static void Leave(GameObject target)
    {
        KeepOnScreen keep = target.GetComponent<KeepOnScreen>();
        if (keep == null)
            keep = target.AddComponent<KeepOnScreen>();
        keep.enabled = false;
    }

    /// <summary>Shifts target so that it and its children are inside its canvas.</summary>
    public static void Clamp(RectTransform target, float marginPixels)
    {
        marginPixels = Margin(target, marginPixels);
        Rect canvas = CanvasWorldRect(target);
        Rect bounds = WorldBounds(target);
        Vector3 shift = Vector3.zero;
        if (bounds.width + 2f * marginPixels >= canvas.width)
            shift.x = canvas.center.x - bounds.center.x;
        else if (bounds.xMin < canvas.xMin + marginPixels)
            shift.x = canvas.xMin + marginPixels - bounds.xMin;
        else if (bounds.xMax > canvas.xMax - marginPixels)
            shift.x = canvas.xMax - marginPixels - bounds.xMax;
        if (bounds.height + 2f * marginPixels >= canvas.height)
            shift.y = canvas.center.y - bounds.center.y;
        else if (bounds.yMin < canvas.yMin + marginPixels)
            shift.y = canvas.yMin + marginPixels - bounds.yMin;
        else if (bounds.yMax > canvas.yMax - marginPixels)
            shift.y = canvas.yMax - marginPixels - bounds.yMax;
        if (shift != Vector3.zero)
            target.position += shift;
    }

    /// <summary>The root canvas's rectangle, in the same space as the target's position.</summary>
    private static Rect CanvasWorldRect(RectTransform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        RectTransform root = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
        if (root == null)
            return new Rect(0f, 0f, Screen.width, Screen.height);
        return CornersToRect(root);
    }

    /// <summary>What target and its active children cover, in world space.</summary>
    public static Rect WorldBounds(RectTransform target)
    {
        Rect bounds = CornersToRect(target);
        foreach (RectTransform child in target.GetComponentsInChildren<RectTransform>(false))
        {
            if (child == target)
                continue;
            Rect r = CornersToRect(child);
            bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin),
                Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax));
        }
        return bounds;
    }

    private static readonly Vector3[] Corners = new Vector3[4];

    private static Rect CornersToRect(RectTransform rect)
    {
        rect.GetWorldCorners(Corners);
        return Rect.MinMaxRect(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
    }
}
