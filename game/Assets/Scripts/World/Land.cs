using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    public partial class World
    {
        // Height by how far in you are. The contour lines bend round the mountain, so the cliffs do too: there is no strolling round the back.
        static readonly Vector2[] Prof = { new(-400, -14), new(-128, -9), new(-112, .2f), new(-100, 2), new(-20, 2), new(-15.5f, 13.6f), new(31, 13.6f), new(36, 33.7f), new(77, 33.7f), new(82, 57.7f), new(127, 57.7f), new(132, 85.7f), new(177, 85.7f), new(182, 107.7f), new(226, 107.7f), new(231, 135.7f), new(241, 135.7f), new(246, 139), new(251.5f, 139), new(254, 143.2f), new(257, 143.4f), new(259.5f, 147.6f), new(264, 147.6f), new(266, 152), new(269.5f, 152), new(271.5f, 156.6f), new(275.5f, 156.8f), new(277, 161), new(280.5f, 161), new(282.5f, 165.4f), new(286, 165.6f), new(289, 169.7f), new(300, 169.8f) };
        public const float SeaY = 0;
        static float Prf(float z) { for (int i = 1; i < Prof.Length; i++) if (z < Prof[i].x) { var a = Prof[i - 1]; var b = Prof[i]; return Mathf.Lerp(a.y, b.y, (z - a.x) / (b.x - a.x)); } return Prof[^1].y; }
        static float Nz(float x, float z) => Mathf.PerlinNoise(x + 113.7f, z + 57.3f) * 2 - 1;
        public static float Ground(float x, float z)
        {
            float ax = Mathf.Abs(x), wild = Mathf.SmoothStep(0, 1, (ax - 46) / 30), ze = Mathf.Min(z, 606 - z) - Mathf.Max(0, ax - 58) * 1.45f - Mathf.Max(0, ax - 120) * .8f; ze += (1 - wild) * (Nz(x * .11f, z * .05f) * 1.5f + Nz(x * .34f, z * .2f) * .7f) * Mathf.InverseLerp(-30, -18, z) * (z > 236 ? .22f : 1); ze += wild * (Nz(x * .028f, z * .028f) * 16 + Nz(x * .09f, z * .09f) * 4); float h = Prf(ze); if (h > 3) h += wild * Nz(x * .06f + 9, z * .06f) * 3.2f; else if (h > 1.99f && wild > 0) h += wild * Mathf.Max(0, Nz(x * .03f, z * .03f + 40)) * 2.5f;
            // the harbour basin and the pools are holes in the ground
            if (x > -13 && x < 31 && z > 135 && z < 175) h = Mathf.Min(h, 78); if (x > 13.6f && x < 18.4f && z > -44.5f && z < -31.5f) h = -1.4f;
            if (x > 15 && x < 21 && z > 29 && z < 57) h = Mathf.Min(h, 13.6f); // the excavation
            // the crevasse, open at the bottom end so that it hands you back to the castle; and the gully under the windy ledge, which drains into it
            if (x > -25 && x < -18.4f && z > 226 && z < 262.1f) h = Mathf.Min(h, 107.6f + Mathf.Max(0, z - 238) * .9f); if (x > -21 && x < 5.1f && z > 253 && z < 262.1f) h = Mathf.Min(h, 128.4f + (x + 20) * .42f); return h;
        }
        void Land()
        {
            var xs = new List<float>(); var zs = new List<float>(); for (float x = -420; x < -90; x += 12) xs.Add(x); for (float x = -90; x < 90; x += 2) xs.Add(x); for (float x = 90; x <= 420; x += 12) xs.Add(x); for (float z = -260; z < -132; z += 16) zs.Add(z); for (float z = -132; z < 306; z += 2) zs.Add(z); for (float z = 306; z <= 760; z += 14) zs.Add(z);
            int nx = xs.Count, nz = zs.Count; var hs = new float[nx * nz]; for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) hs[j * nx + i] = Ground(xs[i], zs[j]); var tris = new List<int>(nx * nz * 6);
            for (int j = 0; j < nz - 1; j++) for (int i = 0; i < nx - 1; i++) { int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1; if (hs[a] < -8 && hs[b] < -8 && hs[c] < -8 && hs[d] < -8) continue; if ((i + j) % 2 == 0) tris.AddRange(new[] { a, c, d, a, d, b }); else tris.AddRange(new[] { a, c, b, b, c, d }); }
            var pos = new Vector3[nx * nz]; for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) pos[j * nx + i] = new Vector3(xs[i], hs[j * nx + i], zs[j]);
            var cm = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = pos, triangles = tris.ToArray() }; var g = new GameObject("land") { layer = Lay.World }; g.transform.SetParent(Root, false); var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = cm; mc.sharedMaterial = Phys.Get("ground"); if (!Show) return;
            // The picture is cut into tiles so that most of the mountain can stay out of the camera's way.
            cm.RecalculateNormals(); var nor = cm.normals; var land = new Mat(Mat.Land, 0x808080, .1f); var tiles = new Dictionary<int, (Buf b, Dictionary<int, int> map)>(); for (int t = 0; t < tris.Count; t += 3) { var p = pos[tris[t]]; int k = Mathf.FloorToInt((p.x + 500) / 90) * 100 + Mathf.FloorToInt((p.z + 500) / 90); if (!tiles.TryGetValue(k, out var q)) tiles[k] = q = (new Buf(), new Dictionary<int, int>()); int V(int i) { if (q.map.TryGetValue(i, out int o)) return o; return q.map[i] = q.b.Add(pos[i], nor[i], land); } q.b.Tri(V(tris[t]), V(tris[t + 1]), V(tris[t + 2])); }
            foreach (var (b, _) in tiles.Values) { var o = new GameObject("tile") { layer = Lay.World }; o.transform.SetParent(Root, false); o.AddComponent<MeshFilter>().sharedMesh = b.Make("land"); o.AddComponent<MeshRenderer>().sharedMaterial = Still; } Object.DontDestroyOnLoad(cm);
            Sea(); CloudSea(); Woods();
        }
        void Flat(string name, Shader sh, System.Action<List<Vector3>, List<Color>, List<int>> fill, System.Action<Material> tune = null) { var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); fill(v, c, t); var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); var g = new GameObject(name) { layer = Lay.Water }; g.transform.SetParent(Root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sharedMaterial = new Material(sh); tune?.Invoke(r.sharedMaterial); }
        /// <summary>Tells the shader where the water is, for the light that dances under it and on whatever stands over it.</summary>
        void Wet() { if (!Show) return; var r = new Vector4[2]; var y = new Vector4(-999, -999, SeaY, 0); for (int i = 0; i < 2 && i < Waters.Count; i++) { var b = Waters[i].B; if (b.size.x > 500) continue; r[i] = new Vector4(b.min.x, b.min.z, b.max.x, b.max.z); y[i] = Waters[i].Y; } Shader.SetGlobalVectorArray("_WetBox", r); Shader.SetGlobalVector("_WetY", y); }
        void Sea() => Flat("sea", Refs.I.Sea, (v, c, t) =>
        {
            Waters.Add(new Mirror.Water { B = new Bounds(E(0, SeaY, 0), new Vector3(5000, .1f, 5000)), Y = SeaY, Far = 64 });
            var xs = new List<float>(); var zs = new List<float>(); foreach (float e in new[] { -2400f, -1200, -700 }) { xs.Add(e); zs.Add(e); } for (float a = -440; a <= 440; a += 8) xs.Add(a); for (float a = -440; a <= 780; a += 8) zs.Add(a); foreach (float e in new[] { 1100f, 1600, 2600 }) { xs.Add(e); zs.Add(e); }
            int n = xs.Count; for (int j = 0; j < zs.Count; j++) for (int i = 0; i < n; i++) { float h = Mathf.Abs(xs[i]) < 441 && zs[j] > -441 && zs[j] < 781 ? Ground(xs[i], zs[j]) : -14; v.Add(E(xs[i], SeaY, zs[j])); c.Add(new Color(Mathf.InverseLerp(-9, 0, h), Mathf.InverseLerp(-6, .4f, h), Mathf.InverseLerp(-3.2f, .1f, h), 1)); } for (int j = 0; j < zs.Count - 1; j++) for (int i = 0; i < n - 1; i++) { if (xs[i] < 24 && xs[i + 1] > 8 && zs[j] < -24 && zs[j + 1] > -52) continue; int a = j * n + i; t.AddRange(new[] { a, a + n, a + 1, a + 1, a + n, a + n + 1 }); }
        });
        void Water(string name, float x0, float z0, float x1, float z1, float y, bool pool = true) => Flat(name, Refs.I.Sea, (v, c, t) => { Waters.Add(new Mirror.Water { B = new Bounds(E((x0 + x1) / 2, y, (z0 + z1) / 2), new Vector3(x1 - x0, .1f, z1 - z0)), Y = y, Far = pool ? 18 : 60 }); v.AddRange(new[] { E(x0, y, z0), E(x0, y, z1), E(x1, y, z1), E(x1, y, z0) }); for (int i = 0; i < 4; i++) c.Add(new Color(pool ? 1 : .25f, 0, 0, 1)); t.AddRange(new[] { 0, 1, 2, 0, 2, 3 }); }, m => { m.SetFloat("_Pool", pool ? 1 : 0); if (pool) { m.SetColor("_Shallow", new Color(.05f, .50f, .56f)); m.SetColor("_Deep", new Color(.02f, .3f, .36f)); } });
        void CloudSea() => Flat("clouds", Refs.I.Clouds, (v, c, t) =>
        {
            const int Sheets = 11; for (int s = 0; s < Sheets; s++) { float h = (s + .5f) / Sheets, y = 66 + h * 26; float[] rs = { 0, 40, 80, 130, 220, 380, 640, 1000, 1600, 2300 }; int n = 40, o = v.Count; for (int j = 0; j < rs.Length; j++) for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; float dx = Mathf.Sin(a), dz = Mathf.Cos(a); v.Add(E(dx * (96 + rs[j]), y, 110 + dz * (205 + rs[j]))); c.Add(new Color(h, 0, 0, Mathf.SmoothStep(0, 1, j / 2.5f) * (j == rs.Length - 1 ? 0 : 1))); } for (int j = 0; j < rs.Length - 1; j++) for (int i = 0; i < n; i++) { int a = o + j * (n + 1) + i; t.AddRange(new[] { a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2 }); } }
        });
        void Woods()
        {
            for (int i = 0; i < 900; i++)
            {
                float x = R(-190, 190), z = R(-104, 330); if (Mathf.Abs(x) < 52 && z < 306) continue; float y = Ground(x, z); if (y < 2.2f || y > 150) continue; float sl = Mathf.Abs(Ground(x + 2, z) - Ground(x - 2, z)) + Mathf.Abs(Ground(x, z + 2) - Ground(x, z - 2)); if (sl > 3.4f) { if (sl > 7 && i % 3 == 0) G.Model("rock" + i % 3, E(x, y, z), Quaternion.Euler(R(-20, 20), R(0, 360), R(-20, 20)), Vector3.one * R(1.4f, 4)); continue; }
                bool pine = y > 45 || Rng.NextDouble() < .35; G.Model(y > 118 ? "pine_snow_far" : pine ? "pine_far" : "oak_far", E(x, y - .1f, z), R(0, 360), R(.9f, 1.9f));
            }
        }
    }
}
