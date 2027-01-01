using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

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
        /// <summary>How much the sentences that taught it new words spoke for religion, social life, science and
        /// conquest, the latest ones most: the style of the civilisation's window (see SentenceLook).</summary>
        public Vector4 wordStyle;
        /// <summary>The real civilisation whose art it paints in (ArtCultures id).</summary>
        public string artCulture;
        /// <summary>This civilisation's journal: its founding, the sentences it heard, its research and discoveries.</summary>
        public List<JournalEntry> journal;
        /// <summary>The civilisation's name, invented when it's founded (its object is only numbered).</summary>
        public string civName;
        /// <summary>The value events going on (ValueEvents ids), each forbidding some words.</summary>
        public List<string> activeEvents;
        /// <summary>The year of the chronicler's latest era story (0 before the first).</summary>
        public int lastEraYear;
        /// <summary>The leanings (religion, social, science, conquest) when that story was written.</summary>
        public Vector4 eraValues;
        /// <summary>Trust added by a high social life (see Territory), on top of the balance of its leanings.</summary>
        public float trustBonus;
        /// <summary>The civilisations (object names) this one is allied with, after an expedition.</summary>
        public List<string> allies;
        /// <summary>The civilisations (object names) this one is at war with.</summary>
        public List<string> enemies;
        /// <summary>What the civilisation asks of the player now (Wishes id), or empty.</summary>
        public string wish;
        /// <summary>The year the wish was made, and the year the next one may come.</summary>
        public int wishYear;
        public int nextWishYear;
        /// <summary>Extra words their next discoveries teach, earned by answering their wishes.</summary>
        public int extraWords;
        /// <summary>The words of the latest sentences, oldest first, repeated: a word heard too often moves them less.</summary>
        public List<string> heardWords;
        /// <summary>Trust lost to sentences that went against what they are; it fades with the years.</summary>
        public float clash;
        /// <summary>The year the player last told them a sentence (0: never yet).</summary>
        public int lastSpokenYear;
        /// <summary>Trust lost to the player's silence (see Civilisation.UpdateNeglect).</summary>
        public float neglect;
        /// <summary>Technologies whose two roots the player bought as a hint in the tree of knowledge.</summary>
        public List<string> hints;
        /// <summary>The year of the latest disaster, and the next year one may strike.</summary>
        public int lastDisasterYear;
        public int nextDisasterYear;
        /// <summary>Disasters (and wonders) since the latest age story, for the chronicler.</summary>
        public List<string> recentDisasters;
        /// <summary>The year the civilisation turned away (its ruins stay on the map), or 0.</summary>
        public int fallenYear;
        /// <summary>The disaster announced for nextDisasterYear (Disasters id), or empty.</summary>
        public string omen;
        /// <summary>True once this civilisation used the game's second chance.</summary>
        public bool secondChance;
        /// <summary>The civilisation (object name) whose faith this one took, or empty: its own.</summary>
        public string faith;
        /// <summary>The civilisation (object name) that took this one's last city, or empty.</summary>
        public string conqueredBy;
        /// <summary>Endings, in the player's own data: the year no one listened any more, and the year all the
        /// peoples became allied (0 when they aren't).</summary>
        public int unheardSince;
        public int peaceSince;
        /// <summary>Years of world war added up; peaceful years take them back.</summary>
        public int ashesYears;
        /// <summary>The secret sentences this civilisation heard (Secrets ids).</summary>
        public List<string> secrets;
        /// <summary>The year from which this civilisation may send another envoy.</summary>
        public int nextEnvoyYear;
        /// <summary>The year from which the player may have it send another expedition.</summary>
        public int nextExpeditionYear;
        /// <summary>In the player's own data: the task under way (Goals id), and those done in this world.</summary>
        public string goal;
        public List<string> goalsDone;
        /// <summary>Where the city moved on the map (0,0: not placed yet), the year from which it may
        /// move again, and true once the player was warned that its land wears out.</summary>
        public Vector2 city;
        public int nextMoveYear;
        /// <summary>When a people stuck on a dead land suffers from it again.</summary>
        public int nextSufferYear;
        public bool landWarned;
        /// <summary>The year their land became tired; 0 while it isn't.</summary>
        public int tiredSince;
        /// <summary>What it keeps from old ruins (see Relics), and the year of its museum's next exhibition.</summary>
        public List<Relics.Relic> relics;
        public int nextExhibitionYear;
        /// <summary>How many people they are (0: not counted yet), and the most they ever were (see Population).</summary>
        public long people;
        public long mostPeople;
        /// <summary>The situations they are or were in, each with the law they made for it (see Laws).</summary>
        public List<SituationState> situations;
        /// <summary>The year a plague last struck them unprotected (0: never).</summary>
        public int lastPlagueYear;
        /// <summary>The year the epidemic under way began (0: none), the one it ends by itself, and how many it took (see Population).</summary>
        public int epidemicSince;
        public int epidemicUntil;
        public long epidemicDead;
        /// <summary>True if an epidemic took the last of them.</summary>
        public bool wipedOut;
        /// <summary>The people (object name) they parted from, or empty, and when; what divides them now, since when (0: nothing),
        /// and the year from which they may quarrel again (see Schisms).</summary>
        public string parent;
        public int partedYear;
        public string quarrel;
        public int quarrelSince;
        public int nextQuarrelYear;
        /// <summary>The player's sentences they remember, some of them legends now, and the year the next one may become one
        /// (see Legends).</summary>
        public List<Saying> sayings;
        public int nextLegendYear;
        /// <summary>The year another disaster last struck them unprotected (0: never).</summary>
        public int lastRuinYear;
        /// <summary>The words they once took for another, and understand since (see CivilisationMind); how many times
        /// that happened, and how many sentences they were told.</summary>
        public List<string> explained;
        public int misunderstood;
        public int sentencesTold;
        /// <summary>How they saw themselves, age after age (see SelfPortraits).</summary>
        public List<Portrait> portraits;
        /// <summary>In the player's own data: the words said, and which leanings they spoke for (see ClerkMirror).</summary>
        public List<Said> said;
        public Vector4 spokeFor;
    };

    /// <summary>A sentence of the player's, as they remember it.</summary>
    [Serializable]
    public class Saying
    {
        /// <summary>What was really said, what they say now, and the year it was said.</summary>
        public string said;
        public string told;
        public int year;
        /// <summary>How much it changed their life.</summary>
        public int weight;
        /// <summary>What it is to them (a proverb, a commandment...), the year it became a legend (0: not one yet), and the next
        /// year it changes.</summary>
        public string kind;
        public int since;
        public int nextYear;
    }

    /// <summary>A word the player said, and how many times.</summary>
    [Serializable]
    public class Said
    {
        public string word;
        public int count;
    }

    /// <summary>A civilisation's picture of itself at the end of an age: the building that holds what it knows.</summary>
    [Serializable]
    public class Portrait
    {
        public int year;
        /// <summary>The age's name, or empty.</summary>
        public string title;
        /// <summary>What they knew best then (Mind's themes), their strongest leaning, and the latest sentence that
        /// taught them something.</summary>
        public List<string> themes;
        public int leaning;
        public string sentence;
    }

    /// <summary>How a civilisation stands in one of Laws' situations.</summary>
    [Serializable]
    public class SituationState
    {
        /// <summary>The situation (Laws id), and the law in force for it, or empty.</summary>
        public string id;
        public string law;
        public int lawYear;
        /// <summary>True while it lasts, and the year it last began or ended.</summary>
        public bool active;
        public int since;
        /// <summary>The year the player was last told, and the next one it brings trouble if there is no law.</summary>
        public int told;
        public int nextTrouble;
    }

    /// <summary>One entry of a civilisation's journal.</summary>
    [Serializable]
    public class JournalEntry
    {
        /// <summary>The year (game turn) it happened.</summary>
        public int year;
        /// <summary>founding, sentence, research, discovery, word, event, law, era or end.</summary>
        public string kind;
        public string title;
        public string text;
        /// <summary>The technology it's about (its picture and story are shown), if any.</summary>
        public string tech;
        /// <summary>The word it's about (its picture is shown), if any.</summary>
        public string word;
        /// <summary>The relic it's about (RelicPictures.Id; its picture is shown), if any.</summary>
        public string relic;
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
        /// <summary>
        /// Whether this civilisation trusted the player enough, when the research began, to learn one of the
        /// technology's words: it learns it when the research ends.
        /// </summary>
        [HideInInspector]
        public bool earnsWord;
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
#if UNITY_EDITOR
            AssetDatabase.Refresh();
#endif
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

    /// <summary>
    /// A saved game brought up to the current technology tree: the techs and words are the tree's (its order,
    /// its words and their values), with what the save knew kept (techs researched or learned, their time,
    /// story and image words, words known). Techs and words added to the tree since are new: those of the
    /// starting techs are known, as in a new game. Techs and words removed from the tree are dropped.
    /// </summary>
    public Data UpdateToCurrentTree(Data saved)
    {
        Data current = GetData();
        List<Technos> savedTree = saved.TechnologyTree ?? new List<Technos>();
        foreach (Technos tech in current.TechnologyTree)
        {
            bool starting = tech.dependances.Count == 0;
            Technos old = savedTree.Find(x => x.name == tech.name);
            if (old != null)
            {
                tech.useable = old.useable;
                tech.learned = old.learned;
                tech.time = old.time;
                tech.imagePhrase = old.imagePhrase;
                tech.story = old.story;
                tech.earnsWord = old.earnsWord;
            }
            else if (starting)
            {
                tech.useable = true;
                tech.learned = true;
            }
            KeepKnownWords(tech.words.subjects, old?.words.subjects, starting);
            KeepKnownWords(tech.words.verbs, old?.words.verbs, starting);
            KeepKnownWords(tech.words.objects, old?.words.objects, starting);
            // A technology discovered without a word (older games) gets its first one, so its category shows.
            if (tech.learned)
            {
                List<Word> words = tech.words.subjects.Count > 0 ? tech.words.subjects
                    : tech.words.verbs.Count > 0 ? tech.words.verbs : tech.words.objects;
                if (words.Count > 0 && !words.Exists(x => x.useable))
                    words[0].useable = true;
            }
        }
        saved.TechnologyTree = current.TechnologyTree;
        return saved;
    }

    /// <summary>Marks the tree's words the save knew; a word the save never had is known only in a starting tech.</summary>
    private static void KeepKnownWords(List<Word> words, List<Word> savedWords, bool starting)
    {
        foreach (Word word in words)
        {
            Word old = savedWords?.Find(x => x.name == word.name);
            word.useable = old != null ? old.useable : starting;
        }
    }

   
}
