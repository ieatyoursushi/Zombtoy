using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Run via unity run . -- -executeMethod ArenaProbeBuild.Build
public static class ArenaProbeBuild
{
    public static void Build()
    {
        var target = NamedBuildTarget.Standalone;
        string id = PlayerSettings.GetApplicationIdentifier(target);
        string product = PlayerSettings.productName;
        try
        {
            PlayerSettings.productName = "ZombtoyArenaProbe";
            PlayerSettings.SetApplicationIdentifier(target, "local.zombtoy.arenaprobe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Level1.unity" },
                locationPathName = "Builds/Arena/Probe.app",
                target = BuildTarget.StandaloneOSX,
                extraScriptingDefines = new[] { "ARENA_PROBE" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Arena probe build failed");
        }
        finally
        {
            PlayerSettings.SetApplicationIdentifier(target, id);
            PlayerSettings.productName = product;
        }
    }
}
