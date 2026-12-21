using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEditor;

[ExecuteInEditMode]
public class JsonParser : MonoBehaviour
{
    public static JsonParser Instance;
    public bool Load = false;
    public bool Save = false;
    public bool DeleteAll;
    [Serializable]
    public struct DataTree
    {
        public string text;
        public string techno;
    };

    [Serializable]
    public struct Data
    {
        public List<JsonParser.Technos> TechnologyTree;
        /// <summary>
        /// Words of the latest sentences told to this civilisation, newest first: they shape its painting style.
        /// </summary>
        public List<string> styleWords;
        /// <summary>This civilisation's journal: its founding, the sentences it heard, its research and discoveries.</summary>
        public List<JournalEntry> journal;
        /// <summary>The civilisation's name, invented when it's founded (its object is only numbered).</summary>
        public string civName;
        /// <summary>The value events going on (ValueEvents ids), each forbidding some words.</summary>
        public List<string> activeEvents;
    };

    /// <summary>One entry of a civilisation's journal.</summary>
    [Serializable]
    public class JournalEntry
    {
        /// <summary>The year (game turn) it happened.</summary>
        public int year;
        /// <summary>founding, sentence, research, discovery, word or end.</summary>
        public string kind;
        public string title;
        public string text;
        /// <summary>The technology it's about (its picture and story are shown), if any.</summary>
        public string tech;
        /// <summary>The word it's about (its picture is shown), if any.</summary>
        public string word;
    }

    [Serializable]
    public class Word
    {
        public override string ToString()
        {
            return name;
        }

        public string name;
        [VectorLabels("Religion", "Social", "Science", "Conquest")]
        public Vector4 value;
        [HideInInspector]
        public bool useable;
    }

    [Serializable]
    public struct WordsStruct
    {
        public List<Word> subjects;
        public List<Word> verbs;
        public List<Word> objects;
    };

    [Serializable]
    public class Technos
    {
        public override string ToString()
        {
            return name;
        }

        public string name;
        public List<string> dependances;
        public WordsStruct words;
        public string type;
        public float time;
        [HideInInspector]
        public bool useable;
        [HideInInspector]
        public bool learned;
        [VectorLabels("Religion", "Social", "Science", "Conquest")]
        public Vector4 limits;
        /// <summary>The words that led this civilisation to the technology, used in its image prompts.</summary>
        [HideInInspector]
        public string imagePhrase;
        /// <summary>How this civilisation came to the technology, written by the chronicler.</summary>
        [HideInInspector]
        public string story;
    };

    public TechTree data;
    [FormerlySerializedAs("nameFile")] [SerializeField] private string _nameFile;

    private void Update()
    {
        if (Load)
        {
            string dataText = Resources.Load<TextAsset>(_nameFile).text;
            data.Data = JsonUtility.FromJson<Data>(dataText);
            Load = false;
        }

        if (Save)
        {
            string dataJson = JsonUtility.ToJson(data);
            System.IO.File.WriteAllText(Application.dataPath + "/Resources/"  + _nameFile + ".json", dataJson);
            AssetDatabase.Refresh();
            Save = false;
        }

        if (DeleteAll)
        {
            Regex reg = new Regex(@"(\.save)$");
            Directory.EnumerateFiles(@Application.persistentDataPath)
                .Where(file => reg.Match(file).Success).ToList()
                .ForEach(File.Delete);
            PlayerPrefs.DeleteAll();
            DeleteAll = false;
        }
    }

    private void Awake()
    {
        Instance = this;
        data.Data = JsonUtility.FromJson<Data>(Resources.Load<TextAsset>(_nameFile).text);
    }

    public Data GetData()
    {
        return (JsonUtility.FromJson<Data>(Resources.Load<TextAsset>(_nameFile).text));
    }

   
}
