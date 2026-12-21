using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Starts the generation server (Server/start_server.bat, which starts Forge and Ollama) when entering
/// Play mode, if the game uses a server on this computer and it isn't running yet. It keeps running after
/// Play mode ends, so later sessions don't wait for the models to load again. Per machine (EditorPrefs),
/// under Tools > Generation Server. A server on another computer is started there, by hand.
/// </summary>
[InitializeOnLoad]
public static class ImageServerLauncher
{
    private const string AutoLaunchKey = "ImmortalClerk.GenerationServer.AutoLaunch";
    private const string ProcessIdKey = "ImmortalClerk.GenerationServer.ProcessId";
    private const string MenuAutoLaunch = "Tools/Generation Server/Launch On Play";

    static ImageServerLauncher()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static bool AutoLaunch
    {
        get => EditorPrefs.GetBool(AutoLaunchKey, true);
        set => EditorPrefs.SetBool(AutoLaunchKey, value);
    }

    private static string ServerFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Server"));

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode || !AutoLaunch)
            return;
        if (GenerationServer.IsLocal)
            StartServer();
        else
            Debug.Log("[GenerationServer] Using the server at " + GenerationServer.Url + ": start it on that computer.");
    }

    [MenuItem("Tools/Generation Server/Start Server")]
    public static void StartServer()
    {
        if (IsListening() || IsLaunchedServerAlive())
            return;
        string bat = Path.Combine(ServerFolder, "start_server.bat");
        if (!File.Exists(bat))
        {
            Debug.LogWarning("[GenerationServer] No start_server.bat in " + ServerFolder + ".");
            return;
        }
        try
        {
            Process process = Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"")
            {
                WorkingDirectory = ServerFolder,
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Minimized
            });
            if (process != null)
                SessionState.SetInt(ProcessIdKey, process.Id);
            Debug.Log("[GenerationServer] Starting the generation server (and Forge and Ollama). " +
                      "The first images wait a minute or two for the models to load.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GenerationServer] Couldn't start " + bat + ": " + e.Message);
        }
    }

    [MenuItem("Tools/Generation Server/Check Server")]
    private static void CheckServer()
    {
        Application.OpenURL(GenerationServer.Url + "/v1/health");
    }

    [MenuItem("Tools/Generation Server/Open Server Settings")]
    private static void OpenSettings()
    {
        EditorUtility.RevealInFinder(Path.Combine(ServerFolder, "server_config.json"));
    }

    [MenuItem(MenuAutoLaunch)]
    private static void ToggleAutoLaunch()
    {
        AutoLaunch = !AutoLaunch;
    }

    [MenuItem(MenuAutoLaunch, true)]
    private static bool ToggleAutoLaunchValidate()
    {
        Menu.SetChecked(MenuAutoLaunch, AutoLaunch);
        return true;
    }

    private static bool IsListening()
    {
        try
        {
            Uri uri = new Uri(GenerationServer.Url);
            using (TcpClient client = new TcpClient())
            {
                return client.ConnectAsync(uri.Host, uri.Port).Wait(300) && client.Connected;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// True while a server this editor launched is still starting up (its port isn't open yet).
    /// Stored in SessionState because entering Play mode reloads the scripts.
    /// </summary>
    private static bool IsLaunchedServerAlive()
    {
        int id = SessionState.GetInt(ProcessIdKey, 0);
        if (id == 0)
            return false;
        try
        {
            return !Process.GetProcessById(id).HasExited;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
