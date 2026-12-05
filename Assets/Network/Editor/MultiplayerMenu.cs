using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Tools/Multiplayer menu: local testing with several windows and the release build.</summary>
public static class MultiplayerMenu
{
    private const string LocalModePath = "Tools/Multiplayer/Local Mode (no Steam)";
    private const string LocalBuild = "Builds/Local/Game.exe";
    private const string ReleaseBuild = "Builds/Windows/Game.exe";

    [MenuItem(LocalModePath, priority = 0)]
    private static void ToggleLocalMode() => LocalMode.EnabledInEditor = !LocalMode.EnabledInEditor;

    [MenuItem(LocalModePath, true)]
    private static bool ValidateLocalMode()
    {
        Menu.SetChecked(LocalModePath, LocalMode.EnabledInEditor);
        return !Application.isPlaying;
    }

    [MenuItem("Tools/Multiplayer/Build and Run Local Client", priority = 20)]
    private static void BuildAndRunLocalClient()
    {
        Build(LocalBuild, BuildOptions.Development);
        RunLocalClient();
    }

    [MenuItem("Tools/Multiplayer/Run Another Local Client", priority = 21)]
    private static void RunLocalClient()
    {
        Process.Start(new ProcessStartInfo(Path.GetFullPath(LocalBuild), "-local -screen-fullscreen 0 -screen-width 960 -screen-height 540"));
    }

    [MenuItem("Tools/Multiplayer/Run Another Local Client", true)]
    private static bool ValidateRunLocalClient() => File.Exists(LocalBuild);

    /// <summary>Also used by Deploy/deploy.ps1.</summary>
    [MenuItem("Tools/Multiplayer/Build Release", priority = 40)]
    public static void BuildRelease() => Build(ReleaseBuild, BuildOptions.None);

    private static void Build(string path, BuildOptions options)
    {
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = options
        });

        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"Build failed: {report.summary.result}");
        UnityEngine.Debug.Log($"Build ready: {Path.GetFullPath(path)}");
    }
}
