using UnityEngine;
using UnityEngine.UI;

/// <summary>A line between two places of the map, lying on the planet and hidden where it goes behind. See Planet.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PlanetLine : MaskableGraphic
{
    private const int Steps = 40;

    private Vector2 _from, _to;
    private float _width;
    private int _turns = -1;

    public void Draw(Vector2 from, Vector2 to, float width, Color colour)
    {
        color = colour;
        int turns = Planet.Instance != null ? Planet.Instance.Turns : 0;
        if (from == _from && to == _to && Mathf.Approximately(width, _width) && turns == _turns)
            return;
        (_from, _to, _width, _turns) = (from, to, width, turns);
        SetVerticesDirty();
    }

    // The planet turns after the line was asked for: drawn again with it.
    private void LateUpdate()
    {
        if (Planet.Instance != null && Planet.Instance.Turns != _turns)
        {
            _turns = Planet.Instance.Turns;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Planet planet = Planet.Instance;
        if (planet == null)
            return;
        for (int i = 0; i <= Steps; i++)
        {
            Vector3 at = planet.Local(Vector2.Lerp(_from, _to, (float)i / Steps));
            Vector2 before = planet.Local(Vector2.Lerp(_from, _to, (i - 0.5f) / Steps));
            Vector2 after = planet.Local(Vector2.Lerp(_from, _to, (i + 0.5f) / Steps));
            Vector2 side = Vector2.Perpendicular(after - before).normalized * (_width / 2f);
            Color faded = color;
            faded.a *= OnPlanet.Shown(at.z);
            mesh.AddVert((Vector2)at + side, faded, Vector2.zero);
            mesh.AddVert((Vector2)at - side, faded, Vector2.zero);
            if (i == 0)
                continue;
            int v = i * 2;
            mesh.AddTriangle(v - 2, v, v + 1);
            mesh.AddTriangle(v - 2, v + 1, v - 1);
        }
    }
}
