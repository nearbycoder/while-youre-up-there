using System;
using System.Collections;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using WYUT;

/// <summary>Proves the mountain can be climbed. tools/course.sh [region or step] [-trace]  solves every step on its own; Course.Whole does them in one go without letting go of the evening.</summary>
public static class Course
{
    static void Put(World w, Sim s, World.Step t) { w.Reset(); s.Lad.SetExt(t.Ext, true); s.Dad.Teleport(t.Dad + Vector3.up * .05f, t.Yaw); s.Lad.Teleport(t.Foot, t.Rot); Physics.SyncTransforms(); }
    public static World Make(bool show, out Sim s) { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); var root = new GameObject("World").transform; var sw = System.Diagnostics.Stopwatch.StartNew(); var w = new World(root, show); Debug.Log($"LAB world built in {sw.ElapsedMilliseconds} ms, {Geo.Boxes} boxes"); s = new Sim(root) { WaterY = World.SeaY }; s.Movers.AddRange(w.Movers); w.Attach(s); Physics.SyncTransforms(); return w; }
    public static bool Try(World w, Sim s, World.Step t, bool trace, bool put = true)
    {
        if (put) Put(w, s, t); var b = new Bot(s); string ev = ""; s.Dad.On = (e, v) => { if (e is "slip" or "crash" or "mantle") ev += $" {e}({v:F0})@{b.Doing}"; }; double t0 = s.Time; var sw = System.Diagnostics.Stopwatch.StartNew(); string last = ""; if (put) for (int i = 0; i < 40; i++) s.Tick(b.I); b.Do(t.Plan(b));
        for (int i = 0; i < 15000 && (b.Busy || i < 3); i++) { s.Tick(b.Next()); if (trace && (b.Doing != last || i % 50 == 0)) { last = b.Doing; Debug.Log($"T {s.Time - t0:F2} {b.Doing} dad {s.Dad.Pos:F2} v {s.Dad.Rb.linearVelocity:F1} yaw {s.Dad.Yaw:F0} g{(s.Dad.Grounded ? 1 : 0)} c{(s.Dad.Climb ? 1 : 0)} h{s.Dad.Held} foot {s.Lad.Foot:F2} tip {s.Lad.Tip:F2} ext {s.Lad.Ext:F2} pl{(s.Dad.Planted ? 1 : 0)} end{s.Dad.End} pit {b.I.Pitch:F0}"); } }
        string bad = b.Fail ?? (b.Busy ? "ran out of time: " + b.Doing : null) ?? ((s.Dad.Pos - t.Done).magnitude > t.DoneR + 1.5f ? $"ended at {s.Dad.Pos:F1}, wanted {t.Done:F1}" : (s.Lad.Mid - s.Dad.Pos).magnitude > 5 ? $"left the ladder at {s.Lad.Mid:F1}" : null); Debug.Log($"LAB {(bad == null ? "PASS" : "FAIL")} {t.Region}: {t.Name} {s.Time - t0:F1}s [{sw.ElapsedMilliseconds} ms] {bad}{ev}"); return bad == null;
    }
    /// <summary>The whole mountain in one go, nothing put back in between. -from 12 starts further up; a step that fails is noted and the next one starts from its own place.</summary>
    public static void Whole()
    {
        int from = int.Parse(Shot.Arg("-from", "0")), to = int.Parse(Shot.Arg("-to", "99")); var w = Make(false, out var s); bool put = true; int ok = 0, n = 0; double t = 0; for (int i = from; i < w.Steps.Count && i <= to; i++) { double t0 = s.Time; bool good = Try(w, s, w.Steps[i], false, put); if (!good && !put) { Debug.Log($"LAB CHAIN broke before {i} {w.Steps[i].Name}"); good = Try(w, s, w.Steps[i], false, true); } else if (good) ok++; put = !good; n++; t += s.Time - t0; } Debug.Log($"LAB WHOLE {ok} of {n} in one go, {t / 60:F1} minutes"); s.Dispose();
    }
    public static void Run()
    {
        string only = Shot.Arg("-only"); bool tr = Array.IndexOf(Environment.GetCommandLineArgs(), "-trace") > 0; var w = Make(false, out var s); int ok = 0, n = 0; foreach (var t in w.Steps) if (only == null || only.Split(',').Any(o => t.Region.ToLower().Contains(o.ToLower()) || t.Name.ToLower().Contains(o.ToLower()))) { n++; if (Try(w, s, t, tr)) ok++; } Debug.Log($"LAB {ok} of {n}"); s.Dispose();
    }
    /// <summary>What a mistake costs. Every step is climbed part of the way, then both hands let go and somebody nudges him; how far down do he and the ladder end up?</summary>
    public static void Slips()
    {
        var w = Make(false, out var s); var all = new System.Collections.Generic.List<float>(); var rng = new System.Random(3);
        for (int n = 0; n < w.Steps.Count; n++)
        {
            var t = w.Steps[n]; string line = ""; double T0 = s.Time; Put(w, s, t); int len = 0; { var b = new Bot(s); for (int i = 0; i < 40; i++) s.Tick(b.I); b.Do(t.Plan(b)); for (; len < 15000 && (b.Busy || len < 3); len++) s.Tick(b.Next()); }
            foreach (float f in new[] { .35f, .55f, .72f, .9f })
            {
                Put(w, s, t); var b = new Bot(s); for (int i = 0; i < 40; i++) s.Tick(b.I); b.Do(t.Plan(b)); for (int i = 0; i < len * f; i++) s.Tick(b.Next()); float a = (float)rng.NextDouble() * 6.28f, y0 = s.Dad.Pos.y; s.Dad.Rb.linearVelocity += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.2f; s.Lad.Rb.linearVelocity -= new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .8f; var idle = new Inp(); idle.Yaw = b.I.Yaw; idle.Pitch = b.I.Pitch; for (int i = 0; i < 1500; i++) s.Tick(idle);
                float d = t.Dad.y - s.Dad.Pos.y, l = t.Dad.y - s.Lad.Mid.y, apart = (s.Lad.Mid - s.Dad.Pos).magnitude; all.Add(Mathf.Max(0, d)); line += $" | {y0 - t.Dad.y:+0;-0} him {-d:+0;-0;0} it {-l:+0;-0;0} apart {apart:0}";
            }
            Debug.Log($"LAB SLIP {n} y{t.Dad.y:0} {t.Region}: {t.Name}{line}");
        }
        all.Sort(); int c = all.Count; Debug.Log($"LAB SLIPS none {all.Count(v => v < 1.5f) * 100 / c}%, under 6 m {all.Count(v => v >= 1.5f && v < 6) * 100 / c}%, 6 to 20 m {all.Count(v => v >= 6 && v < 20) * 100 / c}%, 20 to 60 m {all.Count(v => v >= 20 && v < 60) * 100 / c}%, more {all.Count(v => v >= 60) * 100 / c}%"); s.Dispose();
    }
    /// <summary>How close every step comes to a real drop: on the way, how far to the side is the nearest place where one would fall at least 7 m below the start, and how far down is it from there?</summary>
    public static void Edges()
    {
        var w = Make(false, out var s); for (int n = 0; n < w.Steps.Count; n++)
        {
            var t = w.Steps[n]; Put(w, s, t); var b = new Bot(s); for (int i = 0; i < 40; i++) s.Tick(b.I); b.Do(t.Plan(b)); float near = 99, drop = 0; Vector3 at = default; string dir = "";
            for (int i = 0; i < 15000 && (b.Busy || i < 3); i++)
            {
                s.Tick(b.Next()); if (i % 25 != 0 || (s.Dad.Grounded && s.Dad.Pos.y < t.Dad.y + 1)) continue;
                for (int k = 0; k < 16; k++) for (float r = .5f; r < Mathf.Min(near, 9); r += .5f) { var p = s.Dad.Pos + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * r + Vector3.up; float y = -20; foreach (var h in Physics.RaycastAll(p, Vector3.down, 250)) if (!h.rigidbody || h.rigidbody != s.Lad.Rb && h.rigidbody != s.Dad.Rb) y = Mathf.Max(y, h.point.y); if (Physics.Linecast(s.Dad.Pos + Vector3.up, p, out var wall) && (!wall.rigidbody || wall.rigidbody.isKinematic)) break; if (t.Dad.y - y > 7) { near = r; drop = t.Dad.y - y; at = s.Dad.Pos; dir = $"{k * 22.5f:0}"; break; } }
            }
            Debug.Log($"LAB EDGE {n} y{t.Dad.y:0} {t.Region}: {t.Name} from {t.Dad:F1} | {(near > 90 ? "no drop within 9 m" : $"{near:0.0} m to a drop of {drop:0} m, towards {dir}, at {at:F1}")}");
        } s.Dispose();
    }
}
