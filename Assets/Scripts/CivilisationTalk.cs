using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The conversation with a civilisation: what it answers to a sentence, the words it hears wrong when it doesn't
/// trust the player much, and the secret sentences.
/// </summary>
public partial class Civilisation
{
    [Header("Conversation")]
    [Tooltip("Under this trust, they may hear one of the three words wrong.")]
    [SerializeField, Range(0f, 100f)] private float _mishearUnder = 60f;
    [Tooltip("The chance of it when their trust is at its lowest; it falls to nothing at the trust above.")]
    [SerializeField, Range(0f, 1f)] private float _mishearChance = 0.35f;
    [Tooltip("Seconds their answer stays in the sentence panel, unless a new sentence is begun.")]
    [SerializeField, Min(1f)] private float _replySeconds = 14f;

    // ---------------------------------------------------------------- Hearing wrong

    /// <summary>
    /// They may take one of the sentence's words for another they know. Changes the sentence itself, so everything
    /// that follows comes from what they heard. True if they misheard.
    /// </summary>
    private bool Mishear()
    {
        float chance = _mishearChance * Mathf.InverseLerp(_mishearUnder, RefusesUnder, _trustIndice.value);
        if (Random.value >= chance)
            return false;
        Word word = _words[Random.Range(0, _words.Length)];
        List<KeyValuePair<JsonParser.Technos, JsonParser.Word>> others =
            new List<KeyValuePair<JsonParser.Technos, JsonParser.Word>>();
        foreach (JsonParser.Technos tech in data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            List<JsonParser.Word> list = word.type == Word.wordType.subject ? tech.words.subjects
                : word.type == Word.wordType.verb ? tech.words.verbs : tech.words.objects;
            foreach (JsonParser.Word other in list)
                if (other.useable && other.name != word.word.name && ForbiddenBy(other) == null)
                    others.Add(new KeyValuePair<JsonParser.Technos, JsonParser.Word>(tech, other));
        }
        if (others.Count == 0)
            return false;
        KeyValuePair<JsonParser.Technos, JsonParser.Word> heard = others[Random.Range(0, others.Count)];
        word.technos = heard.Key;
        word.word = heard.Value;
        if (word.type == Word.wordType.subject)
            tmpSubject = heard.Value.value;
        else if (word.type == Word.wordType.verb)
            tmpVerb = heard.Value.value;
        else
            tmpObject = heard.Value.value;
        return true;
    }

    // ---------------------------------------------------------------- Secret sentences

    /// <summary>A secret sentence happens once to each people. True if this was one.</summary>
    private bool CheckSecret(List<string> sentence)
    {
        Secrets.Secret secret = Secrets.Match(sentence);
        if (done || secret == null || (data.secrets != null && data.secrets.Contains(secret.id)))
            return false;
        if (data.secrets == null)
            data.secrets = new List<string>();
        data.secrets.Add(secret.id);
        string said = string.Join(" ", sentence);
        string shift = Sway(secret.lean);
        AddTrustBonus(Secrets.Trust, 30f);
        bool isNew = Secrets.Collect(secret, said, DisplayName);
        Debug.Log("[Secrets] " + DisplayName + ": " + secret.title + (isNew ? " (new)." : "."));
        Notify((isNew ? "Secret sentence found (" + Secrets.Found + " of " + Secrets.All.Count + "): " : DisplayName + " : ") +
               secret.title + (secret.monument ? "\nThey raise a monument for it." : ""));
        _journal?.Add("secret", secret.title, secret.text + MovedSentence(shift));
        EraSummary.Show(DisplayName, Player.Instance.turn, secret.title, secret.text, shift, null);
        Sfx.Play(Sfx.Kind.Chime);
        return true;
    }

    /// <summary>Moves their leanings, within the limits of events. Returns how, for the journal.</summary>
    public string SwayBy(Vector4 shift)
    {
        return Sway(shift);
    }

    // ---------------------------------------------------------------- Answers

    private GameObject _reply;
    private TextMeshProUGUI _replyText;
    private float _replyUntil;
    private int _replyFrame, _replyNumber;
    private static bool _askingReply;

    /// <summary>
    /// They answer in the sentence panel, at once. When nothing else is asked of the chronicler for this sentence,
    /// it may write a better answer, which takes the place of the first if it is still there.
    /// </summary>
    private void Answer(Replies.Mood mood, List<string> heard, bool askChronicler)
    {
        ShowReply(Replies.Pick(mood, Concepts.Of(data), DominantValue(), heard));
        // One at a time: a slow server must not pile them up in front of the stories.
        if (!askChronicler || _askingReply || !_storyInterpreter.enabled || !_imageGenerator.enabled)
            return;
        int number = _replyNumber;
        _askingReply = true;
        Player.Instance.StartCoroutine(_storyInterpreter.Reply(BuildStoryContext("", string.Join(" ", heard)),
            Mathf.RoundToInt(_trustIndice.value), mood == Replies.Mood.Misheard, reply =>
            {
                _askingReply = false;
                if (this != null && reply != null && number == _replyNumber && _reply != null && _reply.activeSelf)
                    ShowReply(reply);
            }));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ForgetReplies()
    {
        // A request cut by a scene change never comes back.
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => _askingReply = false;
    }

    private void ShowReply(string text)
    {
        if (_reply == null)
            BuildReply();
        _replyNumber++;
        _replyText.text = "<size=80%><smallcaps>" + DisplayName + "</smallcaps></size>\n<i>" + text + "</i>";
        _reply.SetActive(true);
        _reply.transform.SetAsLastSibling();
        _replyUntil = Time.unscaledTime + _replySeconds;
        _replyFrame = Time.frameCount;
    }

    private void BuildReply()
    {
        // Named for the theme to leave alone: it has its own small paper.
        _reply = new GameObject("Art Nouveau reply", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)_reply.transform;
        rect.SetParent(_open.transform, false);
        UiKit.Stretch(rect, new Vector2(MiddleColumn.x, BottomRow.x), new Vector2(MiddleColumn.y, BottomRow.y),
            new Vector2(46f, 88f), new Vector2(-46f, -44f));
        Image paper = _reply.GetComponent<Image>();
        paper.sprite = ArtNouveauPainter.PaperToast;
        paper.type = Image.Type.Sliced;
        paper.raycastTarget = false;
        _replyText = UiKit.Text(rect, "Text", "", 20f, TextAlignmentOptions.Center);
        UiKit.Stretch(_replyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-18f, -10f));
        _replyText.enableAutoSizing = true;
        _replyText.fontSizeMin = 12f;
        _replyText.fontSizeMax = 20f;
    }

    /// <summary>The answer goes away with time, or when a new sentence is begun.</summary>
    private void UpdateReply()
    {
        if (_reply == null || !_reply.activeSelf)
            return;
        bool newSentence = _words != null && _words.Length > 0 && Time.frameCount > _replyFrame + 2;
        if (newSentence || Time.unscaledTime >= _replyUntil)
            _reply.SetActive(false);
    }
}
