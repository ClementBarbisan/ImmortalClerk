using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Asks before the game and the achievements are erased: one wrong click must not cost them.</summary>
public static class ResetWindow
{
    /// <summary>Shows the question (saved: the game in progress, or null); erase runs only when the player confirms.</summary>
    public static void Open(GameSave.State saved, UnityEngine.Events.UnityAction erase)
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        UiKit.Window window = UiKit.MakeWindow(canvas, "Reset", new Vector2(0.28f, 0.3f), new Vector2(0.72f, 0.7f));
        UiKit.OnTop(window.root, 90);
        window.title.text = "Erase all?";
        string question = saved != null
            ? "The game of year " + saved.year + ", all your achievements and the secret sentences you found will be erased for good."
            : "All your achievements and the secret sentences you found will be erased for good.";
        UiKit.Text(window.content, "Question", question, 20f, TextAlignmentOptions.Center);
        RectTransform row = UiKit.Row(window.content, 24f);
        row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        Size(UiKit.MakeButton(row, "Keep them", 18f, () => Object.Destroy(window.root)));
        Size(UiKit.MakeButton(row, "Erase", 18f, erase));
    }

    private static void Size(Button button)
    {
        LayoutElement element = button.gameObject.AddComponent<LayoutElement>();
        element.minWidth = element.preferredWidth = 160f;
        element.minHeight = element.preferredHeight = 44f;
    }
}
