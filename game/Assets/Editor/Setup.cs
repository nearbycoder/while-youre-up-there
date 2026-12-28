using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using WYUT;

/// <summary>Everything about the project that is not a file somebody wrote: pipeline, layers, import settings, player settings, the one scene. Safe to run again: tools/unity.sh Setup.Run</summary>
public static class Setup
{
    public const string Version = "1.0.0", Id = "com.nearbycoder.whileyoureupthere";
    [MenuItem("Ladder/Set up project")]
    public static void Run()
    {
        foreach (var d in new[] { "Assets/Settings", "Assets/Resources", "Assets/Scenes" }) Directory.CreateDirectory(d); AssetDatabase.Refresh(); Layers(); Textures(); var desk = Pipeline("Desktop", true); var phone = Pipeline("Phone", false); Quality(desk, phone); Panel(); MakeRefs(); Scene(); Player(); AssetDatabase.SaveAssets(); Debug.Log("SETUP ok");
    }
    static T Asset<T>(string path, System.Func<T> make) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }
    static void Set(SerializedObject o, string n, object v) { var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("no property " + n); return; } switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; case Vector3 q: p.vector3Value = q; break; case Object x: p.objectReferenceValue = x; break; } }
    static void Layers()
    {
        var t = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l = t.FindProperty("layers"); for (int i = 0; i < Lay.Names.Length; i++) l.GetArrayElementAtIndex(8 + i).stringValue = Lay.Names[i]; t.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(Lay.Ghost, i, true); Physics.IgnoreLayerCollision(Lay.World, Lay.Mover, true); Physics.IgnoreLayerCollision(Lay.Mover, Lay.Mover, true);
    }
    static void Textures()
    {
        foreach (var n in new[] { "Surface", "Bump" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"Assets/Art/{n}.png"); var s = new TextureImporterSettings(); ti.ReadTextureSettings(s); if (s.textureShape == TextureImporterShape.Texture2DArray && ti.maxTextureSize == 4096 && ti.GetPlatformTextureSettings("WebGL").overridden) continue;
            s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 4; s.flipbookRows = 4; s.sRGBTexture = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Trilinear; s.aniso = n == "Surface" ? 8 : 4; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; ti.SetTextureSettings(s); ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var (p, max, f) in new[] { ("Standalone", 4096, TextureImporterFormat.BC7), ("WebGL", 2048, TextureImporterFormat.ASTC_6x6), ("Android", 2048, TextureImporterFormat.ASTC_6x6), ("iPhone", 2048, TextureImporterFormat.ASTC_6x6) }) ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = p, overridden = true, maxTextureSize = max, format = p == "WebGL" ? TextureImporterFormat.DXT5 : f, compressionQuality = 50 }); ti.SaveAndReimport();
        }
        { var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Noise.png"); if (ti.GetPlatformTextureSettings("WebGL").format != TextureImporterFormat.RGBAHalf) { ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Uncompressed; foreach (var pf in new[] { "Standalone", "Android", "iPhone", "WebGL" }) ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pf, overridden = true, maxTextureSize = 512, format = TextureImporterFormat.RGBAHalf }); ti.SaveAndReimport(); } }
    }
    static UniversalRenderPipelineAsset Pipeline(string name, bool hi)
    {
        var rd = Asset($"Assets/Settings/{name}Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>()); rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); rd.renderingMode = RenderingMode.Forward;
        if (hi)
        {
            T Feature<T>(string n) where T : ScriptableRendererFeature { var f = rd.rendererFeatures.OfType<T>().FirstOrDefault(); if (f) return f; f = ScriptableObject.CreateInstance<T>(); f.name = n; AssetDatabase.AddObjectToAsset(f, rd); var o = new SerializedObject(rd); var l = o.FindProperty("m_RendererFeatures"); l.arraySize++; l.GetArrayElementAtIndex(l.arraySize - 1).objectReferenceValue = f; o.ApplyModifiedPropertiesWithoutUndo(); return f; }
            var s = new SerializedObject(Feature<ScreenSpaceAmbientOcclusion>("SSAO")); Set(s, "m_Settings.Intensity", 1.6f); Set(s, "m_Settings.Radius", .7f); Set(s, "m_Settings.DirectLightingStrength", .3f); Set(s, "m_Settings.Falloff", 140f); Set(s, "m_Settings.Downsample", true); s.ApplyModifiedPropertiesWithoutUndo();
            var sh = Feature<Shafts>("Shafts"); sh.Shade = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Shafts.shader"); EditorUtility.SetDirty(sh);
        }
        var pm = Asset("Assets/Settings/MirrorRenderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>()); pm.postProcessData = rd.postProcessData; pm.renderingMode = RenderingMode.Forward; EditorUtility.SetDirty(pm);
        { var ro = new SerializedObject(rd); Set(ro, "m_IntermediateTextureMode", 0); ro.ApplyModifiedPropertiesWithoutUndo(); } EditorUtility.SetDirty(rd); var a = Asset($"Assets/Settings/{name}.asset", () => UniversalRenderPipelineAsset.Create(rd)); var so = new SerializedObject(a);
        { var l = so.FindProperty("m_RendererDataList"); l.arraySize = 2; l.GetArrayElementAtIndex(0).objectReferenceValue = rd; l.GetArrayElementAtIndex(1).objectReferenceValue = pm; } Set(so, "m_SoftShadowQuality", hi ? 3 : 1); Set(so, "m_SupportsHDR", true); Set(so, "m_MSAA", hi ? 4 : 2); Set(so, "m_RenderScale", 1f); Set(so, "m_MainLightShadowsSupported", true); Set(so, "m_MainLightShadowmapResolution", hi ? 4096 : 2048); Set(so, "m_ShadowDistance", hi ? 190f : 90f); Set(so, "m_ShadowCascadeCount", hi ? 4 : 2); Set(so, "m_Cascade4Split", new Vector3(.055f, .17f, .44f)); Set(so, "m_Cascade2Split", .22f); Set(so, "m_ShadowDepthBias", 1f); Set(so, "m_ShadowNormalBias", .7f); Set(so, "m_SoftShadowsSupported", true); Set(so, "m_AdditionalLightsRenderingMode", 0); Set(so, "m_AdditionalLightShadowsSupported", false); Set(so, "m_UseSRPBatcher", true); Set(so, "m_RequireDepthTexture", false); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
    }
    static void Quality(RenderPipelineAsset desk, RenderPipelineAsset phone)
    {
        GraphicsSettings.defaultRenderPipeline = desk; var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = q.FindProperty("m_QualitySettings"); l.arraySize = 2;
        for (int i = 0; i < 2; i++) { var e = l.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = i == 0 ? "Desktop" : "Phone"; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = i == 0 ? desk : phone; e.FindPropertyRelative("vSyncCount").intValue = i == 0 ? 1 : 0; e.FindPropertyRelative("anisotropicTextures").intValue = 1; e.FindPropertyRelative("lodBias").floatValue = i == 0 ? 2f : 1f; e.FindPropertyRelative("excludedTargetPlatforms").ClearArray(); }
        q.FindProperty("m_CurrentQuality").intValue = 0; var per = q.FindProperty("m_PerPlatformDefaultQuality"); per.ClearArray(); int k = 0; foreach (var (n, v) in new[] { ("Android", 1), ("iPhone", 1), ("Standalone", 0), ("WebGL", 1) }) { per.InsertArrayElementAtIndex(k); var e = per.GetArrayElementAtIndex(k++); e.FindPropertyRelative("first").stringValue = n; e.FindPropertyRelative("second").intValue = v; } q.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Panel()
    {
        string tss = "Assets/Resources/Theme.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
        var p = Asset("Assets/Resources/Panel.asset", () => ScriptableObject.CreateInstance<PanelSettings>()); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = 1; p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); EditorUtility.SetDirty(p);
    }
    static void MakeRefs()
    {
        var r = Asset("Assets/Resources/Refs.asset", () => ScriptableObject.CreateInstance<Refs>()); Shader S(string n) => AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Shaders/{n}.shader"); r.World = S("World"); r.Sky = S("Sky"); r.Sea = S("Sea"); r.Clouds = S("Clouds"); r.Fx = S("Fx"); r.Shafts = S("Shafts"); r.Surface = AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/Art/Surface.png"); r.Bump = AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/Art/Bump.png"); r.Noise = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Noise.png"); Font F(string n) => AssetDatabase.LoadAssetAtPath<Font>($"Assets/Fonts/{n}.ttf"); r.Display = F("Display"); r.Text = F("Text"); r.TextBold = F("TextBold"); r.Hand = F("Hand"); EditorUtility.SetDirty(r); if (!r.Surface || !r.Bump || !r.Noise) Debug.LogError("SETUP textures missing: run tools/bake_textures.py and tools/bake_noise.py");
    }
    static void Scene() { var t = System.Type.GetType("WYUT.Game, Assembly-CSharp"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = new GameObject("Game"); if (t != null) g.AddComponent(t); EditorSceneManager.SaveScene(s, "Assets/Scenes/Mountain.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Mountain.unity", true) }; }
    static void Player()
    {
        var v = new System.Version(Version); int code = v.Major * 10000 + v.Minor * 100 + v.Build; PlayerSettings.companyName = "Nearbycoder"; PlayerSettings.productName = "While You're Up There"; PlayerSettings.bundleVersion = Version; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = Color.black; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.gcIncremental = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.statusBarHidden = true;
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS }) PlayerSettings.SetApplicationIdentifier(t, Id); foreach (var t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS }) { PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Medium); }
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.bundleVersionCode = code; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel37; PlayerSettings.Android.compileSdkVersion = new AndroidSdkVersionFull(37); PlayerSettings.Android.autoRotationBehavior = AndroidAutoRotationBehavior.Sensor; PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.iOS.buildNumber = code.ToString(); PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad; PlayerSettings.iOS.requiresFullScreen = true; PlayerSettings.iOS.appleEnableAutomaticSigning = false; PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = false; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.initialMemorySize = 384; PlayerSettings.WebGL.maximumMemorySize = 2048; PlayerSettings.WebGL.threadsSupport = false; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.WebGL.showDiagnostics = false; PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off; PlayerSettings.WebGL.wasm2023 = true; PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); Set(ps, "activeInputHandler", 1); ps.ApplyModifiedPropertiesWithoutUndo(); EditorSettings.serializationMode = SerializationMode.ForceText;
        Texture2D Pic(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/{n}.png"); foreach (var n in new[] { "Icon", "IconFull", "IconDroid", "IconMono" }) { var ti = AssetImporter.GetAtPath($"Assets/Art/{n}.png") as TextureImporter; if (ti && (ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed)) { ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); } } var icon = Pic("Icon"); if (icon) { PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.iOS }) PlayerSettings.SetIcons(t, Enumerable.Repeat(icon, PlayerSettings.GetIconSizes(t, IconKind.Application).Length).ToArray(), IconKind.Application); foreach (var k in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android)) { var l = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, k); foreach (var i in l) if (i.maxLayerCount > 2) i.SetTextures(Pic("IconDroid"), Pic("IconDroid"), Pic("IconMono")); else if (i.maxLayerCount > 1) i.SetTextures(Pic("IconDroid"), Pic("IconDroid")); else i.SetTexture(icon); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, k, l); } }
        var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var inc = gs.FindProperty("m_AlwaysIncludedShaders"); foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" })) { var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); bool have = false; for (int i = 0; i < inc.arraySize; i++) have |= inc.GetArrayElementAtIndex(i).objectReferenceValue == s; if (!have) { inc.InsertArrayElementAtIndex(inc.arraySize); inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = s; } } gs.ApplyModifiedPropertiesWithoutUndo();
    }
}
