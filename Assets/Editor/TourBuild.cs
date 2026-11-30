using UnityEditor;
using UnityEditor.Build.Reporting;

/// Command-line build used for the automated screenshot tour:
/// Unity.exe -batchmode -projectPath <copy> -executeMethod TourBuild.Build -mbBuildOut <folder>
public static class TourBuild
{
    public static void Build()
    {
        string outDir = "Build/Tour";
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-mbBuildOut") outDir = args[i + 1];

        var lib = MarsModels.AutoAssign();
        MarsModels.AssignToScene(lib);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Mars.unity" },
            locationPathName = outDir + "/MarsBloom.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
