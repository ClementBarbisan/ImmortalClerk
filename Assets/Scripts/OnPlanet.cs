using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Keeps something at its place of the map while the planet turns, and hides it behind. Its size is used for that:
/// nothing else should scale it (its children are free). A drag that begins on it turns the planet too.
/// </summary>
public class OnPlanet : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    private static readonly List<OnPlanet> All = new List<OnPlanet>();

    /// <summary>The place on the map, 0..1.</summary>
    public Vector2 at;
    /// <summary>How far from that place it is drawn, in canvas units.</summary>
    public Vector2 offset;
    /// <summary>Drawn facing left.</summary>
    public bool flipped;

    /// <summary>Pins something on the planet, or moves what is pinned already.</summary>
    public static OnPlanet Pin(Transform target, Vector2 at, Vector2 offset = default)
    {
        OnPlanet pin = target.GetComponent<OnPlanet>();
        if (pin == null)
            pin = target.gameObject.AddComponent<OnPlanet>();
        pin.at = at;
        pin.offset = offset;
        return pin;
    }

    /// <summary>How much of something is shown, from how it faces the player: it shrinks away near the edge.</summary>
    public static float Shown(float depth) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.22f, depth));

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    public static void PlaceAll(Planet planet)
    {
        foreach (OnPlanet pin in All)
            pin.Place(planet);
    }

    private void Place(Planet planet)
    {
        Vector3 local = planet.Local(at);
        float shown = Shown(local.z);
        Vector3 place = planet.transform.TransformPoint(new Vector3(local.x + offset.x * shown, local.y + offset.y * shown, 0f));
        place.z = transform.position.z;
        transform.position = place;
        transform.localScale = new Vector3(flipped ? -shown : shown, shown, 1f);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // It stays under the finger: letting go must not count as a click on it.
        eventData.eligibleForClick = false;
        Planet.Instance?.OnBeginDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData) => Planet.Instance?.OnDrag(eventData);

    public void OnEndDrag(PointerEventData eventData) => Planet.Instance?.OnEndDrag(eventData);

    public void OnScroll(PointerEventData eventData) => Planet.Instance?.OnScroll(eventData);
}
