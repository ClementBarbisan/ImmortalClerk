using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class WordKeeper : MonoBehaviour
{
    [SerializeField] private GameObject _prefabTechno;
    [SerializeField] private GameObject _prefabConcept;
    [SerializeField] private GameObject _panelDrawing;
    [SerializeField] private GameObject _panelConcept;
    [SerializeField] private Transform _posSubject;
    [SerializeField] private Transform _posVerb;
    [SerializeField] private Transform _posObject;
    
    private JsonParser.Data _data;
    /// <summary>The civilisation this word keeper speaks to: it uses and teaches only its vocabulary.</summary>
    private Civilisation _civ;
    private JsonParser.Technos _result;
    public GameObject buttonOpen;
    public GameObject buttonClose;

    private JsonParser.Word _currentSubject;
    private JsonParser.Word _currentVerb;
    private JsonParser.Word _currentObject;

    private bool _wordsSets = false;
    private JsonParser.Word _currentWord;
    [SerializeField]
    private Vector4 _values;

    /// <summary>
    /// The nearest civilisation still playing, preferring those that learned a technology beyond
    /// the starting ones (a word keeper needs one to make its sentence).
    /// </summary>
    private Civilisation ChooseCivilisation()
    {
        Vector3 here = buttonOpen != null ? buttonOpen.transform.position : transform.position;
        Civilisation best = null;
        float bestScore = float.MaxValue;
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (civ.done || civ.data.TechnologyTree == null)
                continue;
            float score = Vector2.Distance(here, civ.OpenButton.transform.position);
            if (!civ.data.TechnologyTree.Exists(x => x.learned && x.dependances.Count > 0))
                score += 100000f;
            if (score < bestScore)
            {
                bestScore = score;
                best = civ;
            }
        }
        return best;
    }

    private void Start()
    {
        Word.MakeRoomForCaptions(transform);
        _civ = ChooseCivilisation();
        if (_civ == null)
        {
            Debug.Log("[WordKeeper] No civilisation left to teach: the word keeper leaves.");
            Player.Instance.wordKeep = true;
            Player.Instance.lastTurn = Player.Instance.turn;
            Player.Instance.DeleteWordKeeper(this.gameObject);
            Destroy(gameObject);
            return;
        }
        _data = _civ.data;
        _values = new Vector4(Random.Range(5, 90), Random.Range(5, 90), Random.Range(5, 90), Random.Range(5, 90));
        List<JsonParser.Technos> technos = _data.TechnologyTree.FindAll(x => x.learned && x.dependances.Count > 0);
        JsonParser.Technos general = _data.TechnologyTree.Find(x => x.name == "general");
        _currentSubject = general.words.subjects[Random.Range(0, general.words.subjects.Count)];
        if (technos.Count <= 0)
        {
            Debug.Log("[WordKeeper] No technology learned beyond the starting ones yet: the word keeper leaves.");
            Player.Instance.wordKeep = true;
            Player.Instance.lastTurn = Player.Instance.turn;
            Player.Instance.DeleteWordKeeper(this.gameObject);
            Destroy(gameObject);
            return;
        }

        int indexFirst = Random.Range(0, technos.Count);
        int index = indexFirst;
        do
        {
            JsonParser.Technos tech1 = _data.TechnologyTree.Find(x => x.name == technos[index].dependances[0]);
            JsonParser.Technos tech2 = _data.TechnologyTree.Find(x => x.name == technos[index].dependances[1]);
            if (tech1 != null && tech2 != null)
            {
                if (tech1.words.verbs.Count > 0 && tech2.words.objects.Any(x => x.useable) &&
                    tech1.words.verbs.Any(x => x.useable))
                {
                    _currentObject = tech2.words.objects.FindAll(x => x.useable).OrderBy((x)
                        => Vector4.Distance(x.value, _values)).First();
                    _currentVerb = tech1.words.verbs.FindAll(x => x.useable).OrderBy((x)
                        => Vector4.Distance(x.value, _values)).First();
                }
                else if (tech2.words.verbs.Count > 0 && tech1.words.objects.Any(x => x.useable) &&
                         tech2.words.verbs.Any(x => x.useable))
                {
                    _currentObject = tech1.words.objects.FindAll(x => x.useable).OrderBy((x)
                        => Vector4.Distance(x.value, _values)).First();
                    _currentVerb = tech2.words.verbs.FindAll(x => x.useable).OrderBy((x)
                        => Vector4.Distance(x.value, _values)).First();
                }
                if (technos[index].words.verbs.Count > 0 && technos[index].words.verbs.Any(x => x.useable == false))
                {
                    _currentWord = technos[index].words.verbs.FindAll(x => x.useable == false).OrderBy((x)
                        => Vector4.Distance(x.value, _values)).First();;
                }
                else if (technos[index].words.objects.Count > 0 && technos[index].words.objects.Any(x => x.useable == false))
                {
                    _currentWord = technos[index].words.objects.FindAll(x => x.useable == false).OrderBy((x)
                        => Vector4.Distance(x.value, _values)).First();;
                }
                _result = technos[index];
                if (_currentObject != null && _currentVerb != null && _currentWord != null)
                {
                    _wordsSets = true;
                    break;
                }
                _currentObject = null;
                _currentVerb = null;
                _currentWord = null;
            }
            index = (index + 1) % technos.Count;
        } while (index != indexFirst);
        if (!_wordsSets)
        {
            Debug.Log("[WordKeeper] Every learned technology's words are already known: the word keeper leaves.");
            Player.Instance.wordKeep = true;
            Player.Instance.lastTurn = Player.Instance.turn;
            Player.Instance.DeleteWordKeeper(this.gameObject);
            Destroy(gameObject);
            return;
        }
        GameObject subject = Instantiate(_prefabTechno, _posSubject.position, Quaternion.identity, _posSubject);
        Word.PlaceCaption(subject);
        subject.transform.localPosition = Vector3.zero;
        subject.transform.localScale = Vector3.one;

        // Outside debug mode the sentence shows only the words' images.
        subject.GetComponentInChildren<TextMeshProUGUI>().text = Player.Instance.debug ? _currentSubject.name : "";
        Sprite subjectSprite = _civ.GetWordSprite(_currentSubject.name);
        if (subjectSprite != null)
            subject.GetComponentInChildren<Image>().sprite = subjectSprite;
        GameObject verb = Instantiate(_prefabTechno, _posVerb.position, Quaternion.identity, _posVerb);
        Word.PlaceCaption(verb);
        verb.GetComponentInChildren<TextMeshProUGUI>().text = Player.Instance.debug ? _currentVerb.name : "";
        verb.transform.localPosition = Vector3.zero;
        verb.transform.localScale = Vector3.one;

        Sprite verbSprite = _civ.GetWordSprite(_currentVerb.name);
        if (verbSprite != null)
            verb.GetComponentInChildren<Image>().sprite = verbSprite;
        GameObject obj = Instantiate(_prefabTechno, _posObject.position, Quaternion.identity, _posObject);
        Word.PlaceCaption(obj);
        obj.GetComponentInChildren<TextMeshProUGUI>().text = Player.Instance.debug ? _currentObject.name : "";
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localScale = Vector3.one;

        Sprite objectSprite = _civ.GetWordSprite(_currentObject.name);
        if (objectSprite != null)
            obj.GetComponentInChildren<Image>().sprite = objectSprite;
        for (int i = 0; i < _data.TechnologyTree.Count; i++)
        {
            if (!_data.TechnologyTree[i].learned)
                continue;
            GameObject go = Instantiate(_prefabConcept, Vector3.zero, Quaternion.identity, _panelConcept.transform);
            Word.PlaceCaption(go);
            go.transform.localScale = Vector3.one;

            if (_data.TechnologyTree[i].name == _result.name)
            {
                go.GetComponent<Button>().onClick.AddListener(delegate
                {
                    bool foundWord = false;
                    for (int j = 0; j < _result.words.verbs.Count; j++)
                    {
                        if (_result.words.verbs[j].name == _currentWord.name)
                        {
                            _result.words.verbs[j] = _currentWord;
                            foundWord = true;
                            break;
                        }
                    }

                    if (!foundWord)
                    {
                        for (int j = 0; j < _result.words.objects.Count; j++)
                        {
                            if (_result.words.objects[j].name == _currentWord.name)
                            {
                                _result.words.objects[j] = _currentWord;
                                break;
                            }
                        }
                    }

                    for (int j = 0; j < _data.TechnologyTree.Count; j++)
                    {
                        if (_data.TechnologyTree[j].name == _result.name)
                        {
                            _data.TechnologyTree[j] = _result;
                        }
                    }

                    Notifications.Instance.gameObject.SetActive(true);
                    Notifications.Instance.TimeVisible += 2.5f;
                    // The word spreads to every civilisation; each paints it over its own images of the sentence.
                    int learned = Civilisation.SpreadWord(_currentWord.name, _result.name,
                        new List<string> { _currentSubject.name, _currentVerb.name, _currentObject.name }, _civ);
                    Notifications.Instance.AddText(_civ.DisplayName + " learns a new word : " + _currentWord.name +
                        (learned > 1 ? " - it spreads to every civilisation" : ""));
                    Player.Instance.wordKeep = true;
                    Player.Instance.lastTurn = Player.Instance.turn;
                    Player.Instance.DeleteWordKeeper(this.gameObject);
                    Player.Instance.Close();
                    Destroy(gameObject);
                });
            }
            else
            {
                go.GetComponent<Button>().onClick.AddListener(delegate
                {
                    Notifications.Instance.gameObject.SetActive(true);
                    Notifications.Instance.TimeVisible += 2.5f;
                    Notifications.Instance.AddText("You didn't understand!");
                    Player.Instance.wordKeep = true;
                    Player.Instance.lastTurn = Player.Instance.turn;
                    Player.Instance.DeleteWordKeeper(this.gameObject);
                    Player.Instance.Close();
                    Destroy(gameObject);
                });
            }
            buttonOpen.GetComponent<Button>().onClick.AddListener(delegate
            {
                Player.Instance.Open(this.gameObject);
                
            });
            buttonClose.GetComponent<Button>().onClick.AddListener(delegate
            {
                Player.Instance.Close();
                
            });
            go.GetComponentInChildren<TextMeshProUGUI>().text = Player.Instance.debug ? _data.TechnologyTree[i].name : "";
            // The latest image any civilisation generated for this tech, else its starting image.
            Sprite techSprite = _civ.GetTechSprite(_data.TechnologyTree[i].name);
            if (techSprite != null)
                go.GetComponentInChildren<Image>().sprite = techSprite;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
