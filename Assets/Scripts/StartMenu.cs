using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartMenu : MonoBehaviour
{
    private TMP_InputField _seed;

    /// <summary>A field at the bottom of the menu for the world's seed: empty makes a new world.</summary>
    void Start()
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        Button deeds = UiKit.MakeButton(canvas, "Achievements", 18f, Achievements.Open);
        RectTransform deedsRect = (RectTransform)deeds.transform;
        deedsRect.anchorMin = deedsRect.anchorMax = deedsRect.pivot = new Vector2(1f, 0f);
        deedsRect.sizeDelta = new Vector2(170f, 44f);
        deedsRect.anchoredPosition = new Vector2(-70f, 70f);

        GameObject field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        field.name = "Seed";
        RectTransform rect = (RectTransform)field.transform;
        rect.SetParent(canvas, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(340f, 44f);
        rect.anchoredPosition = new Vector2(0f, 70f);
        _seed = field.GetComponent<TMP_InputField>();
        _seed.contentType = TMP_InputField.ContentType.IntegerNumber;
        _seed.characterLimit = 9;
        foreach (TMP_Text text in field.GetComponentsInChildren<TMP_Text>(true))
        {
            if (UiKit.Font != null)
                text.font = UiKit.Font;
            text.fontSize = 20f;
            text.alignment = TextAlignmentOptions.Center;
        }
        if (_seed.placeholder is TMP_Text placeholder)
            placeholder.text = "World seed (empty: a new world)";
        int saved = PlayerPrefs.GetInt("seed", 0);
        if (saved != 0)
            _seed.text = saved.ToString();
    }

    public void ChangeLevel(bool debug)
    {
        PlayerPrefs.SetString("debug", debug.ToString());
        // The seed typed in, so a world can be shared; none makes a new world.
        int seed = 0;
        if (_seed != null && int.TryParse(_seed.text, out int typed))
            seed = typed;
        PlayerPrefs.SetInt("seed", seed);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }
}
