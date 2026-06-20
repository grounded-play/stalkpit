using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor utility that validates the Steamworks integration without entering Play mode.
/// Run via StalkPit > Validate Steam Setup.
/// </summary>
public static class SteamValidator
{
    const string AppIdPath    = "steam_appid.txt";
    const string SteamMgrPath = "Assets/Scripts/Core/SteamManager.cs";
    const string PkgKey       = "com.rlabrecque.steamworks.net";

    [MenuItem("StalkPit/Validate Steam Setup")]
    public static void Validate()
    {
        var results = new System.Text.StringBuilder();
        results.AppendLine("=== StalkPit Steam Validation ===\n");

        // 1. steam_appid.txt
        bool appIdOk = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), AppIdPath));
        string appIdContents = appIdOk ? File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), AppIdPath)).Trim() : "";
        Log(results, appIdOk, $"steam_appid.txt exists (AppID: {appIdContents})");

        // 2. Steamworks.NET package in manifest
        bool pkgOk = false;
        var manifestPath = Path.Combine(Directory.GetCurrentDirectory(), "Packages/manifest.json");
        if (File.Exists(manifestPath))
            pkgOk = File.ReadAllText(manifestPath).Contains(PkgKey);
        Log(results, pkgOk, $"Steamworks.NET package present in manifest.json");

        // 3. SteamManager.cs script exists
        bool mgrOk = File.Exists(Path.Combine(Application.dataPath.Replace("Assets", ""), SteamMgrPath));
        Log(results, mgrOk, $"SteamManager.cs exists at {SteamMgrPath}");

        // 4. SteamManager type resolves
        var mgrType = typeof(SteamManager);
        Log(results, mgrType != null, $"SteamManager type resolves in editor domain");

        // 5. Steamworks.NET assembly resolvable
        bool steamAsmOk = false;
        try
        {
            var steamType = System.Type.GetType("Steamworks.SteamAPI, com.rlabrecque.steamworks.net");
            if (steamType == null)
                steamType = System.Type.GetType("Steamworks.SteamAPI, Steamworks.NET");
            steamAsmOk = steamType != null;
        }
        catch { }
        Log(results, steamAsmOk, "Steamworks.SteamAPI type resolvable (assembly loaded)");

        // 6. steam_appid.txt is numeric
        bool validId = int.TryParse(appIdContents, out int parsedId) && parsedId > 0;
        Log(results, validId, $"AppID is a positive integer ({parsedId})");

        results.AppendLine("\nTo test overlay: ensure Steam is running, then enter Play Mode and press F10.");

        string report = results.ToString();
        Debug.Log(report);
        EditorUtility.DisplayDialog("Steam Validation", report, "OK");
    }

    static void Log(System.Text.StringBuilder sb, bool pass, string message)
    {
        sb.AppendLine($"  {(pass ? "✓" : "✗")} {message}");
    }
}
