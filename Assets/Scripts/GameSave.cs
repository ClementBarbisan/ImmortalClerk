using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// The game in progress, in one file (persistentDataPath/game.save): the year, the world (its seed and shape),
/// who holds each land, the wars, and each people with its leanings, knowledge and journal. The Player writes it
/// every few seconds; the start menu's Continue button loads it; a finished game deletes it.
/// In a browser (WebGL) the file is also pushed to the browser's storage, so it is there after the tab closes.
/// </summary>
public static class GameSave
{
    [Serializable]
    public class People
    {
        /// <summary>The civilisation's object name ("0", "1"...).</summary>
        public string name;
        /// <summary>Religion, social, science, conquest.</summary>
        public Vector4 values;
        public JsonParser.Data data;
    }

    [Serializable]
    public class State
    {
        public int version;
        public int year;
        public int seed;
        /// <summary>The map's width over its height: with the seed, it makes the same world in any window.</summary>
        public float aspect;
        public JsonParser.Data player;
        public List<People> peoples = new List<People>();
        /// <summary>Who holds each land: the index in peoples, or -1.</summary>
        public List<int> lands = new List<int>();
        public int landsAcross;
        /// <summary>When each war began, by Diplomacy's key.</summary>
        public List<string> wars = new List<string>();
        public List<int> warYears = new List<int>();
    }

    /// <summary>To raise when an older save can no longer be read.</summary>
    private const int Version = 1;

    /// <summary>The saved game being continued, or null in a new game.</summary>
    public static State Loaded { get; private set; }

    /// <summary>The people about to be made by the spawner from Loaded, or null for a new one.</summary>
    public static People Next { get; set; }

    private static string FilePath => Application.persistentDataPath + "/game.save";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget()
    {
        Loaded = null;
        Next = null;
    }

    /// <summary>The saved game, or null when there is none that can be read.</summary>
    public static State Read()
    {
        try
        {
            if (!File.Exists(FilePath))
                return null;
            State state = JsonUtility.FromJson<State>(File.ReadAllText(FilePath));
            return state != null && state.version == Version && state.peoples.Count > 0 ? state : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't read " + FilePath + ": " + e.Message);
            return null;
        }
    }

    /// <summary>The next game goes on from the save. False when there is none.</summary>
    public static bool Continue()
    {
        Loaded = Read();
        return Loaded != null;
    }

    /// <summary>The next game is a new one (the old save stays until the new game is saved).</summary>
    public static void StartNew()
    {
        Loaded = null;
    }

    public static void Write(State state)
    {
        state.version = Version;
        try
        {
            // Written beside the old one first, so a crash halfway never leaves a broken save.
            string draft = FilePath + ".new";
            File.WriteAllText(draft, JsonUtility.ToJson(state));
            File.Copy(draft, FilePath, true);
            File.Delete(draft);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't write " + FilePath + ": " + e.Message);
        }
        Sync();
    }

    public static void Delete()
    {
        Loaded = null;
        try
        {
            File.Delete(FilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't delete " + FilePath + ": " + e.Message);
        }
        Sync();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void ImmortalClerkSyncFiles();
#endif

    /// <summary>In a browser, stores the files written so far; elsewhere they already are.</summary>
    public static void Sync()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ImmortalClerkSyncFiles();
#endif
    }
}
