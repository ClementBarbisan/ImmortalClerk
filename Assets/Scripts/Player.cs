using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class Player : MonoBehaviour
{
    public static Player Instance;
    [FormerlySerializedAs("Data")] public JsonParser.Data data;
    [FormerlySerializedAs("Turn")] public int turn = 0;
    private Civilisation[] _civilisations;
    private RaycastHit2D _hit;
    private float _turns = 0;
    private TextMeshProUGUI _turnText;
    [SerializeField] private GameObject _prefabWordKeeper;
    [SerializeField] private Transform _parent;
    public bool debug;
    [Tooltip("Saves the game when quitting and continues it at the next launch. Off: every game starts new.")]
    public bool autosave = false;

    [Header("Word keepers (in years: 1 year = 1 second)")]
    [Tooltip("Years before the first word keeper of a new game, min and max (both included).")]
    public Vector2Int firstKeeperDelay = new Vector2Int(0, 4);
    [Tooltip("Years before the first word keeper after loading a saved game (autosave on), min and max (both included).")]
    public Vector2Int loadedKeeperDelay = new Vector2Int(20, 29);
    [Tooltip("Years between the end of a word keeper and the next one, min and max (both included).")]
    public Vector2Int keeperInterval = new Vector2Int(10, 19);

    private int _turnPast;
    [HideInInspector]
    public bool wordKeep = true;
    public int lastTurn;
    private List<GameObject> _wordKeepers;
    private bool _open;

    public void AddTurn()
    {
        for (int i = 0; i < _civilisations.Length; i++)
            _civilisations[i].AddTurn();
        _turnText.text = "Year " + turn;
    }

    /// <summary>
    /// The year sits in the top-left corner, right of the civilisation window's Exit button and left of the
    /// value gauges, inside the screen frame. Long years shrink instead of overflowing.
    /// </summary>
    private static void PlaceYear(TextMeshProUGUI year)
    {
        RectTransform rect = year.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(92f, -64f);
        rect.sizeDelta = new Vector2(150f, 50f);
        year.alignment = TextAlignmentOptions.MidlineLeft;
        year.textWrappingMode = TextWrappingModes.NoWrap;
        year.enableAutoSizing = true;
        year.fontSizeMin = 12f;
        year.fontSizeMax = 36f;
    }

    private void Awake()
    {
        // hit = new RaycastHit2D();
        Instance = this;
        // A UI game doesn't need more; rendering uncapped heats the GPU that also generates the tech images.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;
        _wordKeepers = new List<GameObject>();
        _turnText = GameObject.FindWithTag("Turn").GetComponent<TextMeshProUGUI>();
        PlaceYear(_turnText);
        if (PlayerPrefs.HasKey("debug"))
            debug = bool.Parse(PlayerPrefs.GetString("debug"));
        if (!LoadsSave(gameObject.name))
        {
            data = JsonParser.Instance.GetData();
            for (int i = 0; i < data.TechnologyTree.Count; i++)
            {
                if (data.TechnologyTree[i].dependances.Count == 0)
                {
                    var tmpStruct = data.TechnologyTree[i];
                    tmpStruct.useable = true;
                    tmpStruct.learned = true;
                    for (int j = 0; j < tmpStruct.words.objects.Count; j++)
                    {
                        var tmpStructDescends = tmpStruct.words.objects[j];
                        tmpStructDescends.useable = true;
                        tmpStruct.words.objects[j] = tmpStructDescends;
                    }
                    for (int j = 0; j < tmpStruct.words.subjects.Count; j++)
                    {
                        var tmpStructDescends = tmpStruct.words.subjects[j];
                        tmpStructDescends.useable = true;
                        tmpStruct.words.subjects[j] = tmpStructDescends;
                    }
                    for (int j = 0; j < tmpStruct.words.verbs.Count; j++)
                    {
                        var tmpStructDescends = tmpStruct.words.verbs[j];
                        tmpStructDescends.useable = true;
                        tmpStruct.words.verbs[j] = tmpStructDescends;
                    }
                    data.TechnologyTree[i] = tmpStruct;
                }
                // else if (debug)
                // {
                //     JsonParser.Technos tmpStruct = data.TechnologyTree[i];
                //     tmpStruct.useable = Random.Range(0, 5) < 2;
                //     tmpStruct.learned = tmpStruct.useable;
                //     data.TechnologyTree[i] = tmpStruct;
                // }
            }
            _turnPast = RandomYears(firstKeeperDelay);
        }
        else
        {
            if (PlayerPrefs.HasKey("year"))
                _turns = PlayerPrefs.GetInt("year");
            data = JsonParser.Instance.UpdateToCurrentTree(
                JsonUtility.FromJson<JsonParser.Data>(File.ReadAllText(SavePath(gameObject.name))));
            // lastTurn isn't saved: count the first delay from the loaded year, not from year 0.
            lastTurn = (int)_turns;
            _turnPast = RandomYears(loadedKeeperDelay);
        }
    }

    /// <summary>Where an object's save file is (the player's, or a civilisation's by its name).</summary>
    public static string SavePath(string objectName)
    {
        return Application.persistentDataPath + "/" + objectName + ".save";
    }

    /// <summary>True when this launch continues a saved game for that object: autosave on, no debug, a save exists.</summary>
    public bool LoadsSave(string objectName)
    {
        return autosave && !debug && File.Exists(SavePath(objectName));
    }

    // Start is called before the first frame update
    void Start()
    {
        FindObjectOfType<CivilisationSpawner>().SpawnCivilisations();
        _civilisations = FindObjectsOfType<Civilisation>();
    }

    public void Done(string level)
    {
        if (level == "end")
        {
            PlayerPrefs.DeleteAll();
            File.Delete(Application.persistentDataPath + "/" + gameObject.name + ".save");
            for (int i = 0; i < _civilisations.Length; i++)
            {
                File.Delete(Application.persistentDataPath + "/" + _civilisations[i].gameObject.name + ".save");
            }
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
        else
        {
            bool fail = true;
            Notifications.Instance.gameObject.SetActive(true);
            Notifications.Instance.TimeVisible += 2.5f;
            Notifications.Instance.AddText("Civilisation fail : " + level);
            for (int i = 0; i < _civilisations.Length; i++)
            {
                if (!_civilisations[i].done)
                {
                    fail = false;
                    break;
                }
            }

            if (fail)
            {
                File.Delete(Application.persistentDataPath + "/" + gameObject.name + ".save");
                for (int i = 0; i < _civilisations.Length; i++)
                {
                    File.Delete(Application.persistentDataPath + "/" + _civilisations[i].gameObject.name + ".save");
                }
                PlayerPrefs.DeleteAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 2);
            }
        }
    }

    public void DeleteWordKeeper(GameObject obj)
    {
        _wordKeepers.Remove(obj);
    }

    public void Close()
    {
        _open = false;
        for (int i = 0; i < _civilisations.Length; i++)
            _civilisations[i].gameObject.SetActive(true);
        for (int i = 0; i < _wordKeepers.Count; i++)
        {
            _wordKeepers[i].gameObject.SetActive(true);
        }
    }

    public void Open(GameObject obj)
    {
        _open = true;
        for (int i = 0; i < _civilisations.Length; i++)
        {
            if (_civilisations[i].gameObject != obj)
                _civilisations[i].gameObject.SetActive(false);
        }
        for (int i = 0; i < _wordKeepers.Count; i++)
        {
            if (_wordKeepers[i].gameObject != obj)
                _wordKeepers[i].gameObject.SetActive(false);
        }

    }

    /// <summary>A random number of years in a min-max range, both included (in either order).</summary>
    private static int RandomYears(Vector2Int range)
    {
        int min = Mathf.Max(0, Mathf.Min(range.x, range.y));
        int max = Mathf.Max(0, Mathf.Max(range.x, range.y));
        return Random.Range(min, max + 1);
    }

    private void OnApplicationQuit()
    {
        if (autosave && !debug)
        {
            File.WriteAllText(SavePath(gameObject.name), JsonUtility.ToJson(data));
            PlayerPrefs.SetInt("year", turn);
            PlayerPrefs.Save();
        }
    }

    void Update()
    {
        _turns += Time.deltaTime;
        if (turn != (int)(_turns))
        {
            turn = (int)(_turns);
            AddTurn();
        }

        // A word keeper needs a technology learned beyond the starting ones; until then the timer just waits,
        // so the first keeper comes as soon as one is learned instead of vanishing on the spot.
        if (wordKeep && _turnPast < turn - lastTurn &&
            data.TechnologyTree.Exists(x => x.learned && x.dependances.Count > 0))
        {
            wordKeep = false;
            // lastTurn = turn;
            GameObject go = Instantiate(_prefabWordKeeper, new Vector2(Screen.width / 2f, Screen.height / 2f), Quaternion.identity, _parent);
            go.transform.localScale = Vector3.one;
            GameObject openButton = go.GetComponent<WordKeeper>().buttonOpen;
            // In the middle half of the canvas, the whole button visible, and kept on screen if the window changes.
            KeepOnScreen.PlaceRandomly((RectTransform)openButton.transform, new Vector2(0.25f, 0.25f),
                new Vector2(0.75f, 0.75f));
            _wordKeepers.Add(go);
            if (_open)
                go.SetActive(false);
            _turnPast = RandomYears(keeperInterval);
        }
    }
}
