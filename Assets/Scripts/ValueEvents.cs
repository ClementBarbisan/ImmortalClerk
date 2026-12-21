using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Events a civilisation goes through when one of its values climbs too high (Resources/valueEvents.json):
/// while one lasts, the words strongly tied to another value can't be used. A high religion forbids the words
/// of science (Dogma), a high science forbids the words of religion (Age of Reason)...
/// An event starts when its value reaches startAbove and ends when it falls under endBelow, so it doesn't
/// flicker on and off around one level.
/// </summary>
public static class ValueEvents
{
    [Serializable]
    public class ValueEvent
    {
        public string id;
        public string title;
        /// <summary>The value that sets it off: religion, social, science or conquest.</summary>
        public string gauge;
        public float startAbove = 75f;
        public float endBelow = 65f;
        /// <summary>The value whose words it forbids.</summary>
        public string forbidsGauge;
        /// <summary>A word is forbidden when its value on forbidsGauge is at least this.</summary>
        public float forbidsAtLeast = 4f;
        public string startText;
        public string endText;

        public int GaugeIndex => ValueEvents.GaugeIndex(gauge);
        public int ForbidsIndex => ValueEvents.GaugeIndex(forbidsGauge);

        public bool Forbids(JsonParser.Word word)
        {
            int index = ForbidsIndex;
            return word != null && index >= 0 && word.value[index] >= forbidsAtLeast;
        }
    }

    [Serializable]
    private class File
    {
        public List<ValueEvent> events;
    }

    private static List<ValueEvent> _all;

    /// <summary>Every event of the game, from Resources/valueEvents.json.</summary>
    public static List<ValueEvent> All
    {
        get
        {
            if (_all != null)
                return _all;
            _all = new List<ValueEvent>();
            TextAsset text = Resources.Load<TextAsset>("valueEvents");
            if (text == null)
                return _all;
            try
            {
                File file = JsonUtility.FromJson<File>(text.text);
                if (file != null && file.events != null)
                {
                    foreach (ValueEvent e in file.events)
                    {
                        if (string.IsNullOrEmpty(e.id) || e.GaugeIndex < 0 || e.ForbidsIndex < 0)
                        {
                            Debug.LogWarning("[ValueEvents] Skipping an event without id, gauge or forbidsGauge: " + e.id);
                            continue;
                        }
                        _all.Add(e);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ValueEvents] Couldn't read Resources/valueEvents.json: " + ex.Message);
            }
            return _all;
        }
    }

    public static ValueEvent Find(string id)
    {
        return All.Find(e => e.id == id);
    }

    /// <summary>Index in the words' values (x religion, y social, z science, w conquest), or -1.</summary>
    public static int GaugeIndex(string gauge)
    {
        switch ((gauge ?? "").ToLowerInvariant())
        {
            case "religion": return 0;
            case "social": return 1;
            case "science": return 2;
            case "conquest": return 3;
            default: return -1;
        }
    }
}
