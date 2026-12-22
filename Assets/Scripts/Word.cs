using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Word : MonoBehaviour
{
    public enum wordType
    {
        subject,
        verb,
        obj
    }

    public wordType type;
    public JsonParser.Technos technos;
    public JsonParser.Word word;

    private void Start()
    {
        PlaceCaption(gameObject);
    }

    /// <summary>
    /// Puts a picture's name just under it, on one line, shrinking long names: the prefabs had it too low
    /// (under the next row of pictures) or over the picture.
    /// </summary>
    public static void PlaceCaption(GameObject card)
    {
        if (card == null)
            return;
        TMP_Text label = card.GetComponentInChildren<TMP_Text>(true);
        if (label == null || label.transform == card.transform)
            return;
        RectTransform rect = label.rectTransform;
        RectTransform cardRect = (RectTransform)card.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -4f);
        rect.sizeDelta = new Vector2(Mathf.Max(cardRect.rect.width, 90f) + 20f, 26f);
        // Some prefabs' labels carry large inner margins that draw the text far below its box.
        label.margin = Vector4.zero;
        // The name only shows: clicks go to the picture. (Its box overlaps the neighbouring cards, and
        // would open them.)
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Top;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 10f;
        label.fontSizeMax = 18f;
    }

    /// <summary>
    /// Greys out a word an event forbids, so it can't be chosen, and writes the event's name under it
    /// (shown even outside debug mode: it says why the word can't be used).
    /// </summary>
    public static void MarkForbidden(GameObject card, string eventTitle)
    {
        Fade(card);
        foreach (Button button in card.GetComponentsInChildren<Button>(true))
            button.interactable = false;
        TMP_Text label = card.GetComponentInChildren<TMP_Text>(true);
        if (label != null && label.transform != card.transform)
        {
            PlaceCaption(card);
            label.richText = true;
            label.text = "<color=#7A2633><i>" + eventTitle + "</i></color>";
        }
    }

    /// <summary>Makes a card pale.</summary>
    public static void Fade(GameObject card)
    {
        CanvasGroup group = card.GetComponent<CanvasGroup>();
        if (group == null)
            group = card.AddComponent<CanvasGroup>();
        group.alpha = 0.45f;
    }

    /// <summary>Opens the rows of square picture grids under root, so each name fits under its picture.</summary>
    public static void MakeRoomForCaptions(Transform root)
    {
        if (root == null)
            return;
        foreach (GridLayoutGroup grid in root.GetComponentsInChildren<GridLayoutGroup>(true))
        {
            if (!Mathf.Approximately(grid.cellSize.x, grid.cellSize.y))
                continue;
            grid.spacing = new Vector2(grid.spacing.x, Mathf.Max(grid.spacing.y, 34f));
            RectOffset padding = grid.padding;
            grid.padding = new RectOffset(padding.left, padding.right, padding.top, Mathf.Max(padding.bottom, 30));
        }
    }

    /// <summary>
    /// Makes the picture grids under root scroll: a grid's content grows with its pictures (from the top,
    /// as wide as its view), instead of staying the size of the view with nothing to scroll, and the mouse
    /// wheel moves it at a usable speed.
    /// </summary>
    public static void MakeScrollable(Transform root)
    {
        if (root == null)
            return;
        foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>(true))
        {
            RectTransform content = scroll.content;
            // Only plain grids: a content that draws (the word picker's parchment) sizes itself already.
            if (content == null || content.GetComponent<GridLayoutGroup>() == null ||
                content.GetComponent<Graphic>() != null)
                continue;
            scroll.scrollSensitivity = Mathf.Max(scroll.scrollSensitivity, 30f);
            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter == null)
                fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            if (scroll.horizontal && !scroll.vertical)
            {
                // Grows to the right from the left edge, as tall as its view.
                content.anchorMin = new Vector2(0f, 0f);
                content.anchorMax = new Vector2(0f, 1f);
                content.pivot = new Vector2(0f, 0.5f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = new Vector2(content.rect.width, 0f);
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }
            else
            {
                // Grows down from the top edge, as wide as its view.
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = new Vector2(0f, content.rect.height);
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scroll.horizontal = false;
            }
        }
    }
}
