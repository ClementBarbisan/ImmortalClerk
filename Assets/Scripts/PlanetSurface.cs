using UnityEngine;
using UnityEngine.UI;

/// <summary>A picture wrapped around the planet: its ground, or the lands the peoples hold. See Planet.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PlanetSurface : MaskableGraphic, ICanvasRaycastFilter
{
    private const int Columns = 96, Rows = 48;

    [System.NonSerialized] public Planet planet;
    [System.NonSerialized] public Texture picture;
    /// <summary>What the picture covers from south to north, in radians; it always goes all the way round.</summary>
    [System.NonSerialized] public float latitudes = Mathf.PI;

    private readonly Vector3[] _points = new Vector3[(Columns + 1) * (Rows + 1)];

    public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (planet == null)
            return;
        Vector2 centre = rectTransform.rect.center;
        float radius = planet.Radius;
        for (int y = 0; y <= Rows; y++)
        {
            for (int x = 0; x <= Columns; x++)
            {
                float u = (float)x / Columns, v = (float)y / Rows;
                Vector3 point = planet.Turned((u - 0.5f) * 2f * Mathf.PI, (v - 0.5f) * latitudes);
                _points[y * (Columns + 1) + x] = point;
                Vector2 drawn = point;
                // Just behind the edge: brought back on it, so that the planet stays round.
                if (point.z < 0f)
                    drawn = centre + (drawn - centre).normalized * radius;
                mesh.AddVert(drawn, color, new Vector2(u, v));
            }
        }
        for (int y = 0; y < Rows; y++)
        {
            for (int x = 0; x < Columns; x++)
            {
                int a = y * (Columns + 1) + x, b = a + 1, c = a + Columns + 1, d = c + 1;
                if (_points[a].z <= 0f && _points[b].z <= 0f && _points[c].z <= 0f && _points[d].z <= 0f)
                    continue;
                mesh.AddTriangle(a, c, d);
                mesh.AddTriangle(a, d, b);
            }
        }
    }

    /// <summary>Only the planet itself can be dragged, not the sky.</summary>
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        return planet != null &&
               RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local) &&
               Vector2.Distance(local, rectTransform.rect.center) <= planet.Radius;
    }
}
