using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Command-line Windows build: builds the race scene with MasterAutomator, saves it as
/// Assets/Scenes/DragRace.unity, and writes a 64-bit player to Builds/Windows/DragRacingGame.exe.
/// Unity.exe -batchmode -quit -projectPath . -executeMethod WindowsBuild.Build -logFile build.log
/// </summary>
public static class WindowsBuild
{
    const string ScenePath = "Assets/Scenes/DragRace.unity";
    const string OutPath = "Builds/Windows/DragRacingGame.exe";

    [MenuItem("Tools/Build Windows Player")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MasterAutomator.BuildScene(autoRace: false);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) Fail("could not save " + ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        var s = report.summary;
        Debug.Log($"[WindowsBuild] {s.result}: {s.totalErrors} errors, {s.totalSize / (1024 * 1024)} MB, {s.totalTime} -> {OutPath}");
        if (s.result != BuildResult.Succeeded) Fail(s.result.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Fail(string why)
    {
        Debug.LogError("[WindowsBuild] FAILED: " + why);
        if (Application.isBatchMode) EditorApplication.Exit(1);
        throw new System.Exception(why);
    }
}
