using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Two expeditions of different peoples that pass near each other stop and talk. They share no language, so each
/// shows three pictures (who, does, what) of words it knows, picked after its mood. Then they swap words, become
/// allies, quarrel, or go to war, and each goes on its way.
/// </summary>
public partial class Diplomacy
{
    [Header("Meetings on the way")]
    [Tooltip("How near two expeditions must pass to meet, as a share of the map's width (0: they never meet).")]
    [Range(0f, 0.5f)] public float meetDistance = 0.12f;
    [Tooltip("Years before travellers of the same two peoples may stop to talk again.")]
    [Min(0)] public int yearsBetweenMeetings = 30;
    [Tooltip("Seconds each side shows its three pictures. The speed of the years doesn't change it.")]
    [Min(0.5f)] public float lineSeconds = 2.8f;
    [Tooltip("How many times each side speaks.")]
    [Range(1, 4)] public int linesEach = 2;
    [Tooltip("Size of a picture in the talk.")]
    [Range(20f, 90f)] public float talkPicture = 48f;
    [Tooltip("Chance that a friendly talk ends in an alliance rather than a swap of words, and a harsh one in a war.")]
    [Range(0f, 1f)] public float talkChance = 0.4f;

    private class Talk
    {
        public Expedition a, b;
        public RectTransform root;
        public readonly GameObject[] bubbles = new GameObject[2];
        public float left;
        public int said;
        public float toneA, toneB;
    }

    private readonly List<Talk> _talks = new List<Talk>();
    private readonly Dictionary<string, int> _lastMeeting = new Dictionary<string, int>();

    private void UpdateTalks()
    {
        for (int i = 0; i < _travelling.Count; i++)
        {
            for (int j = i + 1; j < _travelling.Count; j++)
            {
                Expedition a = _travelling[i], b = _travelling[j];
                if (a.from != b.from && CanMeet(a, b))
                    Meet(a, b);
            }
            foreach (Band band in _bands)
                if (CanMeet(_travelling[i], band.traveller))
                    Meet(_travelling[i], band.traveller);
        }
        for (int i = _talks.Count - 1; i >= 0; i--)
        {
            Talk talk = _talks[i];
            talk.left -= Time.deltaTime;
            if (talk.left > 0f)
                continue;
            if (talk.said < linesEach * 2)
            {
                Speak(talk);
                continue;
            }
            EndTalk(talk);
            Conclude(talk);
        }
    }

    /// <summary>True if two travellers are near, free to talk, and haven't seen each other for some years.</summary>
    private bool CanMeet(Expedition a, Expedition b)
    {
        return a.talk == null && b.talk == null && !a.isEnvoy && !b.isEnvoy && !a.met && !b.met &&
               Vector2.Distance(Flat(a.pin.at), Flat(b.pin.at)) <= meetDistance * Layer.rect.width &&
               !(_lastMeeting.TryGetValue(MeetingKey(a, b), out int year) && Year < year + yearsBetweenMeetings);
    }

    private void Meet(Expedition a, Expedition b)
    {
        // Whoever stands on the left speaks on the left.
        if (a.pin.at.x > b.pin.at.x)
            (a, b) = (b, a);
        a.met = a.band == null;
        b.met = b.band == null;
        _lastMeeting[MeetingKey(a, b)] = Year;
        Talk talk = new Talk { a = a, b = b };
        a.talk = b.talk = talk;
        a.icon.localScale = Vector3.one;
        b.icon.localScale = new Vector3(-1f, 1f, 1f);
        // Over the cities, under the windows.
        talk.root = (RectTransform)new GameObject("Art Nouveau talk", typeof(RectTransform)).transform;
        talk.root.SetParent(transform, false);
        talk.root.anchorMin = talk.root.anchorMax = new Vector2(0.5f, 0.5f);
        talk.root.SetAsLastSibling();
        Vector2 between = (a.pin.at + b.pin.at) / 2f;
        // Out of sight, simply above them: that stays right once the planet has turned.
        bool seen = Planet.Instance.Local(between).z > 0.25f;
        Vector2 off = seen ? TalkPlace(Seen(a.pin.at), Seen(b.pin.at)) - Seen(between) : new Vector2(0f, 1000f);
        // Never far from those who talk.
        off.x = Mathf.Clamp(off.x, -BubbleSize.x, BubbleSize.x);
        off.y = Mathf.Clamp(off.y, -travellerSize - BubbleSize.y, travellerSize + BubbleSize.y / 2f + 8f);
        OnPlanet.Pin(talk.root, between, off);
        _talks.Add(talk);
        Speak(talk);
        Debug.Log("[Diplomacy] " + NameOf(a) + " and " + NameOf(b) + " meet on the way.");
    }

    /// <summary>Where a place of the map is on screen now, from the middle of the layer.</summary>
    private static Vector2 Seen(Vector2 at)
    {
        return (Vector2)Planet.Instance.Local(at) - ((RectTransform)Planet.Instance.transform).rect.center;
    }

    /// <summary>Where the bubbles go: above or below the travellers, moved aside where they would hide them or a city's name.</summary>
    private Vector2 TalkPlace(Vector2 a, Vector2 b)
    {
        Vector2 half = Layer.rect.size / 2f, bubble = BubbleSize, best = Vector2.zero;
        List<Vector2> cities = new List<Vector2>();
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            cities.Add(Seen(Planet.PlaceOf(civ)));
        float least = float.MaxValue;
        foreach (float across in new[] { 0f, -0.5f, 0.5f, -1f, 1f })
        {
            foreach (int side in new[] { 1, -1 })
            {
                Vector2 at = new Vector2((a.x + b.x) / 2f + across * bubble.x * 1.4f, side > 0
                    ? Mathf.Max(a.y, b.y) + travellerSize + bubble.y / 2f
                    : Mathf.Min(a.y, b.y) - travellerSize - 12f - bubble.y / 2f);
                at.x = Mathf.Clamp(at.x, -half.x + bubble.x + 50f, half.x - bubble.x - 50f);
                at.y = Mathf.Clamp(at.y, -half.y + bubble.y / 2f + 50f, half.y - bubble.y / 2f - 50f);
                float cost = Mathf.Abs(across);
                foreach (Vector2 city in cities)
                    if (Mathf.Abs(city.x - at.x) < bubble.x + 80f && Mathf.Abs(city.y - at.y) < bubble.y / 2f + 42f)
                        cost += 10f;
                foreach (Vector2 traveller in new[] { a, b })
                    if (Mathf.Abs(traveller.x - at.x) < bubble.x + 15f && Mathf.Abs(traveller.y - at.y) < bubble.y / 2f + 15f)
                        cost += 20f;
                if (cost >= least)
                    continue;
                least = cost;
                best = at;
            }
        }
        return best;
    }

    private Vector2 BubbleSize => new Vector2(talkPicture * 3f + 40f, talkPicture + 58f);

    /// <summary>The next one shows its three pictures; what the other said stays, a little faded.</summary>
    private void Speak(Talk talk)
    {
        int side = talk.said % 2;
        talk.said++;
        talk.left = lineSeconds;
        Expedition teller = side == 0 ? talk.a : talk.b;
        Civilisation listener = (side == 0 ? talk.b : talk.a).from;
        // Nomads make do with the words the others know, and are kind: they travel light.
        Civilisation speaker = teller.band != null ? listener : teller.from;
        JsonParser.Word[] line = Line(speaker, teller.band != null ? 1 : Mood(speaker, listener));
        if (talk.bubbles[side] != null)
            Destroy(talk.bubbles[side]);
        if (talk.bubbles[1 - side] != null)
            talk.bubbles[1 - side].GetComponent<CanvasGroup>().alpha = 0.75f;
        if (line == null)
            return;
        float tone = Tone(MessageOf(line));
        if (side == 0)
            talk.toneA += tone;
        else
            talk.toneB += tone;

        GameObject go = new GameObject("Art Nouveau bubble", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        talk.bubbles[side] = go;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(talk.root, false);
        rect.sizeDelta = BubbleSize;
        rect.anchoredPosition = new Vector2((side == 0 ? -1f : 1f) * (BubbleSize.x / 2f + 4f), 0f);
        go.GetComponent<CanvasGroup>().blocksRaycasts = false;
        Image paper = go.GetComponent<Image>();
        paper.sprite = ArtNouveauPainter.PaperToast;
        paper.type = Image.Type.Sliced;
        Label(rect, NameOf(teller), 13f, BubbleSize.y / 2f - 17f, "<b>{0}</b>");
        for (int i = 0; i < 3; i++)
        {
            Image picture = new GameObject("Art Nouveau word", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(rect, false);
            picture.rectTransform.sizeDelta = new Vector2(talkPicture, talkPicture);
            picture.rectTransform.anchoredPosition = new Vector2((i - 1) * (talkPicture + 5f), 2f);
            speaker.ShowWord(picture, line[i].name);
        }
        Label(rect, line[0].name + " " + line[1].name + " " + line[2].name, 13f, -BubbleSize.y / 2f + 17f, "<i>{0}</i>");
    }

    private static void Label(RectTransform parent, string text, float size, float y, string style)
    {
        TextMeshProUGUI label = UiKit.Text(parent, "Art Nouveau text", string.Format(style, text), size, TextAlignmentOptions.Center);
        label.color = ArtNouveauPainter.Ink;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 8f;
        label.fontSizeMax = size;
        Vector2 middle = new Vector2(0.5f, 0.5f);
        float half = parent.sizeDelta.x / 2f - 14f;
        UiKit.Stretch(label.rectTransform, middle, middle, new Vector2(-half, y - 9f), new Vector2(half, y + 9f));
    }

    /// <summary>-1 for harsh words, 1 for kind ones, 0 for any.</summary>
    private int Mood(Civilisation speaker, Civilisation listener)
    {
        return speaker.Warlike >= _territory.highValue || AtWar(speaker, listener) ? -1
            : AreAllies(speaker, listener) || speaker.Friendly >= friendlySocial ? 1 : 0;
    }

    /// <summary>
    /// What a people says, from the words it knows: the harshest of a few sentences, the kindest, or any, after
    /// its mood. Null if it has no words.
    /// </summary>
    private JsonParser.Word[] Line(Civilisation speaker, int mood)
    {
        List<JsonParser.Word>[] known = { new List<JsonParser.Word>(), new List<JsonParser.Word>(), new List<JsonParser.Word>() };
        foreach (JsonParser.Technos tech in speaker.data.TechnologyTree)
        {
            if (!tech.learned)
                continue;
            List<JsonParser.Word>[] words = { tech.words.subjects, tech.words.verbs, tech.words.objects };
            for (int kind = 0; kind < 3; kind++)
                known[kind].AddRange(words[kind].FindAll(w => w.useable && speaker.ForbiddenBy(w) == null));
        }
        if (known[0].Count == 0 || known[1].Count == 0 || known[2].Count == 0)
            return null;
        JsonParser.Word[] best = null;
        float bestTone = 0f;
        for (int i = 0; i < 10; i++)
        {
            JsonParser.Word[] line = new JsonParser.Word[3];
            for (int kind = 0; kind < 3; kind++)
                line[kind] = known[kind][Random.Range(0, known[kind].Count)];
            float tone = Tone(MessageOf(line)) * mood;
            if (best != null && tone <= bestTone)
                continue;
            best = line;
            bestTone = tone;
        }
        return best;
    }

    /// <summary>What the talk leads to, from what each side said and what they are to each other.</summary>
    private void Conclude(Talk talk)
    {
        Civilisation a = talk.a.from, b = talk.b.from;
        ShareSickness(talk.a, talk.b);
        if (talk.a.band != null || talk.b.band != null)
        {
            Civilisation civ = talk.a.band != null ? b : a;
            if (civ != null && !civ.done)
                TradeWithNomads(civ, talk.a.band ?? talk.b.band);
            return;
        }
        if (a == null || b == null || a.done || b.done)
            return;
        if (CompareLegends(a, b))
            return;
        float toneA = talk.toneA / linesEach, toneB = talk.toneB / linesEach;
        string met = a.DisplayName + " and " + b.DisplayName + " meet on the way: ";
        if (toneA <= harshTone || toneB <= harshTone)
        {
            bool war = !AtWar(a, b) && !AreAllies(a, b) && TruceLeft(a, b) <= 0 &&
                       a.Warlike >= _territory.highValue && b.Warlike >= _territory.highValue && Random.value < talkChance;
            // A quarrel stays in the journals, and so do smiles.
            if (war)
                Notifications.Instance.AddText(met + "they come to blows.");
            ToldBoth(a, b, "A quarrel on the road", "Their travellers met those of the {0} people. They showed each other pictures, " +
                                                    "and neither liked what it saw.", new Vector4(0f, -1f, 0f, 1f));
            if (war)
                DeclareWar(a, b, "Their travellers met on the road, and came to blows over a few drawings.");
            return;
        }
        if (toneA + toneB >= kindTone && !AtWar(a, b))
        {
            if (!AreAllies(a, b) && !Estranged(a, b) && a.Warlike < _territory.highValue && b.Warlike < _territory.highValue &&
                a.Friendly >= friendlySocial && b.Friendly >= friendlySocial && Random.value < talkChance)
            {
                Notifications.Instance.AddText(met + "they become friends.");
                MakeAlliance(a, b,
                    "Their travellers met those of the " + b.DisplayName + " people on the road. They talked in pictures, and became friends.",
                    "Their travellers met those of the " + a.DisplayName + " people on the road. They talked in pictures, and became friends.");
                return;
            }
            string how = "Travellers of the {0} people drew it for theirs, when they met on the road.";
            string first = a.BorrowWord(b, string.Format(how, b.DisplayName)), second = b.BorrowWord(a, string.Format(how, a.DisplayName));
            // BorrowWord writes the new words in the journals.
            if (first != null || second != null)
                return;
        }
        ToldBoth(a, b, "A meeting on the road", "Their travellers met those of the {0} people. They showed each other pictures for a while, and " +
                                                "parted without being sure what was said.", new Vector4(0f, 1f, 1f, 0f));
    }

    private static void ToldBoth(Civilisation a, Civilisation b, string title, string text, Vector4 shift)
    {
        a.Chronicle("expedition", title, string.Format(text, b.DisplayName) + Civilisation.MovedSentence(a.SwayBy(shift)));
        b.Chronicle("expedition", title, string.Format(text, a.DisplayName) + Civilisation.MovedSentence(b.SwayBy(shift)));
    }

    private void EndTalk(Talk talk)
    {
        talk.a.talk = talk.b.talk = null;
        _talks.Remove(talk);
        if (talk.root != null)
            Destroy(talk.root.gameObject);
    }
}
