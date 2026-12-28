using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace WYUT
{
    /// <summary>The evening. Builds the mountain, runs the clock, and passes messages between the man, the ladder, the neighbours and the speakers.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I; public enum Mode { Boot, Title, Play, Pause, Film, Credits }
        public Mode Now = Mode.Boot; public Transform Root; public World W; public Sim S; public Body Doug; public Eye Eye; public Sound Snd; public Run R; public Folk Folk; public Fx Fx; public Air Air; public Mirror Mirror; public Keys Keys; public Hud Ui; public Stream Str; public Job Job; public bool Lite;
        float acc, save, dusk = -1, flash, back, apart, garyWait, lastV; double idle; public float FilmT; public int Film; Vector3 filmA; Quaternion filmQ; bool falling, ladFalling; float fallFrom, ladFrom, settle, ladSettle, airT; int song = -1; public float Fps = 60; public Bot Robot; Light sun; public System.Action<int> Entered; public System.Action<float, bool> Fell;
        /// <summary>Set by the trailer and the tests: takes over the camera, and nobody saves anything.</summary>
        public System.Action<float> Director; public bool Quiet;
        void Awake() { I = this; Application.targetFrameRate = Application.isMobilePlatform ? 60 : -1; Application.runInBackground = true; Screen.sleepTimeout = SleepTimeout.NeverSleep; Root = transform; Keys = new Keys(); Lite = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer; int q = Prefs.I.Quality; if (q < 0) q = Lite ? 1 : 0; else Lite = q > 0; QualitySettings.SetQualityLevel(q, true); }
        IEnumerator Start()
        {
            Refs.I.Bind(); Ui = new Hud(this); yield return null; yield return null; Build(); yield return null; Dev.Boot(this); if (Now == Mode.Boot) Title();
        }
        void Build()
        {
            sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; Air = new Air(sun); RenderSettings.skybox = new Material(Refs.I.Sky); RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; Look.Volume(Lite); Air.Set(0);
            var w = new GameObject("World").transform; w.SetParent(Root, false); W = new World(w, true); S = new Sim(w) { WaterY = World.SeaY }; S.Movers.AddRange(W.Movers); W.Attach(S); Doug = new Body(Root, W.People); Eye = new Eye(Lite); Mirror = new Mirror(Lite); Snd = new Sound(Root); Fx = new Fx(Root) { Max = Lite ? 350 : 900 }; R = new Run(); Folk = new Folk(this); Str = new Stream(this); Job = new Job(this); Folk.Subtitle = Ui.Say; Str.Did = Ui.Heckle; S.Wind = p => W.LocalWind(p) + Str.Wind; S.Dad.On += Did; S.OnHit = Hit; W.Noise = (n, p) => Snd.Play(n switch { "crack" => "stone", "slab" => "thud2", "creak" => "crane", _ => "thud2" }, p, 1, n == "crack" ? 1.2f : 1); W.Boing = v => { Snd.Play("boing", S.Dad.Pos, Mathf.Clamp01(v / 9), 1.1f - v * .02f); Doug.Land(v * .5f); }; W.Zapped = p => { Fx.Bolt(p); Fx.Sparks(p, 3); flash = 1; Snd.Play("thunder", p, 1, 1, .1f, .3f); Eye.Shake(.9f); R.Zaps++; };
            Doug.Step = (p, heavy) => { string g = Feel(S.Dad.GroundCol); if (S.Dad.OnLadder) { Snd.Play(Random.value < .5f ? "tink1" : "tink2", p, .35f, .8f); return; } string s = g switch { "grass" => "step_grass" + Random.Range(0, 4), "snow" or "ice" => "step_snow" + Random.Range(0, 4), "wood" => "step_wood" + Random.Range(0, 3), _ => "step" + Random.Range(0, 4) }; Snd.Play(s, p, heavy ? .5f : .4f, heavy ? .92f : 1, .05f); if (g is "snow" or "grass") Fx.Puff(p, .1f, g); };
            foreach (var m in W.Gondolas) { Snd.Loop("wheel", m, .35f, 30); break; } if (W.Train.Count > 0) Snd.Loop("coaster", W.Train[0], .9f, 80); foreach (var m in W.Movers) if (m.Name.Contains("crane")) { Snd.Loop("crane", m, .5f, 45); break; } for (int i = 0; i < W.Cars.Count; i += 4) Snd.Loop("engine", W.Cars[i], .5f, 26); Rewind();
        }
        public void Settle() { dusk = -1; fallFrom = ladFrom = S.Dad.Pos.y; falling = ladFalling = false; ladFrom = S.Lad.Mid.y; }
        static string Feel(Collider c) => c && c.sharedMaterial ? c.sharedMaterial.name.Split(' ')[0] : "stone";

        // ------------------------------------------------------------------ starting and stopping
        void Rewind() { W.Reset(); S.Time = 0; S.Lad.SetExt(0, true); S.Dad.Teleport(World.Spawn, 60); S.Lad.Teleport(new Vector3(-6.6f, 2.8f, -59.8f), Quaternion.Euler(90, 0, 0)); foreach (var m in W.Movers) m.Jump(0); Physics.SyncTransforms(); fallFrom = World.Spawn.y; ladFrom = 3; falling = ladFalling = false; Job.Clear(); }
        public void Title() { if (Now == Mode.Play || Now == Mode.Pause) Save(); Now = Mode.Title; Time.timeScale = 1; Snd.Ring(false); Folk.Hush(); Free(true); idle = S.Time; dusk = -1; Snd.Music("title", true); Ui.Open("title"); Keys.LetGo(); }
        public void NewGame(bool supervised) { Run.Forget(); R = new Run { Supervised = supervised }; Rewind(); Folk.Fresh(); Begin(); Film = 1; FilmT = 0; Now = Mode.Film; Snd.NoMusic(); }
        public void Continue() { var r = Run.Load(); if (r == null) { NewGame(false); return; } R = r; Rewind(); Folk.Fresh(); R.Restore(S, W); Folk.Greeted(R.Told); fallFrom = S.Dad.Pos.y; Begin(); Keys.Keep(S.Dad.L.On, S.Dad.R.On); Now = Mode.Play; }
        void Begin() { Ui.Open(""); Eye.Film = false; Eye.Snap(S.Dad.Pos); Keys.LetGo(); Keys.Face(R.Yaw == 0 && R.Time == 0 ? 60 : R.Yaw, R.Pitch); acc = 0; song = -1; dusk = -1; Free(false); save = 2; apart = 0; }
        public void Pause(bool on) { if (on && Now is Mode.Play or Mode.Film && on) { Now = Mode.Pause; Save(); Ui.Open("pause"); Free(true); Snd.Hold(true); } else if (!on && Now == Mode.Pause) { Now = Film > 0 ? Mode.Film : Mode.Play; Ui.Open(""); Free(false); Snd.Hold(false); if (Now == Mode.Play) Keys.Keep(Keys.Latch ? Keys.I.Left : S.Dad.L.On, Keys.Latch ? Keys.I.Right : S.Dad.R.On); else Keys.LetGo(); } }
        public void Save() { if (Quiet || Robot != null || R == null || R.Stage >= 5 || Now is Mode.Boot or Mode.Title or Mode.Credits) return; R.Store(S, W); }
        /// <summary>The mouse belongs to the menu or to the ladder.</summary>
        public void Free(bool on) { bool m = Keys.Now != Keys.Dev.Touch; Cursor.lockState = on || !m ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on && Keys.Now == Keys.Dev.Mouse; }
        void OnApplicationPause(bool p) { if (p && Now == Mode.Play) Pause(true); } void OnApplicationFocus(bool f) { if (!f && Now == Mode.Play && !Quiet && Robot == null) Pause(true); } void OnApplicationQuit() { Save(); Str?.Close(); } void OnDestroy() { S?.Dispose(); Str?.Close(); }

        // ------------------------------------------------------------------ what happened
        void Did(string e, float v)
        {
            var d = S.Dad; var p = d.Pos; switch (e)
            {
                case "grab": if (v > .05f) Snd.Play("grab", p + Vector3.up, .7f, 1, .06f); else Snd.Play("tink1", p + Vector3.up, .28f, 1.15f, .06f); break; case "slip": Snd.Play("cloth", p + Vector3.up, .8f, 1.3f); Snd.Play("grunt2", p + Vector3.up, .6f, 1, .8f); break; case "ledge": Snd.Play("grab", p + Vector3.up * 2, .8f, .8f); break;
                case "jump": R.Jumps++; Snd.Play("grunt" + Random.Range(1, 4), p + Vector3.up, .32f, 1.06f, .5f); break; case "mantle": Snd.Play("grunt" + Random.Range(1, 4), p + Vector3.up, .5f, 1, .3f); Snd.Play("cloth", p, .5f); break; case "getup": Snd.Play("cloth", p, .6f); Snd.Play("grunt3", p, .5f, .9f); break; case "extend": Snd.Extending(S.Lad.Mid); break;
                case "land": if (v > 1.5f) { Doug.Land(v); Snd.Play(v > 5 ? "thud" : "step0", p, Mathf.Clamp01(v / 9), 1); Fx.Puff(p, v / 9, Feel(d.GroundCol)); if (v > 5) Eye.Shake(v / 26); } break;
                case "crash": Snd.Play(v > 11 ? "thud2" : "thud", p, Mathf.Clamp01(v / 13), 1, .12f); if (v > 9) Snd.Play("yell", p, .0f); Fx.Puff(p, v / 9, Feel(d.GroundCol)); Eye.Shake(Mathf.Clamp01(v / 18)); break; case "zap": Snd.Play("grunt2", p, .9f, 1.3f); break;
            }
        }
        void Hit(string who, Vector3 at, float imp, float slip, Collider c) { if (who != "ladder") return; string f = Feel(c); Snd.Clang(at, imp, slip, f); if (slip > .5f && imp > .3f) Snd.Scraping(at, slip * .35f * (f is "grass" or "snow" ? .4f : 1)); if (imp > 22 && f is "metal" or "stone" && imp > 22) Fx.Sparks(at, imp / 40); if (imp > 14) { Fx.Puff(at, imp / 90, f); Eye.Shake(Mathf.Clamp01(imp / 160) / (1 + (at - S.Dad.Pos).magnitude * .15f)); } }

        // ------------------------------------------------------------------ one tick
        void Tick(in Inp i)
        {
            var d = S.Dad; var l = S.Lad; bool wet = d.Swimming; S.Tick(i); Job.Tick(Sim.Dt); if (R.Stage < 5) R.Time += Sim.Dt; var p = d.Pos; bool held = d.Grounded || d.L.On || d.R.On || d.Swimming; if (d.Swimming && !wet) { float v = -d.PrevV.y; Fx.Splash(new Vector3(p.x, d.WaterY, p.z), v / 10); Snd.Play("splash", p, Mathf.Clamp01(.3f + v / 12)); R.Swims++; }
            // how far did he fall
            if (held && !d.Down) { if (falling) { settle += Sim.Dt; if (settle > .25f) { falling = false; float h = fallFrom - p.y; if (h > 2.5f) Landed(h); fallFrom = p.y; } } else fallFrom = p.y; airT = 0; } else { settle = 0; airT += Sim.Dt; fallFrom = Mathf.Max(fallFrom, p.y); if (airT > .3f) falling = true; }
            var m = l.Mid; if (d.Held > 0) { ladFalling = false; ladFrom = m.y; } else { ladFrom = Mathf.Max(ladFrom, m.y); bool still = l.Rb.linearVelocity.magnitude < .5f; if (!ladFalling && ladFrom - m.y > 3 && l.Rb.linearVelocity.y < -3) { ladFalling = true; ladSettle = 0; if (d.Pos.y > m.y - 3) Folk.LadderFell(ladFrom - m.y); } if (still) { ladSettle += Sim.Dt; if (ladSettle > .6f) { if (ladFalling) { float h = ladFrom - m.y; R.LadderFalls++; R.LadderLongest = Mathf.Max(R.LadderLongest, h); } ladFalling = false; ladFrom = m.y; } } else ladSettle = 0; }
            if (d.Climb && !d.Grounded && d.Rb.linearVelocity.y > .1f) R.Climbed += d.Rb.linearVelocity.y * Sim.Dt; if (held && !d.Down && R.Stage < 5) Arrive(p, d, l);
        }
        void Arrive(Vector3 p, Dad d, Ladder l)
        {
            R.Best = Mathf.Max(R.Best, p.y); int r = World.RegionAt(p); if (d.Grounded && r > R.BestRegion && r < 9) { for (int i = R.BestRegion + 1; i <= r; i++) R.Splits[i] = R.Time; R.BestRegion = r; Entered?.Invoke(r); Ui.Region(r, R.Time); if (r != 8) Snd.Music(Sound.SongFor(r)); if (r is 2 or 5 or 7) Folk.Say("doug_up", false, 2.5f); }
            if (R.Supervised && d.Grounded && (S.Ticks & 31) == 0) { int s = Folk.StepAt; if (s > R.Point && (p - W.Steps[s].Dad).magnitude < 3.2f && (l.Mid - p).magnitude < 5 && R.Stage < 4) { R.Point = s; Ui.Note("Checkpoint. Pam wrote it down."); Snd.Flat("lock", .7f, 1.2f); } }
            if (R.Stage == 4 && d.Held == 0 && d.Grounded && new Vector2(l.Mid.x - World.Garage.x, l.Mid.z - World.Garage.z).magnitude < 3.6f && l.Mid.y < 6 && l.Rb.linearVelocity.magnitude < .3f && (p - World.Garage).magnitude < 9) Done();
        }
        void Landed(float h) { R.Falls++; R.Longest = Mathf.Max(R.Longest, h); Folk.Fell(h, false); Fell?.Invoke(h, false); if (h > 6) Ui.Incident(h); }

        // ------------------------------------------------------------------ the two endings
        public void Lit() { R.TopTime = R.Time; Snd.Flat("bulb_on", 1); Snd.Music("win", true); Film = 2; FilmT = 0; filmA = Eye.T.position; filmQ = Eye.T.rotation; if (Now == Mode.Play) Now = Mode.Film; Folk.Say("doug_done_0", true, 2.5f); }
        void Done() { R.Stage = 5; float t = R.Time; bool best = Run.BestTime == 0 || t < Run.BestTime; if (Robot == null && !Quiet) { if (best && !R.Supervised) Run.BestTime = t; Run.Forget(); } Film = 3; FilmT = 0; filmA = Eye.T.position; filmQ = Eye.T.rotation; if (Director == null) Now = Mode.Film; Folk.Ring("wife_end_0"); Snd.Music("credits"); }

        // ------------------------------------------------------------------ help from Gary
        /// <summary>The ladder is somewhere above you and you are not. Gary can fix that.</summary>
        public bool CanYell => !R.Supervised && R.Stage != 5 && Apart && garyWait <= 0; public bool Apart => S.Dad.Held == 0 && S.Dad.Grounded && S.Lad.Foot.y > S.Dad.Pos.y + 2.6f && S.Lad.Tip.y > S.Dad.Pos.y + 2.6f; public float ApartFor => apart;
        public bool CanReturn => R.Supervised && R.Stage < 5;
        void Yell()
        {
            Snd.Play("yell", S.Dad.Pos + Vector3.up * 1.5f, 1); garyWait = 14; R.Told |= 1 << 12; StartCoroutine(Toss());
        }
        IEnumerator Toss()
        {
            for (float t = 0; t < 1.9f; t += Time.deltaTime) { if (Now != Mode.Play) t -= Time.deltaTime; yield return null; } if (!Apart) yield break; var d = S.Dad; var a = S.Lad.Rb.worldCenterOfMass; Vector3 to = d.Pos; for (int i = 0; i < 16; i++) { var q = d.Pos + Quaternion.Euler(0, i * 67, 0) * Vector3.forward * (3 + i * .2f); if (Physics.Raycast(q + Vector3.up * 3, Vector3.down, out var h, 5, Lay.Solid) && Mathf.Abs(h.point.y - d.Pos.y) < .7f && h.normal.y > .9f && !Physics.CheckSphere(q + Vector3.up * 1.6f, 1.1f, Lay.Solid)) { to = h.point; break; } }
            float up = 2.6f, vy = Mathf.Sqrt(2 * 9.81f * up), T = vy / 9.81f + Mathf.Sqrt(2 * (a.y + up - to.y) / 9.81f); var v = (to - a) / T; v.y = vy; v.x = Mathf.Clamp(v.x, -30, 30); v.z = Mathf.Clamp(v.z, -30, 30); Physics.IgnoreLayerCollision(Lay.Ladder, Lay.World, true); S.Lad.Rb.linearVelocity = v; S.Lad.Rb.angularVelocity = Random.onUnitSphere * 1.5f; Snd.Play("clang3", a, 1); Folk.Say("gary_ladder", true, .4f); R.Returns++;
            for (float t = 0; t < .75f; t += Time.deltaTime) { if (Now != Mode.Play) t -= Time.deltaTime; yield return null; } Physics.IgnoreLayerCollision(Lay.Ladder, Lay.World, false);
        }
        public void ReturnNow() => Return();
        void Return() { var s = W.Steps[R.Point]; R.Returns++; S.Lad.SetExt(s.Ext, true); S.Dad.Teleport(s.Dad + Vector3.up * .05f, s.Yaw); S.Lad.Teleport(s.Foot, s.Rot); Physics.SyncTransforms(); Eye.Snap(s.Dad); Keys.LetGo(); Keys.Face(s.Yaw); fallFrom = s.Dad.y; falling = ladFalling = false; ladFrom = s.Foot.y; Snd.Flat("lock", .8f); Job.Clear(); }

        // ------------------------------------------------------------------ one frame
        void Update()
        {
            if (Now == Mode.Boot) { Ui?.Frame(Time.unscaledDeltaTime); return; } float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); if (Quiet && Time.captureDeltaTime > 0) dt = Time.captureDeltaTime; Fps = Mathf.Lerp(Fps, 1 / Mathf.Max(.001f, dt), .04f); Keys.Frame(dt, Now == Mode.Play); var d = S.Dad; var l = S.Lad; float k = 1;
            if (Keys.Pause && Robot == null) { if (Now == Mode.Play || Now == Mode.Film && Film != 3) Pause(true); else if (Now == Mode.Pause) Ui.Back(); else if (Now == Mode.Title || Now == Mode.Credits) Ui.Back(); }
            if (Now == Mode.Film && Keys.Any && Film == 1 && FilmT > .4f) FilmT = 99;
            bool run = Now is Mode.Play or Mode.Film or Mode.Credits; if (run)
            {
                Inp i = Keys.I; if (Now != Mode.Play) { i = d.In; i.Move = Vector2.zero; i.Jump = false; i.Extend = i.Shuffle = 0; if (Film == 1) i.Left = i.Right = false; }
                acc += dt; int n = 0; while (acc >= Sim.Dt && n++ < 12) { if (Robot != null) i = Robot.Next(); Tick(i); i.Jump &= n < 1; acc -= Sim.Dt; } if (acc >= Sim.Dt) acc = 0; k = acc / Sim.Dt; W.Draw(k); if (Keys.Latch) { bool out_ = d.Down && Keys.Now != Keys.Dev.Touch; Keys.Open(d.L.Torn || out_, d.R.Torn || out_); } if (Now == Mode.Play) Extras(dt, d, l);
            }
            else if (Now == Mode.Title) { idle += dt; W.Show_(idle); }
            if (Now != Mode.Pause) { Doug.Phone = Folk.OnCall; Doug.Frame(d, l, k, dt); Job.Frame(dt); } var v = d.Rb.linearVelocity; if (Director != null) { Director(dt); if (Film == 2) FilmT += dt; } else if (Now is Mode.Film or Mode.Credits) Filming(dt, v); else if (Now == Mode.Title) TitleShot(dt); else if (Now == Mode.Play) Eye.Frame(dt, Doug.P, v, Keys.I, d, l);
            // the light
            float want = Now == Mode.Title ? .06f : Mathf.Clamp01((Mathf.Max(R.Best, d.Pos.y) - 5) / 200); dusk = dusk < 0 ? want : Mathf.MoveTowards(dusk, want, dt * .02f); flash = Mathf.MoveTowards(flash, 0, dt * 3.2f); Air.Flash = flash * flash * (Random.value > .3f ? 1 : .4f); Air.Set(dusk); float power = R.Stage < 4 || Now == Mode.Title ? 0 : Film == 2 ? Glow(FilmT) : 1; Air.Bulb(World.BulbAt + Vector3.up * .1f, power * (Film == 2 ? 1.75f : 1.0f), Film == 2 ? Mathf.Lerp(6, 1400, Mathf.Pow(Mathf.Clamp01((FilmT - 1.5f) / 13), 2.2f)) : 1400); W.Storm = R.Stage < 4;
            var eye = Eye.T; if (Now != Mode.Pause) { if (run) Folk.Frame(dt); float y = eye.position.y; Fx.Weather(eye.position, eye.forward, W.LocalWind(eye.position) + Str.Wind, Mathf.Clamp01((y - 134) / 12) * (y < 172 ? 1 : .55f), run && World.Sliding(S.Time) ? World.SlideAt(S.Time) : null, dt); if (power > 0) { float s = power * (1 + .05f * Mathf.Sin(Time.time * 40)); var lamp = World.BulbAt + Vector3.up * .14f; var near = lamp + (eye.position - lamp).normalized * .22f; Fx.Light(near, new Color(1, .80f, .46f, 1) * (3 * s), .55f * s, .001f); Fx.Light(near, new Color(1, .62f, .26f, .6f) * (1.3f * s), 4.2f * s + (eye.position - World.BulbAt).magnitude * .012f, .001f); } Fx.Frame(eye, dt); }
            float ch = run && d.Pos.y > 172 && W.Storm && l.Mid.y > 172 ? World.Charge(S.Time) : 0; if (ch > 0 && Random.value < ch * .8f) Fx.Sparks(Vector3.Lerp(l.Foot, l.Tip, Random.value), .1f); Snd.Frame(eye.position, Now == Mode.Title ? World.Spawn : d.Pos, v, dt, Now is Mode.Play or Mode.Film, Str.Blowing, run && World.Sliding(S.Time) ? World.SlideAt(S.Time) : null, ch, Now == Mode.Title); Str.Frame(dt); Ui.Frame(dt); if (!Eye.C.targetTexture) Mirror.Frame(Eye.C, W.Waters, Eye.C.pixelWidth, Eye.C.pixelHeight);
        }
        void Extras(float dt, Dad d, Ladder l)
        {
            if (Keys.Answer && Folk.Ringing) Folk.Accept(); else if (Keys.Decline && Folk.Ringing) Folk.Decline(); garyWait -= dt; apart = Apart ? apart + dt : 0; if (Keys.BackHeld > .7f && back <= 0) { back = 1; if (CanReturn) Return(); else if (CanYell) Yell(); } if (Keys.BackHeld == 0) back = 0;
            int r = World.RegionAt(d.Pos); if (song < 0) { song = r; if (R.Time > 5) Snd.Music(Sound.SongFor(r)); } else if (r != song && d.Grounded) { song = r; if (R.Stage < 4) Snd.Music(Sound.SongFor(r)); } save -= dt; if (save <= 0) { save = 2; Save(); } if (Cursor.lockState != CursorLockMode.Locked && Keys.Now == Keys.Dev.Mouse && Keys.Any) Free(false);
        }
        static float Glow(float t) { if (t < 1) return 0; t -= 1; float f = t < .5f ? (Mathf.PerlinNoise(t * 22, 0) > .5f ? .3f : 0) : 1; return f * Mathf.SmoothStep(.2f, 1, Mathf.Clamp01((t - .4f) / 3)); }
        void TitleShot(float dt)
        {   // low in the front garden, the ladder waiting and the whole job behind it
            float t = Time.unscaledTime; Eye.T.position = new Vector3(-9.2f + Mathf.Sin(t * .05f) * .8f, 3.0f + Mathf.Sin(t * .07f) * .25f, -66.4f); Eye.T.rotation = Quaternion.Euler(-13 + Mathf.Sin(t * .06f), 5 + Mathf.Sin(t * .043f) * 2.5f, 0); Eye.C.fieldOfView = 64;
        }
        void Filming(float dt, Vector3 v)
        {
            FilmT += dt; var E = Eye.T; var d = S.Dad; if (Film == 1)
            {   // from the bulb all the way down to him
                float a = 5.2f; if (FilmT >= a + 1.6f) { Film = 0; Now = Mode.Play; Eye.Snap(d.Pos); Eye.Frame(dt, Doug.P, v, Keys.I, d, S.Lad); Ui.Start(); Folk.Say("doug_start_0", false, .4f); Folk.CallWait = 26; return; }
                Eye.Snap(d.Pos); for (int i = 0; i < 3; i++) Eye.Frame(.1f, Doug.P, Vector3.zero, Keys.I, d, S.Lad); var p1 = E.position; var q1 = E.rotation; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((FilmT - 1.4f) / (a - 1))); var p0 = new Vector3(-6.4f, 6.2f, -88); var look = Quaternion.LookRotation(World.BulbAt - p0); E.position = Vector3.Lerp(p0, p1, k * k); E.rotation = Quaternion.Slerp(look, q1, k); Eye.C.fieldOfView = Mathf.Lerp(2.6f, Prefs.I.Fov, Mathf.Pow(Mathf.SmoothStep(0, 1, Mathf.Clamp01((FilmT - .8f) / 3.6f)), 1.6f)); return;
            }
            if (Film == 2)
            {   // the light goes on, and the camera leaves
                float t = FilmT; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 2.2f) / 15)); float ang = (200 + t * 5) * Mathf.Deg2Rad, rad = Mathf.Lerp(3.2f, 175, k * k * k + .06f * k); var to = World.BulbAt + new Vector3(Mathf.Sin(ang) * rad, Mathf.Lerp(.7f, 46, k * k), Mathf.Cos(ang) * rad); float b = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 2.4f)); E.position = Vector3.Lerp(filmA, to, b); E.rotation = Quaternion.Slerp(filmQ, Quaternion.LookRotation(World.BulbAt - new Vector3(0, 30 * k * k, 0) - to), b); Eye.C.fieldOfView = Mathf.Lerp(Eye.C.fieldOfView, 56, dt);
                if (t > 20 && !Folk.Ringing && !Folk.OnCall && !ringed) { ringed = true; Folk.Ring("wife_bulb_0"); } if (Folk.Ringing && (Keys.Answer || Keys.Decline || Folk.RingFor > 3.2f)) Folk.Accept(); if (ringed && !Folk.Ringing && !Folk.OnCall) { ringed = false; Film = 0; if (Director == null) Now = Mode.Play; Eye.Snap(d.Pos); Ui.Objective(true); Snd.NoMusic(); Folk.CallWait = 200; } return;
            }
            if (Film == 3)
            {
                float t = FilmT; if (Folk.Ringing && Folk.RingFor > 2.5f) Folk.Accept(); float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 12)); var to = new Vector3(Mathf.Lerp(-9, -1.5f, k), Mathf.Lerp(3.4f, 9, k), Mathf.Lerp(-61, -84, k)); E.position = Vector3.Lerp(filmA, to, Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 3))); E.rotation = Quaternion.Slerp(filmQ, Quaternion.Euler(Mathf.Lerp(-2, -17, k), Mathf.Lerp(5, -2, k), 0), Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 3))); if (t > 9.5f && Now == Mode.Film && Director == null) { Now = Mode.Credits; Free(true); Ui.Open("credits"); if (Folk.Gary.On) Folk.Say("gary_end_0", false, 4); }
            }
        }
        bool ringed;
    }
}
