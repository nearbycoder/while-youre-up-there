using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WYUT;

/// <summary>Physics experiments without a player: Unity -batchmode -quit -executeMethod Lab.Run -only lean,climb</summary>
public static class Lab
{
    static PhysicsMaterial ground;
    static GameObject Box(Transform r, Vector3 lo, Vector3 hi, float mu = .7f) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.layer = Lay.World; g.transform.SetParent(r); g.transform.position = (lo + hi) / 2; g.transform.localScale = hi - lo; var m = new PhysicsMaterial { dynamicFriction = mu, staticFriction = mu * 1.1f }; g.GetComponent<Collider>().sharedMaterial = m; return g; }
    static bool Go(string name, Func<Sim, Bot, IEnumerator> plan, Action<Transform> world, Func<Sim, string> check, Vector3 dad, Vector3 lad, Quaternion lq, float limit = 60, bool trace = false)
    {
        var root = new GameObject("Lab").transform; Box(root, new Vector3(-60, -1, -60), new Vector3(60, 0, 60)); world?.Invoke(root); var s = new Sim(root); Physics.SyncTransforms(); s.Dad.Teleport(dad, 0); s.Lad.Teleport(lad, lq); Physics.SyncTransforms(); var b = new Bot(s); b.Do(plan(s, b)); string ev = ""; s.Dad.On = (e, v) => { if (e is "slip" or "crash" or "mantle") ev += $" {e}({v:F0})@{s.Time:F1}"; }; var w = System.Diagnostics.Stopwatch.StartNew(); string last = "";
        for (int i = 0; i < limit * 100 && (b.Busy || i < 5); i++) { s.Tick(b.Next()); if (trace && (b.Doing != last || i % 50 == 0)) { last = b.Doing; Debug.Log($"T {s.Time:F2} {b.Doing} dad {s.Dad.Pos:F2} v {s.Dad.Rb.linearVelocity:F1} g{(s.Dad.Grounded ? 1 : 0)} c{(s.Dad.Climb ? 1 : 0)} h{s.Dad.Held} foot {s.Lad.Foot:F2} tip {s.Lad.Tip:F2} ext {s.Lad.Ext:F2} pl{(s.Dad.Planted ? 1 : 0)} end{s.Dad.End} pit {b.I.Pitch:F0}"); } }
        string bad = b.Fail ?? (b.Busy ? "ran out of time: " + b.Doing : null) ?? check(s); Debug.Log($"LAB {(bad == null ? "PASS" : "FAIL")} {name} {s.Time:F1}s in {w.ElapsedMilliseconds}ms {bad}{ev}"); s.Dispose(); UnityEngine.Object.DestroyImmediate(root.gameObject); return bad == null;
    }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-only"); var only = k > 0 ? a[k + 1].Split(',') : null; bool tr = Array.IndexOf(a, "-trace") > 0; bool Want(string n) => only == null || only.Contains(n); var F = Vector3.forward; var flat = Quaternion.Euler(90, 0, 0);
        if (Want("settle")) Go("settle", (s, b) => b.Wait(4), r => Box(r, new Vector3(-3, 0, 3), new Vector3(3, 4, 9)), s => (s.Lad.Tip.y < 3 ? "ladder fell" : null), new Vector3(3, .05f, -3), new Vector3(0, .02f, 1.95f), Quaternion.Euler(16, 0, 0), 10, tr);
        if (Want("walk")) Go("walk", (s, b) => b.WalkTo(new Vector3(0, 0, 8)), null, s => s.Dad.Pos.y > .1f ? "floating" : null, new Vector3(0, .05f, -3), new Vector3(5, .1f, 0), flat, 10, tr);
        if (Want("pickup")) Go("pickup", (s, b) => b.PickUp(), null, s => s.Dad.Held < 2 ? "not holding" : Mathf.Abs(s.Lad.Up.y) > .4f ? $"not level {s.Lad.Up}" : s.Lad.Mid.y < .8f ? "not lifted" : null, new Vector3(0, .05f, -3), new Vector3(2, .1f, 0), flat, 20, tr);
        IEnumerator Lean(Sim s, Bot b, float h) { yield return b.PickUp(); var e = new Vector3(0, h, 6); yield return b.Lean(e, F); }
        foreach (float h in new[] { 2.8f, 4.0f, 5.0f }) if (Want("lean") || Want("lean" + h)) Go("lean" + h, (s, b) => Lean(s, b, h), r => Box(r, new Vector3(-3, 0, 6), new Vector3(3, h, 12)), s => Mathf.Max(s.Lad.Tip.y, s.Lad.Foot.y) < h ? $"ladder is not up: {s.Lad.Foot} {s.Lad.Tip}" : null, new Vector3(0, .05f, -4), new Vector3(2, .1f, -4), flat, 60, tr);
        IEnumerator Climb(Sim s, Bot b, float h) { yield return Lean(s, b, h); yield return b.ClimbOver(new Vector3(0, h, 6), F); }
        foreach (float h in new[] { 2.8f, 4.0f, 5.0f }) if (Want("climb") || Want("climb" + h)) Go("climb" + h, (s, b) => Climb(s, b, h), r => Box(r, new Vector3(-3, 0, 6), new Vector3(3, h, 12)), s => s.Dad.Pos.y < h - .1f ? $"not on the roof {s.Dad.Pos}" : null, new Vector3(0, .05f, -4), new Vector3(2, .1f, -4), flat, 60, tr);
        IEnumerator Hoist(Sim s, Bot b, float h) { yield return Climb(s, b, h); yield return b.Hoist(new Vector3(0, h, 6), F); }
        foreach (float h in new[] { 2.8f, 4.0f, 5.0f }) if (Want("hoist") || Want("hoist" + h)) Go("hoist" + h, (s, b) => Hoist(s, b, h), r => Box(r, new Vector3(-3, 0, 6), new Vector3(3, h, 12)), s => s.Dad.Pos.y < h - .1f || s.Lad.Mid.y < h ? $"dad {s.Dad.Pos} lad {s.Lad.Mid}" : null, new Vector3(0, .05f, -4), new Vector3(2, .1f, -4), flat, 90, tr);
        IEnumerator Bridge(Sim s, Bot b, float g) { yield return b.PickUp(); yield return b.Bridge(new Vector3(0, 6, 6), new Vector3(0, 6, 6 + g)); yield return b.Cross(new Vector3(0, 6, 6 + g)); yield return b.Retrieve(new Vector3(0, 6, 6 + g), F); }
        foreach (float g in new[] { 2.6f, 3.6f, 4.8f }) if (Want("bridge") || Want("bridge" + g)) Go("bridge" + g, (s, b) => Bridge(s, b, g), r => { Box(r, new Vector3(-3, 0, -6), new Vector3(3, 6, 6)); Box(r, new Vector3(-3, 0, 6 + g), new Vector3(3, 6, 18)); }, s => s.Dad.Pos.y < 5.9f || s.Lad.Mid.y < 5.9f ? $"dad {s.Dad.Pos} lad {s.Lad.Mid}" : null, new Vector3(0, 6.05f, -3), new Vector3(1, 6.1f, -3), flat, 90, tr);
        IEnumerator Vault(Sim s, Bot b, float g) { yield return b.PickUp(); yield return b.Vault(new Vector3(0, 6, 6), F); yield return b.Wait(.6f); }
        foreach (float g in new[] { 3.2f, 4.0f, 4.6f }) if (Want("vault") || Want("vault" + g)) Go("vault" + g, (s, b) => Vault(s, b, g), r => { Box(r, new Vector3(-3, 0, -10), new Vector3(3, 6, 6)); Box(r, new Vector3(-3, 0, 6 + g), new Vector3(3, 6, 20)); }, s => s.Dad.Pos.y < 5.8f || s.Dad.Pos.z < 6 + g ? $"dad {s.Dad.Pos}" : null, new Vector3(0, 6.05f, -5), new Vector3(1, 6.1f, -6), flat, 60, tr);
    }
}
