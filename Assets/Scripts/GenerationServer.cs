using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Where this game instance asks for its images and stories: the ImmortalClerk generation server
/// (Server/generation_server.py), which runs Forge and Ollama on the machine with the GPU. Every game
/// instance, on this computer or another one, sends its requests there over the network.
///
/// The address is taken from, first found wins:
///   the command line:      ImmortalClerk.exe -server https://example.org:8790 -server-key secret -server-cert AB12...
///   environment variables: IMMORTALCLERK_SERVER, IMMORTALCLERK_SERVER_KEY, IMMORTALCLERK_SERVER_CERT
///   generationServer.json next to the game's executable: {"url": "...", "key": "...", "cert": "..."}
///   Resources/generationServer.json (built into the game)
///   http://127.0.0.1:8790 (a server on this computer).
///
/// A server on the internet speaks HTTPS with its own self-signed certificate: "cert" is that certificate's
/// SHA-256 (the server prints it, and the installer saves it in connection.txt). Only a server holding exactly
/// that certificate is trusted. Without "cert", an https server needs a certificate from a public authority.
/// </summary>
public static class GenerationServer
{
    public const string DefaultUrl = "http://127.0.0.1:8790";

    private static bool _loaded;
    private static string _url;
    private static string _key;
    private static string _cert;

    /// <summary>Identifies this game instance, so the server serves the instances in turns.</summary>
    public static readonly string ClientId = Environment.MachineName + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);

    [Serializable]
    private class Settings
    {
        public string url;
        public string key;
        public string cert;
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

    /// <summary>The SHA-256 of the server's certificate (64 hex digits), or empty to trust public authorities.</summary>
    public static string CertificateFingerprint
    {
        get
        {
            Load();
            return _cert;
        }
        set => _cert = (value ?? "").Replace(":", "").Replace(" ", "").Trim().ToUpperInvariant();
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
        string url = null, key = null, cert = null;

        TextAsset file = Resources.Load<TextAsset>("generationServer");
        if (file != null)
            ReadSettings(file.text, "Resources/generationServer.json", ref url, ref key, ref cert);
        // A player's own settings, next to the executable (in the Editor: next to the Assets folder).
        string local = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "generationServer.json");
        if (File.Exists(local))
        {
            try
            {
                ReadSettings(File.ReadAllText(local), local, ref url, ref key, ref cert);
            }
            catch (IOException e)
            {
                Debug.LogWarning("[GenerationServer] Couldn't read " + local + ": " + e.Message);
            }
        }
        url = Environment.GetEnvironmentVariable("IMMORTALCLERK_SERVER") ?? url;
        key = Environment.GetEnvironmentVariable("IMMORTALCLERK_SERVER_KEY") ?? key;
        cert = Environment.GetEnvironmentVariable("IMMORTALCLERK_SERVER_CERT") ?? cert;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-server")
                url = args[i + 1];
            else if (args[i] == "-server-key")
                key = args[i + 1];
            else if (args[i] == "-server-cert")
                cert = args[i + 1];
        }

        Url = url;
        Key = key;
        CertificateFingerprint = cert;
        if (!string.IsNullOrEmpty(_cert) && _cert.Length != 64)
            Debug.LogWarning("[GenerationServer] The server certificate should be 64 hex digits (its SHA-256).");
        if (!IsLocal && _url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            Debug.LogWarning("[GenerationServer] " + _url + " isn't HTTPS: the key and the pictures cross the network " +
                             "in clear. Use https:// with the server's certificate.");
        Debug.Log("[GenerationServer] Images and stories come from " + _url +
                  (string.IsNullOrEmpty(_key) ? "" : " (with a key)") + ", as " + ClientId + ".");
    }

    /// <summary>Takes the values a settings file gives (an empty or missing one keeps the earlier value).</summary>
    private static void ReadSettings(string json, string where, ref string url, ref string key, ref string cert)
    {
        try
        {
            Settings settings = JsonUtility.FromJson<Settings>(json);
            if (settings == null)
                return;
            if (!string.IsNullOrEmpty(settings.url))
                url = settings.url;
            if (!string.IsNullOrEmpty(settings.key))
                key = settings.key;
            if (!string.IsNullOrEmpty(settings.cert))
                cert = settings.cert;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[GenerationServer] Couldn't read " + where + ": " + e.Message);
        }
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
        if (!string.IsNullOrEmpty(CertificateFingerprint))
        {
            request.certificateHandler = new PinnedCertificate(CertificateFingerprint);
            request.disposeCertificateHandlerOnDispose = true;
        }
        request.SetRequestHeader("X-Client-Id", ClientId);
        if (!string.IsNullOrEmpty(Key))
            request.SetRequestHeader("X-ImmortalClerk-Key", KeyForHeader(Key));
    }

    /// <summary>
    /// Unity refuses headers with some characters, like brackets. A key with anything but letters, digits,
    /// "-", "_" and "." is sent as hexadecimal, which the server turns back.
    /// </summary>
    private static string KeyForHeader(string key)
    {
        bool plain = true;
        foreach (char c in key)
            plain &= c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_' || c == '.';
        if (plain)
            return key;
        StringBuilder hex = new StringBuilder("utf8-hex-");
        foreach (byte b in Encoding.UTF8.GetBytes(key))
            hex.Append(b.ToString("x2"));
        return hex.ToString();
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

    /// <summary>Trusts only the server whose certificate has this SHA-256 (its self-signed one).</summary>
    private class PinnedCertificate : CertificateHandler
    {
        private readonly string _fingerprint;

        public PinnedCertificate(string fingerprint)
        {
            _fingerprint = fingerprint;
        }

        protected override bool ValidateCertificate(byte[] certificateData)
        {
            if (certificateData == null)
                return false;
            using (SHA256 sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(certificateData)).Replace("-", "");
                if (hash == _fingerprint)
                    return true;
                Debug.LogError("[GenerationServer] The server's certificate isn't the expected one (" + hash +
                               "): not sending anything to it.");
                return false;
            }
        }
    }

    [Serializable]
    private class ErrorReply
    {
        public string error;
    }
}
