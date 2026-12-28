#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

/// <summary>What Unity has no setting for in the Xcode project of the iPhone app: lines of the Info.plist, an icon without see-through corners, a plain dark launch screen, and no paths of the building computer in the code.</summary>
static class IosPost
{
    [PostProcessBuild(90)]
    static void Run(BuildTarget target, string dir) { if (target != BuildTarget.iOS) return; Plist(dir); Icon(dir); Launch(dir); Project(dir); }

    static void Plist(string dir)
    {
        string path = Path.Combine(dir, "MainApp", "Info.plist"); if (!File.Exists(path)) path = Path.Combine(dir, "Info.plist"); var p = new PlistDocument(); p.ReadFromFile(path); var r = p.root;
        r.SetBoolean("ITSAppUsesNonExemptEncryption", false);      // the only encryption is what the system does for https, so the question need not be asked at every upload
        // With this set the system hands over every button of a controller and does not press things on the screen by itself.
        r.SetBoolean("GCSupportsControllerUserInteraction", true); var pads = r.CreateArray("GCSupportedGameControllers"); pads.AddDict().SetString("ProfileName", "ExtendedGamepad");
        r.SetString("LSApplicationCategoryType", "public.app-category.games"); r.SetBoolean("UIRequiresFullScreen", true); p.WriteToFile(path);
    }

    /// <summary>One opaque picture of 1024 pixels without the round corners; the phone cuts its own. Xcode makes every smaller size from it.</summary>
    static void Icon(string dir)
    {
        var sets = Directory.GetDirectories(dir, "AppIcon.appiconset", SearchOption.AllDirectories); if (sets.Length == 0) throw new BuildFailed("no icon set in the Xcode project"); var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes("Assets/Art/IconFull.png")); var o = new Texture2D(t.width, t.height, TextureFormat.RGB24, false); o.SetPixels32(t.GetPixels32()); o.Apply(); var png = o.EncodeToPNG(); Object.DestroyImmediate(t); Object.DestroyImmediate(o);
        foreach (var set in sets)
        {
            foreach (var f in Directory.GetFiles(set)) File.Delete(f); File.WriteAllBytes(Path.Combine(set, "icon-1024.png"), png);
            File.WriteAllText(Path.Combine(set, "Contents.json"), "{ \"images\" : [ { \"filename\" : \"icon-1024.png\", \"idiom\" : \"universal\", \"platform\" : \"ios\", \"size\" : \"1024x1024\" } ], \"info\" : { \"author\" : \"xcode\", \"version\" : 1 } }\n");
        }
    }

    /// <summary>Until the first frame the phone shows one colour, the same the game starts from. Unity would show its logo.</summary>
    static void Launch(string dir)
    {
        var c = new Color(.078f, .075f, .059f); string F(float v) => v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var f in Directory.GetFiles(dir, "LaunchScreen*.storyboard", SearchOption.AllDirectories)) File.WriteAllText(f, $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<document type=""com.apple.InterfaceBuilder3.CocoaTouch.Storyboard.XIB"" version=""3.0"" toolsVersion=""15702"" targetRuntime=""iOS.CocoaTouch"" propertyAccessControl=""none"" useAutolayout=""YES"" launchScreen=""YES"" useTraitCollections=""YES"" useSafeAreas=""YES"" colorMatched=""YES"" initialViewController=""WYU-vc-001"">
<dependencies><deployment identifier=""iOS""/><plugIn identifier=""com.apple.InterfaceBuilder.IBCocoaTouchPlugin"" version=""15704""/><capability name=""documents saved in the Xcode 8 format"" minToolsVersion=""8.0""/></dependencies>
<scenes><scene sceneID=""WYU-sc-001""><objects>
    <viewController id=""WYU-vc-001"" sceneMemberID=""viewController""><view key=""view"" contentMode=""scaleToFill"" id=""WYU-vw-001""><rect key=""frame"" x=""0.0"" y=""0.0"" width=""844"" height=""390""/><autoresizingMask key=""autoresizingMask"" widthSizable=""YES"" heightSizable=""YES""/><color key=""backgroundColor"" red=""{F(c.r)}"" green=""{F(c.g)}"" blue=""{F(c.b)}"" alpha=""1"" colorSpace=""custom"" customColorSpace=""sRGB""/></view></viewController>
    <placeholder placeholderIdentifier=""IBFirstResponder"" id=""WYU-fr-001"" sceneMemberID=""firstResponder""/>
</objects></scene></scenes>
</document>
");
    }

    static void Project(string dir)
    {
        string path = Path.Combine(Directory.GetDirectories(dir, "*.xcodeproj")[0], "project.pbxproj"); var p = new PBXProject(); p.ReadFromFile(path);
        foreach (var t in new[] { p.GetUnityMainTargetGuid(), p.GetUnityFrameworkTargetGuid() }) p.AddBuildProperty(t, "OTHER_CFLAGS", "-ffile-prefix-map=$(PROJECT_DIR)=.");
        p.WriteToFile(path);
    }
    sealed class BuildFailed : System.Exception { public BuildFailed(string why) : base("The iPhone project is not as expected: " + why) { } }
}
#endif
