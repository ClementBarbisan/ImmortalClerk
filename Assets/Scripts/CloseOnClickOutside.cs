using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Hides this UI panel when the player clicks or taps anywhere outside it.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CloseOnClickOutside : MonoBehaviour
{
    /// <summary>Adds the behaviour to a panel once (safe to call every time the panel's owner is enabled).</summary>
    public static void Attach(GameObject panel)
    {
        if (panel != null && panel.GetComponent<CloseOnClickOutside>() == null)
            panel.AddComponent<CloseOnClickOutside>();
    }

    private RectTransform _rect;
    private Canvas _canvas;
    private int _openedFrame;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _canvas = GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        // The click that opened the panel must not close it.
        _openedFrame = Time.frameCount;
    }

    private void Update()
    {
        if (Time.frameCount == _openedFrame)
            return;
        if (!PressedThisFrame(out Vector2 position))
            return;
        // A quick click on a message's X has already removed it: it would seem to be on what was behind.
        if (Notifications.ClosedFrame == Time.frameCount || IsInside(position))
            return;
        if (Player.Instance != null && Player.Instance.debug)
            Debug.Log("[CloseOnClickOutside] " + name + " closed by a click at " + position + " on " +
                      (Hits.Count > 0 && Hits[0].gameObject != null ? Hits[0].gameObject.name : "nothing") + ".");
        gameObject.SetActive(false);
    }

    private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

    /// <summary>
    /// True when the pointer is on this panel: on any UI element of it (its words included), as the
    /// EventSystem sees it, or within its rectangle.
    /// </summary>
    private bool IsInside(Vector2 position)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null)
        {
            Hits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, Hits);
            // Closing a message of the log leaves the window open.
            if (Hits.Count > 0 && Hits[0].gameObject.GetComponentInParent<Notifications>() != null)
                return true;
            // Neither does the tutorial's card.
            if (Hits.Count > 0 && Hits[0].gameObject.GetComponentInParent<Canvas>().name == "Art Nouveau tutorial")
                return true;
            foreach (RaycastResult hit in Hits)
            {
                if (hit.gameObject != null && hit.gameObject.transform.IsChildOf(transform))
                    return true;
            }
        }
        if (_canvas == null)
            _canvas = GetComponentInParent<Canvas>();
        Camera eventCamera = _canvas == null || _canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : _canvas.rootCanvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(_rect, position, eventCamera);
    }

    private static bool PressedThisFrame(out Vector2 position)
    {
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            position = mouse.position.ReadValue();
            return true;
        }
        if (Touchscreen.current != null)
        {
            foreach (TouchControl touch in Touchscreen.current.touches)
            {
                if (touch.press.wasPressedThisFrame)
                {
                    position = touch.position.ReadValue();
                    return true;
                }
            }
        }
        position = default;
        return false;
    }
}
