using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Batch player build for run-and-observe: -executeMethod PlayerBuild.Win64 (output PizzaCoop/Builds/Win64, git-ignored).</summary>
public static class PlayerBuild
{
    public static void Win64()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, "Builds/Win64/PizzaRush.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("PlayerBuild: " + report.summary.result);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
