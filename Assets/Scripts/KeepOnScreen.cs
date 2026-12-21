using UnityEngine;

/// <summary>
/// Keeps a UI element (with its children) fully inside its canvas: when it is placed and whenever
/// the screen size changes. Also places elements at random points where they fit entirely.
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

    /// <summary>
    /// Moves target to a random point of its canvas, between min and max (0..1 of the canvas width and height),
    /// where it and its children fit entirely, then adds a KeepOnScreen to it.
    /// </summary>
    public static void PlaceRandomly(RectTransform target, Vector2 min, Vector2 max, float marginPixels = 8f)
    {
        Rect canvas = CanvasWorldRect(target);
        Rect bounds = WorldBounds(target);
        Vector2 pivot = target.position;
        float margin = Margin(target, marginPixels);
        // Distance from the target's pivot to each side of what it draws.
        float left = pivot.x - bounds.xMin + margin;
        float right = bounds.xMax - pivot.x + margin;
        float bottom = pivot.y - bounds.yMin + margin;
        float top = bounds.yMax - pivot.y + margin;

        float xMin = Mathf.Max(canvas.xMin + left, canvas.xMin + min.x * canvas.width);
        float xMax = Mathf.Min(canvas.xMax - right, canvas.xMin + max.x * canvas.width);
        float yMin = Mathf.Max(canvas.yMin + bottom, canvas.yMin + min.y * canvas.height);
        float yMax = Mathf.Min(canvas.yMax - top, canvas.yMin + max.y * canvas.height);
        float x = xMin <= xMax ? Random.Range(xMin, xMax) : canvas.center.x;
        float y = yMin <= yMax ? Random.Range(yMin, yMax) : canvas.center.y;
        target.position = new Vector3(x, y, target.position.z);

        KeepOnScreen keep = target.GetComponent<KeepOnScreen>();
        if (keep == null)
            keep = target.gameObject.AddComponent<KeepOnScreen>();
        keep.marginPixels = marginPixels;
        Clamp(target, marginPixels);
    }

    /// <summary>Moves target to a world position, then keeps it and its children inside its canvas.</summary>
    public static void PlaceAt(RectTransform target, Vector3 worldPosition, float marginPixels = 8f)
    {
        target.position = new Vector3(worldPosition.x, worldPosition.y, target.position.z);
        KeepOnScreen keep = target.GetComponent<KeepOnScreen>();
        if (keep == null)
            keep = target.gameObject.AddComponent<KeepOnScreen>();
        keep.marginPixels = marginPixels;
        Clamp(target, marginPixels);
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
