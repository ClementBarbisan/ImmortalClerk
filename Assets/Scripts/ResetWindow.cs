using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Asks before a game is erased: one wrong click must not cost a long game.</summary>
public static class ResetWindow
{
    /// <summary>Shows the question; erase runs only when the player confirms.</summary>
    public static void Open(int year, UnityEngine.Events.UnityAction erase)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        UiKit.Window window = UiKit.MakeWindow(canvas, "Reset", new Vector2(0.28f, 0.3f), new Vector2(0.72f, 0.7f));
        UiKit.OnTop(window.root, 90);
        window.title.text = "Erase this game?";
        UiKit.Text(window.content, "Question", "The game of year " + year + " will be erased for good, with its peoples and " +
                                               "their stories. Your achievements stay.", 20f, TextAlignmentOptions.Center);
        RectTransform row = UiKit.Row(window.content, 24f);
        row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        Size(UiKit.MakeButton(row, "Keep playing", 18f, () => Object.Destroy(window.root)));
        Size(UiKit.MakeButton(row, "Erase", 18f, erase));
    }

    private static void Size(Button button)
    {
        LayoutElement element = button.gameObject.AddComponent<LayoutElement>();
        element.minWidth = element.preferredWidth = 160f;
        element.minHeight = element.preferredHeight = 44f;
    }
}
