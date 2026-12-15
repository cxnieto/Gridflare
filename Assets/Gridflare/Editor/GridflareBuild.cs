using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class GridflareBuild
{
    [MenuItem("Gridflare/Build Windows")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string path = Path.Combine("Builds", "Windows", "Gridflare.exe");
        BuildReport report = BuildPipeline.BuildPlayer(scenes, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary summary = report.summary;
        Debug.Log($"Gridflare build: {summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}, " +
                  $"size={summary.totalSize / (1024 * 1024)} MB, path={path}");
    }
}
