using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class Objects : MonoBehaviour
{
    [SerializeField]
    private Civilisation _civ;
    [SerializeField]
    private GameObject _prefab;
    [SerializeField]
    private GameObject _content;
    // Start is called before the first frame update
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _positionObjects;
    [SerializeField]
    private GameObject _prefabObjects;
    [SerializeField] private GameObject _prefabResult;


    private int currentObject;
    public void OnDisable()
    {
        foreach(Transform child in _content.transform)
        {
            Destroy(child.gameObject);
        }

    }
    // Start is called before the first frame update
    public void OnEnable()
    {
        // The word list closes when the player clicks outside it.
        CloseOnClickOutside.Attach(_panel);
        OnDisable();
        for (int i = 0; i < _civ.data.TechnologyTree.Count; i++)
        {
            if (_civ.data.TechnologyTree[i].useable && _civ.data.TechnologyTree[i].learned)
            {
                if (_civ.data.TechnologyTree[i].words.objects.FindAll(x=>x.useable).Count > 0)
                {
                    GameObject go = Instantiate<GameObject>(_prefab, Vector3.zero, Quaternion.identity, _content.transform);
                    go.transform.localScale = Vector3.one;
                    int tmpInt = i;
                    go.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        ClickOnObject(tmpInt); });
                    if (Player.Instance.debug)
                        go.GetComponentInChildren<TextMeshProUGUI>().text = _civ.data.TechnologyTree[i].name;
                    else
                        go.GetComponentInChildren<TextMeshProUGUI>().text = "";
                    // Faded when an event forbids all its words (still opens, to show why).
                    if (_civ.data.TechnologyTree[i].words.objects.TrueForAll(x => !x.useable || _civ.ForbiddenBy(x) != null))
                        Word.Fade(go);
                    // The name under the picture, which doesn't catch the clicks meant for the neighbours.
                    Word.PlaceCaption(go);
                    Sprite techSprite = _civ.GetTechSprite(_civ.data.TechnologyTree[i].name);
                    if (techSprite != null)
                        go.GetComponentInChildren<Image>().sprite = techSprite;
                }
            }
        }
    }

    void ClickOnObject(int tech)
    {
        Word[] words = _panel.GetComponentsInChildren<Word>();
        for (int i = 0; i < words.Length; i++)
        {
            Destroy(words[i].gameObject);
        }

        _panel.SetActive(true);
        for (int i = 0; i < _civ.data.TechnologyTree[tech].words.objects.Count; i++)
        {
            if (!_civ.data.TechnologyTree[tech].words.objects[i].useable)
                continue;
            GameObject go = Instantiate(_prefabObjects, Vector3.zero, Quaternion.identity, _panel.transform);
            go.transform.localScale = Vector3.one;
            if (Player.Instance.debug)
                go.GetComponentInChildren<TextMeshProUGUI>().text = _civ.data.TechnologyTree[tech].words.objects[i].name;
            else
                go.GetComponentInChildren<TextMeshProUGUI>().text = "";
            int tmpInt = i;
            go.GetComponentInChildren<Button>().onClick.AddListener(delegate
            {
                ChooseObject(tmpInt, tech); });
            Sprite wordSprite = _civ.GetWordSprite(_civ.data.TechnologyTree[tech].words.objects[i].name);
            if (wordSprite != null)
                go.GetComponentInChildren<Image>().sprite = wordSprite;
            go.transform.SetParent(_panel.transform);
            // Hovering shows how the word would move their leanings.
            WordTooltip.Attach(go, _civ.data.TechnologyTree[tech].words.objects[i], _civ);
            // A word forbidden by an event (Dogma, Age of Reason...) is shown, greyed, with the event's name.
            ValueEvents.ValueEvent forbiddenBy = _civ.ForbiddenBy(_civ.data.TechnologyTree[tech].words.objects[i]);
            if (forbiddenBy != null)
                Word.MarkForbidden(go, forbiddenBy.title);
        }
    }

    void ChooseObject(int index, int tech)
    {
        if (_civ.ForbiddenBy(_civ.data.TechnologyTree[tech].words.objects[index]) != null)
            return;
        if (_positionObjects.GetComponentInChildren<Word>() != null)
        {
            GameObject word = _positionObjects.GetComponentInChildren<Word>().gameObject;
            Destroy(word);
        }    
        GameObject go = Instantiate(_prefabResult, Vector3.zero, Quaternion.identity, _positionObjects);
        go.transform.localScale = Vector3.one;
        // Outside debug mode the sentence shows only the words' images.
        go.GetComponentInChildren<TextMeshProUGUI>().text =
            Player.Instance.debug ? _civ.data.TechnologyTree[tech].words.objects[index].name : "";
        Word currentWord = go.GetComponent<Word>();
        currentWord.word = _civ.data.TechnologyTree[tech].words.objects[index];
        currentWord.technos = _civ.data.TechnologyTree[tech];
        currentWord.type = Word.wordType.obj;
        _civ.tmpObject = new Vector4(currentWord.word.value[0], currentWord.word.value[1],
            currentWord.word.value[2],currentWord.word.value[3]);
        Sprite wordSprite = _civ.GetWordSprite(_civ.data.TechnologyTree[tech].words.objects[index].name);
        if (wordSprite != null)
            go.GetComponentInChildren<Image>().sprite = wordSprite;
        go.transform.localPosition = Vector3.zero;
        _panel.SetActive(false);
    }
    
  
}
