using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// The whole mountain, put together from code in one go when the game starts: no scenes to load, no doors that are really loading screens. What you can see you
    /// can get to, and what you fall past is really there. Every region is in a file of its own. The same code builds it for the player, for the test robots
    /// (without pictures) and for the trailer.
    /// </summary>
    public partial class World
    {
        public readonly Transform Root; public readonly bool Show; public readonly Geo G, S; public readonly Material Solid, Still, People; public readonly List<Mover> Movers = new(); public readonly List<Loose> Things = new(); public readonly List<Step> Steps = new(); public readonly List<Mirror.Water> Waters = new(); public Sim Sim; public readonly System.Random Rng = new(11);
        /// <summary>A loose thing: planks, crates, whatever the suburbs left lying about. Where it started, so a new game can put it back.</summary>
        public class Loose { public string Name; public Rigidbody Rb; public Vector3 P; public Quaternion Q; public Vector3 A, B; public Quaternion Qa, Qb; public float Home; public Transform View; }
        /// <summary>One problem on the way up, where it starts, and how the robot solves it.</summary>
        public class Step { public string Name, Region; public Vector3 Dad; public float Yaw; public Vector3 Foot; public Quaternion Rot; public float Ext; public Func<Bot, IEnumerator> Plan; public Vector3 Done; public float DoneR = 3; }
        public static readonly string[] Regions = { "Suburbia", "Downtown", "The Construction Site", "The Abandoned Carnival", "The Shipping Port", "The Castle", "The Alps", "The Radio Tower", "The Lightbulb" };
        public static readonly float[] Floors = { -50, 12.5f, 33, 57, 85, 107, 135, 169.5f, 196 };
        public static int RegionAt(Vector3 p) { int r = 0; for (int i = 1; i < Floors.Length; i++) if (p.y > Floors[i]) r = i; return r; }

        public World(Transform root, bool show)
        {
            Root = root; Show = show; if (show) { Solid = new Material(Refs.I.World) { name = "Solid" }; Still = new Material(Solid) { name = "Still" }; Still.SetFloat("_Snow", 1); People = new Material(Solid) { name = "People" }; People.SetFloat("_Rim", 1); }
            G = new Geo(root, show, true); S = new Geo(root, show, true) { Small = true }; Land(); Suburb(); Downtown(); Site(); Fair(); Port(); Castle(); Alps(); Tower(); G.Finish(Still); S.Finish(Still); Waters.Sort((a, b) => a.Far.CompareTo(b.Far)); Wet(); Physics.SyncTransforms();
        }
        // ------------------------------------------------------------------ helpers for the regions
        public static Vector3 E(float x, float y, float z) => new(x, y, z); public static readonly Vector3 N = Vector3.forward, So = Vector3.back, Ea = Vector3.right, We = Vector3.left; float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
        /// <summary>Something on rails. The shape is built round its own origin.</summary>
        public Mover Move(string name, Action<Geo> build, Func<double, (Vector3, Quaternion)> path) { var g = new GameObject(name) { layer = Lay.Mover }; g.transform.SetParent(Root, false); var v = Skin(name); var geo = new Geo(v, Show, false, Lay.Mover, g.transform); build(geo); geo.Finish(Solid); var m = new Mover(g, path) { View = v }; m.Draw(1); Movers.Add(m); return m; }
        /// <summary>What you see of a moving thing is a separate object from what you bump into, so that it can be drawn in between two ticks.</summary>
        Transform Skin(string name) { if (!Show) return null; var v = new GameObject(name + " skin").transform; v.SetParent(Root, false); return v; }
        public Loose Drop(string name, Vector3 p, Quaternion q, float mass, Action<Geo> build, float home = 0) { var g = new GameObject(name) { layer = Lay.Prop }; g.transform.SetParent(Root, false); g.transform.SetPositionAndRotation(p, q); var v = Skin(name); if (v) v.SetPositionAndRotation(p, q); var geo = new Geo(v ? v : g.transform, Show, false, Lay.Prop, g.transform); build(geo); geo.Finish(Solid); var rb = g.AddComponent<Rigidbody>(); rb.mass = mass; rb.linearDamping = .05f; rb.angularDamping = .2f; rb.maxAngularVelocity = 10; rb.solverIterations = 12; var l = new Loose { Name = name, Rb = rb, P = p, Q = q, A = p, B = p, Qa = q, Qb = q, Home = home, View = v }; Things.Add(l); return l; }
        void Plan(string region, string name, Vector3 dad, float yaw, Vector3 mid, float ladYaw, float ext, Vector3 done, Func<Bot, IEnumerator> plan, float r = 3) { var q = Quaternion.Euler(90, ladYaw, 0); Steps.Add(new Step { Region = region, Name = name, Dad = dad, Yaw = yaw, Foot = mid - q * new Vector3(0, (Ladder.Section + ext) / 2, 0) + Vector3.up * .1f, Rot = q, Ext = ext, Done = done, DoneR = r, Plan = plan }); }
        /// <summary>There and back with a pause at each end, for lifts and shuttles: 0..1.</summary>
        public static float Shuttle(double t, float travel, float dwell) { double p = 2 * (travel + dwell); t %= p; float k = t < dwell ? 0 : t < dwell + travel ? (float)(t - dwell) / travel : t < 2 * dwell + travel ? 1 : 1 - (float)(t - 2 * dwell - travel) / travel; return k * k * (3 - 2 * k); }
        /// <summary>Puts every moving thing where it is this fraction of the way through the current tick.</summary>
        public void Draw(float k) { foreach (var m in Movers) m.Draw(k); foreach (var l in Things) if (l.View) l.View.SetPositionAndRotation(Vector3.Lerp(l.A, l.B, k), Quaternion.Slerp(l.Qa, l.Qb, k)); }
        /// <summary>Only the picture, at any moment you like. The title screen uses it.</summary>
        public void Show_(double t) { foreach (var m in Movers) if (m.View) { var (p, q) = m.Path(t); m.View.SetPositionAndRotation(p, q); } }
        public void Reset() { foreach (var l in Things) Put(l, l.P, l.Q); }
        public static void Put(Loose l, Vector3 p, Quaternion q) { l.Rb.transform.SetPositionAndRotation(p, q); l.Rb.position = p; l.Rb.rotation = q; l.Rb.linearVelocity = l.Rb.angularVelocity = Vector3.zero; l.A = l.B = p; l.Qa = l.Qb = q; }
        /// <summary>Hands the simulation everything about the place that it has to know: what moves, where the water is, which way the wind blows.</summary>
        public void Attach(Sim s) { Sim = s; s.Pools = Pools; s.Before = Tick; s.Wind = p => LocalWind(p); }
        /// <summary>Called every tick by whoever runs the simulation.</summary>
        public void Tick(Sim s) { Sim = s; foreach (var l in Things) { l.A = l.B; l.Qa = l.Qb; l.B = l.Rb.position; l.Qb = l.Rb.rotation; if (l.B.y < -12) Put(l, l.P, l.Q); } foreach (var h in Hooks) h(s); }
        public readonly List<Action<Sim>> Hooks = new();
        /// <summary>Wind that belongs to a place, before the weather and the audience add theirs.</summary>
        public Func<Vector3, Vector3> LocalWind = p => Vector3.zero;

        // ------------------------------------------------------------------ things several regions use
        void Tree(float x, float z, float y, float k = 1, string kind = "oak", bool solid = true) { G.Lod(kind, E(x, y, z), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * k, .20f, Still, 0); if (solid) { var c = new GameObject("trunk") { layer = Lay.World }; c.transform.SetParent(Root, false); c.transform.position = E(x, y + 1.5f * k, z); var b = c.AddComponent<CapsuleCollider>(); b.radius = .2f * k; b.height = 3.4f * k; b.sharedMaterial = Phys.Get("wood"); } }
        void Windows(Vector3 c, Vector3 right, float w, float h, int nx, int ny, Mat frame, Mat glass, float pw = .62f, float ph = .62f, float litChance = 0, string kind = null, uint paint = 0, float ac = 0, Func<int, int, bool> skip = null)
        {   // a grid of windows on a wall. c is the lower left corner on the face, right runs along it, outwards is to the right of that seen from above
            var outw = Vector3.Cross(Vector3.up, right); float cw = w / nx, ch = h / ny; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { var p = c + right * (cw * (i + .5f)) + Vector3.up * (ch * (j + .5f)); var q = Quaternion.LookRotation(outw); bool lit = Rng.NextDouble() < litChance; if (skip != null && skip(i, j)) continue; if (kind != null) { Pane(kind, p, q, cw, cw * pw, ch * ph, lit, paint, ac); continue; } S.Box(p + outw * .015f, new Vector3(cw * pw + .14f, ch * ph + .14f, .05f), frame, q, .012f, false); S.Box(p + outw * .035f, new Vector3(cw * pw, ch * ph, .03f), lit ? new Mat(Mat.Plain, 0xFFD48A, .5f, 0, .30f) : glass, q, 0, false); S.Box(p + outw * .05f, new Vector3(.05f, ch * ph, .04f), frame, q, 0, false); S.Box(p + outw * .09f - Vector3.up * (ch * ph / 2 + .07f), new Vector3(cw * pw + .26f, .06f, .16f), frame, q, .01f, false); }
        }
        readonly System.Random deco = new(5); float Q(float a, float b) => a + (float)deco.NextDouble() * (b - a);
        /// <summary>One modelled window: sashes, curtains or blinds, and whatever the people behind it have hung outside.</summary>
        void Pane(string kind, Vector3 p, Quaternion q, float cell, float w, float h, bool lit, uint paint, float ac)
        {
            if (!Show) return; bool house = kind == "window"; if (house) w = Mathf.Min(w, h * .82f); var s = house ? new Vector3(w, h / 1.4f, 1) : new Vector3(w / 1.4f, h / 1.7f, 1); Mat Glow(Vector3 v, string n, Mat m) => n == "glass" ? lit ? new Mat(Mat.Plain, 0xE89A3C, .6f, 0, .20f) : new Mat(Mat.Glass, 0x34464F, .95f) : n == "cream" && lit ? new Mat(Mat.Fabric, 0xF2C98A, .1f, 0, .05f) : m; void Put(string node) => S.Model(kind, p, q, s, paint, false, node, Glow);
            Put("frame"); Put("pane"); if (house) { if (Q(0, 1) < .85f) Put("curtain"); if (cell > w * 2.05f) Put("shutter"); if (Q(0, 1) < .22f) Put("box"); } else { Put("stone"); if (Q(0, 1) < .6f) Put("blind"); if (Q(0, 1) < ac) Put("ac"); }
        }
        /// <summary>Machinery on a roof, filling this box exactly.</summary>
        void Plant(float x0, float y0, float z0, float x1, float y1, float z1) { G.Span(x0, y0, z0, x1, y1, z1, Galv, 0, true, "metal", false); int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 1.6f)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 1.6f)); float w = (x1 - x0) / nx, d = (z1 - z0) / nz; for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) S.Model("hvac", E(x0 + w * (i + .5f), y0, z0 + d * (j + .5f)), Quaternion.Euler(0, 180, 0), new Vector3(w / 1.41f, (y1 - y0) / 1.11f, d / 1.41f)); }
        /// <summary>Grass that got away, along a line.</summary>
        void Tufts(Vector3 a, Vector3 b, float every = .7f, float off = .25f) { int n = Mathf.RoundToInt((b - a).magnitude / every); for (int i = 0; i < n; i++) S.Model("tuft", Vector3.Lerp(a, b, (i + Q(0, 1)) / n) + E(Q(-off, off), 0, Q(-off, off)), Q(0, 360), Q(.7f, 1.5f)); }
        void Bed(Vector3 a, Vector3 b, uint c, uint c2) { int n = Mathf.RoundToInt((b - a).magnitude / .55f); for (int i = 0; i < n; i++) S.Model("flowers", Vector3.Lerp(a, b, (i + .5f) / n) + E(Q(-.12f, .12f), 0, Q(-.12f, .12f)), Q(0, 360), Q(.9f, 1.35f), i % 2 == 0 ? c : c2); }
        void Rail(Vector3 a, Vector3 b, Mat m, float h = 1.0f, bool solid = true) { var d = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.6f)); for (int i = 0; i <= n; i++) { var p = a + d * i / n; G.Rod(p, p + Vector3.up * h, .025f, m, -1, 6, false); } G.Rod(a + Vector3.up * h, b + Vector3.up * h, .03f, m, -1, 6, solid); G.Rod(a + Vector3.up * h * .5f, b + Vector3.up * h * .5f, .02f, m, -1, 6, solid); }
        public static readonly Mat Dark = new(Mat.Glass, 0x3A4B55, .95f), Trim = new(Mat.Plain, 0xEDE8DC, .3f), Steel = new(Mat.Iron, 0x7B858C, .5f, .7f, 0, .8f), Galv = new(Mat.Iron, 0xA9B1B4, .5f, .75f, 0, .6f), Yell = new(Mat.Iron, 0xE8A912, .45f, .1f, 0, .7f), Conc = new(Mat.Concrete, 0xA9A398, .18f), Tar = new(Mat.Asphalt, 0x3C3D40, .2f), Stone = new(Mat.Castle, 0x9C9282, .12f), Pine = new(Mat.Wood, 0xB98F58, .2f), Oak = new(Mat.Wood, 0x7A5634, .25f), Rusty = new(Mat.Rust, 0x8A5434, .25f, .3f), Lawn = new(Mat.Grass, 0x6B8A2E, .1f), Mud = new(Mat.Dirt, 0x8A6A46, .1f), Ice = new(Mat.Snow, 0xA8D4EA, .88f, 0, 0, .25f), Snowy = new(Mat.Snow, 0xDDE4F0, .3f);
    }
}
