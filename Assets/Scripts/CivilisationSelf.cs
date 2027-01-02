using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// How a civilisation sees itself: the building that holds all it knows (SelfPortraits), first when it first learns
/// something, then at the end of each age.
/// The latest is in its window, by the journal; a click shows them all, with what they had learned to become so.
/// </summary>
public partial class Civilisation
{
    private UiKit.Window _selfWindow;

    private JsonParser.Portrait LatestPortrait =>
        data.portraits != null && data.portraits.Count > 0 ? data.portraits[data.portraits.Count - 1] : null;

    /// <summary>What paints and writes for this civilisation, for the ending's page.</summary>
    public TechImageGenerator Painter => _imageGenerator;
    public StoryInterpreter Teller => _storyInterpreter;

    /// <summary>Their first discovery lays the first stone.</summary>
    private void SeeThemselves()
    {
        if (LatestPortrait == null)
            PaintSelf(Player.Instance.turn, "The first discovery");
    }

    /// <summary>Notes who they are this year, and has it painted.</summary>
    private void PaintSelf(int year, string title)
    {
        JsonParser.Portrait before = LatestPortrait, now = NotePortrait(year, title);
        if (now == null)
            return;
        // On the Player: this civilisation is inactive while another one's window is open.
        Player.Instance.StartCoroutine(SelfPortraits.PaintWithRetries(_imageGenerator, gameObject.name, DisplayName, data.artCulture,
            now, before));
        if (_journal != null)
            _journal.Refresh();
    }

    /// <summary>Who they are this year; null when they learned nothing yet, or were already seen this year.</summary>
    public JsonParser.Portrait NotePortrait(int year, string title)
    {
        if (Knowledge.Discoveries == 0 || (LatestPortrait != null && LatestPortrait.year >= year))
            return null;
        JsonParser.Portrait portrait = new JsonParser.Portrait
        {
            year = year,
            title = string.IsNullOrWhiteSpace(title) ? "" : title.Trim(),
            themes = Knowledge.Best(3),
            leaning = DominantValue(),
            sentence = LatestLesson()
        };
        if (data.portraits == null)
            data.portraits = new List<JsonParser.Portrait>();
        data.portraits.Add(portrait);
        return portrait;
    }

    /// <summary>The sentence behind their latest discovery, or empty.</summary>
    private string LatestLesson()
    {
        for (int i = (data.journal?.Count ?? 0) - 1; i >= 0; i--)
        {
            if (data.journal[i].kind != "discovery")
                continue;
            JsonParser.Technos tech = data.TechnologyTree.Find(t => t.name == data.journal[i].tech);
            if (tech != null && !string.IsNullOrEmpty(tech.imagePhrase))
                return tech.imagePhrase;
        }
        return "";
    }

    /// <summary>A loaded game whose latest portrait was never painted, or was lost: asks for it again.</summary>
    private void RepaintSelf()
    {
        if (_freshStart)
        {
            SelfPortraits.Forget(gameObject.name);
            return;
        }
        if (LatestPortrait == null || done)
            return;
        Player.Instance.StartCoroutine(SelfPortraits.PaintWithRetries(_imageGenerator, gameObject.name, DisplayName, data.artCulture,
            LatestPortrait, data.portraits.Count > 1 ? data.portraits[data.portraits.Count - 2] : null));
    }

    /// <summary>What they tell their own story from, when the game ends.</summary>
    public void TellForEnding(List<string> lessons, List<string> ages, out StoryInterpreter.Context context, out string fate)
    {
        string first = data.portraits != null && data.portraits.Count > 0 ? data.portraits[0].sentence : "";
        context = BuildStoryContext("", string.IsNullOrEmpty(first) ? "almost nothing" : first);
        foreach (JsonParser.JournalEntry entry in data.journal ?? new List<JsonParser.JournalEntry>())
        {
            if (entry.kind == "discovery")
                lessons.Add(entry.tech);
            else if (entry.kind == "era")
                ages.Add(entry.title);
        }
        fate = !string.IsNullOrEmpty(data.conqueredBy)
            ? "you were conquered by the " + PeopleName(data.conqueredBy) + " people, and are no more"
            : data.wipedOut ? "an epidemic took the last of you, as you had no graveyard, and your cities are ruins now"
            : done ? "you turned away from the adviser, and your cities are ruins now"
            : Knows("aerospatial") ? "you left for the stars" : "you live on";
    }

    // ---------------------------------------------------------------- Shown

    /// <summary>Shows their latest portrait in a picture; the one before stays until it is painted.</summary>
    public void ShowSelf(Image image)
    {
        JsonParser.Portrait latest = LatestPortrait;
        if (latest == null)
        {
            PictureSlot.Show(image, () => null, null);
            return;
        }
        PictureSlot.Show(image, () =>
        {
            for (int i = data.portraits.Count - 1; i >= 0; i--)
            {
                Sprite sprite = SelfPortraits.Get(gameObject.name, data.portraits[i].year);
                if (sprite != null)
                    return sprite;
            }
            return null;
        }, null, SelfPortraits.PathOf(gameObject.name, latest.year));
    }

    public void OpenSelf()
    {
        if (_selfWindow == null)
        {
            _selfWindow = UiKit.MakeWindow(_open.transform, "Who they are", new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.92f));
            UiKit.OnTop(_selfWindow.root, 40);
        }
        _selfWindow.title.text = "How " + DisplayName + " see themselves";
        _selfWindow.root.SetActive(true);
        _selfWindow.root.transform.SetAsLastSibling();
        UiKit.Clear(_selfWindow.content);
        if (LatestPortrait == null)
        {
            UiKit.Text(_selfWindow.content, "Nobody", "<i>They have built nothing yet. The first stone will come with the first thing you teach them.</i>",
                20f, TextAlignmentOptions.Center);
            return;
        }
        UiKit.Text(_selfWindow.content, "Why", "<i>They are what they learned. This is the house of all they know, and each age builds on the one before.</i>",
            16f, TextAlignmentOptions.Center);
        for (int i = data.portraits.Count - 1; i >= 0; i--)
        {
            JsonParser.Portrait portrait = data.portraits[i];
            bool latest = i == data.portraits.Count - 1;
            RectTransform row = UiKit.Row(_selfWindow.content, 20f);
            PictureSlot.Show(UiKit.Picture(row, null, latest ? 200f : 120f),
                () => SelfPortraits.Get(gameObject.name, portrait.year), null, SelfPortraits.PathOf(gameObject.name, portrait.year));
            RectTransform column = UiKit.Column(row, 6f);
            UiKit.Text(column, "Heading", "<b>Year " + portrait.year + "</b>  <smallcaps>" + portrait.title + "</smallcaps>",
                latest ? 22f : 18f);
            UiKit.Text(column, "Themes", "What they knew best: <b>" + Mind.Names(portrait.themes) + "</b>.", latest ? 18f : 15f);
            if (!string.IsNullOrEmpty(portrait.sentence))
                UiKit.Text(column, "Lesson", "The latest thing you taught them came from \"" + portrait.sentence + "\".",
                    latest ? 18f : 15f);
            if (i > 0)
                UiKit.Rule(_selfWindow.content);
        }
    }
}
