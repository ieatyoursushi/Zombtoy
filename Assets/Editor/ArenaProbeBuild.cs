using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Run via unity run . -- -executeMethod ArenaProbeBuild.Build
public static class ArenaProbeBuild
{
    public static void Build() => BuildPlayer(false);
    public static void BuildTesting() => BuildPlayer(true);

    static void BuildPlayer(bool testing)
    {
        var target = NamedBuildTarget.Standalone;
        string id = PlayerSettings.GetApplicationIdentifier(target);
        string product = PlayerSettings.productName;
        try
        {
            PlayerSettings.productName = testing ? "ZombtoyTestingProbe" : "ZombtoyArenaProbe";
            PlayerSettings.SetApplicationIdentifier(target, testing ? "local.zombtoy.testingprobe" : "local.zombtoy.arenaprobe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = testing ? EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray() : new[] { "Assets/Level1.unity" },
                locationPathName = testing ? "Builds/Testing/Probe.app" : "Builds/Arena/Probe.app",
                target = BuildTarget.StandaloneOSX,
                extraScriptingDefines = new[] { testing ? "TESTING_PROBE" : "ARENA_PROBE" }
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
