using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The pictures being made, so the cards that will show them can say so (PictureSlot): each is known by a key,
/// its file for a people's own picture, or StartKey / WordKey for a shared one.
/// </summary>
public static class PendingPictures
{
    /// <summary>Seconds without any answer from the generation server before cards stop saying "loading".</summary>
    private const float Patience = 20f;

    private static readonly HashSet<string> Keys = new HashSet<string>();
    private static float _silentSince = -1f;

    /// <summary>Goes up each time a picture arrives, starts or fails: a card only looks again then.</summary>
    public static int Version { get; private set; }

    /// <summary>True once the generation server stopped answering; the requests keep trying meanwhile.</summary>
    public static bool ServerUnreachable { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        _silentSince = -1f;
        ServerUnreachable = false;
        Clear();
    }

    public static string StartKey(string techName) => "start/" + techName;
    public static string WordKey(string wordName) => "word/" + wordName;

    public static void Begin(string key)
    {
        if (Keys.Add(key))
            Version++;
    }

    /// <summary>The picture arrived, or won't.</summary>
    public static void End(string key)
    {
        Keys.Remove(key);
        Version++;
    }

    /// <summary>The game is left: what was being made for it stops.</summary>
    public static void Clear()
    {
        Keys.Clear();
        Version++;
    }

    public static bool IsPending(params string[] keys)
    {
        foreach (string key in keys)
            if (Keys.Contains(key))
                return true;
        return false;
    }

    /// <summary>After each try to reach the generation server.</summary>
    public static void ServerAnswered(bool answered)
    {
        if (answered)
            _silentSince = -1f;
        else if (_silentSince < 0f)
            _silentSince = Time.realtimeSinceStartup;
        bool unreachable = !answered && Time.realtimeSinceStartup - _silentSince >= Patience;
        if (unreachable == ServerUnreachable)
            return;
        ServerUnreachable = unreachable;
        Version++;
    }
}
