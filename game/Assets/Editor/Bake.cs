using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using WYUT;

/// <summary>
/// The last step for a model on its way from the workshop into the game: how much sky every corner can see is measured with rays and kept, and the whole thing is packed small.
/// tools/unity.sh Bake.Models [-names doug,car]     tools/model.sh doug   (builds, bakes and photographs)
/// </summary>
public static class Bake
{
    class Raw { public string Node, Mat; public Vector3[] P, N; public uint[] D; public int[] I; public float[] A; public Vector3[] Wp; }
    static string Src => Path.GetFullPath(Application.dataPath + "/../../build/models"); static string Dst => Application.dataPath + "/Resources/Models/";
    /// <summary>Hanging things have no ground under them; these stand on it.</summary>
    static readonly HashSet<string> Air_ = new() { "gondola", "chairlift", "hook", "dish", "bulb", "bulb_big", "phone", "doug", "gary", "pam", "ladder_base", "ladder_fly", "coaster", "letters", "window", "window_city", "crate", "torch", "shield", "lifering", "awning", "ship", "cornice", "snowball" }, Bare = new() { "letters" };

    public static void Models() { var n = Shot.Arg("-names"); foreach (var s in n != null ? n.Split(',') : Directory.GetFiles(Src, "*.bsm").Select(Path.GetFileNameWithoutExtension)) One(s); AssetDatabase.Refresh(); }
    static void One(string name)
    {
        var t0 = DateTime.Now; var b = File.ReadAllBytes(Src + "/" + name + ".bsm"); int o = 0; int U() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; } string S() { int n = U(); var s = System.Text.Encoding.ASCII.GetString(b, o, n); o += n; return s; } S(); var parts = new List<Raw>(); int np = U();
        for (int k = 0; k < np; k++)
        {
            var p = new Raw { Node = S(), Mat = S() }; int n = U(); var P = new Vector3[n]; var N = new Vector3[n]; var D = new uint[n]; for (int i = 0; i < n; i++) { float x = F(), y = F(), z = F(); P[i] = new Vector3(-x, y, z); x = F(); y = F(); z = F(); N[i] = new Vector3(-x, y, z).normalized; D[i] = (uint)U(); } n = U(); var I = new List<int>(); for (int i = 0; i < n; i += 3) { int a = U(), c = U(), d = U(); if (a == c || c == d || a == d) continue; if (Vector3.Cross(P[c] - P[a], P[d] - P[a]).sqrMagnitude < 1e-18f) continue; I.Add(a); I.Add(d); I.Add(c); }
            var map = new Dictionary<(Vector3Int, Vector3Int, uint), int>(); var keep = new List<int>(); var to = new int[P.Length]; for (int i = 0; i < I.Count; i++) { int v = I[i]; var key = (Vector3Int.RoundToInt(P[v] * 20000), Vector3Int.RoundToInt(N[v] * 100), D[v]); if (!map.TryGetValue(key, out int w)) { map[key] = w = keep.Count; keep.Add(v); } I[i] = w; }
            p.P = keep.Select(v => P[v]).ToArray(); p.N = keep.Select(v => N[v]).ToArray(); p.D = keep.Select(v => D[v]).ToArray(); p.I = I.ToArray(); p.A = new float[p.P.Length]; parts.Add(p);
        }
        if (!Bare.Contains(name)) foreach (var g in parts.GroupBy(p => p.Node)) Shade(g.ToList(), !Air_.Contains(name));
        Save(name, parts, t0); if (Far.TryGetValue(name, out float share)) Save(name + "_far", parts.Select(p => Less(p, share)).Where(p => p.I.Length > 0).ToList(), DateTime.Now);
    }
    /// <summary>These get a plainer copy of themselves for when they are far away, with about this share of the triangles.</summary>
    static readonly Dictionary<string, float> Far = new() { ["car"] = .10f, ["wagon"] = .10f, ["pickup"] = .10f, ["van"] = .10f, ["bus"] = .08f, ["duck"] = .08f, ["coaster"] = .10f, ["streetlamp"] = .15f, ["crate"] = .10f, ["chairlift"] = .15f, ["gondola"] = .15f, ["ship"] = .15f, ["gnome"] = .1f, ["gargoyle"] = .1f, ["window"] = .10f, ["window_city"] = .3f, ["door"] = .08f, ["bench"] = .1f, ["fence"] = .16f, ["bush"] = .16f, ["hedge"] = .14f, ["awning"] = .15f, ["hvac"] = .12f, ["rock0"] = .10f, ["rock1"] = .10f, ["rock2"] = .10f, ["barrel"] = .1f, ["cornice"] = .3f, ["dish"] = .1f, ["shield"] = .1f, ["torch"] = .15f, ["bin"] = .12f, ["vent"] = .12f, ["pallet"] = .3f, ["hydrant"] = .08f, ["cone"] = .12f, ["snowman"] = .06f, ["grill"] = .06f, ["mailbox"] = .1f, ["lifering"] = .1f, ["bollard"] = .1f, ["lights"] = .12f, ["tank"] = .15f, ["flamingo"] = .08f, ["container"] = .3f };
    /// <summary>Unity's own simplifier, one material at a time. Small print goes altogether.</summary>
    static Raw Less(Raw p, float share)
    {
        var none = new Raw { Node = p.Node, Mat = p.Mat, P = new Vector3[0], N = new Vector3[0], D = new uint[0], A = new float[0], I = new int[0] }; if (p.I.Length == 0) return none; var bb = new Bounds(p.P[0], Vector3.zero); foreach (var v in p.P) bb.Encapsulate(v); int tris = p.I.Length / 3; if (bb.size.magnitude < .10f || tris > 60 && bb.size.y < .14f && bb.size.magnitude < .9f && p.Mat is "black" or "white" or "cream") return none; if (tris < 40) return p;
        // corners that share a place are joined first, or nothing could be folded away; the paint goes with the first of them
        var map = new Dictionary<Vector3Int, int>(); var keep = new List<int>(); var to = new int[p.P.Length]; for (int i = 0; i < p.P.Length; i++) { var k = Vector3Int.RoundToInt(p.P[i] * 2000); if (!map.TryGetValue(k, out int w)) { map[k] = w = keep.Count; keep.Add(i); } to[i] = w; }
        var P = keep.Select(i => p.P[i]).ToArray(); var I = new List<int>(); for (int i = 0; i < p.I.Length; i += 3) { int a = to[p.I[i]], b = to[p.I[i + 1]], c = to[p.I[i + 2]]; if (a != b && b != c && a != c) { I.Add(a); I.Add(b); I.Add(c); } }
        var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = P, triangles = I.ToArray() }; m.RecalculateNormals(); MeshLodUtility.GenerateMeshLods(m, 8); int[] best = I.ToArray(); if (m.lodCount > 1) { for (int l = 0; l < m.lodCount; l++) { var r = m.GetLod(0, l); var q = new int[r.indexCount]; using var md = Mesh.AcquireReadOnlyMeshData(m); var ib = md[0].GetIndexData<uint>(); for (int i = 0; i < q.Length; i++) q[i] = (int)ib[(int)r.indexStart + i]; best = q; if (q.Length / 3 <= Mathf.Max(24, tris * share)) break; } }
        var used = best.Distinct().ToList(); var at = new Dictionary<int, int>(); for (int i = 0; i < used.Count; i++) at[used[i]] = i; var f = new Mesh { vertices = used.Select(i => P[i]).ToArray(), triangles = best.Select(i => at[i]).ToArray() }; f.RecalculateNormals(); var o = new Raw { Node = p.Node, Mat = p.Mat, P = f.vertices, N = f.normals, I = f.triangles, D = used.Select(i => p.D[keep[i]]).ToArray(), A = used.Select(i => p.A[keep[i]]).ToArray() }; UnityEngine.Object.DestroyImmediate(m); UnityEngine.Object.DestroyImmediate(f); return o;
    }
    static void Save(string name, List<Raw> parts, DateTime t0)
    {
        using var w2 = new BinaryWriter(File.Create(Dst + name + ".bytes")); void Str(string s) { var q = System.Text.Encoding.ASCII.GetBytes(s); w2.Write(q.Length); w2.Write(q); } Str("BSM3"); w2.Write(parts.Count); int tris = 0;
        foreach (var p in parts)
        {
            Str(p.Node); Str(p.Mat); w2.Write(p.P.Length); bool dyed = p.D.Any(d => d >> 24 != 0); w2.Write(dyed ? 1 : 0); var bb = new Bounds(p.P.Length > 0 ? p.P[0] : Vector3.zero, Vector3.zero); foreach (var v in p.P) bb.Encapsulate(v); var lo = bb.min; var sz = bb.size; for (int i = 0; i < 3; i++) w2.Write(lo[i]); for (int i = 0; i < 3; i++) w2.Write(sz[i]);
            foreach (var v in p.P) for (int i = 0; i < 3; i++) w2.Write((ushort)(sz[i] < 1e-9f ? 0 : Mathf.RoundToInt((v[i] - lo[i]) / sz[i] * 65535))); for (int i = 0; i < p.P.Length; i++) { for (int j = 0; j < 3; j++) w2.Write((sbyte)Mathf.RoundToInt(p.N[i][j] * 127)); w2.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(p.A[i]) * 127)); }
            if (dyed) foreach (var d in p.D) { w2.Write((byte)(d >> 16)); w2.Write((byte)(d >> 8)); w2.Write((byte)d); w2.Write((byte)(d >> 24)); } w2.Write(p.I.Length); bool wide = p.P.Length > 65535; foreach (int i in p.I) if (wide) w2.Write(i); else w2.Write((ushort)i); tris += p.I.Length / 3;
        }
        if (Shot.Arg("-list") != null) foreach (var p in parts) Debug.Log($"BUILD    {name} {p.Node} {p.Mat} {p.I.Length / 3}"); Debug.Log($"BUILD {name}: {tris} triangles, {parts.Sum(p => p.P.Length)} corners, {w2.BaseStream.Length / 1024} KB, {(DateTime.Now - t0).TotalSeconds:0.0} s");
    }
    static readonly Vector3[] Fan = Enumerable.Range(0, 64).Select(i => { float r = Mathf.Sqrt((i + .5f) / 64), a = i * 2.39996f; return new Vector3(r * Mathf.Cos(a), Mathf.Sqrt(1 - r * r), r * Mathf.Sin(a)); }).ToArray();
    static void Shade(List<Raw> parts, bool ground)
    {
        var made = new List<UnityEngine.Object>(); var bb = new Bounds(); bool first = true; foreach (var p in parts) foreach (var v in p.P) if (first) { bb = new Bounds(v, Vector3.zero); first = false; } else bb.Encapsulate(v); if (first) return; float size = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z)), reach = Mathf.Clamp(size * .5f, .04f, 1.4f), k = 1; if (size < 1) k = 1 / size;
        // everything is scaled up to about a metre, because the physics is happier there
        foreach (var p in parts) { if (p.I.Length == 0 || p.Mat is "bulbglass" or "glass") continue; var g = new GameObject("t"); var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = p.P.Select(v => v * k).ToArray(), triangles = p.I }; var c = g.AddComponent<MeshCollider>(); c.cookingOptions = MeshColliderCookingOptions.None; c.sharedMesh = m; made.Add(g); made.Add(m); }
        if (ground && bb.min.y > -.5f && bb.min.y < .1f) { var g = new GameObject("g"); g.transform.position = new Vector3(0, -.5f * k - .002f, 0); g.AddComponent<BoxCollider>().size = new Vector3(60, 1 * k, 60); made.Add(g); }
        Physics.SyncTransforms(); var qp = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, true); float L = reach * k;
        foreach (var p in parts)
        {
            // leaves cast their shadows in the dye; rays would only find each other
            if (p.Mat is "leaves" or "needles" or "fluff" or "blades" or "petal") { for (int i = 0; i < p.A.Length; i++) p.A[i] = .06f; continue; }
            int n = p.P.Length; var cm = new NativeArray<RaycastCommand>(n * 64, Allocator.TempJob); var hit = new NativeArray<RaycastHit>(n * 64, Allocator.TempJob);
            // a bar only has corners at its ends, and those are usually stuck into something; so each corner looks out from a little way along the faces it belongs to
            var mid = new Vector3[n]; var many = new int[n]; for (int i = 0; i < p.I.Length; i += 3) { var c = (p.P[p.I[i]] + p.P[p.I[i + 1]] + p.P[p.I[i + 2]]) / 3; for (int a = 0; a < 3; a++) { mid[p.I[i + a]] += c; many[p.I[i + a]]++; } }
            for (int i = 0; i < n; i++) { var nn = p.N[i]; var q = Quaternion.FromToRotation(Vector3.up, nn) * Quaternion.Euler(0, i * 137.5f % 360, 0); var from = many[i] > 0 ? Vector3.Lerp(p.P[i], mid[i] / many[i], .4f) : p.P[i]; from += nn * Mathf.Max(0, Vector3.Dot(p.P[i] - from, nn)); var at = from * k + nn * .0025f; for (int j = 0; j < 64; j++) cm[i * 64 + j] = new RaycastCommand(Physics.defaultPhysicsScene, at, q * Fan[j], qp, L); }
            RaycastCommand.ScheduleBatch(cm, hit, 512).Complete(); var bad = new bool[n]; for (int i = 0; i < n; i++) { float s = 0; int back = 0; for (int j = 0; j < 64; j++) { var h = hit[i * 64 + j]; if (h.normal == Vector3.zero) continue; float d = 1 - h.distance / L; s += d * d; if (Vector3.Dot(h.normal, cm[i * 64 + j].direction) > 0) back++; } p.A[i] = Mathf.Pow(s / 64, .8f); bad[i] = back > 26; } cm.Dispose(); hit.Dispose();
            // a corner that is buried in its neighbour says nothing about the part you can see: it takes after the corners it is joined to
            for (int pass = 0; pass < 4; pass++) { var sum = new float[n]; var cnt = new int[n]; for (int i = 0; i < p.I.Length; i += 3) for (int a = 0; a < 3; a++) { int u = p.I[i + a]; if (!bad[u]) continue; for (int c = 1; c < 3; c++) { int v = p.I[i + (a + c) % 3]; if (!bad[v]) { sum[u] += p.A[v]; cnt[u]++; } } } bool any = false; for (int i = 0; i < n; i++) if (cnt[i] > 0) { p.A[i] = Mathf.Lerp(sum[i] / cnt[i], 1, .25f); bad[i] = false; any = true; } if (!any) break; }
        }
        foreach (var x in made) UnityEngine.Object.DestroyImmediate(x);
    }

    /// <summary>Bakes the named models and takes each one's picture from several sides on a studio floor.</summary>
    public static void Turn()
    {
        Models(); Kit.Forget(); var c = Shot.Stage(out _, .12f); var m = new Material(Refs.I.World); string o = Shot.Arg("-out", "../build/shots"); var floor = new Geo(new GameObject("floor").transform, true, true); floor.Span(-60, -.2f, -60, 60, 0, 60, new Mat(Mat.Plain, 0x9A958A, .15f)); floor.Finish(m); int res = int.Parse(Shot.Arg("-res", "760")); var views = Shot.Arg("-views", "200,8 235,14 90,6 20,14").Split(' ').Select(v => Array.ConvertAll(v.Split(','), float.Parse)).ToArray(); var zoom = Shot.Arg("-zoom", ""); uint paint = Convert.ToUInt32(Shot.Arg("-paint", "B03A2E"), 16);
        foreach (var name in Shot.Arg("-names").Split(','))
        {
            if (name == "letters") continue; var root = new GameObject(name).transform; Bounds bb; if (name is "doug" or "gary" or "pam") { var rig = new Rig(root, name, m); root.rotation = Quaternion.Euler(0, float.Parse(Shot.Arg("-turn", "0")), 0); rig.Rest(); rig.Face.Now = Enum.Parse<Face.Mood>(Shot.Arg("-mood", "Calm")); UnityEngine.Random.InitState(4); for (int i = 0; i < 40; i++) rig.Face.Frame(.03f); bb = new Bounds(new Vector3(0, .93f, 0), new Vector3(.75f, 1.75f, .5f)); } else { var g = new Geo(root, true, false); g.Model(name, Vector3.zero, 0, 1, paint); g.Finish(m); bb = new Bounds(); bool f = true; foreach (var r in root.GetComponentsInChildren<Renderer>()) if (f) { bb = r.bounds; f = false; } else bb.Encapsulate(r.bounds); if (bb.min.y < -.02f && Air_.Contains(name)) { root.position = Vector3.up * -bb.min.y; bb.center -= Vector3.up * bb.min.y; } }
            var pics = new List<Texture2D>(); void Go(Bounds q, float fov) { foreach (var v in views) { var rot = Quaternion.Euler(v[1], v[0] + 180, 0); c.fieldOfView = fov; float d = q.extents.magnitude / Mathf.Tan(fov / 2 * Mathf.Deg2Rad) * 1.02f; c.nearClipPlane = Mathf.Max(.01f, d * .02f); var at = q.center - rot * Vector3.forward * d; if (at.y < .04f) at.y = .04f; c.transform.SetPositionAndRotation(at, Quaternion.LookRotation(q.center - at)); string f = $"{o}/t_{pics.Count}.png"; Shot.Snap(c, f, res, res); var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(f)); File.Delete(f); pics.Add(t); } }
            Go(bb, 26); foreach (var z in zoom.Split(' ')) { var q = z.Split(':'); if (q[0] != name || q.Length < 2) continue; if (q[1].Contains(',')) { var a = Array.ConvertAll(q[1].Split(','), float.Parse); Go(new Bounds(root.position + new Vector3(a[0], a[1], a[2]), Vector3.one * a[3]), 20); } else Go(root.GetComponentsInChildren<Renderer>().First(r => r.name == q[1]).bounds, 20); }
            int nx = Mathf.Min(4, views.Length), ny = Mathf.CeilToInt(pics.Count / (float)nx); var sheet = new Texture2D(nx * res, ny * res, TextureFormat.RGB24, false); for (int i = 0; i < pics.Count; i++) sheet.SetPixels32(i % nx * res, (ny - 1 - i / nx) * res, res, res, pics[i].GetPixels32()); File.WriteAllBytes($"{o}/m_{name}.jpg", sheet.EncodeToJPG(90)); UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }
}
