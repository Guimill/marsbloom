using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// Builds for Steam (Windows 64-bit), from the menu Mars Bloom > Build:
///  - the Steam demo: the same game with the MARSBLOOM_DEMO define (first eleven mission steps, big means locked),
///    in Builds/Demo;
///  - the full game, in Builds/Full, and right after it the Windows installer (Builds/Installer/MarsBloom_Setup.exe,
///    Inno Setup), so that the installer always holds the build just made.
/// Both keep the same company and product names, so they read and write the same save folder: the demo's game
/// carries over to the full game. "Play the demo in the editor" turns the define on in the editor to try it.
public static class SteamBuilds
{
    const string DemoDefine = "MARSBLOOM_DEMO";

    [MenuItem("Mars Bloom/Build/Démo Steam (Windows)")]
    public static void BuildDemo() => Build("Builds/Demo", true);

    [MenuItem("Mars Bloom/Build/Jeu complet (Windows)")]
    public static void BuildFull() => Build("Builds/Full", false);

    static void Build(string outDir, bool demo)
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[MarsBloom] Stop Play mode before building."); return; }
        var lib = MarsModels.AutoAssign();
        MarsModels.AssignToScene(lib);
        KeepFogVariants();
        Directory.CreateDirectory(outDir);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Mars.unity" },
            locationPathName = outDir + "/MarsBloom.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
            extraScriptingDefines = demo ? new[] { DemoDefine } : null,
        });
        var s = report.summary;
        if (s.result == BuildResult.Succeeded)
        {
            Debug.Log($"[MarsBloom] {(demo ? "Démo" : "Jeu complet")} : {s.outputPath} ({s.totalSize / (1024f * 1024f):0} Mo, {s.totalTime.TotalSeconds:0} s)");
            string setup = demo ? null : BuildInstaller();
            EditorUtility.RevealInFinder(setup ?? s.outputPath);
        }
        else Debug.LogError($"[MarsBloom] Build {(demo ? "démo" : "complet")} : {s.result}, {s.totalErrors} erreur(s)");
    }

    // ---- fog: the scene has none of its own (the game turns it on by script), so "Automatic" fog stripping dropped
    // every fog variant from the build: the exe drew the world without its haze. Every fog mode is kept.
    static void KeepFogVariants()
    {
        var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (all == null || all.Length == 0 || !all[0]) return;
        var gs = new SerializedObject(all[0]);
        var mode = gs.FindProperty("m_FogStripping");
        if (mode == null) return;
        mode.intValue = 1;                                                   // custom: the modes below
        foreach (var k in new[] { "m_FogKeepLinear", "m_FogKeepExp", "m_FogKeepExp2" })
        {
            var p = gs.FindProperty(k);
            if (p != null) p.boolValue = true;
        }
        if (gs.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssets();
    }

    // ---- the Windows installer (Inno Setup 6), built from Builds/Full right after it

    static string FindIscc()
    {
        string[] dirs =
        {
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) + "/Programs/Inno Setup 6",
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFilesX86) + "/Inno Setup 6",
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles) + "/Inno Setup 6",
        };
        foreach (var d in dirs)
        {
            string f = Path.Combine(d, "ISCC.exe");
            if (File.Exists(f)) return f;
        }
        return null;
    }

    /// Compiles Tools/Installer/MarsBloom.iss; returns the installer's path, or null.
    static string BuildInstaller()
    {
        string iscc = FindIscc();
        if (iscc == null)
        {
            UnityEngine.Debug.LogWarning("[MarsBloom] Inno Setup 6 introuvable : installateur non refait (https://jrsoftware.org/isdl.php).");
            return null;
        }
        string iss = Path.GetFullPath("Tools/Installer/MarsBloom.iss");
        var sw = Stopwatch.StartNew();
        EditorUtility.DisplayProgressBar("Mars Bloom", "Installateur Windows (Inno Setup)…", 0.5f);
        try
        {
            var psi = new ProcessStartInfo(iscc, $"/Q \"{iss}\"")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(iss),
            };
            using (var p = Process.Start(psi))
            {
                var output = p.StandardOutput.ReadToEndAsync();
                string err = p.StandardError.ReadToEnd();
                if (!p.WaitForExit(20 * 60 * 1000)) { p.Kill(); UnityEngine.Debug.LogError("[MarsBloom] Installateur : trop long, arrêté."); return null; }
                if (p.ExitCode != 0)
                {
                    UnityEngine.Debug.LogError($"[MarsBloom] Installateur : échec ({p.ExitCode})\n{err}\n{output.Result}");
                    return null;
                }
            }
            string setup = Path.GetFullPath("Builds/Installer/MarsBloom_Setup.exe");
            long size = File.Exists(setup) ? new FileInfo(setup).Length : 0;
            UnityEngine.Debug.Log($"[MarsBloom] Installateur : {setup} ({size / (1024f * 1024f):0} Mo, {sw.Elapsed.TotalSeconds:0} s)");
            return setup;
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError("[MarsBloom] Installateur : " + e.Message);
            return null;
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    // ---- trying the demo in the editor (the define on the Windows target; scripts recompile)

    const string ToggleMenu = "Mars Bloom/Build/Jouer la démo dans l'éditeur";

    [MenuItem(ToggleMenu)]
    static void ToggleDemoInEditor()
    {
        var target = NamedBuildTarget.Standalone;
        string defines = PlayerSettings.GetScriptingDefineSymbols(target);
        bool on = HasDemo(defines);
        if (on) defines = string.Join(";", System.Array.FindAll(defines.Split(';'), x => x.Trim() != DemoDefine));
        else defines = string.IsNullOrEmpty(defines) ? DemoDefine : defines + ";" + DemoDefine;
        PlayerSettings.SetScriptingDefineSymbols(target, defines);
        Debug.Log($"[MarsBloom] Démo dans l'éditeur : {(on ? "désactivée" : "activée")} (recompilation)");
    }

    [MenuItem(ToggleMenu, true)]
    static bool ToggleDemoInEditorCheck()
    {
        Menu.SetChecked(ToggleMenu, HasDemo(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone)));
        return true;
    }

    static bool HasDemo(string defines) => System.Array.Exists(defines.Split(';'), x => x.Trim() == DemoDefine);
}
