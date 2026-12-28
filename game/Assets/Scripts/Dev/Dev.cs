using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace WYUT
{
    /// <summary>
    /// Switches for testing and filming; does nothing in a normal game. The game can be told what to do from the command line and take its own picture, without a
    /// window:  tools/play.sh "new; wait 3; shot start; at 4; robot 4; shot roof"
    /// </summary>
    public class Dev : MonoBehaviour
    {
        Game G; static string[] args; RenderTexture cam, ui, res; Texture2D read; int w = 1920, h = 1080, errors; string first, dir; Material mat; int film = -1; string filmTo; readonly List<string> log = new();
        static string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; } static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        public static void Boot(Game g) { args = Environment.GetCommandLineArgs(); if (Arg("-do") == null) return; g.gameObject.AddComponent<Dev>().Go(g); }
        void Go(Game g)
        {
            G = g; G.Quiet = true; Application.logMessageReceived += (m, s, t) => { if (t is LogType.Exception or LogType.Error or LogType.Assert) { errors++; first ??= m + " | " + s; } }; if (Arg("-res") != null) { var p = Arg("-res").Split('x'); w = int.Parse(p[0]); h = int.Parse(p[1]); } Time.captureFramerate = Arg("-fps") != null ? int.Parse(Arg("-fps")) : 30; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; dir = Arg("-out") ?? "."; Directory.CreateDirectory(dir); if (Arg("-touch") != null) G.Keys.Now = Keys.Dev.Touch; if (Arg("-pad") != null) G.Keys.Now = Keys.Dev.Pad; if (Arg("-lite") != null) { G.Lite = true; QualitySettings.SetQualityLevel(1, true); }
            cam = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); res = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32); read = new Texture2D(w, h, TextureFormat.RGB24, false); mat = new Material(Shader.Find("Hidden/WYUT/Composite")); G.Ui.Film(ui); G.Eye.C.targetTexture = cam; StartCoroutine(Run_());
        }
        IEnumerator Run_()
        {
            if (Arg("-trace") != null) G.S.Dad.On += (e, v) => { if (e != "grab") Say($"  {G.R.Time:0.00} {e} {v:0}"); }; Thumbs.Test = new Vector2Int(w, h); G.Title(); foreach (var raw in Arg("-do").Split(';'))
            {
                var a = raw.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; string x = a.Length > 1 ? a[1] : "";
                switch (a[0])
                {
                    case "title": G.Title(); break; case "new": G.NewGame(x == "sup"); break; case "skip": G.FilmT = 99; yield return null; yield return null; break; case "page": G.Ui.Open(x == "none" ? "" : x); break; case "pause": G.Pause(true); break; case "resume": G.Pause(false); break; case "pointer": Prefs.I.Pointer = int.Parse(x); break; case "forget": G.Ui.Forget(); break; case "sel": G.Ui.Menu.Test(int.Parse(x)); break;
                    case "wait": for (float e = Time.time + F(x); Time.time < e;) yield return null; break; case "bench": { yield return new WaitForEndOfFrame(); void Shot(bool m) { var c = G.Eye.C; G.Mirror.Frame(c, G.W.Waters, w, h, m); if (!m) Shader.SetGlobalVector("_MirrorAt", new Vector4(-999, 0, 0, 0)); var rq = new RenderPipeline.StandardRequest { destination = cam }; RenderPipeline.SubmitRenderRequest(c, rq); var o = RenderTexture.active; RenderTexture.active = cam; read.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); RenderTexture.active = o; } double T(bool m) { for (int i = 0; i < 5; i++) Shot(m); double t0 = Time.realtimeSinceStartupAsDouble; for (int i = 0; i < 40; i++) Shot(m); return (Time.realtimeSinceStartupAsDouble - t0) * 25; } Say($"bench {x} {T(false):0.0} ms a frame, {T(true):0.0} with the mirror ({(G.Mirror.On ? 1 : 0)}) at {w}x{h}, quality {QualitySettings.GetQualityLevel()}"); break; }
                    case "shot": yield return Snap(Path.Combine(dir, x + ".jpg")); break;
                    case "at": At(G.W.Steps[Num(x)]); break; case "put": { var v = V(x); G.S.Dad.Teleport(v, a.Length > 2 ? F(a[2]) : 0); G.Keys.Face(a.Length > 2 ? F(a[2]) : 0); G.Eye.Snap(v); break; } case "lad": { var v = V(x); G.S.Lad.SetExt(a.Length > 5 ? F(a[5]) : 0, true); G.S.Lad.Teleport(v, Quaternion.Euler(F(a[2]), F(a[3]), F(a[4]))); Physics.SyncTransforms(); break; }
                    case "robot": { var q = x.Split('-'); int i0 = Num(q[0]), i1 = q.Length > 1 ? Num(q[1]) : i0; for (int i = i0; i <= i1; i++) { var t = G.W.Steps[i]; float t0 = G.R.Time; G.Robot = new Bot(G.S); G.Robot.I = G.S.Dad.In; G.Robot.Do(t.Plan(G.Robot)); while (G.Robot.Busy) yield return null; Say($"robot {i} {t.Name} {(G.Robot.Fail == null ? "ok" : "FAIL " + G.Robot.Fail)} {G.R.Time - t0:0.0}s"); if (G.Robot.Fail != null) break; } G.Keys.I = G.Robot.I; G.Keys.Fake = true; G.Robot = null; break; }
                    case "go": { G.Robot = new Bot(G.S); G.Robot.I = G.S.Dad.In; int i = Num(x); G.Robot.Do(G.W.Steps[i].Plan(G.Robot)); break; } case "bulb": { G.Robot = new Bot(G.S); G.Robot.I = G.S.Dad.In; G.Robot.Do(G.Robot.Bulb(() => G.R.Stage, () => G.Job.Pocket)); int f = 0; while (G.Robot.Busy) { if (Arg("-trace") != null && f++ % 4 == 0) { var d = G.S.Dad; Say($"{G.R.Time:0.0} {G.Robot.Doing} {d.Pos:F2} v {d.Rb.linearVelocity:F1} h{(d.L.On ? 1 : 0)}{(d.R.On ? 1 : 0)} climb {d.Climb} near {G.Job.Near} at {G.Job.At != null} work {G.Job.Work:0.0} strain {d.L.Strain:0} {d.R.Strain:0} lad {G.S.Lad.Foot:F1} {G.S.Lad.Tip:F1} pit {d.In.Pitch:0}"); } yield return null; } Say("bulb " + (G.Robot.Fail ?? "ok") + " " + G.R.Stage); G.Keys.I = G.Robot.I; G.Keys.Fake = true; G.Robot = null; break; } case "yell": G.Keys.Fake = true; G.Keys.BackHeld = 2; for (int i = 0; i < 3; i++) yield return null; G.Keys.BackHeld = 0; break; case "steps": for (int i = 0; i < G.W.Steps.Count; i++) Say($"{i} {G.W.Steps[i].Region}: {G.W.Steps[i].Name}"); break; case "free": if (G.Robot != null) { G.Keys.I = G.Robot.I; G.Keys.Fake = true; } G.Robot = null; break;
                    case "keys": { var I = G.Keys.I; I.Left = x.Contains('L'); I.Right = x.Contains('R'); I.Move = new Vector2((x.Contains('d') ? 1 : 0) - (x.Contains('a') ? 1 : 0), (x.Contains('w') ? 1 : 0) - (x.Contains('s') ? 1 : 0)); I.Jump = x.Contains('j'); I.Heave = x.Contains('h'); I.Extend = (x.Contains('e') ? 1 : 0) - (x.Contains('q') ? 1 : 0); I.Shuffle = (x.Contains('r') ? 1 : 0) - (x.Contains('f') ? 1 : 0); G.Keys.I = I; G.Keys.Fake = true; break; }
                    case "face": G.Keys.Face(F(x), a.Length > 2 ? F(a[2]) : 0); break; case "stage": G.R.Stage = int.Parse(x); break; case "best": G.R.Best = F(x); G.Settle(); break; case "ring": G.Folk.Ring(x == "" ? null : x); break; case "answer": G.Folk.Accept(); break; case "decline": G.Folk.Decline(); break; case "act": G.Str.Try(int.Parse(x), a.Length > 2 ? a[2] : "somebody"); break; case "say": G.Folk.Say(x, true); break; case "region": G.Ui.Region(int.Parse(x), 754); break; case "fell": G.Ui.Incident(F(x)); break; case "pref": JsonUtility.FromJsonOverwrite(raw[(raw.IndexOf('{'))..], Prefs.I); break; case "lit": G.R.Stage = 4; G.Lit(); break; case "back": G.Keys.BackHeld = 2; yield return null; yield return null; break;
                    case "cam": { var v = V(x); var to = V(a[2]); float fov = a.Length > 3 ? F(a[3]) : 50; G.Director = _ => { var q = G.Doug.P; var p = x.StartsWith('@') ? q + G.Doug.Yaw * v : v; var l = a[2].StartsWith('@') ? q + G.Doug.Yaw * to : to; G.Eye.T.SetPositionAndRotation(p, Quaternion.LookRotation(l - p)); G.Eye.C.fieldOfView = fov; }; break; } case "nocam": G.Director = null; break;
                    // for the trailer: fly from to lookFrom lookTo fovFrom fovTo seconds. A place that starts with @ is measured from Doug, and @@ from Doug without turning with him.
                    case "fly": { float t0 = Time.time, n = F(a[7]), f0 = F(a[5]), f1 = F(a[6]); string p0 = a[1], p1 = a[2], l0 = a[3], l1 = a[4]; Vector3 P(string s) { var v = V(s); return s.StartsWith("@@") ? G.Doug.P + v : s.StartsWith('@') ? G.Doug.P + G.Doug.Yaw * v : s.StartsWith('L') ? G.S.Lad.Mid + V(s[1..]) : v; } Vector3 soft = default; bool on = false; G.Director = _ => { float k = Mathf.Clamp01((Time.time - t0) / n); k = k * k * (3 - 2 * k); var p = Vector3.Lerp(P(p0), P(p1), k); var l = Vector3.Lerp(P(l0), P(l1), k); soft = on ? Vector3.Lerp(soft, l, 1 - Mathf.Exp(-9 * Time.deltaTime)) : l; on = true; G.Eye.T.SetPositionAndRotation(p, Quaternion.LookRotation(soft - p)); G.Eye.C.fieldOfView = Mathf.Lerp(f0, f1, k); }; break; }
                    case "off": { if (G.Robot != null) G.Keys.I = G.Robot.I; G.Robot = null; var I = G.Keys.I; I.Left = I.Right = false; I.Move = default; G.Keys.I = I; G.Keys.Fake = true; break; } case "shove": G.S.Dad.Rb.linearVelocity += V(x); break; case "ladshove": G.S.Lad.Rb.linearVelocity += V(x); if (a.Length > 2) G.S.Lad.Rb.angularVelocity += V(a[2]); break;
                    case "gary": G.Folk.Pose(G.Folk.Gary, V(x), F(a[2])); break; case "pam": G.Folk.Pose(G.Folk.Pam, V(x), F(a[2])); break; case "until": { while (G.Robot != null && G.Robot.Busy && !G.Robot.Doing.StartsWith(x.Replace('_', ' '))) yield return null; Say("until " + x + " " + (G.Robot?.Doing ?? "-")); break; } case "time": G.S.Time = F(x); break; case "hold": G.Folk.Posed = true; G.Folk.Hush(); break; case "state": Say($"dad {G.S.Dad.Pos:F2} held {G.S.Dad.Held} climb {G.S.Dad.Climb} down {G.S.Dad.Down} grounded {G.S.Dad.Grounded} lad {G.S.Lad.Foot:F2} {G.S.Lad.Tip:F2} stage {G.R.Stage} t {G.R.Time:0.0} region {G.R.BestRegion} gary {G.Folk.Gary.On} {G.Folk.Gary.At:F1} perches {G.Folk.Perched}/{G.W.Steps.Count} falls {G.R.Falls} fps {G.Fps:0}"); break;
                    case "save": G.R.Store(G.S, G.W); break; case "load": G.Continue(); break; case "film": film = 0; filmTo = Path.Combine(dir, x); Directory.CreateDirectory(filmTo); StartCoroutine(Rolling()); break; case "cut": film = -1; break;
                    default: Say("what is " + a[0]); break;
                }
            }
            Say($"done errors {errors} {first}"); Console.WriteLine(string.Join("\n", log)); Application.Quit(errors > 0 ? 2 : 0);
        }
        int Num(string s) => int.TryParse(s, out int n) ? n : G.W.Steps.FindIndex(t => t.Name.Replace(' ', '_') == s); static Vector3 V(string s) { var q = s.TrimStart('@', 'L').Split(','); return new Vector3(F(q[0]), F(q[1]), F(q[2])); }
        void Say(string s) { log.Add("DEV " + s); Debug.Log("DEV " + s); }
        void At(World.Step t) { G.W.Reset(); G.S.Lad.SetExt(t.Ext, true); G.S.Dad.Teleport(t.Dad + Vector3.up * .05f, t.Yaw); G.S.Lad.Teleport(t.Foot, t.Rot); Physics.SyncTransforms(); G.Keys.Face(t.Yaw); var i = G.S.Dad.In; i.Yaw = t.Yaw; i.Pitch = 0; i.Left = i.Right = false; G.S.Dad.In = i; G.Eye.Snap(t.Dad); G.R.Best = Mathf.Max(G.R.Best, t.Dad.y); G.R.BestRegion = World.RegionAt(t.Dad); G.Settle(); }
        void Film() { var c = G.Eye.C; G.Mirror.Frame(c, G.W.Waters, w, h, true); var rq = new RenderPipeline.StandardRequest { destination = cam }; if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else c.Render(); }
        IEnumerator Rolling() { while (film >= 0) { yield return Snap(Path.Combine(filmTo, $"{film++:00000}.jpg"), 95); } }
        IEnumerator Snap(string file, int q = 90)
        {
            yield return new WaitForEndOfFrame(); Film(); mat.SetTexture("_UiTex", Arg("-nohud") != null ? Texture2D.blackTexture : ui); Graphics.Blit(cam, res, mat, 0); var o = RenderTexture.active; RenderTexture.active = res; read.ReadPixels(new Rect(0, 0, w, h), 0, 0); read.Apply(); RenderTexture.active = o; File.WriteAllBytes(file, read.EncodeToJPG(q)); if (q == 90) yield return null;
        }
    }
}
