using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The links of the tree of knowledge: a curved gold line from each root to what grew out of it, drawn behind the
/// cards. While the pointer is on a card, its own links stand out and the others fade.
/// </summary>
public class TreeLinks : MaskableGraphic
{
    private const int Steps = 20;
    private const float Feather = 1.2f;

    private struct Link
    {
        public RectTransform root, child;
    }

    private readonly List<Link> _links = new List<Link>();
    private RectTransform _pointed;

    /// <summary>Links the bottom of a root's card to the top of the card of what grew out of it.</summary>
    public void Add(RectTransform root, RectTransform child)
    {
        _links.Add(new Link { root = root, child = child });
        SetVerticesDirty();
    }

    /// <summary>Brings out the links of a card, or none (null).</summary>
    public void Point(RectTransform card)
    {
        _pointed = card;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        // The links brought out are drawn last, over the others.
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (Link link in _links)
            {
                if (link.root == null || link.child == null)
                    continue;
                bool pointed = _pointed != null && (link.root == _pointed || link.child == _pointed);
                if (pointed != (pass == 1))
                    continue;
                Color colour = pointed ? ArtNouveauPainter.Terracotta : ArtNouveauPainter.Gold;
                colour.a = pointed ? 1f : _pointed != null ? 0.2f : 0.65f;
                Draw(mesh, Edge(link.root, false), Edge(link.child, true), pointed ? 1.8f : 1.1f, colour);
            }
        }
    }

    /// <summary>The middle of a card's top or bottom edge, in this graphic's space.</summary>
    private Vector2 Edge(RectTransform card, bool top)
    {
        Rect rect = card.rect;
        Vector3 point = new Vector3(rect.center.x, top ? rect.yMax + 5f : rect.yMin, 0f);
        return rectTransform.InverseTransformPoint(card.TransformPoint(point));
    }

    /// <summary>A line leaving the root downwards and reaching the child from above, with soft edges.</summary>
    private static void Draw(VertexHelper mesh, Vector2 from, Vector2 to, float halfWidth, Color colour)
    {
        // Bent within the space between rows, so a long link runs straight in between.
        float bend = Mathf.Clamp((from.y - to.y) * 0.6f, 24f, 90f);
        Vector2 a = from + Vector2.down * bend, b = to + Vector2.up * bend;
        Color clear = colour;
        clear.a = 0f;
        int first = mesh.currentVertCount;
        for (int i = 0; i <= Steps; i++)
        {
            float t = i / (float)Steps, u = 1f - t;
            Vector2 point = u * u * u * from + 3f * u * u * t * a + 3f * u * t * t * b + t * t * t * to;
            Vector2 way = 3f * u * u * (a - from) + 6f * u * t * (b - a) + 3f * t * t * (to - b);
            Vector2 side = new Vector2(-way.y, way.x).normalized;
            mesh.AddVert(point + side * (halfWidth + Feather), clear, Vector2.zero);
            mesh.AddVert(point + side * halfWidth, colour, Vector2.zero);
            mesh.AddVert(point - side * halfWidth, colour, Vector2.zero);
            mesh.AddVert(point - side * (halfWidth + Feather), clear, Vector2.zero);
            if (i == 0)
                continue;
            int now = first + i * 4, before = now - 4;
            for (int k = 0; k < 3; k++)
            {
                mesh.AddTriangle(before + k, before + k + 1, now + k + 1);
                mesh.AddTriangle(before + k, now + k + 1, now + k);
            }
        }
    }
}

/// <summary>Tells the links when the pointer is on a card's picture.</summary>
public class TreeCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TreeLinks links;
    public RectTransform card;

    public void OnPointerEnter(PointerEventData eventData)
    {
        links.Point(card);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        links.Point(null);
    }
}
