using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class Verbs : MonoBehaviour
{
    [SerializeField]
    private Civilisation _civ;
    [SerializeField]
    private GameObject _prefab;
    [SerializeField]
    private GameObject _content;
    
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _positionVerbs;
    [SerializeField]
    private GameObject _prefabVerbs;
    [SerializeField] private GameObject _prefabResult;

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
                if (_civ.data.TechnologyTree[i].words.verbs.FindAll(x=>x.useable).Count > 0)
                {
                    GameObject go = Instantiate<GameObject>(_prefab, Vector3.zero, Quaternion.identity, _content.transform);
                    go.transform.localScale = Vector3.one;

                    int tmpInt = i;
                    go.GetComponent<Button>().onClick.AddListener(delegate
                    {
                        ClickOnVerbs(tmpInt); });
                    if (Player.Instance.debug)
                        go.GetComponentInChildren<TextMeshProUGUI>().text = _civ.data.TechnologyTree[i].name;
                    else
                        go.GetComponentInChildren<TextMeshProUGUI>().text = "";
                    // Faded when an event forbids all its words (still opens, to show why).
                    if (_civ.data.TechnologyTree[i].words.verbs.TrueForAll(x => !x.useable || _civ.ForbiddenBy(x) != null))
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

    void ClickOnVerbs(int tech)
    {
        Word[] words = _panel.GetComponentsInChildren<Word>();
        for (int i = 0; i < words.Length; i++)
        {
            Destroy(words[i].gameObject);
        }


        _panel.SetActive(true);
        for (int i = 0; i < _civ.data.TechnologyTree[tech].words.verbs.Count; i++)
        {
            if (!_civ.data.TechnologyTree[tech].words.verbs[i].useable)
                continue;
            GameObject go = Instantiate(_prefabVerbs, Vector3.zero, Quaternion.identity, _panel.transform);
            go.transform.localScale = Vector3.one;

            if (Player.Instance.debug)
                go.GetComponentInChildren<TextMeshProUGUI>().text = _civ.data.TechnologyTree[tech].words.verbs[i].name;
            else
                go.GetComponentInChildren<TextMeshProUGUI>().text = "";
            int tmpInt = i;
            go.GetComponentInChildren<Button>().onClick.AddListener(delegate
            {
                ChooseVerb(tmpInt, tech); });
            Sprite wordSprite = _civ.GetWordSprite(_civ.data.TechnologyTree[tech].words.verbs[i].name);
            if (wordSprite != null)
                go.GetComponentInChildren<Image>().sprite = wordSprite;
            go.transform.SetParent(_panel.transform);
            // Hovering shows how the word would move their leanings.
            WordTooltip.Attach(go, _civ.data.TechnologyTree[tech].words.verbs[i], _civ);
            // A word forbidden by an event (Dogma, Age of Reason...) is shown, greyed, with the event's name.
            ValueEvents.ValueEvent forbiddenBy = _civ.ForbiddenBy(_civ.data.TechnologyTree[tech].words.verbs[i]);
            if (forbiddenBy != null)
                Word.MarkForbidden(go, forbiddenBy.title);
        }
    }

    void ChooseVerb(int index, int tech)
    {
        if (_civ.ForbiddenBy(_civ.data.TechnologyTree[tech].words.verbs[index]) != null)
            return;
        if (_positionVerbs.GetComponentInChildren<Word>() != null)
        {
            GameObject word = _positionVerbs.GetComponentInChildren<Word>().gameObject;
            Destroy(word);
        }    
        GameObject go = Instantiate(_prefabResult, Vector3.zero, Quaternion.identity, _positionVerbs);
        go.transform.localScale = Vector3.one;

        // Outside debug mode the sentence shows only the words' images.
        go.GetComponentInChildren<TextMeshProUGUI>().text =
            Player.Instance.debug ? _civ.data.TechnologyTree[tech].words.verbs[index].name : "";
        Word currentWord = go.GetComponent<Word>();
        currentWord.word = _civ.data.TechnologyTree[tech].words.verbs[index];
        currentWord.technos = _civ.data.TechnologyTree[tech];
        currentWord.type = Word.wordType.verb;
        _civ.tmpVerb = new Vector4(currentWord.word.value[0], currentWord.word.value[1],
            currentWord.word.value[2],currentWord.word.value[3]);
        Sprite wordSprite = _civ.GetWordSprite(_civ.data.TechnologyTree[tech].words.verbs[index].name);
        if (wordSprite != null)
            go.GetComponentInChildren<Image>().sprite = wordSprite;
        go.transform.localPosition = Vector3.zero;
        _panel.SetActive(false);
    }

}
