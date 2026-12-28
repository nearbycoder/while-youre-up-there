using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Players from the command line: tools/build.sh Web Mac Windows Linux Android iOS, or Build.Dev for the one the tests drive (left unpacked, so it is made in seconds).</summary>
public static class Build
{
    static string Out => Environment.GetEnvironmentVariable("WYUT_OUT") ?? Path.GetFullPath(Application.dataPath + "/../../build/out"); static bool Has(string f) => Array.IndexOf(Environment.GetCommandLineArgs(), f) >= 0;
    static bool Go(BuildTarget t, string path, BuildOptions o = BuildOptions.CompressWithLz4HC)
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Mountain.unity" }, target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = Out + "/" + path, options = o }); Debug.Log($"BUILD {t} {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime.TotalSeconds:0} s errors {r.summary.totalErrors}"); if (r.summary.result == BuildResult.Succeeded) return true; EditorApplication.Exit(3); return false;
    }
    static void Core() => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.CoreCLR);
    public static void Dev() { Go(BuildTarget.StandaloneOSX, "dev/Ladder.app", BuildOptions.None); }
    public static void Mac() { Core(); Go(BuildTarget.StandaloneOSX, "mac/While You're Up There.app"); }
    public static void Windows() { Core(); Go(BuildTarget.StandaloneWindows64, "windows/WhileYoureUpThere.exe"); }
    public static void Linux() { Core(); Go(BuildTarget.StandaloneLinux64, "linux/WhileYoureUpThere.x86_64"); }
    public static void iOS() { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; Go(BuildTarget.iOS, "ios"); }
    /// <summary>One installable file. The key comes from outside (tools/android.sh): updates install over each other only while they are all signed with the same one.</summary>
    public static void Android()
    {
        string key = Environment.GetEnvironmentVariable("WYUT_KEYSTORE"), pass = Environment.GetEnvironmentVariable("WYUT_KEYPASS"); bool own = !string.IsNullOrEmpty(key) && File.Exists(key); PlayerSettings.Android.useCustomKeystore = own;
        if (own) { PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = pass; PlayerSettings.Android.keyaliasName = "ladder"; } else Debug.Log("BUILD android: no key given, signed with the debug key of this machine"); EditorUserBuildSettings.buildAppBundle = false; Go(BuildTarget.Android, "android/while-youre-up-there.apk");
    }
    /// <summary>
    /// Twice from the same code: computers read DXT, phones read ASTC, and either would unpack the other's sheets to four bytes a pixel and run out of memory. The page picks.
    /// -quick skips the phone half and most of the optimising.
    /// </summary>
    public static void Web()
    {
        bool quick = Has("-quick"); PlayerSettings.WebGL.template = "PROJECT:Ladder"; UnityEditor.WebGL.UserBuildSettings.codeOptimization = quick ? UnityEditor.WebGL.WasmCodeOptimization.BuildTimes : UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeedLTO; PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSpeed);
        if (!quick) { Sheets(true); if (!Go(BuildTarget.WebGL, "web-phone", BuildOptions.None)) return; } Sheets(false); if (!Go(BuildTarget.WebGL, "web", BuildOptions.None)) return; WebPack.Run(Out + "/web", quick ? null : Out + "/web-phone");
    }
    static void Sheets(bool phone)
    {
        EditorUserBuildSettings.webGLBuildSubtarget = phone ? WebGLTextureSubtarget.ASTC : WebGLTextureSubtarget.DXT; foreach (var n in new[] { "Surface", "Bump" }) { var i = (TextureImporter)AssetImporter.GetAtPath($"Assets/Art/{n}.png"); var s = i.GetPlatformTextureSettings("WebGL"); var f = phone ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.DXT5; if (s.format == f) continue; s.format = f; s.overridden = true; i.SetPlatformTextureSettings(s); i.SaveAndReimport(); }
    }
}
