using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WYUT;

/// <summary>Pictures without a window: tools/unity.sh Shot.Models -out dir</summary>
public static class Shot
{
    public static string Arg(string n, string d = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    public static Camera Stage(out Air air, float t = .1f)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); QualitySettings.SetQualityLevel(Arg("-phone") != null ? 1 : 0); Refs.I.Bind(); var l = new GameObject("Sun").AddComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.Soft; air = new Air(l); air.Set(t); RenderSettings.skybox = new Material(Refs.I.Sky); RenderSettings.sun = l; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        var c = new GameObject("Cam").AddComponent<Camera>(); c.nearClipPlane = .08f; c.farClipPlane = 2500; c.fieldOfView = 55; c.allowHDR = true; c.clearFlags = CameraClearFlags.Skybox; var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; Look.Volume(); return c;
    }
    public static void Snap(Camera c, string file, int w = 1600, int h = 900)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else { c.targetTexture = rt; c.Render(); c.targetTexture = null; } var o = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = o; Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, file.EndsWith("jpg") ? t.EncodeToJPG(90) : t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); rt.Release(); Debug.Log("BUILD shot " + file);
    }
    public static void Models()
    {
        var c = Stage(out _, .12f); var m = new Material(Refs.I.World); var root = new GameObject("r").transform; var g = new Geo(root, true, true); g.Span(-40, -.2f, -10, 60, 0, 60, new Mat(Mat.Concrete, 0xA8A294, .2f)); string[] n = { "bulb", "bulb_big", "phone", "beer", "gnome", "flamingo", "hydrant", "mailbox", "cone", "barrel", "lawnchair", "grill", "sawhorse", "duck", "gargoyle", "hook", "dish", "coaster", "chairlift", "gondola", "rock0", "rock1", "rock2" };
        float x = -7; int row = 0; foreach (var s in n) { float k = s.StartsWith("bulb") ? 5 : s is "phone" or "beer" ? 4 : 1, up = s == "gondola" ? 2.3f : s == "chairlift" ? 2.2f : s == "hook" ? 1.6f : s == "dish" ? 1.1f : s == "phone" ? .35f : s.StartsWith("bulb") ? .25f : 0; g.Model(s, new Vector3(x, up, 1.5f + row * 3), 200, k, 0xD0402A); x += k > 1 ? 1 : 2; if (x > 7) { x = -7; row++; } }
        x = -9; foreach (var s in new[] { "car", "van", "bus", "container", "oak", "pine", "pine_snow", "streetlamp" }) { g.Model(s, new Vector3(x, 0, 18), s == "container" ? 20 : 210, 1, s == "bus" ? 0xE8A020u : s == "container" ? 0x2C7A8Cu : 0xB03A2Eu); x += s is "bus" or "container" ? 6 : 4; } g.Finish(m); string o = Arg("-out", "../build/shots");
        c.transform.SetPositionAndRotation(new Vector3(0, 4.2f, -6.5f), Quaternion.Euler(22, 0, 0)); Snap(c, o + "/models1.jpg"); c.transform.SetPositionAndRotation(new Vector3(3, 6, 1.5f), Quaternion.Euler(16, 0, 0)); c.fieldOfView = 70; Snap(c, o + "/models2.jpg");
        c.fieldOfView = 30; for (int i = 0; i < 3; i++) { var w = new[] { "doug", "gary", "pam" }[i]; var r = new GameObject(w).transform; r.position = new Vector3(-1.2f + i * 1.2f, 0, -8); var rig = new Rig(r, w, m); rig.Rest(); } c.transform.SetPositionAndRotation(new Vector3(0, 1.35f, -13f), Quaternion.Euler(3, 0, 0)); foreach (Transform t in root.parent == null ? new Transform[0] : new Transform[0]) { } GameObject.Find("doug").transform.rotation = Quaternion.Euler(0, 205, 0); GameObject.Find("gary").transform.rotation = Quaternion.Euler(0, 180, 0); GameObject.Find("pam").transform.rotation = Quaternion.Euler(0, 160, 0); Snap(c, o + "/people.jpg"); c.fieldOfView = 9; c.transform.position = new Vector3(-1.2f, 1.62f, -12f); c.transform.rotation = Quaternion.identity; Snap(c, o + "/doug.jpg", 1000, 1000);
    }

    /// <summary>tools/shot.sh name=x,y,z,yaw,pitch[,fov[,evening[,clock]]] ...</summary>
    public static void Place()
    {
        Kit.Tally = new(); var c = Stage(out var air, .05f); var root = new GameObject("World").transform; var w = new World(root, true); var mir = new Mirror(Arg("-phone") != null); { var top = new System.Collections.Generic.List<string>(); foreach (var k in Kit.Tally) if (k.Value > 9000) top.Add($"{k.Value / 1000,6}k {k.Key}"); top.Sort(); top.Reverse(); Debug.Log("BUILD tally " + string.Join(",", top)); Kit.Tally = null; } var s = new Sim(root) { WaterY = 0 }; w.Attach(s); s.Movers.AddRange(w.Movers); string o = Arg("-out", "../build/shots"); var lad = Kit.Spawn("ladder_base", s.Lad.T, w.People); var fly = Kit.Spawn("ladder_fly", s.Lad.Fly, w.People); fly.transform.localPosition = new Vector3(0, 0, .055f); s.Lad.Teleport(new Vector3(-6.6f, 2.8f, -59.8f), Quaternion.Euler(90, 0, 0)); int tris = 0; foreach (var f in root.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh) tris += (int)(f.sharedMesh.GetIndexCount(0) / 3); Debug.Log($"BUILD world has {tris} triangles in {root.GetComponentsInChildren<MeshRenderer>().Length} meshes");
        foreach (var a in Arg("-views").Split(' ')) { var q = a.Split('='); var v = Array.ConvertAll(q[1].Split(','), float.Parse); c.fieldOfView = v.Length > 5 ? v[5] : 62; air.Set(v.Length > 6 ? v[6] : Mathf.Clamp01((v[1] - 5) / 200)); double t = v.Length > 7 ? v[7] : 3; foreach (var m in w.Movers) { var (p, r) = m.Path(t); m.Rb.transform.SetPositionAndRotation(p, r); if (m.View) m.View.SetPositionAndRotation(p, r); } c.transform.SetPositionAndRotation(new Vector3(v[0], v[1], v[2]), Quaternion.Euler(-v[4], v[3], 0)); mir.Frame(c, w.Waters, 1600, 900, true); Snap(c, o + "/" + q[0] + ".jpg"); } mir.Dispose(); s.Dispose();
    }
}
