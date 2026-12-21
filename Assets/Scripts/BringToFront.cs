using UnityEngine;

/// <summary>Draws a popup over its siblings every time it opens, so the window's other panels never cover it.</summary>
public class BringToFront : MonoBehaviour
{
    private void OnEnable()
    {
        transform.SetAsLastSibling();
    }

    public static void Attach(GameObject popup)
    {
        if (popup != null && popup.GetComponent<BringToFront>() == null)
            popup.AddComponent<BringToFront>();
    }
}
