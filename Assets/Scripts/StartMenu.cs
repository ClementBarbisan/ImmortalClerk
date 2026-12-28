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
        AddLogo(canvas);
        Button deeds = UiKit.MakeButton(canvas, "Achievements", 18f, Achievements.Open);
        RectTransform deedsRect = (RectTransform)deeds.transform;
        deedsRect.anchorMin = deedsRect.anchorMax = deedsRect.pivot = new Vector2(1f, 0f);
        deedsRect.sizeDelta = new Vector2(170f, 44f);
        deedsRect.anchoredPosition = new Vector2(-70f, 70f);

        Button secrets = UiKit.MakeButton(canvas, "Secrets", 18f, Secrets.Open);
        RectTransform secretsRect = (RectTransform)secrets.transform;
        secretsRect.anchorMin = secretsRect.anchorMax = secretsRect.pivot = new Vector2(1f, 0f);
        secretsRect.sizeDelta = new Vector2(170f, 44f);
        secretsRect.anchoredPosition = new Vector2(-70f, 124f);

        Button rules = UiKit.MakeButton(canvas, "How to play", 18f, RulesWindow.Open);
        RectTransform rulesRect = (RectTransform)rules.transform;
        rulesRect.anchorMin = rulesRect.anchorMax = rulesRect.pivot = Vector2.zero;
        rulesRect.sizeDelta = new Vector2(170f, 44f);
        rulesRect.anchoredPosition = new Vector2(70f, 70f);

        Button tutorial = UiKit.MakeButton(canvas, "Tutorial", 18f, StartTutorial);
        RectTransform tutorialRect = (RectTransform)tutorial.transform;
        tutorialRect.anchorMin = tutorialRect.anchorMax = tutorialRect.pivot = Vector2.zero;
        tutorialRect.sizeDelta = new Vector2(170f, 44f);
        tutorialRect.anchoredPosition = new Vector2(70f, 124f);

        // The game left in progress, if there is one.
        if (!SaveFile.CanKeep)
        {
            TMPro.TextMeshProUGUI warning = UiKit.Text(canvas, "No storage",
                "Your browser blocks this site's data: the game will be lost when you leave the page.", 14f,
                TMPro.TextAlignmentOptions.Center);
            warning.color = ArtNouveauPainter.Ivory;
            UiKit.Stretch(warning.rectTransform, new Vector2(0.2f, 0f), new Vector2(0.8f, 0f), new Vector2(0f, 36f),
                new Vector2(0f, 60f));
        }
        GameSave.State saved = GameSave.Read();
        if (saved != null)
        {
            Button resume = UiKit.MakeButton(canvas, "Continue - year " + saved.year, 28f, ContinueGame);
            RectTransform resumeRect = (RectTransform)resume.transform;
            resumeRect.anchorMin = resumeRect.anchorMax = resumeRect.pivot = new Vector2(0.5f, 0.5f);
            resumeRect.sizeDelta = new Vector2(340f, 60f);
            resumeRect.anchoredPosition = new Vector2(0f, -120f);
        }

        // Always there, but pale when there is nothing to erase: no saved game, no achievement, no secret found and no tutorial seen.
        Button reset = UiKit.MakeButton(canvas, "Reset", 18f, () => ResetWindow.Open(saved, EraseAll));
        reset.interactable = saved != null || Achievements.Any || Secrets.Found > 0 || Tutorial.Seen;
        RectTransform resetRect = (RectTransform)reset.transform;
        resetRect.anchorMin = resetRect.anchorMax = resetRect.pivot = new Vector2(0.5f, 0.5f);
        resetRect.sizeDelta = new Vector2(170f, 44f);
        resetRect.anchoredPosition = new Vector2(0f, saved != null ? -186f : -116f);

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
        int savedSeed = PlayerPrefs.GetInt("seed", 0);
        if (savedSeed != 0)
            _seed.text = savedSeed.ToString();
    }

    /// <summary>The game's logo, above the Start button (Resources/Logo).</summary>
    private static void AddLogo(Transform canvas)
    {
        Sprite logo = Resources.Load<Sprite>("Logo");
        if (logo == null)
            return;
        // Named so that the theme leaves it as it is.
        GameObject go = new GameObject("Art Nouveau logo", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(canvas, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(394f, 296f);
        rect.anchoredPosition = new Vector2(0f, -34f);
        Image image = go.GetComponent<Image>();
        image.sprite = logo;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    /// <summary>Goes on with the saved game.</summary>
    private void ContinueGame()
    {
        Tutorial.Wanted = false;
        if (GameSave.Continue())
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    /// <summary>Erases the saved game, the achievements and the secrets found, and shows the menu without them.</summary>
    private void EraseAll()
    {
        GameSave.Delete();
        Achievements.Delete();
        Secrets.Delete();
        Tutorial.Delete();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>A new game; it takes the place of the saved one at its first save.</summary>
    public void ChangeLevel(bool debug)
    {
        // The very first game is a guided one.
        NewGame(debug, !Tutorial.Seen && !Achievements.Any && GameSave.Read() == null);
    }

    /// <summary>A guided game, with the words' names like the Start button's. The saved one stays until the player chooses to play on.</summary>
    private void StartTutorial() => NewGame(true, true);

    private void NewGame(bool debug, bool guided)
    {
        Tutorial.Wanted = guided;
        GameSave.StartNew();
        PlayerPrefs.SetString("debug", debug.ToString());
        // The seed typed in, so a world can be shared; none makes a new world.
        int seed = 0;
        if (_seed != null && int.TryParse(_seed.text, out int typed))
            seed = typed;
        PlayerPrefs.SetInt("seed", seed);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }
}
