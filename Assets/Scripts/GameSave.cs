using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The game in progress, in one file (game.save, see SaveFile): the year, the world (its seed and shape),
/// who holds each land, the wars, and each people with its leanings, knowledge and journal. The Player writes it
/// every few seconds; the start menu's Continue button loads it; a finished game deletes it.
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
        /// <summary>True in the games begun since every world has enough land (BiomeMap): older ones keep their map.</summary>
        public bool enoughLand;
        public JsonParser.Data player;
        public List<People> peoples = new List<People>();
        /// <summary>Who holds each land: the index in peoples, or -1.</summary>
        public List<int> lands = new List<int>();
        public int landsAcross;
        /// <summary>How worn each land is (see Territory, Habitat.cs).</summary>
        public List<float> landWear = new List<float>();
        /// <summary>The ruins of old civilisations, and what each people says of them (see Ruins.cs).</summary>
        public List<Ruins.Site> ruins = new List<Ruins.Site>();
        /// <summary>True in the games saved since the peoples keep relics (Relics).</summary>
        public bool keepsRelics;
        /// <summary>When each war began, by Diplomacy's key.</summary>
        public List<string> wars = new List<string>();
        public List<int> warYears = new List<int>();
        /// <summary>How many each people lost in each war, by Diplomacy's key for the dead.</summary>
        public List<string> warDead = new List<string>();
        public List<int> warDeadCounts = new List<int>();
        /// <summary>The year each truce ends, and the year from which former allies may be friends again.</summary>
        public List<string> truces = new List<string>();
        public List<int> truceYears = new List<int>();
        public List<string> estranged = new List<string>();
        public List<int> estrangedYears = new List<int>();
        /// <summary>The last time each two talked on the way, and the nomads (see Meetings.cs, Nomads.cs).</summary>
        public List<string> meetings = new List<string>();
        public List<int> meetingYears = new List<int>();
        public List<Diplomacy.NomadCamp> nomads = new List<Diplomacy.NomadCamp>();
    }

    /// <summary>To raise when an older save can no longer be read.</summary>
    private const int Version = 1;

    /// <summary>The saved game being continued, or null in a new game.</summary>
    public static State Loaded { get; private set; }

    /// <summary>The people about to be made by the spawner from Loaded, or null for a new one.</summary>
    public static People Next { get; set; }

    private const string FileName = "game.save";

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
            string text = SaveFile.Read(FileName);
            if (string.IsNullOrEmpty(text))
                return null;
            State state = JsonUtility.FromJson<State>(text);
            return state != null && state.version == Version && state.peoples.Count > 0 ? state : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't read the saved game: " + e.Message);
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
        SaveFile.Write(FileName, JsonUtility.ToJson(state));
    }

    public static void Delete()
    {
        Loaded = null;
        SaveFile.Delete(FileName);
    }
}
