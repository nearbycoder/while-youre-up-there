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
    public static void Run()
    {
        string only = Shot.Arg("-only"); bool tr = Array.IndexOf(Environment.GetCommandLineArgs(), "-trace") > 0; var w = Make(false, out var s); int ok = 0, n = 0; foreach (var t in w.Steps) if (only == null || only.Split(',').Any(o => t.Region.ToLower().Contains(o.ToLower()) || t.Name.ToLower().Contains(o.ToLower()))) { n++; if (Try(w, s, t, tr)) ok++; } Debug.Log($"LAB {ok} of {n}"); s.Dispose();
    }
}
