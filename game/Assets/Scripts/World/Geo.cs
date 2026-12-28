using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WYUT
{
    /// <summary>Triangles being collected, all in the one vertex format the game has: position, normal, colour, surface.</summary>
    public class Buf
    {
        public struct Vert { public Vector3 P; public Color32 N; public Color32 C; public Color32 M; }
        public Vert[] V = new Vert[1024]; public int NV; public int[] T = new int[3072]; public int NT;
        static readonly VertexAttributeDescriptor[] Fmt = { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4) };
        public static Color32 Pack(Vector3 n) => new((byte)(sbyte)Mathf.RoundToInt(n.x * 127), (byte)(sbyte)Mathf.RoundToInt(n.y * 127), (byte)(sbyte)Mathf.RoundToInt(n.z * 127), 0);
        public int Add(Vector3 p, Vector3 n, in Mat m) { if (NV == V.Length) Array.Resize(ref V, NV * 2); V[NV] = new Vert { P = p, N = Pack(n), C = m.C, M = m.M }; return NV++; }
        /// <summary>The same, with how shut in the corner is (0 open .. 127 dark) riding along in the spare byte of the normal.</summary>
        public int Add(Vector3 p, Vector3 n, in Mat m, byte shade) { int i = Add(p, n, m); V[i].N.a = shade; return i; }
        public void Tri(int a, int b, int c) { if (NT + 3 > T.Length) Array.Resize(ref T, T.Length * 2); T[NT++] = a; T[NT++] = b; T[NT++] = c; }
        public Mesh Make(string name, bool keep = false)
        {
            var m = new Mesh { name = name, indexFormat = NV > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertexBufferParams(NV, Fmt); m.SetVertexBufferData(V, 0, 0, NV); m.SetTriangles(T, 0, NT, 0, false); m.RecalculateBounds(); m.UploadMeshData(!keep); return m;
        }
    }
    /// <summary>A model out of the Bloodshot workshop.</summary>
    public class Kit
    {
        public class Part { public string Node, Mat; public Vector3[] P, N; public byte[] Shade; public Color32[] Dye; public int[] I; }
        static readonly Dictionary<string, List<Part>> all = new(); static readonly Dictionary<string, Mesh> meshes = new();
        public static bool Has(string name, string node) { foreach (var p in Load(name)) if (p.Node == node) return true; return false; }
        public static void Forget() { all.Clear(); meshes.Clear(); }
        /// <summary>Packed by Editor/Bake.cs: corners on a 16-bit grid inside the part's own box, the baked shading, and the dye if there is any.</summary>
        public static List<Part> Load(string name)
        {
            if (all.TryGetValue(name, out var l)) return l; l = new List<Part>(); all[name] = l; var ta = Resources.Load<TextAsset>("Models/" + name); if (!ta) { Debug.LogError("no model " + name); return l; } var b = ta.bytes; int o = 0; int U() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; } int H() { int v = b[o] | b[o + 1] << 8; o += 2; return v; } string S() { int n = U(); var s = System.Text.Encoding.ASCII.GetString(b, o, n); o += n; return s; } S(); int parts = U();
            for (int k = 0; k < parts; k++)
            {
                var p = new Part { Node = S(), Mat = S() }; int n = U(); bool dyed = U() != 0; var lo = new Vector3(F(), F(), F()); var sz = new Vector3(F(), F(), F()) / 65535f; p.P = new Vector3[n]; p.N = new Vector3[n]; p.Shade = new byte[n]; for (int i = 0; i < n; i++) p.P[i] = new Vector3(lo.x + H() * sz.x, lo.y + H() * sz.y, lo.z + H() * sz.z); for (int i = 0; i < n; i++) { p.N[i] = new Vector3((sbyte)b[o] / 127f, (sbyte)b[o + 1] / 127f, (sbyte)b[o + 2] / 127f); p.Shade[i] = b[o + 3]; o += 4; }
                if (dyed) { p.Dye = new Color32[n]; for (int i = 0; i < n; i++) { p.Dye[i] = new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]); o += 4; } } n = U(); p.I = new int[n]; bool wide = p.P.Length > 65535; for (int i = 0; i < n; i++) p.I[i] = wide ? U() : H(); l.Add(p);
            }
            Resources.UnloadAsset(ta); return l;
        }
        static Mat Dyed(in Mat m, Color32 d) { if (d.a == 0) return m; var c = Color32.Lerp(new Color32(m.C.r, m.C.g, m.C.b, 255), new Color32(d.r, d.g, d.b, 255), d.a / 255f); return m.Tint(c); }
        /// <summary>One mesh of the whole model, or of one node of it, with the paint already on.</summary>
        public static Mesh Mesh(string name, string node = null, uint paint = 0, Func<Vector3, string, Mat, Mat> dye = null)
        {
            string key = name + "/" + node + "/" + paint; if (meshes.TryGetValue(key, out var m) && m) return m; var b = new Buf(); Pour(b, name, node, Matrix4x4.identity, paint, dye); return meshes[key] = b.Make(key);
        }
        public static void Pour(Buf b, string name, string node, Matrix4x4 x, uint paint, Func<Vector3, string, Mat, Mat> dye = null)
        {
            bool flip = x.determinant < 0; foreach (var p in Load(name)) { if (node != null && p.Node != node) continue; if (Tally != null) Tally[name] = (Tally.TryGetValue(name, out var tl) ? tl : 0) + p.I.Length / 3; var mt = Mat.By.TryGetValue(p.Mat, out var q) ? q : Mat.By["pink"]; if (p.Mat.StartsWith("paint") && paint != 0 || p.Mat == "petal" && paint != 0 && name == "flowers") mt = mt.Tint(Mat.Rgb(paint)); int o = b.NV; for (int i = 0; i < p.P.Length; i++) { var m = p.Dye != null ? Dyed(mt, p.Dye[i]) : mt; b.Add(x.MultiplyPoint3x4(p.P[i]), x.MultiplyVector(p.N[i]).normalized, dye != null ? dye(p.P[i], p.Mat, m) : m, p.Shade[i]); } for (int i = 0; i < p.I.Length; i += 3) b.Tri(o + p.I[i], o + p.I[i + (flip ? 2 : 1)], o + p.I[i + (flip ? 1 : 2)]); }
        }
        /// <summary>Which model costs how many triangles, when somebody wants to know.</summary>
        public static Dictionary<string, int> Tally;
        static Dictionary<int, (string node, float w)> type;
        /// <summary>Raised lettering: centred on p, h tall, facing q's forward.</summary>
        public static float Write(Buf b, string s, Matrix4x4 x, Mat m)
        {
            if (type == null) { type = new(); foreach (var p in Load("letters")) { var a = p.Node.Split(':'); type[int.Parse(a[0])] = (p.Node, float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture)); } } float w = 0; foreach (char c in s) w += type.TryGetValue(c, out var g) ? g.w : .34f; float at = w / 2;
            foreach (char c in s) { if (!type.TryGetValue(c, out var g)) { at -= .34f; continue; } foreach (var p in Load("letters")) if (p.Node == g.node) { int o = b.NV; for (int i = 0; i < p.P.Length; i++) b.Add(x.MultiplyPoint3x4(p.P[i] + new Vector3(at, -.5f, 0)), x.MultiplyVector(p.N[i]).normalized, m); for (int i = 0; i < p.I.Length; i += 3) b.Tri(o + p.I[i], o + p.I[i + 1], o + p.I[i + 2]); } at -= g.w; } return w;
        }
        public static GameObject Spawn(string name, Transform parent, Material mat, uint paint = 0, string node = null) { var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = Mesh(name, node, paint); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return g; }
    }
    /// <summary>How it feels underfoot.</summary>
    public static class Phys
    {
        static readonly Dictionary<string, PhysicsMaterial> all = new();
        public static PhysicsMaterial Get(string n) { if (all.TryGetValue(n, out var m) && m) return m; float mu = n switch { "ice" => .035f, "slide" => .02f, "snow" => .5f, "metal" => .52f, "wood" => .66f, "rail" => .45f, "tarp" => .4f, "slope" => .16f, _ => .72f }; m = new PhysicsMaterial(n) { dynamicFriction = mu, staticFriction = mu * 1.1f, bounciness = 0, frictionCombine = n is "ice" or "slide" or "slope" ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average }; return all[n] = m; }
        /// <summary>Which sound it makes when something metal meets it: the pattern decides.</summary>
        public static string For(Mat m) => m.M.r switch { Mat.Grass or Mat.Dirt or Mat.Leaf => "grass", Mat.Wood or Mat.Bark or Mat.GrainX or Mat.GrainY or Mat.GrainZ => "wood", Mat.Iron or Mat.Rust => "metal", Mat.Snow => "snow", _ => m.M.a > 128 ? "metal" : "stone" };
    }
    /// <summary>
    /// The builder. Everything in the world that was not modelled in the workshop is put together from these few shapes, with the picture and the collider made
    /// in the same call so they cannot disagree. Static things are gathered into blocks of forty metres; moving things get a Geo of their own.
    /// </summary>
    public class Geo
    {
        public readonly Transform Root; public readonly bool Show, Static; readonly Dictionary<long, Buf> cells = new(), fine = new(), plain = new(); Transform cols; public int Layer; const float Cell = 40; public Matrix4x4 X = Matrix4x4.identity; public static int Boxes;
        /// <summary>Small things that stop being drawn from far away.</summary>
        public bool Small;
        /// <summary>The pictures go under root, the colliders under solid (or root as well).</summary>
        public Geo(Transform root, bool show, bool isStatic, int layer = Lay.World, Transform solid = null) { Root = root; Show = show; Static = isStatic; Layer = layer; cols = solid ? solid : root; }
        /// <summary>Models with a plainer copy of themselves that stand still are gathered twice: as they are, and for the far side of the valley. These two are swapped a block at a time.</summary>
        static readonly HashSet<string> pair = new() { "window", "window_city", "door", "bench", "fence", "bush", "hedge", "awning", "hvac", "rock0", "rock1", "rock2", "barrel", "cornice", "dish", "shield", "torch", "bin", "vent", "pallet", "hydrant", "cone", "snowman", "grill", "mailbox", "lifering", "bollard", "lights", "flamingo" }; static readonly HashSet<string> tiny = new() { "flowers", "tuft" };
        Buf In(Dictionary<long, Buf> d, Vector3 p) { p = X.MultiplyPoint3x4(p); const float C = 20; long k = ((long)Mathf.FloorToInt(p.x / C) + 500) * 4000000 + ((long)Mathf.FloorToInt(p.y / C) + 500) * 2000 + Mathf.FloorToInt(p.z / C) + 500; if (!d.TryGetValue(k, out var b)) d[k] = b = new Buf(); return b; }
        Buf At(Vector3 p) { p = X.MultiplyPoint3x4(p); long k = Static ? ((long)Mathf.FloorToInt(p.x / Cell) + 500) * 4000000 + ((long)Mathf.FloorToInt(p.y / Cell) + 500) * 2000 * 2 + (Mathf.FloorToInt(p.z / Cell) + 500) * 2 + (Small ? 1 : 0) : Small ? 1 : 0; if (!cells.TryGetValue(k, out var b)) cells[k] = b = new Buf(); return b; }
        public Buf Raw(Vector3 p) => At(p);
        static readonly Vector3[] Ax = { Vector3.right, Vector3.up, Vector3.forward };
        /// <summary>A box with softened edges.</summary>
        public Collider Box(Vector3 c, Vector3 s, Mat m, Quaternion? rot = null, float bevel = .025f, bool solid = true, string feel = null, bool draw = true)
        {
            Boxes++; var q = rot ?? Quaternion.identity; if (Show && draw) Chamfer(At(c), X * Matrix4x4.TRS(c, q, Vector3.one), s / 2, Mathf.Min(bevel, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .3f), m);
            if (!solid) return null; var g = Holder(c, q); var b = g.AddComponent<BoxCollider>(); b.size = s; b.sharedMaterial = Phys.Get(feel ?? Phys.For(m)); return b;
        }
        /// <summary>The same, by its corners.</summary>
        public Collider Span(float x0, float y0, float z0, float x1, float y1, float z1, Mat m, float bevel = .025f, bool solid = true, string feel = null, bool draw = true) => Box(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), m, null, bevel, solid, feel, draw);
        /// <summary>A beam from here to there.</summary>
        public Collider Beam(Vector3 a, Vector3 b, float w, float h, Mat m, bool solid = true, string feel = null, bool draw = true) { var d = b - a; if (d.sqrMagnitude < 1e-6f) return null; return Box((a + b) / 2, new Vector3(w, h, d.magnitude), m, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .99f ? Vector3.forward : Vector3.up), .015f, solid, feel, draw); }
        GameObject Holder(Vector3 c, Quaternion q) { var g = new GameObject("c") { layer = Layer }; g.transform.SetParent(cols, false); if (X.isIdentity) g.transform.SetLocalPositionAndRotation(c, q); else g.transform.SetLocalPositionAndRotation(X.MultiplyPoint3x4(c), X.rotation * q); return g; }
        static void Chamfer(Buf b, Matrix4x4 x, Vector3 h, float r, Mat m)
        {
            int o = b.NV; for (int f = 0; f < 6; f++) { int a = f >> 1, s = (f & 1) * 2 - 1, u = (a + 1) % 3, w = (a + 2) % 3; var n = x.MultiplyVector(Ax[a] * s); for (int k = 0; k < 4; k++) { var p = Vector3.zero; p[a] = s * h[a]; p[u] = ((k & 1) * 2 - 1) * (h[u] - r); p[w] = ((k >> 1) * 2 - 1) * (h[w] - r); b.Add(x.MultiplyPoint3x4(p), n, m); } int q = o + f * 4; if (s > 0) { b.Tri(q, q + 1, q + 3); b.Tri(q, q + 3, q + 2); } else { b.Tri(q, q + 3, q + 1); b.Tri(q, q + 2, q + 3); } }
            if (r <= .001f) return; int F(int a, int s) => o + (a * 2 + (s > 0 ? 1 : 0)) * 4; int Vx(int a, int sa, int su, int sw) => F(a, sa) + (su > 0 ? 1 : 0) + (sw > 0 ? 2 : 0);
            for (int a = 0; a < 3; a++) { int u = (a + 1) % 3; for (int k = 0; k < 4; k++) { int sa = (k & 1) * 2 - 1, su = (k >> 1) * 2 - 1; int p0 = Vx(a, sa, su, -1), p1 = Vx(a, sa, su, 1), q0 = Vx(u, su, -1, sa), q1 = Vx(u, su, 1, sa); if (sa * su > 0) { b.Tri(p0, q0, q1); b.Tri(p0, q1, p1); } else { b.Tri(p0, q1, q0); b.Tri(p0, p1, q1); } } }
            for (int k = 0; k < 8; k++) { int sx = (k & 1) * 2 - 1, sy = (k >> 1 & 1) * 2 - 1, sz = (k >> 2) * 2 - 1; int a = Vx(0, sx, sy, sz), c = Vx(1, sy, sz, sx), d = Vx(2, sz, sx, sy); if (sx * sy * sz > 0) b.Tri(a, c, d); else b.Tri(a, d, c); }
        }
        /// <summary>A round bar, pipe, trunk or tower between two points.</summary>
        public Collider Rod(Vector3 a, Vector3 b, float r0, Mat m, float r1 = -1, int n = 10, bool solid = true, string feel = null, bool caps = true, bool draw = true)
        {
            if (r1 < 0) r1 = r0; var d = b - a; float len = d.magnitude; if (len < 1e-4f) return null; var q = Quaternion.FromToRotation(Vector3.up, d / len);
            if (Show && draw) { var bf = At((a + b) / 2); int o = bf.NV; float sl = (r0 - r1) / len; for (int i = 0; i <= n; i++) { float t = i * Mathf.PI * 2 / n; var u = q * new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)); var nn = X.MultiplyVector((u + d / len * sl).normalized); bf.Add(X.MultiplyPoint3x4(a + u * r0), nn, m); bf.Add(X.MultiplyPoint3x4(b + u * r1), nn, m); } for (int i = 0; i < n; i++) { int k = o + i * 2; bf.Tri(k, k + 1, k + 3); bf.Tri(k, k + 3, k + 2); }
                if (caps) for (int e = 0; e < 2; e++) { float r = e == 0 ? r0 : r1; if (r < .01f) continue; var c = e == 0 ? a : b; var nn = X.MultiplyVector(d / len * (e * 2 - 1)); int z = bf.Add(X.MultiplyPoint3x4(c), nn, m); for (int i = 0; i <= n; i++) { float t = i * Mathf.PI * 2 / n; bf.Add(X.MultiplyPoint3x4(c + q * new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * r), nn, m); } for (int i = 0; i < n; i++) if (e == 1) bf.Tri(z, z + i + 2, z + i + 1); else bf.Tri(z, z + i + 1, z + i + 2); } }
            if (!solid) return null; var g = Holder((a + b) / 2, q); if (Mathf.Max(r0, r1) < .5f) { var cc = g.AddComponent<CapsuleCollider>(); cc.radius = Mathf.Max(r0, r1); cc.height = len; cc.sharedMaterial = Phys.Get(feel ?? Phys.For(m)); return cc; }
            var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = Drum(r0, r1, len, Mathf.Max(n, 12)); mc.convex = true; mc.sharedMaterial = Phys.Get(feel ?? Phys.For(m)); return mc;
        }
        static Mesh Drum(float r0, float r1, float len, int n) { var v = new Vector3[n * 2]; var t = new List<int>(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v[i] = new Vector3(Mathf.Cos(a) * r0, -len / 2, Mathf.Sin(a) * r0); v[i + n] = new Vector3(Mathf.Cos(a) * r1, len / 2, Mathf.Sin(a) * r1); int j = (i + 1) % n; t.AddRange(new[] { i, i + n, j, j, i + n, j + n }); } return new Mesh { vertices = v, triangles = t.ToArray() }; }
        /// <summary>A lattice girder: four corner bars and the zigzag between them. What you bump into is the whole box.</summary>
        public void Truss(Vector3 a, Vector3 b, float w, float h, Mat m, float bar = .1f)
        {
            Beam(a, b, w, h, m, true, "metal", false); if (!Show) return; var d = b - a; float L = d.magnitude; var q = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .99f ? Vector3.forward : Vector3.up); Vector3 At_(float x, float y, float t) => a + q * new Vector3(x * (w - bar) / 2, y * (h - bar) / 2, t); int n = Mathf.Max(2, Mathf.RoundToInt(L / Mathf.Max(w, h) / 1.1f)); foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) Beam(At_(x, y, 0), At_(x, y, L), bar, bar, m, false);
            for (int i = 0; i < n; i++) { float t0 = L * i / n, t1 = L * (i + 1) / n; int s = i % 2 * 2 - 1; foreach (int e in new[] { -1, 1 }) { Beam(At_(e, -s, t0), At_(e, s, t1), bar * .6f, bar * .6f, m, false); Beam(At_(-s, e, t0), At_(s, e, t1), bar * .6f, bar * .6f, m, false); } } foreach (float t in new[] { bar / 2, L - bar / 2 }) { foreach (int e in new[] { -1, 1 }) { Beam(At_(-1, e, t), At_(1, e, t), bar, bar, m, false); Beam(At_(e, -1, t), At_(e, 1, t), bar, bar, m, false); } }
        }
        void Pairs(Material m, bool shadows)
        {
            foreach (var (k, b) in fine)
            {
                var g = new GameObject("fine") { layer = Layer }; g.transform.SetParent(Root, false); Renderer One(Buf u) { if (u == null || u.NT == 0) return null; var o = new GameObject("detail") { layer = Layer }; o.transform.SetParent(g.transform, false); o.AddComponent<MeshFilter>().sharedMesh = u.Make("detail"); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r; }
                var near = One(b); var far = One(plain.TryGetValue(k, out var pb) ? pb : null); if (!near) continue; var lod = g.AddComponent<LODGroup>(); var c = near.bounds; lod.localReferencePoint = c.center; lod.size = 20; // about forty-five metres, whatever is in the block
                lod.SetLODs(far ? new[] { new LOD(.35f, new[] { near }), new LOD(.004f, new[] { far }) } : new[] { new LOD(.30f, new[] { near }) });
            }
            fine.Clear(); plain.Clear();
        }
        /// <summary>One flat triangle or quad, seen from the side its corners turn clockwise on.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Mat m, bool both = false) { if (!Show) return; var bf = At((a + c) / 2); var n = X.MultiplyVector(Vector3.Cross(b - a, c - a).normalized); int o = bf.NV; bf.Add(X.MultiplyPoint3x4(a), n, m); bf.Add(X.MultiplyPoint3x4(b), n, m); bf.Add(X.MultiplyPoint3x4(c), n, m); bf.Add(X.MultiplyPoint3x4(d), n, m); bf.Tri(o, o + 1, o + 2); bf.Tri(o, o + 2, o + 3); if (both) Quad(d, c, b, a, m); }
        /// <summary>A solid from a flat outline (clockwise from above), pushed up from y0 to y1. Roof gables, rocks, slabs that are not square.</summary>
        public Collider Prism(Vector2[] p, float y0, float y1, Mat side, Mat top, bool solid = true, string feel = null, float taper = 1, bool draw = true)
        {
            int n = p.Length; var mid = Vector2.zero; foreach (var q in p) mid += q / n; Vector3 Lo(int i) => new(p[i % n].x, y0, p[i % n].y); Vector3 Hi(int i) { var q = mid + (p[i % n] - mid) * taper; return new Vector3(q.x, y1, q.y); }
            if (Show && draw) { for (int i = 0; i < n; i++) Quad(Lo(i), Lo(i + 1), Hi(i + 1), Hi(i), side); for (int i = 1; i < n - 1; i++) Quad(Hi(0), Hi(i), Hi(i + 1), Hi(i + 1), top); }
            if (!solid) return null; var v = new Vector3[n * 2]; for (int i = 0; i < n; i++) { v[i] = Lo(i) - Lo(0); v[i + n] = Hi(i) - Lo(0); } var t = new List<int>(); for (int i = 0; i < n; i++) { int j = (i + 1) % n; t.AddRange(new[] { i, i + n, j, j, i + n, j + n }); } for (int i = 1; i < n - 1; i++) t.AddRange(new[] { n, n + i, n + i + 1 }); var g = Holder(Lo(0), Quaternion.identity); var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = new Mesh { vertices = v, triangles = t.ToArray() }; mc.convex = true; mc.sharedMaterial = Phys.Get(feel ?? Phys.For(top)); return mc;
        }
        /// <summary>What you bump into, for models whose own outline would be a lie: the arm of a lamp post is not a wall. Centre and size, in metres.</summary>
        static readonly Dictionary<string, (Vector3 c, Vector3 s)[]> hulls = new()
        {
            ["car"] = B((0, .55f, 0, 1.78f, .82f, 4.36f), (0, 1.10f, -.35f, 1.40f, .62f, 2.5f)), ["wagon"] = B((0, .55f, 0, 1.78f, .82f, 4.36f), (0, 1.14f, -.75f, 1.42f, .68f, 2.9f)), ["pickup"] = B((0, .62f, 0, 1.9f, .9f, 4.86f), (0, 1.32f, .1f, 1.5f, .76f, 1.7f)), ["van"] = B((0, 1.22f, -.25f, 2.05f, 2.1f, 5.0f), (0, .72f, 2.2f, 1.9f, 1.0f, 1.2f)), ["bus"] = B((0, 1.65f, 0, 2.5f, 2.9f, 10.8f)),
            ["streetlamp"] = B((0, 2.6f, 0, .16f, 5.2f, .16f), (0, .3f, 0, .34f, .6f, .34f)), ["lights"] = B((0, 2.5f, 0, .16f, 5.0f, .16f), (0, .3f, 0, .34f, .6f, .34f), (-2.75f, 4.25f, 0, .34f, .94f, .24f), (0, 2.75f, .17f, .34f, .94f, .24f)), ["mailbox"] = B((0, .5f, 0, .1f, 1.0f, .1f), (0, 1.17f, .05f, .22f, .34f, .5f)), ["bollard"] = B((0, .28f, 0, .42f, .56f, .42f)), ["bin"] = B((0, .5f, 0, .56f, 1.0f, .56f)), ["bench"] = B((0, .23f, 0, 1.8f, .46f, .5f), (0, .68f, -.24f, 1.8f, .4f, .1f)), ["snowman"] = B((0, .45f, 0, .9f, .9f, .9f), (0, 1.3f, 0, .6f, 1.1f, .6f)),
            ["barrel"] = B((0, .46f, 0, .68f, .92f, .68f)), ["hvac"] = B((0, .55f, 0, 1.4f, 1.1f, 1.4f)), ["vent"] = B((0, .36f, 0, .42f, .72f, .42f)), ["lifering"] = B(),
        };
        static (Vector3, Vector3)[] B(params (float x, float y, float z, float w, float h, float d)[] b) { var r = new (Vector3, Vector3)[b.Length]; for (int i = 0; i < b.Length; i++) r[i] = (new Vector3(b[i].x, b[i].y, b[i].z), new Vector3(b[i].w, b[i].h, b[i].d)); return r; }
        /// <summary>A model from the workshop, poured into the world.</summary>
        public void Model(string name, Vector3 p, float yaw = 0, float scale = 1, uint paint = 0, bool solid = false, string node = null) => Model(name, p, Quaternion.Euler(0, yaw, 0), Vector3.one * scale, paint, solid, node);
        public void Model(string name, Vector3 p, Quaternion q, Vector3 scale, uint paint = 0, bool solid = false, string node = null, Func<Vector3, string, Mat, Mat> dye = null)
        {
            if (node == null && dye == null && twins.Contains(name)) { Lod(name, p, q, scale, scale.x < .4f ? .9f : name == "ship" ? .5f : .16f, null, paint, solid); return; }
            if (Show) { var mx = X * Matrix4x4.TRS(p, q, scale); if (Static && node == null && dye == null && (pair.Contains(name) || tiny.Contains(name))) { Kit.Pour(In(fine, p), name, null, mx, paint); if (!tiny.Contains(name)) Kit.Pour(In(plain, p), name + "_far", null, mx, paint); } else Kit.Pour(At(p), name, node, mx, paint, dye); } if (solid) Hull(name, p, q, scale, node);
        }
        /// <summary>Models that come with a plainer copy of themselves.</summary>
        static readonly HashSet<string> twins = new() { "car", "wagon", "pickup", "van", "bus", "duck", "coaster", "streetlamp", "crate", "chairlift", "gondola", "ship", "gnome", "gargoyle" }; readonly List<MeshRenderer> late = new();
        public void Hull(string name, Vector3 p, Quaternion q, Vector3 scale, string node = null)
        {
            var feel = Phys.Get(name is "bench" or "barrel" or "crate" or "pallet" or "sawhorse" ? "wood" : name == "snowman" ? "snow" : "metal"); var g = Holder(p, q); void Put(Vector3 c, Vector3 s) { var h = g.AddComponent<BoxCollider>(); h.center = Vector3.Scale(c, scale); h.size = Vector3.Scale(s, scale); h.sharedMaterial = feel; }
            if (hulls.TryGetValue(name, out var hs)) { foreach (var (c, s) in hs) Put(c, s); return; } var b = new Bounds(); bool first = true; foreach (var k in Kit.Load(name)) if (node == null || k.Node == node) foreach (var v in k.P) if (first) { b = new Bounds(v, Vector3.zero); first = false; } else b.Encapsulate(v); Put(b.center, b.size);
        }
        /// <summary>A model on an object of its own, that swaps itself for a plainer one when it is far away. For the big ones there are many of.</summary>
        public void Lod(string name, Vector3 p, Quaternion q, Vector3 scale, float at, Material m, uint paint = 0, bool solid = false)
        {
            if (solid) Hull(name, p, q, scale); if (!Show) return; var g = new GameObject(name) { layer = Layer }; g.transform.SetParent(Root, false); g.transform.SetLocalPositionAndRotation(X.MultiplyPoint3x4(p), X.rotation * q); g.transform.localScale = scale; Renderer One(string n) { var o = Kit.Spawn(n, g.transform, m, paint); o.layer = Layer; var r = o.GetComponent<MeshRenderer>(); if (!m) late.Add(r); r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r; }
            var l = g.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(at, new[] { One(name) }), new LOD(.004f, new[] { One(name + "_far") }) }); l.RecalculateBounds();
        }
        /// <summary>Raised letters h tall, centred on p and read from the side they face. Returns how wide the words came out.</summary>
        public float Text(string s, Vector3 p, Vector3 facing, float h, Mat m, float deep = .5f) { if (!Show) return 0; return Kit.Write(At(p), s, X * Matrix4x4.TRS(p, Quaternion.LookRotation(facing), new Vector3(h, h, h * deep)), m) * h; }
        public float Text(string s, Vector3 p, Quaternion q, float h, Mat m, float deep = .5f) { if (!Show) return 0; return Kit.Write(At(p), s, X * Matrix4x4.TRS(p, q, new Vector3(h, h, h * deep)), m) * h; }
        public void Finish(Material m, bool shadows = true)
        {
            foreach (var r in late) r.sharedMaterial = m; late.Clear(); if (!Show) return; Pairs(m, shadows); foreach (var (k, b) in cells) { if (b.NT == 0) continue; var g = new GameObject(Static ? "block" : "shape") { layer = Layer }; g.transform.SetParent(Root, false); g.AddComponent<MeshFilter>().sharedMesh = b.Make("geo"); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; bool small = (k & 1) == 1; if (small) { var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.16f, new Renderer[] { r }) }); lod.RecalculateBounds(); } } cells.Clear();
        }
    }
}
