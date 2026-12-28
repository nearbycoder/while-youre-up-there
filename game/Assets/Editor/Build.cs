using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Players from the command line: tools/build.sh Mac Windows Linux Android iOS Web, or Build.Dev for the one the tests drive.</summary>
public static class Build
{
    static string Out => Environment.GetEnvironmentVariable("WYUT_OUT") ?? Path.GetFullPath(Application.dataPath + "/../../build/out");
    static void Go(BuildTarget t, string path, BuildOptions o = BuildOptions.None)
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Mountain.unity" }, target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = Out + "/" + path, options = o }); Debug.Log($"BUILD {t} {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime.TotalSeconds:0} s errors {r.summary.totalErrors}"); if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
    }
    public static void Dev() { Go(BuildTarget.StandaloneOSX, "dev/Ladder.app"); }
    public static void Mac() { Go(BuildTarget.StandaloneOSX, "mac/While You're Up There.app"); }
    public static void Windows() => Go(BuildTarget.StandaloneWindows64, "windows/WhileYoureUpThere/WhileYoureUpThere.exe");
    public static void Linux() => Go(BuildTarget.StandaloneLinux64, "linux/WhileYoureUpThere/WhileYoureUpThere.x86_64");
    public static void iOS() => Go(BuildTarget.iOS, "ios");
    public static void Android() { EditorUserBuildSettings.buildAppBundle = false; Go(BuildTarget.Android, "android/WhileYoureUpThere.apk"); }
    public static void Web() { UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeedLTO; PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSpeed); Go(BuildTarget.WebGL, "web"); }
}
