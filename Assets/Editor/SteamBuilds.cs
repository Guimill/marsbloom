using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Builds for Steam (Windows 64-bit), from the menu Mars Bloom > Build:
///  - the Steam demo: the same game with the MARSBLOOM_DEMO define (first eleven mission steps, big means locked),
///    in Builds/Demo;
///  - the full game, in Builds/Full.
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
            EditorUtility.RevealInFinder(s.outputPath);
        }
        else Debug.LogError($"[MarsBloom] Build {(demo ? "démo" : "complet")} : {s.result}, {s.totalErrors} erreur(s)");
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
