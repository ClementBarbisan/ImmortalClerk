using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design.Serialization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The log of what happens (new technologies, research, words): white lines at the bottom right of the
/// screen, newest at the bottom, shown over everything while they're visible.
/// </summary>
public class Notifications : MonoBehaviour
{
    public static Notifications Instance;
    public float TimeVisible = 0;
    [SerializeField] private GameObject _text;
    [Tooltip("Where the log sits, in fractions of the screen (bottom left and top right corners).")]
    public Vector2 anchorMin = new Vector2(0.6f, 0.06f);
    public Vector2 anchorMax = new Vector2(0.955f, 0.45f);
    public Color textColor = Color.white;
    public float fontSize = 22f;
    private List<GameObject> _texts;
    private RectTransform _rectTr;
    
    public void AddText(string currentText)
    {
        GameObject go = Instantiate(_text, Vector3.zero, Quaternion.identity, gameObject.transform);
        go.transform.localScale = Vector3.one;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = currentText;
        text.color = textColor;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.BottomRight;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        // A thin dark outline keeps white readable over the map and the windows.
        text.outlineColor = new Color32(20, 52, 50, 255);
        text.outlineWidth = 0.2f;
        _texts.Add(go);
        // Over the civilisations' windows, which are created after the log.
        transform.SetAsLastSibling();
    }

    private void Awake()
    {
        Instance = this;
        _texts = new List<GameObject>();
        _rectTr = gameObject.GetComponent<RectTransform>();
        _rectTr.anchorMin = anchorMin;
        _rectTr.anchorMax = anchorMax;
        _rectTr.offsetMin = Vector2.zero;
        _rectTr.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.childAlignment = TextAnchor.LowerRight;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 4f;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (TimeVisible <= 0)
        {
            for (int i = 0; i < _texts.Count; i++)
                Destroy(_texts[i]);
            _texts.Clear();
            gameObject.SetActive(false);
        }

        if (TimeVisible > 0)
            TimeVisible -= Time.deltaTime;
    }
}
