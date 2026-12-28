using System;
using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// The other people. Gary, who is always already up there; Doug's wife, who is on the phone; her father, who is behind her; and Pam from occupational safety.
    /// Nobody walks anywhere: they change places while you are looking the other way, which is how Gary does it.
    /// </summary>
    public class Folk
    {
        [Serializable] class Line { public string id = "", who = "", text = ""; } [Serializable] class Book { public Line[] l = null; }
        readonly Dictionary<string, Line> lines = new(); readonly Dictionary<string, List<string>> packs = new(); readonly Dictionary<string, int> next = new(); readonly Game G; readonly System.Random rng = new();
        public class Person { public Rig R; public Transform T; public string Kind; public Vector3 At; public float Yaw, Look, Unseen, Sip, Talk; public bool On, Sit; public CapsuleCollider Col; public Transform A, B; public float Seed; }
        public readonly Person Gary, Pam; readonly List<Person> crowd = new(); readonly List<(Vector3 p, float yaw)> perch = new(); int perchAt = -1; float garyIdle = 6, garyHush, busy, pamT, pamNote, crowdT, hoaT; int greeted = -1; public int StepAt { get; private set; }
        readonly Queue<(string id, float wait)> say = new(); float sayWait;
        // the telephone
        public bool Ringing, OnCall; public float RingFor, CallWait = 150; int rang; string pending; public bool Again; float callEnd; public string Caller => "Honey"; public Action<string, string, float> Subtitle;
        static readonly Dictionary<string, string> Names = new() { ["wife"] = "Wife", ["gary"] = "Gary", ["walt"] = "Her dad", ["pam"] = "Pam, OSHA", ["doug"] = "Doug" };
        public Folk(Game g)
        {
            G = g; foreach (var l in JsonUtility.FromJson<Book>(Resources.Load<TextAsset>("Lines").text).l) { lines[l.id] = l; var k = l.id[..l.id.LastIndexOf('_')]; if (!packs.TryGetValue(k, out var p)) packs[k] = p = new(); p.Add(l.id); }
            Gary = Make("gary", true); Pam = Make("pam", false); Gary.A = Kit.Spawn("lawnchair", g.Root, g.W.People).transform; Gary.B = Kit.Spawn("beer", g.Root, g.W.People).transform; Pam.A = Board(); Show(Gary, false); Show(Pam, false); Perches();
        }
        Transform Board() => Kit.Spawn("pam", G.Root, G.W.People, 0, "clip").transform;
        Person Make(string who, bool sit) { var t = new GameObject(who).transform; t.SetParent(G.Root, false); var p = new Person { R = new Rig(t, who, G.W.People), T = t, Kind = who, Sit = sit, Seed = (float)rng.NextDouble() * 9 }; var c = new GameObject(who + " himself") { layer = Lay.World }; c.transform.SetParent(G.Root, false); p.Col = c.AddComponent<CapsuleCollider>(); p.Col.radius = .3f; p.Col.height = sit ? 1.35f : 1.75f; p.Col.center = new Vector3(0, p.Col.height / 2, 0); p.Col.sharedMaterial = Phys.Get("wood"); return p; }
        void Show(Person p, bool on) { p.On = on; p.T.gameObject.SetActive(on); p.Col.gameObject.SetActive(on); if (p.A) p.A.gameObject.SetActive(on); if (p.B) p.B.gameObject.SetActive(on); }
        void Place(Person p, Vector3 at, float yaw) { p.At = at; p.Yaw = p.Look = yaw; p.T.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); p.Col.transform.position = at; p.Unseen = 0; if (p.Sit && p.A) p.A.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); }

        // ------------------------------------------------------------------ where people can stand
        /// <summary>A flat, empty spot near here, out of the way of these points.</summary>
        static bool Spot(Vector3 c, float r0, float r1, IList<Vector3> avoid, out Vector3 at, float dy = .5f, int tries = 40, int seed = 0)
        {
            at = default; float best = -1; for (int i = 0; i < tries; i++) { float a = (i * 137.5f + seed * 31) * Mathf.Deg2Rad, r = Mathf.Lerp(r0, r1, (i * 7 % tries) / (float)tries); var p = c + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); if (!Physics.Raycast(p + Vector3.up * 1.7f, Vector3.down, out var h, 1.7f + dy, 1 << Lay.World, QueryTriggerInteraction.Ignore) || h.normal.y < .97f) continue; p = h.point; if (Physics.CheckCapsule(p + Vector3.up * .5f, p + Vector3.up * 1.5f, .42f, Lay.Solid, QueryTriggerInteraction.Ignore)) continue; bool flat = true; for (int k = 0; k < 4 && flat; k++) { var q = p + Quaternion.Euler(0, k * 90, 0) * new Vector3(0, .5f, .42f); flat = Physics.Raycast(q, Vector3.down, out var h2, .6f, 1 << Lay.World) && Mathf.Abs(h2.point.y - p.y) < .06f; } if (!flat) continue; float s = 9; if (avoid != null) foreach (var q in avoid) s = Mathf.Min(s, new Vector2(q.x - p.x, q.z - p.z).magnitude); if (s > best) { best = s; at = p; } } return best > .8f;
        }
        /// <summary>Puts somebody somewhere and leaves them there: for the trailer.</summary>
        public bool Posed; public void Pose(Person p, Vector3 at, float yaw) { Posed = true; Show(p, true); Place(p, at, yaw); }
        void Perches()
        {
            var S = G.W.Steps; var all = new List<Vector3>(); foreach (var s in S) { all.Add(s.Dad); all.Add(s.Done); all.Add(s.Foot); all.Add((s.Dad + s.Done) / 2); } for (int i = 0; i < S.Count; i++) { var near = all.FindAll(q => (q - S[i].Done).sqrMagnitude < 100 && Mathf.Abs(q.y - S[i].Done.y) < 2); if (Spot(S[i].Done, 1.6f, 5.5f, near, out var at, .5f, 64)) { var d = S[i].Dad - at; perch.Add((at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)); } else perch.Add((Vector3.zero, 0)); }
        }
        public void Fresh() { Hush(); Ringing = OnCall = Again = false; G.Snd.Ring(false); CallWait = 150; perchAt = greeted = -1; Show(Gary, false); Show(Pam, false); foreach (var c in crowd) Show(c, false); pamT = crowdT = hoaT = fallCall = 0; garyIdle = 6; Gary.Sit = true; Gary.Unseen = 9; }
        public int Perched { get { int n = 0; foreach (var p in perch) if (p.p != Vector3.zero) n++; return n; } }
        int Nearest(Vector3 p) { int b = 0; float bd = 1e9f; for (int i = 0; i < G.W.Steps.Count; i++) { var d = G.W.Steps[i].Dad - p; d.y *= 2.5f; float m = d.sqrMagnitude; if (m < bd) { bd = m; b = i; } } return b; }

        // ------------------------------------------------------------------ talking
        string Pick(string pack) { if (!packs.TryGetValue(pack, out var l)) return null; if (!next.TryGetValue(pack, out int i)) i = rng.Next(l.Count); next[pack] = (i + 1) % l.Count; return l[i]; }
        public bool Quiet => busy <= 0 && say.Count == 0;
        /// <summary>Says a line if nobody else is talking. Give a pack name (gary_fall) or a line of it (wife_bulb_0).</summary>
        public bool Say(string what, bool always = false, float wait = 0) { if (!always && !Quiet) return false; var id = lines.ContainsKey(what) ? what : Pick(what); if (id == null) return false; if (say.Count == 0) sayWait = wait; say.Enqueue((id, wait)); return true; }
        public void Hush() { say.Clear(); busy = 0; G.Snd.Hush(); Subtitle?.Invoke("", "", 0); }
        void Speak(string id) { var l = lines[id]; Vector3? at = l.who switch { "gary" => Gary.At + Vector3.up * 1.2f, "pam" => Pam.At + Vector3.up * 1.5f, "doug" => G.Doug.HeadAt, _ => null }; float t = G.Snd.Say(id, at); busy = t + .35f; if (l.who == "gary") Gary.Talk = t; if (l.who == "pam") Pam.Talk = t; if (l.who == "doug" && G.Doug != null) G.Doug.R.Face.Talk = t; Subtitle?.Invoke(Names[l.who], l.text, Mathf.Max(t + .5f, 1.6f)); }

        // ------------------------------------------------------------------ the telephone
        string CallLine() { int r = World.RegionAt(G.S.Dad.Pos); return Pick(r < 2 && G.R.BestRegion < 3 ? "wife_early" : r >= 5 || G.R.BestRegion >= 6 && r >= 4 ? "wife_high" : "wife_mid"); }
        public void Ring(string line = null) { if (Ringing || OnCall) return; Ringing = true; RingFor = 0; pending = line ?? CallLine(); G.Snd.Ring(true); }
        public void Accept() { if (!Ringing) return; Ringing = false; OnCall = true; G.Snd.Ring(false); G.R.Calls++; Hush(); if (Again) { Say("wife_again", true); Again = false; } Say(pending, true, .2f); if (pending != "wife_bulb_0" && pending != "wife_end_0" && G.R.Calls > 2 && rng.NextDouble() < .35) Say("walt", true, .3f); CallWait = 200 + (float)rng.NextDouble() * 200; }
        public void Decline() { if (!Ringing) return; Ringing = false; G.Snd.Ring(false); G.Snd.Flat("phone_down", .7f); G.R.Declined++; Again = true; CallWait = 14 + (float)rng.NextDouble() * 16; }
        void Phone(float dt)
        {
            if (Ringing) { RingFor += dt; G.Snd.Ring(true); if (RingFor > 11) { Decline(); CallWait = 45; } return; }
            if (OnCall) { if (Quiet) { callEnd += dt; if (callEnd > .3f) { OnCall = false; callEnd = 0; G.Snd.Flat("phone_down", .6f); } } else callEnd = 0; return; }
            if (!Prefs.I.Phone || G.R.Stage is > 0 and < 4 || G.R.Stage >= 5) return; CallWait -= dt; if (CallWait > 0) return; var d = G.S.Dad; bool bad = d.Climb && !d.Grounded || d.OnLadder && d.Grounded || d.Hanging; if (bad || CallWait < -40) Ring(Again ? pending : null); // she has a gift
        }

        // ------------------------------------------------------------------ events from the mountain
        public void Fell(float dist, bool hard)
        {
            if (dist < 5 && !hard) return; float g = (Gary.At - G.S.Dad.Pos).magnitude; garyHush = 6; if (Gary.On && g < 70 && rng.NextDouble() < (dist > 12 ? .75 : .45)) { if (Say("gary_fall", false, .5f) && dist > 14 && rng.NextDouble() < .6) Say("doug_fall", true, .5f); } else if (rng.NextDouble() < .6) Say("doug_fall", false, .7f);
            if (dist > 28 && Prefs.I.Phone && !Ringing && !OnCall && G.R.Stage is 0 or 4 && dist > 28 && rng.NextDouble() < .6) { fallCall = 5; } if (G.R.Falls % 9 == 5 && dist > 10) Osha(80);
        }
        float fallCall; public void LadderFell(float dist) { if (rng.NextDouble() < .5 || !Gary.On || (Gary.At - G.S.Dad.Pos).magnitude > 45) Say("doug_lost", false, .1f); else Say("gary_ladder", false, .3f); }
        public void Bonk() { if (garyHush <= 0) { Say("gary_watch_3"); garyHush = 8; } }
        public void Osha(float sec) { pamT = Mathf.Max(pamT, sec); pamNote = 2; pamHello = true; } bool pamHello; public void Hoa() { hoaT = 26; garyIdle = 1.5f; } public void Crowd(float sec) { crowdT = sec; }

        public void Frame(float dt)
        {
            var d = G.S.Dad; var p = d.Pos; StepAt = Nearest(p); busy -= dt; if (busy <= 0 && say.Count > 0) { sayWait -= dt; if (sayWait <= 0) { var q = say.Dequeue(); Speak(q.id); sayWait = say.Count > 0 ? say.Peek().wait : 0; } } if (fallCall > 0) { fallCall -= dt; if (fallCall <= 0 && !Ringing) Ring(Pick("wife_fall")); }
            if (!Posed) { Phone(dt); garyHush -= dt; garyIdle -= dt; Beer(dt, p, d); Safety(dt, p, d); Watchers(dt, p); } if (Gary.On) Draw(Gary, dt); if (Pam.On) Draw(Pam, dt); foreach (var c in crowd) if (c.On) Draw(c, dt);
        }
        void Beer(float dt, Vector3 p, Dad d)
        {
            bool seen = Gary.On && (Gary.At - p).magnitude < 60 && G.Eye.Sees(Gary.At + Vector3.up * .9f); Gary.Unseen = seen ? 0 : Gary.Unseen + dt; if (hoaT > 0) { hoaT -= dt; if (Gary.Sit && Gary.Unseen > .2f || Gary.Sit && hoaT < 24) { if (Spot(p, 1.9f, 3.4f, new[] { p }, out var at, .8f, 40, Time.frameCount)) { Gary.Sit = false; Show(Gary, true); Gary.A.gameObject.SetActive(false); Gary.B.gameObject.SetActive(false); Pam.A.gameObject.SetActive(true); var o = p - at; Place(Gary, at, Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg); Say("gary_hoa", true, .8f); } } if (hoaT <= 0) { Gary.Sit = true; perchAt = -1; if (!Pam.On) Pam.A.gameObject.SetActive(false); } return; }
            // where he ought to be: at the end of whatever you are trying to do now
            int want = StepAt; float close = (Gary.At - p).magnitude; if (G.R.Stage >= 4) want = Mathf.Max(0, StepAt - 1); for (int k = 0; k < 4 && want < perch.Count; k++, want++) if (perch[want].p != Vector3.zero && (G.R.Stage >= 4 || (perch[want].p - p).magnitude > 5)) break; want = Mathf.Min(want, perch.Count - 1);
            if (perch[want].p != Vector3.zero && want != perchAt && (Gary.Unseen > 1.2f && (close > 14 || p.y > Gary.At.y + 1.5f || perchAt < 0)) && !(G.Eye.Sees(perch[want].p + Vector3.up) && (perch[want].p - p).magnitude < 60)) { perchAt = want; Show(Gary, true); Place(Gary, perch[want].p, perch[want].yaw); }
            if (!Gary.On || !Quiet || Ringing || OnCall || d.Down) return; close = (Gary.At - p).magnitude; if (close > 26 || garyHush > 0) return; int reg = World.RegionAt(p);
            if (reg > greeted && close < 22 && d.Grounded) { greeted = reg; G.R.Told |= 1 << reg; if (Say(reg == 0 ? "gary_hello" : reg <= 7 ? "gary_places_" + (reg - 1) : "gary_watch")) { garyIdle = 22; return; } }
            if (garyIdle <= 0 && (d.Held > 0 || d.Climb) && close < 20) { Say(rng.NextDouble() < .22 ? "gary_hello" : "gary_watch"); garyIdle = 24 + (float)rng.NextDouble() * 34; }
        }
        public void Greeted(int told) { for (int i = 0; i < 9; i++) if ((told & 1 << i) != 0) greeted = i; }
        void Safety(float dt, Vector3 p, Dad d)
        {
            if (pamT <= 0) { if (Pam.On && !G.Eye.Sees(Pam.At + Vector3.up)) Show(Pam, false); return; } pamT -= dt; bool seen = Pam.On && G.Eye.Sees(Pam.At + Vector3.up); Pam.Unseen = seen ? 0 : Pam.Unseen + dt; if ((!Pam.On || (Pam.At - p).magnitude > 9 && Pam.Unseen > .4f) && d.Grounded && Spot(p, 2.2f, 5, new[] { p, G.S.Lad.Mid }, out var at, .8f, 40, Time.frameCount) && !G.Eye.Sees(at + Vector3.up)) { Show(Pam, true); var o = p - at; Place(Pam, at, Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg); } if (!Pam.On) return; pamNote -= dt; if (pamNote > 0 || !Quiet || Ringing || OnCall) return; if (pamHello) { pamHello = false; Say("pam_hello"); pamNote = 7; return; } if (Say("pam_note")) { G.R.Violations++; pamNote = 8 + (float)rng.NextDouble() * 7; }
        }
        void Watchers(float dt, Vector3 p)
        {
            if (crowdT <= 0) { if (crowd.Count > 0 && crowd[0].On) { bool any = false; foreach (var c in crowd) any |= G.Eye.Sees(c.At + Vector3.up); if (!any) foreach (var c in crowd) Show(c, false); } return; } crowdT -= dt; while (crowd.Count < 7) { var c = Make(crowd.Count % 3 == 0 ? "pam" : "gary", false); Show(c, false); crowd.Add(c); } var used = new List<Vector3> { p, G.S.Lad.Mid }; for (int i = 0; i < crowd.Count; i++) { var c = crowd[i]; if (!c.On || (c.At - p).magnitude > 14 && !G.Eye.Sees(c.At + Vector3.up)) { if (Spot(p, 2.6f, 7, used, out var at, 1.2f, 30, i * 7 + Time.frameCount)) { Show(c, true); Place(c, at, 0); } } if (c.On) used.Add(c.At); }
        }
        /// <summary>Everybody looks at you. That is the only thing they do.</summary>
        void Draw(Person p, float dt)
        {
            float t = Time.time + p.Seed; p.Talk -= dt; var eye = G.S.Dad.Pos + Vector3.up * 1.2f; var o = eye - (p.At + Vector3.up * (p.Sit ? 1.1f : 1.6f)); float yaw = Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg; p.Look = Mathf.LerpAngle(p.Look, yaw, 1 - Mathf.Exp(-4 * dt)); if (!p.Sit) p.Yaw = Mathf.LerpAngle(p.Yaw, yaw, 1 - Mathf.Exp(-2 * dt)); float pit = -Mathf.Atan2(o.y, new Vector2(o.x, o.z).magnitude) * Mathf.Rad2Deg; var B = Quaternion.Euler(0, p.Yaw, 0); float turn = Mathf.Clamp(Mathf.DeltaAngle(p.Yaw, p.Look), -75, 75); float nod = p.Talk > 0 ? Mathf.Sin(t * 9) * 3.5f + Mathf.Sin(t * 5.3f) * 2.5f : Mathf.Sin(t * .9f); var R = p.R; p.T.rotation = B; R.Face.Now = p.Kind == "gary" ? Face.Mood.Smug : Face.Mood.Stern; R.Face.Talk = p.Talk; R.Face.At = eye + Vector3.up * .4f; R.Face.Frame(dt);
            if (!p.Sit) { R.Pose(p.At + Vector3.up * (Rig.HipH - .01f), B * Quaternion.Euler(Mathf.Sin(t * 1.4f) * .8f, 0, 0), B * Quaternion.Euler(Mathf.Clamp(pit, -50, 50) + nod, turn, 0), B); if (p == Pam && Pam.A || p == Gary && hoaT > 0) { var c = p.At + B * new Vector3(-.02f, 1.18f, .34f); var q = B * Quaternion.Euler(-52, 180, 0); Pam.A.SetPositionAndRotation(c, q); var hp = p.At + Vector3.up * (Rig.HipH - .01f); for (int i = 0; i < 2; i++) { int s = i * 2 - 1; var sh = hp + B * new Vector3(s * Rig.ShW, Rig.ShH, 0); var to = c + B * new Vector3(s * (i == 0 ? .12f : .05f + .04f * Mathf.Sin(t * 11)), i == 0 ? -.03f : .03f + .03f * Mathf.Sin(t * 7), i == 0 ? -.03f : -.06f); R.Reach(i, sh, to, B * new Vector3(s, -.6f, -.3f), Quaternion.LookRotation(B * Vector3.up, (sh - to).normalized), false); } } return; }
            var hip = p.At + B * new Vector3(0, .47f, -.06f); var tq = B * Quaternion.Euler(-14, 0, 0); R.Torso.SetPositionAndRotation(hip, tq); var nk = hip + tq * new Vector3(0, Rig.NeckH, 0); p.Sip += dt; float sip = Mathf.Repeat(p.Sip, 11); float up = p.Talk > 0 ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((sip - 7.2f) / .7f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((sip - 9.4f) / .7f))); if (sip > 7.2f && sip - dt <= 7.2f && (p.At - eye).magnitude < 14) G.Snd.Play("beer", p.At + Vector3.up, .35f, 1, 20); R.Head.SetPositionAndRotation(nk, B * Quaternion.Euler(Mathf.Lerp(Mathf.Clamp(pit, -40, 40), -24, up) + nod, turn * (1 - up), 0));
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; var sh = hip + tq * new Vector3(s * Rig.ShW, Rig.ShH, 0); Vector3 to = hip + B * new Vector3(s * .30f, .20f, .28f); var hq = B * Quaternion.Euler(-80, 0, 0); if (i == 1) { to = Vector3.Lerp(to + B * new Vector3(0, .08f, 0), nk + B * new Vector3(.05f, .07f, .19f), up); hq = Quaternion.LookRotation(B * Quaternion.Euler(0, -90, 0) * Vector3.forward, Vector3.Lerp(-(B * Vector3.forward), Vector3.right * .01f + (sh - to).normalized, up)); if (p.B) p.B.SetPositionAndRotation(to + B * new Vector3(-.02f, 0, .07f) , B * Quaternion.Euler(-95 * up, 0, 0)); } R.Reach(i, sh, to, B * new Vector3(s, -.7f, -.3f), hq, i == 0); var hp = hip + tq * new Vector3(s * Rig.HipW, 0, 0); R.Leg(i, hp, p.At + B * new Vector3(s * .19f, .09f, i == 0 ? .52f : .62f), B * new Vector3(s * .3f, 1, .5f), B * Quaternion.Euler(0, s * 14, 0));
            }
        }
    }
}
