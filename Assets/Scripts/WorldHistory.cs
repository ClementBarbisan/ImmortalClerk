using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// The history of the world on one illustrated page, to keep or to share: its ending, its map, its peoples with
/// the pictures of their discoveries, and what happened to them. What it needs is taken when the game ends
/// (Capture); the page is drawn on the ending's scene, off screen, as a picture.
/// </summary>
public static class WorldHistory
{
    private const int Width = 1200, Margin = 80, PeopleHeight = 124, MomentHeight = 34, MostMoments = 9, MostPictures = 4;

    private class People
    {
        public string name, fate;
        public Color colour;
        public Vector2 place;
        public bool done;
        public readonly List<Sprite> pictures = new List<Sprite>();
    }

    private class Moment
    {
        public int year, weight;
        public string text;
    }

    private static readonly List<People> Peoples = new List<People>();
    private static readonly List<Moment> Moments = new List<Moment>();
    private static Texture2D _map, _lands, _page;
    private static int _year, _seed, _secrets, _tasks;
    private static float _aspect = 1.6f;

    /// <summary>True once a game ended since the last Clear: there is a page to draw.</summary>
    public static bool Ready { get; private set; }

    public static void Clear()
    {
        Ready = false;
        Peoples.Clear();
        Moments.Clear();
        foreach (Texture2D texture in new[] { _map, _lands, _page })
            if (texture != null)
                Object.Destroy(texture);
        _map = _lands = _page = null;
    }

    // ---------------------------------------------------------------- Taken when the game ends

    public static void Capture(int year, int seed, Civilisation[] civs)
    {
        Clear();
        if (BiomeMap.Instance == null || !BiomeMap.Instance.Ready || Territory.Instance == null || !Territory.Instance.Ready)
            return;
        _year = year;
        _seed = seed;
        _tasks = Goals.Done;
        _secrets = 0;
        _aspect = BiomeMap.Instance.Aspect;
        _map = BiomeMap.Instance.CopyPicture();
        _lands = Territory.Instance.CopyPicture();
        List<Civilisation> sorted = new List<Civilisation>(civs);
        sorted.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        HashSet<string> told = new HashSet<string>();
        foreach (Civilisation civ in sorted)
        {
            _secrets += civ.data.secrets != null ? civ.data.secrets.Count : 0;
            People people = new People
            {
                name = civ.DisplayName,
                colour = Territory.Instance.ColourOf(civ),
                place = Planet.PlaceOf(civ),
                done = civ.done,
                fate = Fate(civ, sorted)
            };
            List<JsonParser.JournalEntry> journal = civ.data.journal ?? new List<JsonParser.JournalEntry>();
            // The latest discoveries that have a picture.
            for (int i = journal.Count - 1; i >= 0 && people.pictures.Count < MostPictures; i--)
            {
                if (journal[i].kind != "discovery" || string.IsNullOrEmpty(journal[i].tech))
                    continue;
                Sprite picture = civ.GetTechSprite(journal[i].tech);
                if (picture != null)
                    people.pictures.Add(picture);
            }
            Peoples.Add(people);
            foreach (JsonParser.JournalEntry entry in journal)
            {
                int weight = Weight(entry.kind);
                if (weight == 0)
                    continue;
                // Two peoples write the same war, peace or alliance: told once.
                string title = entry.title;
                string pair = null;
                foreach (Civilisation other in sorted)
                    if (other != civ && title.Contains(other.DisplayName))
                        pair = string.CompareOrdinal(civ.name, other.name) < 0 ? civ.name + other.name : other.name + civ.name;
                if (pair != null && !told.Add(entry.year + entry.kind + pair))
                    continue;
                Moments.Add(new Moment { year = entry.year, weight = weight, text = civ.DisplayName + ": " + title });
            }
        }
        // The most telling ones, back in order; the later of two alike comes first.
        Moments.Sort((a, b) => a.weight != b.weight ? b.weight.CompareTo(a.weight) : b.year.CompareTo(a.year));
        if (Moments.Count > MostMoments)
            Moments.RemoveRange(MostMoments, Moments.Count - MostMoments);
        Moments.Sort((a, b) => a.year.CompareTo(b.year));
        Ready = true;
    }

    private static int Weight(string kind)
    {
        switch (kind)
        {
            case "end": return 5;
            case "parting":
            case "secret": return 4;
            case "ruins": return 3;
            case "war":
            case "conversion":
            case "move":
            case "era": return 3;
            case "alliance":
            case "peace": return 2;
            case "discovery": return 1;
            default: return 0;
        }
    }

    private static string Fate(Civilisation civ, List<Civilisation> civs)
    {
        int discoveries = civ.DiscoveryCount();
        string known = discoveries == 0 ? "They discovered nothing new"
            : discoveries == 1 ? "They made one discovery" : "They made " + discoveries + " discoveries";
        Civilisation parent = string.IsNullOrEmpty(civ.data.parent) ? null : civs.Find(c => c.name == civ.data.parent);
        if (parent != null)
            known = "They left the " + parent.DisplayName + " people in the year " + civ.data.partedYear + ". " + known;
        if (!string.IsNullOrEmpty(civ.data.conqueredBy))
        {
            Civilisation conqueror = civs.Find(c => c.name == civ.data.conqueredBy);
            return known + ", and fell to " + (conqueror != null ? conqueror.DisplayName : "an enemy") +
                   " in the year " + civ.data.fallenYear + ".";
        }
        if (civ.data.wipedOut)
            return known + ", and an epidemic took the last of them in the year " + civ.data.fallenYear + ".";
        if (civ.done)
            return known + ", and turned away from you in the year " + civ.data.fallenYear + ".";
        string age = civ.LatestAge();
        List<Concepts.Concept> ideas = Concepts.Of(civ.data);
        return known + (ideas.Count > 0 ? ", and lived by " + ideas[ideas.Count - 1].id : "") +
               (age != null ? ". Their last age: " + age + "." : ".");
    }

    // ---------------------------------------------------------------- The page

    /// <summary>The page is drawn on this layer. The theme leaves it alone: it has its own colours, ink on parchment.</summary>
    public const int PageLayer = 31;

    /// <summary>The page as a picture, drawn the first time it is asked for.</summary>
    public static Texture2D Page()
    {
        if (_page != null || !Ready)
            return _page;
        int mapWidth = Width - 2 * Margin;
        int mapHeight = Mathf.RoundToInt(mapWidth / Mathf.Clamp(_aspect, 0.8f, 3f));
        int height = 330 + mapHeight + 40 + Peoples.Count * PeopleHeight +
                     (Moments.Count > 0 ? 80 + Moments.Count * MomentHeight : 0) + 130;

        // Its own camera and layer, far from everything: only this picture sees them.
        const int layer = PageLayer;
        GameObject cameraObject = new GameObject("World history camera");
        cameraObject.transform.position = new Vector3(0f, 50000f, 0f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = ArtNouveauPainter.Parchment;
        camera.cullingMask = 1 << layer;
        RenderTexture target = RenderTexture.GetTemporary(Width, height, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;

        GameObject canvasObject = new GameObject("Art Nouveau world history", typeof(RectTransform), typeof(Canvas));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 10f;
        canvas.sortingOrder = -1000;
        try
        {
            Lay(canvasObject.transform, mapWidth, mapHeight, height);
            foreach (Transform child in canvasObject.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            _page = new Texture2D(Width, height, TextureFormat.RGB24, false) { name = "World history" };
            _page.ReadPixels(new Rect(0f, 0f, Width, height), 0, 0);
            _page.Apply();
            RenderTexture.active = before;
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(canvasObject);
            Object.DestroyImmediate(cameraObject);
        }
        Debug.Log("[History] Page drawn, " + Width + " x " + height + ".");
        return _page;
    }

    private static void Lay(Transform page, int mapWidth, int mapHeight, int height)
    {
        Image paper = MakeImage(page, "paper", null, 0f, 0f, Width, height);
        paper.color = ArtNouveauPainter.Parchment;
        Image frame = MakeImage(page, "frame", ArtNouveauPainter.ScreenFrame, 14f, 14f, Width - 28f, height - 28f);
        frame.type = Image.Type.Sliced;

        float y = 62f;
        Write(page, "<smallcaps>The history of world " + _seed + "</smallcaps>", 26f, 160f, y, Width - 320f, 36f, true);
        y += 38f;
        Write(page, "<b>" + GameSummary.Title + "</b>", 66f, 140f, y, Width - 280f, 84f, true);
        y += 90f;
        Write(page, "<i>" + GameSummary.Text + "</i>", 24f, 120f, y, Width - 240f, 108f, true);
        y += 126f;

        MakeRaw(page, _map, Margin, y, mapWidth, mapHeight);
        MakeRaw(page, _lands, Margin, y, mapWidth, mapHeight);
        foreach (People people in Peoples)
        {
            Vector2 at = new Vector2(Margin + people.place.x * mapWidth, y + (1f - people.place.y) * mapHeight);
            float x = Mathf.Clamp(at.x - 90f, Margin + 8f, Margin + mapWidth - 188f);
            Image plate = MakeImage(page, "plate", null, x, at.y - 18f, 180f, 36f);
            plate.color = people.done ? new Color(0.3f, 0.3f, 0.3f, 0.85f) : ArtNouveauPainter.Teal;
            TextMeshProUGUI name = Write(page, people.name, 22f, x + 6f, at.y - 18f, 168f, 36f, true);
            name.color = ArtNouveauPainter.Ivory;
        }
        Image mapFrame = MakeImage(page, "map frame", ArtNouveauPainter.Frame, Margin - 6f, y - 6f, mapWidth + 12f, mapHeight + 12f);
        mapFrame.type = Image.Type.Sliced;
        y += mapHeight + 40f;

        foreach (People people in Peoples)
        {
            Image swatch = MakeImage(page, "colour", null, Margin, y + 6f, 14f, PeopleHeight - 30f);
            swatch.color = people.colour;
            float pictures = MostPictures * 106f;
            float textWidth = mapWidth - 34f - pictures - 16f;
            Write(page, "<b>" + people.name + "</b>", 30f, Margin + 32f, y, textWidth, 40f, false);
            Write(page, people.fate, 20f, Margin + 32f, y + 40f, textWidth, PeopleHeight - 54f, false);
            for (int i = 0; i < people.pictures.Count; i++)
            {
                float x = Margin + mapWidth - (i + 1) * 106f + 10f;
                Image picture = MakeImage(page, "picture", people.pictures[i], x, y + 4f, 94f, 94f);
                picture.preserveAspect = true;
                Image edge = MakeImage(page, "picture frame", ArtNouveauPainter.Frame, x - 4f, y, 102f, 102f);
                edge.type = Image.Type.Sliced;
            }
            y += PeopleHeight;
        }

        if (Moments.Count > 0)
        {
            Image rule = MakeImage(page, "rule", null, Margin + 60f, y + 10f, mapWidth - 120f, 2f);
            rule.color = ArtNouveauPainter.Gold;
            Write(page, "<b><smallcaps>What the clerk wrote down</smallcaps></b>", 26f, Margin, y + 24f, mapWidth, 40f, true);
            y += 80f;
            foreach (Moment moment in Moments)
            {
                Write(page, "<b>Year " + moment.year + "</b>", 21f, Margin + 40f, y, 130f, MomentHeight, false);
                Write(page, moment.text, 21f, Margin + 180f, y, mapWidth - 220f, MomentHeight, false);
                y += MomentHeight;
            }
        }

        string sums = _year + " years  -  " + Count(_secrets, "secret sentence") + "  -  " + Count(_tasks, "task") + " done";
        Write(page, sums, 20f, 160f, height - 112f, Width - 320f, 30f, true);
        Write(page, "<b>Immortal Clerk</b>", 26f, 160f, height - 84f, Width - 320f, 36f, true);
    }

    private static string Count(int count, string what)
    {
        return count + " " + what + (count == 1 ? "" : "s");
    }

    /// <summary>Places something by its top-left corner, in pixels of the page.</summary>
    private static void Place(RectTransform rect, Transform page, float x, float y, float width, float height)
    {
        rect.SetParent(page, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static Image MakeImage(Transform page, string name, Sprite sprite, float x, float y, float width, float height)
    {
        GameObject go = new GameObject("Art Nouveau " + name, typeof(RectTransform), typeof(Image));
        Place((RectTransform)go.transform, page, x, y, width, height);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static void MakeRaw(Transform page, Texture texture, float x, float y, float width, float height)
    {
        GameObject go = new GameObject("Art Nouveau map", typeof(RectTransform), typeof(RawImage));
        Place((RectTransform)go.transform, page, x, y, width, height);
        RawImage image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
    }

    private static TextMeshProUGUI Write(Transform page, string text, float size, float x, float y, float width, float height,
        bool centred)
    {
        TextMeshProUGUI label = UiKit.Text(page, "Art Nouveau text", text, size,
            centred ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft);
        if (ArtNouveauTheme.BodyFont != null)
            label.font = ArtNouveauTheme.BodyFont;
        Place(label.rectTransform, page, x, y, width, height);
        label.enableAutoSizing = true;
        label.fontSizeMin = 10f;
        label.fontSizeMax = size;
        return label;
    }

    // ---------------------------------------------------------------- Window and saving

    private static UiKit.Window _window;

    /// <summary>Shows the page, with a button to save it as a picture.</summary>
    public static void Open()
    {
        Transform canvas = UiKit.RootCanvas();
        Texture2D page = Page();
        if (canvas == null || page == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "World history", new Vector2(0.1f, 0.03f), new Vector2(0.9f, 0.97f));
            UiKit.OnTop(_window.root, 80);
            _window.title.text = "The history of this world";
            RectTransform row = UiKit.Row(_window.content, 16f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Button save = UiKit.MakeButton(row, "Save as a picture", 18f, null);
            LayoutElement size = save.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 230f;
            size.minHeight = size.preferredHeight = 42f;
            TextMeshProUGUI told = UiKit.Text(_window.content, "Saved", "<i>Keep it, or show it to someone.</i>", 15f,
                TextAlignmentOptions.Center);
            save.onClick.AddListener(() => told.text = "<i>" + SavePicture() + "</i>");

            GameObject holder = new GameObject("Art Nouveau page", typeof(RectTransform), typeof(LayoutElement));
            holder.transform.SetParent(_window.content, false);
            GameObject picture = new GameObject("Art Nouveau picture", typeof(RectTransform), typeof(RawImage),
                typeof(AspectRatioFitter));
            picture.transform.SetParent(holder.transform, false);
            RawImage image = picture.GetComponent<RawImage>();
            image.texture = page;
            image.raycastTarget = false;
            AspectRatioFitter fitter = picture.GetComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)page.width / page.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            Canvas.ForceUpdateCanvases();
            float width = Mathf.Max(200f, _window.content.rect.width - 16f);
            LayoutElement holderSize = holder.GetComponent<LayoutElement>();
            holderSize.minHeight = holderSize.preferredHeight = width * page.height / page.width;
        }
        _window.root.SetActive(true);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void ImmortalClerkDownload(string name, byte[] bytes, int length);
#endif

    /// <summary>Saves the page as a JPEG (a download, in a browser); returns what to tell the player.</summary>
    private static string SavePicture()
    {
        Texture2D page = Page();
        if (page == null)
            return "There is nothing to save.";
        string name = "ImmortalClerk-world-" + _seed + "-year-" + _year + ".jpg";
        byte[] bytes = page.EncodeToJPG(90);
#if UNITY_WEBGL && !UNITY_EDITOR
        ImmortalClerkDownload(name, bytes, bytes.Length);
        return "Your browser is downloading " + name + ".";
#else
        try
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(folder))
                folder = Application.persistentDataPath;
            folder = Path.Combine(folder, "Immortal Clerk");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, name);
            File.WriteAllBytes(path, bytes);
            return "Saved in " + path;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[History] Can't save the page: " + e.Message);
            return "It could not be saved: " + e.Message;
        }
#endif
    }
}
