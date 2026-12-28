using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// A robot that plays with the same inputs a person has. It knows a handful of moves (walk, pick up, lean, climb, hoist, bridge, vault) and strings them
    /// together. It is how the course is proven possible, and it is the stunt double in the trailer.
    /// </summary>
    public class Bot
    {
        public readonly Sim S; public Inp I; Dad D => S.Dad; Ladder A => S.Lad; readonly Stack<IEnumerator> stack = new(); public string Doing = ""; public string Fail; public List<string> Log = new(); double limit;
        public Bot(Sim s) { S = s; I.Yaw = s.Dad.Yaw; }
        public bool Busy => stack.Count > 0; public void Do(IEnumerator e) => stack.Push(e);
        public Inp Next()
        {
            I.Jump = false; while (stack.Count > 0) { var e = stack.Peek(); if (Fail != null) { stack.Clear(); break; } if (!e.MoveNext()) { stack.Pop(); continue; } if (e.Current is IEnumerator n) { stack.Push(n); continue; } break; }
            return Clumsy > 0 ? Human(I) : I;
        }
        /// <summary>0 is a machine. 1 is somebody who has had the game for an hour: a sixth of a second behind, an aim that drifts, keys that are down or up and nothing in between, and now and then a finger that slips.</summary>
        public float Clumsy; public System.Random Dice = new(1); readonly Queue<Inp> late = new(); float ny, np, nm, fumble; int fumbled; double dutyT;
        float Bell() { double u = 1 - Dice.NextDouble(), v = Dice.NextDouble(); return (float)(System.Math.Sqrt(-2 * System.Math.Log(u)) * System.Math.Cos(6.2831853 * v)); }
        Inp Human(Inp want)
        {
            late.Enqueue(want); int lag = Mathf.RoundToInt(16 * Clumsy); var o = late.Count > lag ? late.Dequeue() : late.Peek(); const float tau = .9f; float k = Mathf.Sqrt(2 * Sim.Dt / tau); ny += -ny * Sim.Dt / tau + k * Bell(); np += -np * Sim.Dt / tau + k * Bell(); nm += -nm * Sim.Dt / tau + k * Bell();
            o.Yaw += ny * 4.5f * Clumsy; o.Pitch += np * 4.5f * Clumsy; dutyT += Sim.Dt; float len = o.Move.magnitude; if (len > .05f) { var d = Quaternion.Euler(0, 0, nm * 7 * Clumsy) * (o.Move / len); bool down = dutyT % .22 < .22 * len; o.Move = down ? new Vector2(Mathf.Abs(d.x) > .38f ? Mathf.Sign(d.x) : 0, Mathf.Abs(d.y) > .38f ? Mathf.Sign(d.y) : 0) : Vector2.zero; if (o.Move.sqrMagnitude > 1) o.Move.Normalize(); }
            if (fumble > 0) { fumble -= Sim.Dt; if (fumbled == 0) o.Left = false; else o.Right = false; } else if ((o.Left || o.Right) && Dice.NextDouble() < Sim.Dt / 14 * Clumsy) { fumble = .22f; fumbled = Dice.Next(2); } return o;
        }
        void Say(string s) { Doing = s; limit = S.Time; }
        bool Over(float sec, string why) { if (S.Time - limit < sec) return false; Fail = $"{why} [{Doing}] dad {D.Pos:F2} grounded={D.Grounded} climb={D.Climb} held={D.Held} lad foot {A.Foot:F2} tip {A.Tip:F2} ext {A.Ext:F2} planted={D.Planted}"; return true; }
        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        float YawTo(Vector3 p) { var d = Flat(p - D.Pos); return d.sqrMagnitude < .0001f ? I.Yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        void Turn(float yaw, float rate = 260) => I.Yaw = Mathf.MoveTowardsAngle(I.Yaw, yaw, rate * Sim.Dt); void Tilt(float p, float rate = 130) => I.Pitch = Mathf.MoveTowards(I.Pitch, p, rate * Sim.Dt);
        bool Facing(float yaw) => Mathf.Abs(Mathf.DeltaAngle(I.Yaw, yaw)) < 6;
        /// <summary>Walk in a direction of the world, wherever the head points.</summary>
        void Steer(Vector3 dir, float amount = 1) { dir = Quaternion.Euler(0, -D.Yaw, 0) * Flat(dir).normalized; I.Move = new Vector2(dir.x, dir.z) * amount; }
        public IEnumerator Wait(float t) { double e = S.Time + t; I.Move = Vector2.zero; while (S.Time < e) yield return null; }

        public IEnumerator WalkTo(Vector3 p, float tol = .15f, bool run = false, float? face = null, float pitch = 0, float max = 20)
        {
            Say($"walk to {p:F1}"); I.Heave = run; if (D.Held == 2 && !D.Climb && face == null) { double t0 = S.Time; while (S.Time - t0 < 1.8 && Flat(p - D.Pos).magnitude > .5f && !(Facing(YawTo(p)) && Lined())) { Turn(YawTo(p), 200); Tilt(pitch); I.Move = Vector2.zero; yield return null; } }
            while (Flat(p - D.Pos).magnitude > tol) { Turn(face ?? YawTo(p)); Tilt(pitch); var d = Flat(p - D.Pos); float slow = Mathf.Clamp(d.magnitude / .8f, .22f, 1); if (face == null && Mathf.Abs(Mathf.DeltaAngle(I.Yaw, YawTo(p))) > 40) I.Move = Vector2.zero; else Steer(d, run ? 1 : slow); if (Over(max, "did not arrive")) yield break; yield return null; }
            I.Move = Vector2.zero; I.Heave = false;
        }
        public IEnumerator WaitFor(System.Func<bool> ok, string what = "the right moment", float max = 80, float pitch = 0, float? face = null) { Say("wait for " + what); I.Move = Vector2.zero; while (!ok()) { Tilt(pitch); if (face != null) Turn(face.Value); if (Over(max, "gave up waiting")) yield break; yield return null; } }
        /// <summary>Walk to a spot on something that is moving, and stay on it.</summary>
        public IEnumerator WalkOn(Mover m, Vector3 local, float tol = .2f, float pitch = 0, float max = 20, bool run = false, float? face = null) { Say($"walk on {m.Name} to {local:F1}"); I.Heave = run; while (true) { var p = m.Rb.position + m.Rb.rotation * local; var d = Flat(p - D.Pos); if (d.magnitude < tol) break; Turn(face ?? YawTo(p)); Tilt(pitch); Steer(d, run ? 1 : Mathf.Clamp(d.magnitude / .8f, .3f, 1)); if (Over(max, "did not arrive")) yield break; yield return null; } I.Move = Vector2.zero; I.Heave = false; }
        /// <summary>Is the ladder pointing where he looks yet?</summary>
        bool Lined() => D.Held == 0 || Vector3.Dot(A.Up * D.End, Quaternion.Euler(-Mathf.Clamp(I.Pitch * 1.22f + 13, -88, 89), I.Yaw, 0) * Vector3.forward) > .96f && A.Rb.angularVelocity.magnitude < .5f;
        /// <summary>Hold the ladder at an angle, facing a way.</summary>
        public IEnumerator Face(float yaw, float pitch = 0, float max = 4) { Say("turn"); while (!Facing(yaw) || Mathf.Abs(I.Pitch - pitch) > 2 || !Lined()) { Turn(yaw, 200); Tilt(pitch); I.Move = Vector2.zero; if (S.Time - limit > max) break; yield return null; } }
        /// <summary>WalkOn for something that is only known once it has come.</summary>
        public IEnumerator Board(System.Func<Mover> which, Vector3 local, float face) { yield return WalkOn(which(), local, .2f, 0, 6, false, face); }
        /// <summary>Round and round. Degrees from north, clockwise.</summary>
        public IEnumerator Spiral(Vector3 c, float r, float from, float to, float y) { for (float a = from; a < to; a += 12) { float q = a * Mathf.Deg2Rad; yield return WalkTo(new Vector3(c.x + Mathf.Sin(q) * r, y, c.z + Mathf.Cos(q) * r), .3f, false, a + 84, 10, 6); if (Fail != null) yield break; } }
        public IEnumerator Seg_(World w) { var a = new Vector3(-34.1f, 131.8f, 217.4f); var b = new Vector3(-34.1f, 131.8f, 221.6f); yield return PickUp(); yield return Bridge(a, b); yield return Cross(b, .9f); yield return Retrieve(b, Vector3.forward); }
        public Vector3 D0 => D.Pos;
        /// <summary>Along the arm of a crane, out or in: the end that is nearest us is either end, so the sign comes from where we stand.</summary>
        public IEnumerator Ride(Mover m, float from) { var l = Quaternion.Inverse(m.Rb.rotation) * (D.Pos - m.Rb.position); float s = from > 0 ? Mathf.Sign(l.x) : Mathf.Abs(Mathf.DeltaAngle((m.Rb.rotation * Vector3.right).x >= 0 ? 0 : 180, 0)) < 90 ? 1 : -1; if (from > 0) { yield return WalkOn(m, new Vector3(s * 8.6f, 0, 0), .25f); yield return WalkOn(m, Vector3.zero, .15f); } else { yield return WalkOn(m, new Vector3(s * 4, 0, 0), .3f); yield return WalkOn(m, new Vector3(s * 9.4f, 0, 0), .3f); } }
        public IEnumerator Call(System.Action f) { f(); yield break; }
        /// <summary>Go to the ladder and take it with both hands, then find the balance.</summary>
        public IEnumerator PickUp(float at = -1)
        {
            Say("pick up"); I.Left = I.Right = false; var u = A.Up; var side = Vector3.Cross(u, Vector3.up).normalized; if (side.sqrMagnitude < .1f) side = Flat(D.Pos - A.Mid).normalized; if (Vector3.Dot(D.Pos - A.Mid, side) < 0) side = -side; var spot = A.Mid + side * .62f; var goal = new Vector3(spot.x, D.Pos.y, spot.z);
            if (Flat(goal - D.Pos).magnitude > .35f) yield return WalkTo(goal, .2f); double t0 = S.Time; Say("pick up: grab");
            while (D.Held < 2) { Turn(YawTo(A.Mid)); Tilt(-62, 300); I.Left = I.Right = S.Time - t0 > .35f; if (Over(6, "could not grab it")) yield break; yield return null; }
            Tilt(0); if (A.Ext > .05f) { double t1 = S.Time; while (A.Ext > .03f && S.Time - t1 < 3) { I.Extend = -1; Tilt(8); yield return null; } I.Extend = 0; } if (at >= 0) yield return GripAt(at); yield return Level();
        }
        int tries; float Grip => (D.L.Along(A) + D.R.Along(A)) / 2; float FromBack => D.End > 0 ? Grip : A.Length - Grip;
        /// <summary>Shuffle the hands until they are this far from the end that points backwards.</summary>
        public IEnumerator GripAt(float fromBack) { if (D.Held < 2 && tries < 3) { tries++; yield return PickUp(); } Say($"grip at {fromBack:F1}"); while (Mathf.Abs(FromBack - fromBack) > .2f) { I.Shuffle = FromBack < fromBack ? 1 : -1; if (D.Held < 2 && Over(3, "lost the grip")) yield break; if (Over(9, "could not shuffle")) yield break; yield return null; } I.Shuffle = 0; }
        public IEnumerator Level(float pitch = 0) { Say("level"); while (true) { Tilt(pitch); I.Move = Vector2.zero; if (Mathf.Abs(I.Pitch - pitch) < 1 && Lined()) break; if (S.Time - limit > 2.5f) break; yield return null; } }
        public IEnumerator Extend(float to) { Say($"extend to {to:F1}"); while (Mathf.Abs(A.Ext - to) > .03f) { I.Extend = A.Ext < to ? 1 : -1; if (Over(6, "ladder would not slide")) yield break; yield return null; } I.Extend = 0; }

        /// <summary>Stand the ladder against an edge. edge: a point on the lip; dir: flat, towards the wall; ground: height of the floor here.</summary>
        public IEnumerator Lean(Vector3 edge, Vector3 dir, float over = .95f, float slope = .28f)
        {
            float h = edge.y - D.Pos.y, yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; float len = (h + over) * Mathf.Sqrt(1 + slope * slope), ext = Mathf.Clamp(len - Ladder.Section, 0, Ladder.MaxExt); float foot = h * slope; dir = Flat(dir).normalized;
            yield return GripAt(1.25f); if (A.Ext > ext + .05f) yield return Extend(ext); var stand = Flat(edge) - dir * Mathf.Max(foot + 1.6f, 1.2f); Say("lean: raise");
            while (true) { Turn(yaw); Tilt(58, 80); if (Mathf.Abs(Mathf.DeltaAngle(I.Yaw, yaw)) < 2 && Mathf.Abs(I.Pitch - 58) < 1 && A.Up.y * D.End > .93f) break; if (Over(7, "could not raise it")) yield break; yield return null; }
            yield return Extend(ext); yield return GripAt(1.25f); yield return WalkTo(new Vector3(edge.x, 0, edge.z) - dir * (foot + .5f), .12f, false, yaw, 58, 14); yield return Ground(); Say("lean: set");
            while (true) { I.Move = Vector2.zero; Tilt(44, 60); var tipE = D.End > 0 ? A.Tip : A.Foot; if (A.SinceTouch < .05f && S.Time - limit > .5f) break; if (S.Time - limit > 1.6f) break; yield return null; }
            I.Left = I.Right = false; yield return Wait(.7f);
        }
        /// <summary>Walk the hands up the ladder until its feet are on the floor.</summary>
        IEnumerator Ground() { Say("feet down"); while (A.SinceTouch > .05f) { I.Shuffle = 1; if (S.Time - limit > 2.5f) break; yield return null; } I.Shuffle = 0; }
        /// <summary>Climb the ladder that is standing in front of us and step off the top.</summary>
        public IEnumerator ClimbOver(Vector3 edge, Vector3 dir, float inland = .7f, bool keep = false)
        {
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; Say("climb: get on"); var low = A.Foot.y < A.Tip.y ? A.Foot : A.Tip; var up = A.Foot.y < A.Tip.y ? A.Up : -A.Up; var at = low + up * 1.3f; var spot = Flat(at) - Flat(dir).normalized * .55f; I.Left = I.Right = false; yield return WalkTo(new Vector3(spot.x, 0, spot.z), .1f, false, yaw, 10, 8); Say("climb");
            double t0 = S.Time; while (D.Held < 2) { Turn(yaw); Tilt(20); I.Left = I.Right = Facing(yaw); if (Over(4, "could not take the rungs")) yield break; yield return null; }
            while (true) { I.Move = new Vector2(0, 1); Tilt(5); if (D.Grounded && !D.OnLadder && D.Pos.y > edge.y - .15f) break; if (S.Time - limit > 1.5f && D.Grounded && D.Pos.y < edge.y - 1) { if (Over(5, "fell off the ladder")) yield break; } if (Over(24, "did not get up")) yield break; yield return null; }
            if (!keep) { I.Left = I.Right = false; } Say("climb: step off"); var on = Flat(edge) + Flat(dir).normalized * inland; yield return WalkTo(new Vector3(on.x, 0, on.z), .15f, false, yaw, 0, 6);
        }
        /// <summary>From the roof: take the top of the ladder and pull it up hand over hand.</summary>
        public IEnumerator Hoist(Vector3 edge, Vector3 dir, bool stay = false)
        {
            dir = Flat(dir).normalized; float back = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg; Say("hoist: reach"); I.Left = I.Right = false; var hi = A.Foot.y > A.Tip.y ? A.Foot : A.Tip; var spot = Flat(hi) + dir * .55f; if (Vector3.Dot(spot - Flat(edge), dir) < .32f) spot = Flat(edge) + Vector3.ProjectOnPlane(Flat(hi - edge), dir) + dir * .32f; yield return WalkTo(new Vector3(spot.x, 0, spot.z), .12f, false, back, -25, 8); Say("hoist: grab");
            while (D.Held < 2) { Turn(back); Tilt(-35); I.Left = I.Right = Facing(back); if (Over(4, "could not reach the top of it")) yield break; yield return null; }
            I.Move = new Vector2(0, 0); Say("hoist"); while (FromBack < A.Length * .52f) { Tilt(-14); I.Shuffle = 1; I.Move = FromBack > 1.5f && !stay ? new Vector2(0, -.4f) : Vector2.zero; if (D.Held < 2 && S.Time - limit > 1 && Over(3, "dropped it")) yield break; if (Over(14, "could not hoist it")) yield break; yield return null; }
            I.Shuffle = 0; I.Move = stay ? Vector2.zero : new Vector2(0, -.7f); double t = S.Time; while (S.Time < t + 1.4) { Tilt(12); yield return null; } I.Move = Vector2.zero; yield return Level(5);
        }
        /// <summary>The last job. Ladder against the pole, up it, and then everything with one hand.</summary>
        public IEnumerator Bulb(System.Func<int> stage, System.Func<int> pocket)
        {
            var b = World.BulbAt; if (D.Held < 2) yield return PickUp(); yield return Lean(new Vector3(b.x, b.y - .5f, b.z - .15f), Vector3.forward, 1.05f, .25f); if (Fail != null) yield break; Say("bulb: wait for the lightning"); while (World.ZapIn(S.Time) < World.ZapEvery - 1.2) yield return null; Say("bulb: get on"); var foot = A.Foot.y < A.Tip.y ? A.Foot : A.Tip; var up = A.Foot.y < A.Tip.y ? A.Up : -A.Up; var at = foot + up * 1.3f; yield return WalkTo(new Vector3(at.x, 0, at.z - .55f), .1f, false, 0, 10, 8); Say("bulb: take hold"); while (D.Held < 2) { Turn(0); Tilt(20); I.Left = I.Right = Facing(0); if (Over(4, "could not take the rungs")) yield break; yield return null; }
            Say("bulb: climb"); while (D.Pos.y + Dad.Shoulder < b.y - .75f) { I.Move = new Vector2(0, 1); Tilt(5); if (Over(14, "did not get up to the bulb")) yield break; yield return null; } I.Move = Vector2.zero; yield return Wait(.6f); int s = stage();
            while (s < 4) { bool left = s == 2 ? pocket() < 0 : s == 3 && pocket() < 0; Say("bulb: stage " + s); I.Left = I.Right = true; double t = S.Time; while (S.Time < t + .5) { Tilt(5, 300); yield return null; } if (left) I.Left = false; else I.Right = false; t = S.Time; while (S.Time < t + .35) { Aim(b, s); yield return null; } if (left) I.Left = true; else I.Right = true; while (stage() == s) { Aim(b, s); if (Over(9, "could not finish it")) yield break; yield return null; } if (left) I.Left = false; else I.Right = false; yield return Wait(.2f); s = stage(); } I.Left = I.Right = true;
        }
        void Aim(Vector3 b, int s) { if (s == 2) { Tilt(-45, 400); return; } var d = b - (D.Pos + Vector3.up * Dad.Shoulder); Turn(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); Tilt(Mathf.Clamp(Mathf.Atan2(d.y, Flat(d).magnitude) * Mathf.Rad2Deg, -20, 70), 300); }
        /// <summary>Lay the ladder across a gap. from: the near lip, to: the far lip.</summary>
        Vector3? Lip;
        public IEnumerator Bridge(Vector3 from, Vector3 to, float most = 1.2f)
        {
            Lip = from;
            // Like a drawbridge: feet at the lip, straight up, then let it fall away from you.
            var dir = Flat(to - from).normalized; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, gap = (to - from).magnitude; yield return WalkTo(Flat(from) - dir * 1.6f, .15f, false, null, 25); yield return GripAt(1.25f); Say("bridge: raise");
            while (true) { Turn(yaw, 160); Tilt(60, 90); if (Mathf.Abs(Mathf.DeltaAngle(I.Yaw, yaw)) < 1 && A.Up.y * D.End > .95f && A.Rb.angularVelocity.magnitude < .3f) break; if (Over(7, "could not raise it")) yield break; yield return null; }
            float back = Mathf.Min(most, Mathf.Clamp(Ladder.Section + Ladder.MaxExt - gap - .45f, .5f, 1.2f)); yield return Extend(Mathf.Clamp(gap + back + .8f - Ladder.Section, 0, Ladder.MaxExt)); yield return GripAt(1.25f); yield return WalkTo(Flat(from) - dir * (back + .3f), .08f, false, yaw, 60, 6); yield return Ground(); Say("bridge: let it fall");
            while (true) { Tilt(-40, 75); I.Move = new Vector2(0, 0); if (S.Time - limit > .6f && D.Held == 0 || A.Up.y < .80f && Vector3.Dot(A.Up * D.End, dir) > 0) I.Left = I.Right = false; if (S.Time - limit > .8f && A.SinceTouch < .05f && Mathf.Abs(A.Up.y) < .25f && A.Rb.angularVelocity.magnitude < .3f) break; if (S.Time - limit > 3.5f) break; yield return null; }
            I.Left = I.Right = false; yield return Wait(.8f);
        }
public IEnumerator Cross(Vector3 to, float past = .8f)
        {
            var dir = Flat(to - D.Pos).normalized; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; bool nearTip = Vector3.Dot(A.Tip - A.Foot, dir) < 0; Vector3 Near() => nearTip ? A.Tip : A.Foot; Vector3 Far() => nearTip ? A.Foot : A.Tip;
            if (Lip != null && Vector3.Dot(Near() - Lip.Value, dir) > -.32f && Mathf.Abs(Near().y - D.Pos.y) < .5f)
            {   // it slid forward: draw it back a little
                yield return WalkTo(Flat(Near()) - dir * .45f, .1f, false, yaw, -45, 6); Say("draw it back"); while (D.Held < 2) { Turn(yaw); Tilt(-60); I.Left = I.Right = Facing(yaw); if (Over(3, "could not take the near end")) yield break; yield return null; }
                float have = Vector3.Dot(Near() - Lip.Value, dir); while (Vector3.Dot(Near() - Lip.Value, dir) > have - .5f) { Tilt(-20); I.Move = new Vector2(0, -.6f); if (S.Time - limit > 4) break; yield return null; } I.Move = Vector2.zero; Tilt(-40); yield return Wait(.3f); I.Left = I.Right = false; yield return Wait(.6f);
            }
            var a = Flat(Near()); var b = Flat(Far()); yield return WalkTo(a - (b - a).normalized * .3f, .12f, false, null, -10, 6); yield return WalkTo(b - (b - a).normalized * .1f, .12f, false, null, -10, 12); yield return WalkTo(Flat(to) + dir * past, .15f, false, null, -10, 6); if (Fail == null && D.Pos.y < to.y - .6f) Fail = $"fell off the bridge {D.Pos:F1}";
        }
        /// <summary>After crossing: take the near end and pull the bridge after us.</summary>
        public IEnumerator Retrieve(Vector3 lip, Vector3 dir)
        {
            dir = Flat(dir).normalized; float back = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg; Say("retrieve"); I.Left = I.Right = false; var near = Vector3.Dot(A.Tip - A.Foot, dir) > 0 ? A.Tip : A.Foot; var spot = Flat(near) + dir * .5f; yield return WalkTo(new Vector3(spot.x, 0, spot.z), .12f, false, back, -45, 8);
            while (D.Held < 2) { Turn(back); Tilt(-55); I.Left = I.Right = Facing(back); if (Over(4, "could not take the end")) yield break; yield return null; }
            Say("retrieve: pull"); while (FromBack < A.Length * .5f) { Tilt(5, 60); I.Shuffle = 1; I.Move = new Vector2(0, -.5f); if (Over(14, "could not pull it in")) yield break; yield return null; }
            I.Shuffle = 0; I.Move = new Vector2(0, -.6f); double t = S.Time; while (S.Time < t + 1) { Tilt(10); yield return null; } I.Move = Vector2.zero;
        }
        /// <summary>Run up, plant the far end, and go over it.</summary>
        public IEnumerator Vault(Vector3 lip, Vector3 dir, float run = 6, float grip = 1.9f, float plant = .25f)
        {
            dir = Flat(dir).normalized; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; yield return Extend(0); yield return GripAt(A.Length - grip); yield return WalkTo(Flat(lip) - dir * run, .2f, false, null, 0); Say("vault: face"); while (Mathf.Abs(Mathf.DeltaAngle(I.Yaw, yaw)) > 1) { Turn(yaw); Tilt(0); yield return null; }
            Say("vault: run"); I.Heave = true; while (Vector3.Dot(Flat(lip) - D.Pos, dir) > grip * .93f + plant) { Turn(yaw); Steer(dir); Tilt(-12, 200); if (Over(6, "run up")) yield break; yield return null; }
            Say("vault: plant"); while (!D.Planted) { Tilt(-45, 400); Steer(dir); if (Over(1.2f, "never planted")) yield break; yield return null; }
            I.Jump = true; Tilt(80, 900); yield return null; double t = S.Time; while (S.Time < t + 2.4) { Tilt(80, 300); I.Move = new Vector2(0, 1); if (S.Time > t + .3 && D.Grounded) break; yield return null; } I.Heave = false; I.Move = Vector2.zero;
        }
    }
}
