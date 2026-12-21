using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Where this game instance asks for its images and stories: the ImmortalClerk generation server
/// (Server/generation_server.py), which runs Forge and Ollama on the machine with the GPU. Every game
/// instance, on this computer or another one, sends its requests there over the network.
///
/// The address is taken from, first found wins:
///   the command line:      ImmortalClerk.exe -server http://192.168.1.20:8790 -server-key secret
///   environment variables: IMMORTALCLERK_SERVER, IMMORTALCLERK_SERVER_KEY
///   Resources/generationServer.json: {"url": "...", "key": "..."}
///   http://127.0.0.1:8790 (a server on this computer).
/// </summary>
public static class GenerationServer
{
    public const string DefaultUrl = "http://127.0.0.1:8790";

    private static bool _loaded;
    private static string _url;
    private static string _key;

    /// <summary>Identifies this game instance, so the server serves the instances in turns.</summary>
    public static readonly string ClientId = Environment.MachineName + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);

    [Serializable]
    private class Settings
    {
        public string url;
        public string key;
    }

    public static string Url
    {
        get
        {
            Load();
            return _url;
        }
        set => _url = string.IsNullOrWhiteSpace(value) ? DefaultUrl : value.Trim().TrimEnd('/');
    }

    public static string Key
    {
        get
        {
            Load();
            return _key;
        }
        set => _key = value ?? "";
    }

    /// <summary>True if the server runs on this computer (then the Editor can start it on Play).</summary>
    public static bool IsLocal
    {
        get
        {
            try
            {
                string host = new Uri(Url).Host;
                return host == "127.0.0.1" || host == "localhost" || host == "::1" || host == "[::1]";
            }
            catch (UriFormatException)
            {
                return false;
            }
        }
    }

    private static void Load()
    {
        if (_loaded)
            return;
        _loaded = true;
        string url = null, key = null;

        TextAsset file = Resources.Load<TextAsset>("generationServer");
        if (file != null)
        {
            try
            {
                Settings settings = JsonUtility.FromJson<Settings>(file.text);
                url = settings.url;
                key = settings.key;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GenerationServer] Couldn't read Resources/generationServer.json: " + e.Message);
            }
        }
        url = Environment.GetEnvironmentVariable("IMMORTALCLERK_SERVER") ?? url;
        key = Environment.GetEnvironmentVariable("IMMORTALCLERK_SERVER_KEY") ?? key;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-server")
                url = args[i + 1];
            else if (args[i] == "-server-key")
                key = args[i + 1];
        }

        Url = url;
        Key = key;
        Debug.Log("[GenerationServer] Images and stories come from " + _url +
                  (string.IsNullOrEmpty(_key) ? "" : " (with a key)") + ", as " + ClientId + ".");
    }

    /// <summary>A POST of JSON to the server, with this instance's id and the key.</summary>
    public static UnityWebRequest Post(string path, string json, int timeoutSeconds)
    {
        UnityWebRequest request = new UnityWebRequest(Url + path, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        AddHeaders(request);
        request.timeout = timeoutSeconds;
        return request;
    }

    public static UnityWebRequest Get(string path, int timeoutSeconds)
    {
        UnityWebRequest request = UnityWebRequest.Get(Url + path);
        AddHeaders(request);
        request.timeout = timeoutSeconds;
        return request;
    }

    private static void AddHeaders(UnityWebRequest request)
    {
        request.SetRequestHeader("X-Client-Id", ClientId);
        if (!string.IsNullOrEmpty(Key))
            request.SetRequestHeader("X-ImmortalClerk-Key", Key);
    }

    /// <summary>The error the server explained in its reply ({"error": ...}), else Unity's.</summary>
    public static string DescribeError(UnityWebRequest request)
    {
        string text = request.downloadHandler != null ? request.downloadHandler.text : null;
        if (!string.IsNullOrEmpty(text))
        {
            try
            {
                ErrorReply reply = JsonUtility.FromJson<ErrorReply>(text);
                if (reply != null && !string.IsNullOrEmpty(reply.error))
                    return reply.error + " (HTTP " + request.responseCode + ")";
            }
            catch (ArgumentException)
            {
                // Not JSON: fall through.
            }
        }
        return request.error ?? "HTTP " + request.responseCode;
    }

    [Serializable]
    private class ErrorReply
    {
        public string error;
    }
}
