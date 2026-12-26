using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Batch entry point for ./zt build webgl when this checkout has no running Editor.
public static class WebBeta
{
    public static void Build()
    {
        var options = new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            target = BuildTarget.WebGL,
            locationPathName = "Builds/Beta20/WebGL",
            options = BuildOptions.None
        };
        var report=BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("WebGL build failed. Check the Editor log.");
        Debug.Log("[Beta] WebGL ready");
    }
}
