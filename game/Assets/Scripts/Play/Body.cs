using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// What Doug looks like while the simulation throws him about. Nothing is keyframed: the hips follow the capsule, the hands go to wherever the
    /// simulation says they are holding on, the feet look for the floor or the next rung, and whatever is left over flails.
    /// </summary>
    public class Body
    {
        public readonly Transform T; public readonly Rig R; readonly GameObject lad, fly; public readonly Transform LadT, FlyT; float phase, crouch, squash, squashV, bend, lean, side, yaw, breath, look, lookY, fallT; Vector3 pv, acc; readonly Vector3[] ft = new Vector3[2], hd = new Vector3[2], limb = new Vector3[4], limbV = new Vector3[4]; readonly Vector3[] foot = new Vector3[2]; bool first = true; public System.Action<Vector3, bool> Step; public Quaternion Yaw => Quaternion.Euler(0, yaw, 0); public Vector3 P; public Quaternion Q = Quaternion.identity; public Vector3 LadP; public Quaternion LadQ; public Transform Bulb, BigBulb; public Vector3 HeadAt; public bool Phone; Transform phone; public int Pocket = -1; /// <summary>Where a hand is working, and which.</summary>
        public Vector3? Work; public int WorkSide; public bool Glad; float pocket;
        public Body(Transform root, Material m)
        {
            T = new GameObject("Doug").transform; T.SetParent(root, false); R = new Rig(T, "doug", m); LadT = new GameObject("Ladder skin").transform; LadT.SetParent(root, false); lad = Kit.Spawn("ladder_base", LadT, m); FlyT = new GameObject("fly").transform; FlyT.SetParent(LadT, false); fly = Kit.Spawn("ladder_fly", FlyT, m); fly.transform.localPosition = new Vector3(0, 0, .055f);
            Bulb = Kit.Spawn("bulb", root, m).transform; BigBulb = Kit.Spawn("bulb_big", root, m).transform; phone = Kit.Spawn("phone", root, m).transform; Bulb.gameObject.SetActive(false); BigBulb.gameObject.SetActive(false); phone.gameObject.SetActive(false);
        }
        public void Show(bool on) { T.gameObject.SetActive(on); LadT.gameObject.SetActive(on); }
        static float Damp(float a, float b, float k, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
        static Vector3 Damp(Vector3 a, Vector3 b, float k, float dt) => Vector3.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
        /// <param name="k">How far into the current tick we are.</param>
        public void Frame(Dad d, Ladder l, float k, float dt)
        {
            dt = Mathf.Clamp(dt, .0001f, .05f); LadP = Vector3.Lerp(l.P0, l.P1, k); LadQ = Quaternion.Slerp(l.Q0, l.Q1, k); float ext = Mathf.Lerp(l.E0, l.Ext, k); LadT.SetPositionAndRotation(LadP, LadQ); FlyT.localPosition = new Vector3(0, ext, 0);
            P = Vector3.Lerp(d.P0, d.P1, k); Q = Quaternion.Slerp(d.Q0, d.Q1, k); var v = d.Rb.linearVelocity; var gv = d.GroundRb && d.Grounded ? d.GroundRb.GetPointVelocity(P) : Vector3.zero; var rv = v - gv; acc = Damp(acc, (v - pv) / dt, 8, dt); pv = v; if (first) { first = false; yaw = d.Yaw; for (int i = 0; i < 4; i++) limb[i] = P + Vector3.up; hd[0] = hd[1] = P + Vector3.up; }
            yaw = Mathf.LerpAngle(yaw, d.Yaw, 1 - Mathf.Exp(-14 * dt)); breath += dt; var B = Quaternion.Euler(0, yaw, 0); T.SetPositionAndRotation(P, B); Vector3 F = B * Vector3.forward, Ri = B * Vector3.right; phone.gameObject.SetActive(Phone);
            if (d.Down) { Tumble(d, l, dt, v); R.Jiggle(dt); R.Face.Now = v.magnitude > 5 ? Face.Mood.Panic : Face.Mood.Out; R.Face.At = null; R.Face.Frame(dt); return; }
            var flat = new Vector3(rv.x, 0, rv.z); float sp = flat.magnitude; bool hang = !d.Grounded && (d.L.On || d.R.On), climb = d.Climb && !d.Grounded || hang, fall = !d.Grounded && !hang; fallT = fall ? fallT + dt : 0;
            // the hips
            squashV += (-squash * 190 - squashV * 15) * dt; squash += squashV * dt; float carry = d.Held > 0 && !climb ? 1 : 0; float low = 0, need = 0; Vector3 hands = Vector3.zero; int n = 0;
            for (int i = 0; i < 2; i++) { var h = d.Hands[i]; if (!h.On) continue; var at = At(h); hands += at; n++; }
            var chest = P + Vector3.up * (Rig.HipH + Rig.ShH); if (n > 0 && !climb) { hands /= n; need = Mathf.Max(0, (hands - chest).magnitude - .60f); low = Mathf.Clamp01((chest.y - hands.y - .45f) / .9f); }
            bend = Damp(bend, Mathf.Clamp(need * 60 + low * 42, 0, 74), 11, dt); crouch = Damp(crouch, Mathf.Clamp(low * .34f + need * .10f, 0, .42f) + (carry > 0 ? .03f : 0), 11, dt); lean = Damp(lean, Mathf.Clamp(sp * 1.9f, 0, 11) - carry * 6 + (d.In.Heave && sp > 2 ? 5 : 0), 7, dt); side = Damp(side, Mathf.Clamp(-Vector3.Dot(acc, Ri) * .5f, -9, 9), 6, dt);
            float stride = .50f + sp * .15f; if (d.Grounded && sp > .15f) { float was = phase; phase += sp * dt / (stride * 2); if (Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) Step?.Invoke(P + F * .1f, d.Held > 0); } float bob = d.Grounded ? Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2)) * .035f * Mathf.Clamp01(sp / 2) : 0;
            Vector3 hip; Quaternion torso; if (climb)
            {   // the shoulders hang from the hands and the hips hang from the shoulders
                var up = P + Vector3.up * Dad.Shoulder - F * .02f; float sw = Mathf.Sin(breath * 2.1f) * .02f; var hang2 = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(d.Ledged ? 4 : 12, 0, d.Lean * -26 + side); torso = hang2; hip = up - torso * new Vector3(0, Rig.ShH, 0) - F * (.05f + sw);
            }
            else { torso = B * Quaternion.Euler(bend + lean + (fall ? Mathf.Clamp(-v.y * 1.2f, -8, 22) : 0), 0, side); hip = P + Vector3.up * (Rig.HipH - crouch - .012f - Mathf.Clamp(squash, -.02f, .4f) + bob) - F * (bend * .0042f); }
            hip.y = Mathf.Max(hip.y, P.y + .42f); float bz = 1 + Mathf.Sin(breath * 1.7f) * .012f + Mathf.Clamp(squashV * .02f, -.05f, .06f); R.Torso.localScale = new Vector3(bz, 1, bz); R.Torso.SetPositionAndRotation(hip, torso);
            // the head looks where you look, a little late
            look = Damp(look, Mathf.Clamp(Mathf.DeltaAngle(yaw, d.In.Yaw), -60, 60), 10, dt); lookY = Damp(lookY, Mathf.Clamp(d.In.Pitch, -45, 50), 10, dt); var neck = hip + torso * new Vector3(0, Rig.NeckH, -.005f); R.Head.SetPositionAndRotation(neck, B * Quaternion.Euler(-lookY * .75f + bend * .15f, look, side * -.5f)); HeadAt = neck + Vector3.up * .15f;
            // arms
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; var h = d.Hands[i]; var sh = hip + torso * new Vector3(s * Rig.ShW, Rig.ShH, -.01f); Vector3 to; Quaternion q; bool open = false; var pole = B * new Vector3(s * .75f, -.55f, -.45f);
                if (h.On)
                {
                    to = At(h); var rung = h.OnLadder ? LadQ * Vector3.right : Ri; if (Vector3.Dot(rung, Ri) < 0) rung = -rung; var arm = (sh - to).normalized; var y = Vector3.ProjectOnPlane(arm, rung).normalized; if (y.sqrMagnitude < .1f) y = Vector3.up; q = Quaternion.LookRotation(Vector3.Cross(rung, y), y); to += y * .075f; open = h.OnLedge; if (h.OnLedge) { q = B * Quaternion.Euler(-70, 0, 0); to -= Vector3.up * .01f; } hd[i] = to; limb[i] = to; limbV[i] = v;
                }
                else if (Work is Vector3 job && WorkSide == s) { to = job - Vector3.up * .02f + Ri * s * .02f; q = Quaternion.AngleAxis(Mathf.Sin(breath * 7) * 40, Vector3.up) * Quaternion.LookRotation(F, (sh - to).normalized); open = false; hd[i] = Damp(hd[i], to, 16, dt); to = hd[i]; pole = B * new Vector3(s, -.4f, -.3f); }
                else if (Pocket == i) { pocket = Mathf.MoveTowards(pocket, 1, dt * 4); to = hip + B * new Vector3(s * .19f, -.10f + .02f * Mathf.Sin(breath * 14), .06f); q = B * Quaternion.Euler(20, 0, 0); hd[i] = Damp(hd[i], to, 12, dt); to = hd[i]; }
                else if (h.Want && !fall) { to = sh + d.Look * .50f; q = Quaternion.LookRotation(Vector3.up, -d.Look); open = true; hd[i] = Damp(hd[i], to, 18, dt); to = hd[i]; }
                else if (fall && fallT > .35f && v.y < -3) { float a = breath * 15 + i * 2.2f; to = sh + B * new Vector3(s * (.36f + .1f * Mathf.Sin(a)), .10f + .34f * Mathf.Sin(a), .30f * Mathf.Cos(a)); q = Quaternion.LookRotation(F, sh - to); open = true; hd[i] = Damp(hd[i], to, 26, dt); to = hd[i]; pole = B * new Vector3(s, .1f, -.6f); }
                else { float sw = d.Grounded ? -Mathf.Sin((phase + i * .5f) * Mathf.PI * 2) * Mathf.Clamp(sp * .10f, 0, .34f) : 0; to = sh + torso * new Vector3(s * .10f, -.51f, .06f) + F * sw + Vector3.up * Mathf.Abs(sw) * .35f; q = B * Quaternion.Euler(-sw * 60, s * -8, s * 5); open = true; hd[i] = Damp(hd[i], to, 20, dt); to = hd[i]; pole = B * new Vector3(s * .5f, 0, -1); }
                R.Reach(i, sh, to, pole, q, open);
            }
            // legs
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; var hp = hip + torso * new Vector3(s * Rig.HipW, -.03f, 0); Vector3 to; var fq = B * Quaternion.Euler(0, s * 9, 0); var pole = B * new Vector3(s * .28f, 0, 1);
                if (climb)
                {
                    var u = LadQ * Vector3.up; float ly = Vector3.Dot(P + Vector3.up * .18f - LadP, u) / Mathf.Max(.2f, Mathf.Abs(u.y)) * Mathf.Sign(u.y); ly = (P.y + .16f - LadP.y) / (Mathf.Abs(u.y) < .3f ? .3f : u.y); float a = Mathf.Round((ly - Ladder.FirstRung) / Ladder.RungGap / 2 - i * .5f) * 2 + i; float along = Ladder.FirstRung + a * Ladder.RungGap; var on = LadP + u * along + LadQ * new Vector3(0, 0, along > Ladder.Section ? .055f : 0) + Ri * (s * .09f);
                    bool rung = d.Climb && along > 0 && along < Ladder.Section + ext && (on - hp).magnitude < .88f && (on - hp).magnitude > .3f; if (rung) to = on + Vector3.up * .10f - F * .09f; else { float a2 = breath * 2.6f + i * 1.7f; to = hp + Vector3.down * .80f + F * (.08f * Mathf.Sin(a2) - .05f) + Ri * s * .03f - v * .02f; fq = B * Quaternion.Euler(35, s * 9, 0); }
                    ft[i] = Damp(ft[i], to, 13, dt); to = ft[i];
                }
                else if (fall) { float a = breath * 11 + i * Mathf.PI, amp = Mathf.Clamp01(fallT * 2.2f); to = hp + Vector3.down * (.72f - .12f * amp * (1 + Mathf.Cos(a))) + F * (Mathf.Sin(a) * .34f * amp + .05f) + Ri * s * .05f; fq = B * Quaternion.Euler(25 - 30 * Mathf.Sin(a) * amp, s * 9, 0); ft[i] = Damp(ft[i], to, 22, dt); to = ft[i]; }
                else
                {
                    float f = Mathf.Repeat(phase + i * .5f, 1), go = Mathf.Clamp01(sp * 1.4f); var dir = sp > .05f ? flat / sp : F; float x, y; if (f < .5f) { x = Mathf.Lerp(-.5f, .5f, Mathf.SmoothStep(0, 1, f * 2)); y = Mathf.Sin(f * 2 * Mathf.PI) * (.08f + sp * .018f); } else { x = Mathf.Lerp(.5f, -.5f, (f - .5f) * 2); y = 0; }
                    to = P + Ri * (s * (.115f + low * .05f)) + dir * (x * stride * go) + F * (go < .3f ? s * .03f : 0) - F * (bend * .001f); float gy = P.y; if (Physics.Raycast(to + Vector3.up * .45f, Vector3.down, out var h, .8f, Lay.Stand, QueryTriggerInteraction.Ignore)) gy = Mathf.Clamp(h.point.y, P.y - .35f, P.y + .35f); foot[i].y = foot[i].x == 0 ? gy : Damp(foot[i].y, gy, 22, dt); foot[i].x = 1; to.y = foot[i].y + .09f + y * go; fq = B * Quaternion.Euler(f < .5f ? Mathf.Sin(f * 2 * Mathf.PI) * 24 * go : 0, s * 9, 0); ft[i] = to;
                }
                R.Leg(i, hp, to, pole, fq); limb[i + 2] = to; limbV[i + 2] = v;
            }
            R.Jiggle(dt); R.Face.Now = Glad ? Face.Mood.Joy : fall && fallT > .28f ? Face.Mood.Panic : hang && !d.Climb || climb || d.Held > 0 && (sp > .4f || d.In.Heave) || need > .15f ? Face.Mood.Strain : Face.Mood.Calm; R.Face.At = Work ?? (d.Held > 0 && !climb && !Phone ? (Vector3?)l.Mid : HeadAt + d.Look * 6); R.Face.Frame(dt);
            if (Phone) phone.SetPositionAndRotation(R.Head.position + R.Head.rotation * new Vector3(-.13f, .06f, .02f), R.Head.rotation * Quaternion.Euler(0, 90, 12)); if (Pocket < 0) pocket = 0;
            Vector3 At(Hand h) => h.OnLadder ? LadP + LadQ * l.Local(h.Sec, h.Y, h.X) : h.World(l);
        }
        public void Land(float hard) => squashV += Mathf.Clamp(hard * .42f, .3f, 4.6f);
        /// <summary>Flat out: four loose ends on strings, attached to a barrel.</summary>
        void Tumble(Dad d, Ladder l, float dt, Vector3 v)
        {
            var hip = P + Q * new Vector3(0, Rig.HipH, 0) - Q * new Vector3(0, .02f, 0); var tq = Q * Quaternion.Euler(0, yaw, 0); R.Torso.SetPositionAndRotation(hip, tq); var neck = hip + tq * new Vector3(0, Rig.NeckH, 0); R.Head.SetPositionAndRotation(neck, tq * Quaternion.Euler(Mathf.Sin(breath * 9) * 8, 0, Mathf.Sin(breath * 7) * 10)); HeadAt = neck; Vector3 F = tq * Vector3.forward, Ri = tq * Vector3.right;
            for (int i = 0; i < 4; i++)
            {
                bool arm = i < 2; int j = arm ? i : i - 2, s = j * 2 - 1; var from = arm ? hip + tq * new Vector3(s * Rig.ShW, Rig.ShH, 0) : hip + tq * new Vector3(s * Rig.HipW, -.03f, 0); float len = arm ? .52f : .80f; var rest = from + tq * (arm ? new Vector3(s * .42f, .16f, .10f) : new Vector3(s * .22f, -.72f, .08f)); limbV[i] += (Physics.gravity * .55f + (rest - limb[i]) * 46 - (limbV[i] - v) * 5) * dt; limb[i] += limbV[i] * dt; var o = limb[i] - from; if (o.magnitude > len) { limb[i] = from + o.normalized * len; limbV[i] -= o.normalized * Mathf.Max(0, Vector3.Dot(limbV[i] - v, o.normalized)); }
                if (Physics.Linecast(from, limb[i] + (limb[i] - from).normalized * .08f, out var h, Lay.Solid, QueryTriggerInteraction.Ignore)) { limb[i] = h.point + h.normal * .09f; limbV[i] = Vector3.Lerp(limbV[i], v, .6f); }
                if (arm) R.Reach(j, from, limb[i], tq * new Vector3(s * .4f, 0, -1), Quaternion.LookRotation(F, (from - limb[i]).normalized), true); else R.Leg(j, from, limb[i], F + Ri * (s * .4f), Quaternion.LookRotation(F, tq * Vector3.up)); if (arm) hd[j] = limb[i]; else ft[j] = limb[i];
            }
            squash = squashV = 0; fallT = 0;
        }
    }
}
