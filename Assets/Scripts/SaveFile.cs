using System;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// The game's small text files (the game in progress, the achievements, the secret sentences found). On a
/// computer they are files in persistentDataPath. A browser stores such files later, and under the page's
/// address, which changes with each upload on itch.io: there they go in the browser's local storage instead,
/// which is written at once and stays the same for the whole site. The files are kept as well, in case the
/// local storage is full, and for the saves made before.
/// </summary>
public static class SaveFile
{
    private static string PathOf(string name)
    {
        return Application.persistentDataPath + "/" + name;
    }

    /// <summary>What was last written under this name, or null.</summary>
    public static string Read(string name)
    {
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string stored = ImmortalClerkLoad(name);
            if (!string.IsNullOrEmpty(stored))
                return stored;
#endif
            return File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't read " + name + ": " + e.Message);
            return null;
        }
    }

    public static void Write(string name, string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ImmortalClerkStore(name, text);
#endif
        try
        {
            // Written beside the old one first, so a crash halfway never leaves a broken file.
            string draft = PathOf(name) + ".new";
            File.WriteAllText(draft, text);
            File.Copy(draft, PathOf(name), true);
            File.Delete(draft);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't write " + name + ": " + e.Message);
        }
        Sync();
    }

    public static void Delete(string name)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ImmortalClerkErase(name);
#endif
        try
        {
            File.Delete(PathOf(name));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Can't delete " + name + ": " + e.Message);
        }
        Sync();
    }

    /// <summary>False in a browser that refuses to keep anything (a private window, or blocked site data).</summary>
    public static bool CanKeep
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return ImmortalClerkCanStore() != 0;
#else
            return true;
#endif
        }
    }

    /// <summary>In a browser, calls this method of this object when the page is refreshed, closed or hidden.</summary>
    public static void CallOnLeave(string objectName, string method)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ImmortalClerkOnLeave(objectName, method);
#endif
    }

    /// <summary>In a browser, stores the files written so far; elsewhere they already are.</summary>
    private static void Sync()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ImmortalClerkSyncFiles();
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void ImmortalClerkSyncFiles();
    [DllImport("__Internal")]
    private static extern void ImmortalClerkStore(string name, string text);
    [DllImport("__Internal")]
    private static extern string ImmortalClerkLoad(string name);
    [DllImport("__Internal")]
    private static extern void ImmortalClerkErase(string name);
    [DllImport("__Internal")]
    private static extern int ImmortalClerkCanStore();
    [DllImport("__Internal")]
    private static extern void ImmortalClerkOnLeave(string objectName, string method);
#endif
}
