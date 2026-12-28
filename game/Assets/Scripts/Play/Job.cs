using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// The lightbulb itself. Old one out, new one in; except that the new one is the wrong size, and the right one is in the other pocket, and the hand that can
    /// reach that pocket is the hand that is holding on. Nothing here is a cutscene: every step is a hand that is not on the ladder.
    /// </summary>
    public class Job
    {
        readonly Game G; public float Work; public int Side = -1; public bool Near; public Hand At; readonly Transform old, big, small; Vector3 dropV; float dropT = -1; Transform dropping; float soundT; float whine;
        public static readonly float[] Need = { 3, 2.6f, 1.5f, 3.6f };
        public Job(Game g) { G = g; Transform B(string n, uint c = 0) { var t = new GameObject(n).transform; t.SetParent(g.Root, false); t.localScale = Vector3.one * 1.7f; Kit.Spawn(n == "big" ? "bulb_big" : "bulb", t, g.W.Solid, c); t.gameObject.SetActive(false); return t; } old = B("old"); big = B("big"); small = B("small"); g.S.Dad.Busy = Busy; }
        /// <summary>The hand is being used for something better than holding on.</summary>
        bool Busy(Hand h)
        {
            if (G.R == null || G.R.Stage > 3 || !Near) return false; var d = G.S.Dad; var other = h == d.L ? d.R : d.L; if (!other.On && !d.Grounded) return false; var sh = d.ShoulderAt(h.Side);
            if (G.R.Stage == 2) return h.Side == Pocket && d.In.Pitch < -22;
            if (G.R.Stage == 3 && h.Side != Pocket) return false; var o = World.BulbAt - sh; return o.magnitude < 1.25f && Vector3.Angle(o, d.Look) < 48;
        }
        /// <summary>The pocket with the right bulb in it: on the side of whichever hand was holding the ladder.</summary>
        public int Pocket => -G.R.Side;
        public void Tick(float dt)
        {
            var R = G.R; var d = G.S.Dad; At = null; Near = R.Stage < 4 && (d.Pos + Vector3.up * Dad.Shoulder - World.BulbAt).magnitude < 1.7f && !d.Down; if (R.Stage > 3) return;
            foreach (var h in d.Hands) if (h.Want && !h.On && Busy(h)) { At = h; break; } if (At == null) { Work = Mathf.MoveTowards(Work, 0, dt * .5f); return; }
            Work += dt; soundT -= dt; if (soundT <= 0) { soundT = R.Stage == 2 ? .55f : .42f; G.Snd.Play(R.Stage == 2 ? "cloth" : "bulb_turn", World.BulbAt, .8f, R.Stage == 3 ? 1.15f : 1); if (R.Stage == 3 && Work < .5f) G.Folk.Say("doug_bulb"); }
            if (Work < Need[R.Stage]) return; Work = 0; At.Pressed = false; At.Torn = true;
            switch (R.Stage)
            {
                case 0: R.Side = At.Side; R.Stage = 1; Let(old, World.BulbAt); break;
                case 1: R.Side = At.Side; R.Stage = 2; Let(big, World.BulbAt); G.Snd.Flat("clang3", .3f, 1.6f); G.Folk.Say("doug_wrong_0", true, .3f); G.Folk.Say("doug_wrong_1", true, .4f); break;
                case 2: R.Stage = 3; G.Snd.Flat("tink1", .7f, 1.5f); break;
                case 3: R.Stage = 4; G.Lit(); break;
            }
        }
        void Let(Transform t, Vector3 p) { dropping = t; dropT = 0; dropV = new Vector3(Random.Range(-.6f, .6f), 1.2f, -1.4f); t.SetPositionAndRotation(p, Quaternion.identity); }
        public void Frame(float dt)
        {
            int s = G.R?.Stage ?? 0; Quaternion spin = Quaternion.Euler(0, Work * 200, 0); var hand = At == null ? World.BulbAt : World.BulbAt; void Put(Transform t, bool on, Vector3 p, Quaternion q) { if (t == dropping) return; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (on) t.SetPositionAndRotation(p, q); }
            Vector3 up = Vector3.up * .02f; Put(old, s == 0, World.BulbAt + up + Vector3.up * (s == 0 ? Work * .02f : 0), spin); Put(big, s == 1 && At != null, World.BulbAt + Vector3.up * (.07f - .02f * Mathf.Sin(Work * 9)), Quaternion.Euler(0, Work * -200, 6 * Mathf.Sin(Work * 14))); Put(small, s >= 4 || s == 3 && At != null, World.BulbAt + up + Vector3.up * (s == 3 ? .05f * (1 - Work / Need[3]) : 0), spin);
            G.Doug.Work = At == null ? null : s == 2 ? null : World.BulbAt + Vector3.up * .06f; G.Doug.WorkSide = At?.Side ?? 0; G.Doug.Pocket = s == 2 && At != null ? (At.Side + 1) / 2 : -1;
            if (dropping) { dropT += dt; dropV += Vector3.down * (9.8f * dt); dropping.gameObject.SetActive(true); dropping.position += dropV * dt; dropping.Rotate(300 * dt, 40 * dt, 0); if (dropT > 1.6f) G.Snd.Play("bulb_drop", dropping.position, .8f); if (dropT > 1.6f || G.R == null) { dropping.gameObject.SetActive(false); dropping = null; } }
        }
        public void Clear() { Work = 0; if (dropping) dropping.gameObject.SetActive(false); dropping = null; }
    }
}
