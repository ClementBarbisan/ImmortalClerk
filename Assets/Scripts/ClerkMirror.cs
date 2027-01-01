using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The end of the ending's page. First each civilisation, its building one age after the other, and its story as it sees
/// itself, told in its own voice. Then the clerk's mirror: the player's own house, made from the words said during
/// the game, those said most, and what was never spoken of. Taken when the game ends (Capture), shown by GameSummary.
/// </summary>
public class ClerkMirror : MonoBehaviour
{
    /// <summary>Seconds the page waits for a story before showing a simpler one.</summary>
    private const float StoryPatience = 40f;

    private class People
    {
        public string folder, name, culture, plainStory;
        public List<JsonParser.Portrait> portraits;
        /// <summary>The last one, noted as the game ended: still to be painted.</summary>
        public JsonParser.Portrait final;
        public StoryInterpreter.Context context;
        public List<string> lessons = new List<string>(), ages = new List<string>();
        public string fate;
        public TextMeshProUGUI text;
    }

    private static readonly List<People> Peoples = new List<People>();
    private static readonly List<KeyValuePair<JsonParser.Said, Sprite>> Favourites = new List<KeyValuePair<JsonParser.Said, Sprite>>();
    private static TechImageGenerator _painter;
    private static StoryInterpreter _teller;
    private static string _text;
    private static List<string> _themes = new List<string>();
    private static int _leaning, _sentences;
    private static Sprite _clerk;

    // ---------------------------------------------------------------- During the game

    /// <summary>Counts a sentence of the player, as it was said.</summary>
    public static void Remember(Civilisation civ, List<string> sentence, Vector4 voice)
    {
        civ.data.sentencesTold++;
        if (Player.Instance.data.said == null)
            Player.Instance.data.said = new List<JsonParser.Said>();
        foreach (string word in sentence)
        {
            JsonParser.Said said = Player.Instance.data.said.Find(s => s.word == word);
            if (said == null)
                Player.Instance.data.said.Add(said = new JsonParser.Said { word = word });
            said.count++;
        }
        Player.Instance.data.spokeFor += voice;
    }

    // ---------------------------------------------------------------- Taken when the game ends

    public static void Clear()
    {
        Peoples.Clear();
        Favourites.Clear();
        _themes = new List<string>();
        _text = null;
        _clerk = null;
        _sentences = 0;
    }

    public static void Capture(int year, Civilisation[] civs)
    {
        Clear();
        if (civs == null || civs.Length == 0)
            return;
        List<Civilisation> sorted = new List<Civilisation>(civs);
        sorted.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        _painter = sorted[0].Painter;
        _teller = sorted[0].Teller;
        foreach (Civilisation civ in sorted)
        {
            _sentences += civ.data.sentencesTold;
            People people = new People { folder = civ.name, name = civ.DisplayName, culture = civ.data.artCulture };
            // Those who left stay as they were then.
            JsonParser.Portrait last = civ.data.portraits != null && civ.data.portraits.Count > 0
                ? civ.data.portraits[civ.data.portraits.Count - 1] : null;
            if (!civ.done && (last == null || year - last.year >= 10))
                people.final = civ.NotePortrait(year, "The end");
            people.portraits = civ.data.portraits ?? new List<JsonParser.Portrait>();
            civ.TellForEnding(people.lessons, people.ages, out people.context, out people.fate);
            people.plainStory = PlainStory(people, civ);
            Peoples.Add(people);
        }
        Look(sorted);
    }

    /// <summary>What the player's words say of the player.</summary>
    private static void Look(List<Civilisation> civs)
    {
        List<JsonParser.Said> said = new List<JsonParser.Said>(Player.Instance.data.said ?? new List<JsonParser.Said>());
        if (_sentences == 0 || said.Count == 0)
        {
            _text = "You said nothing, and they learned that from you too.";
            return;
        }
        Mind mind = Mind.Of(said);
        _themes = mind.Best(3);
        Vector4 spoke = Player.Instance.data.spokeFor;
        _leaning = 0;
        for (int i = 1; i < 4; i++)
            if (spoke[i] > spoke[_leaning])
                _leaning = i;

        // The words said most, with the picture of the people who heard the player most.
        Civilisation closest = civs[0], farthest = civs[0];
        foreach (Civilisation civ in civs)
        {
            if (civ.data.sentencesTold > closest.data.sentencesTold)
                closest = civ;
            if (civ.data.sentencesTold < farthest.data.sentencesTold)
                farthest = civ;
        }
        List<JsonParser.Said> meant = said.FindAll(s => WordSense.ThemesFor(s.word).Count > 0);
        meant.Sort((a, b) => a.count != b.count ? b.count.CompareTo(a.count) : string.CompareOrdinal(a.word, b.word));
        for (int i = 0; i < meant.Count && i < 5; i++)
            Favourites.Add(new KeyValuePair<JsonParser.Said, Sprite>(meant[i], PictureOf(meant[i].word, closest, civs)));

        // What could have been said, and never was.
        HashSet<string> known = new HashSet<string>();
        foreach (Civilisation civ in civs)
            known.UnionWith(civ.UsableWords());
        known.RemoveWhere(w => said.Exists(s => s.word == w));
        Dictionary<string, List<string>> silent = new Dictionary<string, List<string>>();
        foreach (string word in known)
            foreach (string theme in WordSense.ThemesFor(word))
                if (mind.Ignores(theme))
                {
                    if (!silent.TryGetValue(theme, out List<string> words))
                        silent[theme] = words = new List<string>();
                    words.Add(word);
                }
        string unspoken = null;
        foreach (string theme in silent.Keys)
            if (unspoken == null || silent[theme].Count > silent[unspoken].Count ||
                (silent[theme].Count == silent[unspoken].Count && string.CompareOrdinal(theme, unspoken) < 0))
                unspoken = theme;

        string[] spokenAs =
        {
            "You taught as a believer does: you gave them something to kneel before.",
            "You taught as a neighbour does: you gave them to each other.",
            "You taught as a scholar does: you gave them questions.",
            "You taught as a general does: you gave them something to win."
        };
        string text = "You spoke " + _sentences + (_sentences == 1 ? " sentence" : " sentences") + ", and you kept coming back to <b>" +
                      Mind.Names(_themes) + "</b>. " + spokenAs[_leaning];
        if (closest != farthest && closest.data.sentencesTold > farthest.data.sentencesTold)
            text += " You spoke most to " + closest.DisplayName + ", " +
                    (farthest.data.sentencesTold == 0 ? "and never to " : "and least to ") + farthest.DisplayName + ".";
        if (unspoken != null)
        {
            List<string> words = silent[unspoken];
            words.Sort(string.CompareOrdinal);
            text += " You never spoke of <b>" + Mind.Name(unspoken) + "</b>, though they had words for it: " +
                    CivilisationJournal.JoinAnd(words.GetRange(0, Mathf.Min(3, words.Count))) + ".";
        }
        int misunderstood = 0;
        foreach (Civilisation civ in civs)
            misunderstood += civ.data.misunderstood;
        if (misunderstood > 0)
            text += " " + (misunderstood == 1 ? "Once" : misunderstood + " times") +
                    ", they heard something else than what you meant, because of what you had taught them before.";
        // What became of the sentences they kept.
        int legends = 0;
        foreach (Civilisation civ in civs)
            foreach (JsonParser.Saying legend in civ.Legends)
            {
                if (legend.told == legend.said || legends >= 3)
                    continue;
                text += (legends++ == 0 ? "\n\nThey still repeat your words. " : " ") + "The " + civ.DisplayName + " people " + (civ.done ? "said" : "say") +
                        " \"" + legend.told + "\"; you had said \"" + legend.said + "\".";
                break;
            }
        _text = text + "\n\n<i>You thought you were showing them the world. You were showing them how you see it.</i>";
    }

    /// <summary>A word's picture as those who heard the player most see it, or else as anyone does.</summary>
    private static Sprite PictureOf(string word, Civilisation closest, List<Civilisation> civs)
    {
        Sprite picture = closest.GetWordSprite(word);
        for (int i = 0; i < civs.Count && (picture == null || picture == ArtNouveauPainter.NoPicture); i++)
            picture = civs[i].GetWordSprite(word);
        return picture;
    }

    private static readonly string[] SeenAs =
    {
        "We are the ones the gods look at.", "We are the ones who leave the door open.",
        "We are the ones who ask why.", "We are the ones who do not kneel."
    };

    /// <summary>Their story without the storyteller.</summary>
    private static string PlainStory(People people, Civilisation civ)
    {
        if (people.portraits.Count == 0)
            return "We are the " + people.name + ". We had seeds, songs and a few stones, and nobody taught us anything else. " +
                   "We never found out who we could have been.";
        JsonParser.Portrait first = people.portraits[0], last = people.portraits[people.portraits.Count - 1];
        string text = "We are the " + people.name + ". " + SeenAs[last.leaning] + " It began in the year " + first.year;
        text += string.IsNullOrEmpty(first.sentence) ? "." : ", when a voice told us \"" + first.sentence + "\".";
        if (first.themes.Count > 0 && last.themes.Count > 0)
            text += first.themes[0] == last.themes[0]
                ? " Since then we have seen " + Mind.Name(last.themes[0]) + " in everything."
                : " We saw " + Mind.Name(first.themes[0]) + " in everything then. Now it is " + Mind.Name(last.themes[0]) + ".";
        return text + (civ.done ? " We are gone, and we were right." : " We cannot imagine being anyone else.");
    }

    // ---------------------------------------------------------------- The page

    /// <summary>Adds everything to the ending's page.</summary>
    public static void Build(RectTransform content)
    {
        if (Peoples.Count == 0)
            return;
        ClerkMirror runner = content.gameObject.AddComponent<ClerkMirror>();
        UiKit.Rule(content);
        Heading(content, "As they saw themselves");
        foreach (People people in Peoples)
        {
            RectTransform row = UiKit.Row(content, 20f);
            Image picture = UiKit.Picture(row, null, 150f);
            RectTransform column = UiKit.Column(row, 4f);
            UiKit.Text(column, "Name", "<b>" + people.name + "</b>", 22f);
            TextMeshProUGUI caption = UiKit.Text(column, "Caption", "", 14f);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            people.text = UiKit.Text(column, "Story", "<i>They are gathering their memories...</i>", 17f);
            picture.gameObject.AddComponent<PortraitShow>().Play(picture, caption, people.folder, people.portraits);
        }

        UiKit.Rule(content);
        Heading(content, "The clerk's mirror");
        RectTransform mirror = UiKit.Row(content, 20f);
        if (_sentences > 0)
        {
            PendingPictures.Begin(SelfPortraits.ClerkPath);
            PictureSlot.Show(UiKit.Picture(mirror, null, 180f), () => _clerk, null, SelfPortraits.ClerkPath);
        }
        RectTransform said = UiKit.Column(mirror, 10f);
        UiKit.Text(said, "Text", _text, 18f, _sentences > 0 ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center);
        if (Favourites.Count > 0)
        {
            RectTransform words = UiKit.Row(said, 18f);
            foreach (KeyValuePair<JsonParser.Said, Sprite> favourite in Favourites)
            {
                RectTransform card = UiKit.Column(words, 6f);
                LayoutElement size = card.GetComponent<LayoutElement>();
                size.flexibleWidth = 0f;
                size.minWidth = size.preferredWidth = 84f;
                VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childForceExpandWidth = false;
                UiKit.Picture(card, favourite.Value != null ? favourite.Value : ArtNouveauPainter.NoPicture, 70f);
                UiKit.Text(card, "Word", favourite.Key.word + "\n<size=80%>" + favourite.Key.count +
                    (favourite.Key.count == 1 ? " time" : " times") + "</size>", 14f, TextAlignmentOptions.Center);
            }
        }
        runner.StartCoroutine(runner.Tell());
        runner.StartCoroutine(runner.PaintLast());
    }

    private static void Heading(Transform content, string text)
    {
        UiKit.Text(content, "Heading", "<b><smallcaps>" + text + "</smallcaps></b>", 26f, TextAlignmentOptions.Center);
    }

    /// <summary>The civilisations tell their stories one after the other. One that takes too long gets its plain story, and
    /// keeps it: a text never changes under the reader's eyes.</summary>
    private IEnumerator Tell()
    {
        float until = Time.realtimeSinceStartup + StoryPatience;
        foreach (People people in Peoples)
        {
            string story = null;
            // Those who learned nothing have little to tell.
            bool over = people.lessons.Count == 0 || _teller == null || !_teller.enabled || PendingPictures.ServerUnreachable;
            if (!over)
                StartCoroutine(_teller.TellSelf(people.context, people.lessons, people.ages, people.fate, written =>
                {
                    story = written;
                    over = true;
                }));
            while (!over && Time.realtimeSinceStartup < until && !PendingPictures.ServerUnreachable)
                yield return null;
            // As long as they answer, the next one gets its time too.
            if (story != null)
                until = Time.realtimeSinceStartup + StoryPatience;
            people.text.text = "<i>" + (story ?? people.plainStory) + "</i>";
            Debug.Log("[Self] " + people.name + (story != null ? " tells: " : " (plain) : ") + (story ?? people.plainStory));
        }
    }

    /// <summary>The last buildings, then the clerk's, made from all of them.</summary>
    private IEnumerator PaintLast()
    {
        List<Sprite> faces = new List<Sprite>();
        foreach (People people in Peoples)
        {
            int count = people.portraits.Count;
            if (people.final != null)
                yield return SelfPortraits.Paint(_painter, people.folder, people.name, people.culture, people.final,
                    count > 1 ? people.portraits[count - 2] : null);
            Sprite face = count > 0 ? SelfPortraits.Get(people.folder, people.portraits[count - 1].year) : null;
            if (face != null)
                faces.Add(face);
        }
        if (_sentences > 0)
            yield return SelfPortraits.PaintClerk(_painter, _themes, _leaning, faces, sprite => _clerk = sprite);
    }

    private void OnDestroy()
    {
        // What was asked for this page stops with it.
        PendingPictures.Clear();
    }
}
