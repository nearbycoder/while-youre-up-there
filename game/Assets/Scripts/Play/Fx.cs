using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>Dust, snow, splashes, sparks and lightning: two meshes full of little squares that always face you, rebuilt every frame.</summary>
    public class Fx
    {
        struct Bit { public Vector3 P, V; public Color C; public float S, Grow, Life, Age, G, Drag, Rot; }
        class Layer { public readonly List<Bit> Bits = new(); public readonly Mesh M; public readonly Material Mat; public readonly List<Vector3> V = new(); public readonly List<Color> C = new(); public readonly List<Vector2> U = new(); public readonly List<int> T = new(); public Layer(Transform root, string n, float dst, float kind) { M = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; M.MarkDynamic(); var g = new GameObject(n); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = M; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; Mat = new Material(Refs.I.Fx); Mat.SetFloat("_Dst", dst); Mat.SetFloat("_Kind", kind); r.sharedMaterial = Mat; } }
        readonly Layer puff, glow, beam; readonly System.Random rng = new(5); public int Max = 900; float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); Vector3 Ball() => new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)); float bolt; readonly List<(Vector3 a, Vector3 b, float w)> bolts = new(); readonly List<(Vector3 a, Vector3 b, float w, Color c)> lines = new(); float snowAcc, windAcc;
        public Fx(Transform root) { puff = new Layer(root, "puffs", 10, 1); glow = new Layer(root, "glows", 1, 0); beam = new Layer(root, "beams", 1, 3); }
        void Add(Layer l, Vector3 p, Vector3 v, Color c, float s, float life, float grow = 0, float g = 0, float drag = 1) { if (l.Bits.Count >= Max) return; l.Bits.Add(new Bit { P = p, V = v, C = c, S = s, Life = life, Grow = grow, G = g, Drag = drag, Rot = R(0, 6.28f) }); }
        public static readonly Color Dust = new(.62f, .54f, .42f, .34f), Snow = new(.95f, .97f, 1, .55f), Water = new(.75f, .88f, .95f, .7f), Leaf = new(.42f, .50f, .15f, .95f);
        public void Puff(Vector3 p, float hard, string kind) { if (kind == "water") { Splash(p, hard); return; } var c = kind is "snow" or "ice" ? Snow : kind == "grass" ? new Color(.45f, .42f, .26f, .28f) : Dust; int n = Mathf.Clamp((int)(hard * 8), 2, 16); for (int i = 0; i < n; i++) { float a = R(0, 6.28f), s = R(.3f, 1) * (1 + hard); Add(puff, p + Vector3.up * .05f, new Vector3(Mathf.Cos(a) * s, R(.1f, .9f), Mathf.Sin(a) * s), c, R(.12f, .3f) * (1 + hard * .5f), R(.5f, 1.3f), .7f, .4f, 2.4f); } }
        public void Splash(Vector3 p, float hard) { int n = Mathf.Clamp((int)(hard * 26), 8, 50); for (int i = 0; i < n; i++) { float a = R(0, 6.28f), s = R(.2f, 2.2f) * (.6f + hard); Add(puff, p, new Vector3(Mathf.Cos(a) * s, R(1.5f, 5.5f) * (.5f + hard * .6f), Mathf.Sin(a) * s), Water, R(.08f, .32f), R(.6f, 1.2f), .3f, 9.8f, .3f); } }
        public void Sparks(Vector3 p, float hard) { int n = Mathf.Clamp((int)(hard * 10), 3, 18); for (int i = 0; i < n; i++) Add(glow, p, Ball() * R(1, 4) + Vector3.up * 1.4f, new Color(1, .72f, .32f, 1) * R(1.5f, 4), R(.02f, .05f), R(.15f, .5f), 0, 9.8f, .4f); }
        public void Leaves(Vector3 p, Vector3 v, int n) { for (int i = 0; i < n; i++) Add(puff, p + Ball() * 2.2f, v * R(.5f, 1.1f) + Ball(), i % 3 == 0 ? new Color(.62f, .38f, .1f, .95f) : Leaf, R(.05f, .11f), R(.9f, 1.8f), 0, 1.5f, .5f); }
        public void Bolt(Vector3 to) { bolts.Clear(); bolt = 1; var a = to + new Vector3(R(-20, 20), 130, R(-20, 20)); void Go(Vector3 p, Vector3 q, float w, int d) { int n = 9; var o = p; for (int i = 1; i <= n; i++) { var r = Vector3.Lerp(p, q, i / (float)n) + (i < n ? Ball() * (q - p).magnitude * .045f : Vector3.zero); bolts.Add((o, r, w)); if (d < 2 && i < n - 1 && R(0, 1) < .3f) Go(r, r + (q - p) / n * R(1.5f, 3) + Ball() * (q - p).magnitude * .13f, w * .45f, d + 1); o = r; } } Go(a, to, .55f, 0); }
        public void Light(Vector3 p, Color c, float s, float life) => Add(glow, p, Vector3.zero, c, s, life);
        public void Line(Vector3 a, Vector3 b, float w, Color c) => lines.Add((a, b, w, c));
        /// <summary>Weather that belongs to where you are: flakes in the mountains, streaks when it blows, a white wall when the snow comes down.</summary>
        public void Weather(Vector3 eye, Vector3 fwd, Vector3 wind, float snow, Vector3? slide, float dt)
        {
            snowAcc += dt * snow * 130; while (snowAcc > 1) { snowAcc--; var p = eye + fwd * R(1, 13) + new Vector3(R(-9, 9), R(-3, 8), R(-9, 9)); Add(puff, p, new Vector3(wind.x * .45f + R(-.4f, .4f), -1.4f + R(-.4f, .3f), wind.z * .45f + R(-.4f, .4f)), new Color(1, 1, 1, .85f), R(.02f, .05f), R(1.4f, 2.6f), 0, 0, 0); }
            float w = wind.magnitude; if (w > 3) { windAcc += dt * w * 2.6f; while (windAcc > 1) { windAcc--; var p = eye + fwd * R(2, 12) + new Vector3(R(-7, 7), R(-3, 5), R(-7, 7)); Add(puff, p, wind * R(1.3f, 2), new Color(1, 1, 1, .5f), R(.03f, .10f), R(.3f, .7f), .3f, 0, 0); } }
            if (slide is Vector3 s && (s - eye).magnitude < 170) for (int i = 0; i < 5; i++) Add(puff, s + new Vector3(R(-4.6f, 4.6f), R(0, 2.6f), R(-2, 5)), new Vector3(R(-2, 2), R(1, 4), R(-8, -2)), new Color(.96f, .97f, 1, .6f), R(1.1f, 2.6f), R(.8f, 1.9f), 1.8f, -.5f, 1);
        }
        void Square(Layer l, Vector3 p, Vector3 r, Vector3 u, Color c) { int o = l.V.Count; l.V.Add(p - r - u); l.V.Add(p + r - u); l.V.Add(p + r + u); l.V.Add(p - r + u); for (int i = 0; i < 4; i++) l.C.Add(c); l.U.Add(new Vector2(0, 0)); l.U.Add(new Vector2(1, 0)); l.U.Add(new Vector2(1, 1)); l.U.Add(new Vector2(0, 1)); l.T.Add(o); l.T.Add(o + 1); l.T.Add(o + 2); l.T.Add(o); l.T.Add(o + 2); l.T.Add(o + 3); }
        void Beam(Vector3 a, Vector3 b, float w, Color c, Vector3 eye) { var s = Vector3.Cross(b - a, eye - (a + b) / 2).normalized * w; Square(beam, (a + b) / 2, s, (b - a) / 2, c); }
        public void Frame(Transform eye, float dt)
        {
            Vector3 r = eye.right, u = eye.up; foreach (var l in new[] { puff, glow })
            {
                l.V.Clear(); l.C.Clear(); l.U.Clear(); l.T.Clear(); for (int i = l.Bits.Count - 1; i >= 0; i--) { var b = l.Bits[i]; bool once = b.Life < .01f; if (!once) b.Age += dt; if (once ? b.Age > 0 : b.Age > b.Life) { l.Bits[i] = l.Bits[^1]; l.Bits.RemoveAt(l.Bits.Count - 1); continue; } b.V += Vector3.down * (b.G * dt); b.V *= Mathf.Exp(-b.Drag * dt); b.P += b.V * dt; b.S += b.Grow * dt; if (once) b.Age = 1; l.Bits[i] = b; float k = once ? .3f : b.Age / b.Life, a = Mathf.Min(1, (1 - k) * 2) * Mathf.Min(1, k * 12 + .3f); var c = b.C; c.a *= a; float cs = Mathf.Cos(b.Rot), sn = Mathf.Sin(b.Rot); Square(l, b.P, (r * cs + u * sn) * b.S, (u * cs - r * sn) * b.S, c); } Send(l);
            }
            beam.V.Clear(); beam.C.Clear(); beam.U.Clear(); beam.T.Clear(); if (bolt > 0) { bolt -= dt * 2.6f; float f = Mathf.Max(0, bolt) * (R(0, 1) > .25f ? 1 : .4f); foreach (var (a, b, w) in bolts) { Beam(a, b, w * 2.6f, new Color(.5f, .6f, 1, .4f) * f * 2, eye.position); Beam(a, b, w * .5f, new Color(1, 1, 1, 1) * f * 9, eye.position); } } foreach (var (a, b, w, c) in lines) Beam(a, b, w, c, eye.position); lines.Clear(); Send(beam);
        }
        static void Send(Layer l) { l.M.Clear(); if (l.V.Count == 0) return; l.M.SetVertices(l.V); l.M.SetColors(l.C); l.M.SetUVs(0, l.U); l.M.SetTriangles(l.T, 0, false); l.M.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); }
    }
}
