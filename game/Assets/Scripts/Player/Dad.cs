using System;
using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// The man. A capsule with two very strong arms: each hand that holds something is a spring joint from the shoulder to that thing, so lifting the
    /// ladder, climbing it, hanging off it and vaulting with it are all the same two joints pulling in different directions.
    /// </summary>
    public class Dad
    {
        public const float Mass = 95, Height = 1.78f, Radius = .27f, Shoulder = 1.42f, ShoulderW = .23f, Arm = .92f, WalkSpeed = 3.2f, RunSpeed = 5.7f;
        public readonly Rigidbody Rb; public readonly CapsuleCollider Cap; public readonly Hand[] Hands = { new(-1), new(1) }; public Hand L => Hands[0]; public Hand R => Hands[1];
        public readonly Ladder Lad; public Inp In; Inp was;
        public float Yaw; public bool Grounded, OnLadder, Swimming; public Rigidbody GroundRb; public Collider GroundCol; public Vector3 GroundN = Vector3.up; public float SinceGround, AirTime, Traction = 1;
        /// <summary>Lying down, waiting to be able to stand up again.</summary>
        public bool Down; public float DownFor; float downT;
        /// <summary>The ladder was already standing when it was grabbed, so hands on it means climbing, not carrying.</summary>
        public bool Climb; Vector3 setMid; Quaternion setRot;
        /// <summary>Which end points where you look: +1 the tip, -1 the feet.</summary>
        public int End = 1;
        public float MantleT; Vector3 mantleTo; Rigidbody mantleRb; float auto; int autoSide; bool ghost; float shoulderY; public Vector3 PrevV; float jumpCool; public float Lean;
        public float Strength = 1, GripScale = 1; public Vector3 P0, P1; public Quaternion Q0 = Quaternion.identity, Q1 = Quaternion.identity; public float WaterY = -999; public PhysicsMaterial Slick, Floppy;
        /// <summary>grab, slip, letgo, jump, land, crash, mantle, getup, ledge, extend. The number is how hard.</summary>
        /// <summary>A hand that is busy with a lightbulb does not take hold of anything.</summary>
        public Func<Hand, bool> Busy;
        public Action<string, float> On; public float FallPeak; public float FallFrom;

        public Dad(Transform parent, Ladder ladder)
        {
            Lad = ladder; Slick = new PhysicsMaterial("Dad") { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum }; Floppy = new PhysicsMaterial("DadDown") { dynamicFriction = .30f, staticFriction = .32f, bounciness = .24f, bounceCombine = PhysicsMaterialCombine.Maximum };
            var g = new GameObject("Dad") { layer = Lay.Dad }; g.transform.SetParent(parent, false); Rb = g.AddComponent<Rigidbody>(); Rb.mass = Mass; Rb.constraints = RigidbodyConstraints.FreezeRotation; Rb.linearDamping = .02f; Rb.angularDamping = .6f; Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; Rb.solverIterations = 24; Rb.solverVelocityIterations = 6; Rb.maxAngularVelocity = 9;
            Cap = g.AddComponent<CapsuleCollider>(); Cap.height = Height; Cap.radius = Radius; Cap.center = new Vector3(0, Height / 2, 0); Cap.sharedMaterial = Slick; Cap.providesContacts = true; Rb.centerOfMass = new Vector3(0, .8f, 0); shoulderY = 0;
        }
        public Vector3 Pos => Rb.position; public Quaternion YawQ => Quaternion.Euler(0, Yaw, 0); public Vector3 Fwd => YawQ * Vector3.forward;
        public Vector3 Look => Quaternion.Euler(-In.Pitch, In.Yaw, 0) * Vector3.forward;
        public Vector3 ShoulderAt(int side) => Rb.position + (Down ? Rb.rotation : Quaternion.identity) * (new Vector3(0, Shoulder, 0) + YawQ * new Vector3(side * ShoulderW, 0, .05f));
        public int Held => (L.OnLadder ? 1 : 0) + (R.OnLadder ? 1 : 0); public bool Hanging => !Grounded && (L.On || R.On); public bool Ledged => L.OnLedge || R.OnLedge;
        public bool Planted => Lad.SinceTouch < .08f; public bool Carrying => Held > 0 && !Climb && (Grounded || !Planted);

        public void Teleport(Vector3 p, float yaw) { LetGo(L); LetGo(R); Stand(); Rb.transform.position = p; Rb.position = p; Rb.linearVelocity = Vector3.zero; Yaw = yaw; P0 = P1 = p; PrevV = Vector3.zero; MantleT = 0; FallPeak = 0; FallFrom = p.y; }

        // ------------------------------------------------------------------ the tick
        public void Step(Inp i, float dt)
        {
            In = i; if (!Down) Yaw = Mathf.MoveTowardsAngle(Yaw, i.Yaw, 620 * dt); jumpCool -= dt; Ground(dt); foreach (var h in Hands) { h.Cool -= dt; h.Since += dt; }
            if (Down) { DownStep(dt); was = i; return; }
            Use(L, i.Left, was.Left); Use(R, i.Right, was.Right); Posture(); if (MantleT > 0) Mantling(dt); else { Move(dt); Auto(dt); Arms(dt); Aim(dt); Slide(dt); Jump(); }
            Ghosting(); was = i;
        }

        void Ground(float dt)
        {
            Swimming = Rb.position.y + .95f < WaterY; int mask = ghost ? Lay.Solid : Lay.Stand; bool g = false; GroundRb = null; OnLadder = false; float reach = Grounded ? .16f : .06f;
            if (jumpCool < .12f && Physics.SphereCast(Rb.position + new Vector3(0, .42f, 0), Radius - .03f, Vector3.down, out var hit, .42f - Radius + .03f + reach, mask, QueryTriggerInteraction.Ignore) && hit.normal.y > .6f)
            {
                // Nobody stands on what he is carrying: with a foot against the rail of the ladder in his hands and the floor under it, it is the floor.
                if (Held > 0 && hit.collider.gameObject.layer == Lay.Ladder && Physics.SphereCast(Rb.position + new Vector3(0, .42f, 0), Radius - .03f, Vector3.down, out var real, .42f - Radius + .03f + reach + .06f, Lay.Solid, QueryTriggerInteraction.Ignore) && real.normal.y > .6f) hit = real;
                g = true; GroundRb = hit.rigidbody; GroundCol = hit.collider; GroundN = hit.normal; bool lad = hit.collider.gameObject.layer == Lay.Ladder; OnLadder = lad && Mathf.Abs(Lad.Up.y) < .62f; var m = hit.collider.sharedMaterial; Traction = m ? Mathf.Clamp01(m.dynamicFriction / .7f) : 1; if (lad) Traction = .9f; }
            if (Down) { Grounded = g; return; }
            if (g && !Grounded && SinceGround > .25f) On?.Invoke("land", -PrevV.y); Grounded = g && !Swimming; if (Grounded) { SinceGround = 0; AirTime = 0; } else { SinceGround += dt; AirTime += dt; }
        }

        // ------------------------------------------------------------------ hands
        void Use(Hand h, bool now, bool before)
        {
            h.Want = now; if (now && !before) h.Pressed = true; if (!now) { if (h.On) LetGo(h); h.Pressed = h.Torn = false; return; }
            if (h.On) { Check(h); return; }
            if (h.Cool > 0 || MantleT > 0 || h.Torn || Busy != null && Busy(h)) return; if (FindRung(h, out int s, out float y, out float x, out float score)) { if (FindLedge(h, out var lp, out var lb) && Hanging && lp.y > Lad.World(s, y, x).y - .05f && Look.y > -.2f && !HigherRung()) Hook(h, lp, lb); else Grab(h, s, y, x); }
            else if (h.Pressed && FindLedge(h, out var p, out var b)) Hook(h, p, b);
        }
        /// <summary>What this hand would take hold of if you pressed now. For the picture only.</summary>
        public bool Reachable(Hand h, out Vector3 at) { at = default; if (h.On || MantleT > 0 || Busy != null && Busy(h)) return false; if (FindRung(h, out int s, out float y, out float x, out _)) { at = Lad.World(s, y, x); return true; } if (FindLedge(h, out var p, out var b)) { at = b ? b.position + b.rotation * p : p; return true; } return false; }
        void Check(Hand h)
        {
            var at = h.World(Lad); float d = Vector3.Distance(at, ShoulderAt(h.Side)); float f = h.J ? h.J.currentForce.magnitude : 0; h.Strain = Mathf.Lerp(h.Strain, f, .2f); bool far = d > (SinceGround < .3f && (at.y < Rb.position.y + .9f || h.Since < 1.3f) ? 1.95f : 1.4f);
            if (far || h.Strain > 3000 * GripScale * Strength || h.OnLedge && h.Body && !h.Body.gameObject.activeInHierarchy) { LetGo(h); h.Cool = .3f; h.Torn = true; On?.Invoke("slip", f); }
        }
        bool HigherRung() { float left = -9; bool up = Lad.Up.y >= 0; foreach (var h in Hands) if (h.OnLadder) { float l = up ? Lad.Length - h.Along(Lad) : h.Along(Lad); left = left < -8 ? l : Mathf.Min(left, l); } return left > .38f; }
        bool FindRung(Hand h, out int sec, out float y, out float x, out float best)
        {
            sec = 0; y = 0; x = 0; best = 99; var sh = ShoulderAt(h.Side); if ((Lad.Rb.worldCenterOfMass - sh).sqrMagnitude > 25) return false;
            var want = sh + Look * .8f; var q = Lad.Rb.rotation; var side = Vector3.Dot(q * Vector3.right, YawQ * Vector3.right) >= 0 ? h.Side : -h.Side; float hx = side * .12f; var other = h == L ? R : L; bool air = !Grounded; bool ok = false;
            for (int s = 1; s >= 0; s--) for (int i = 0; i < Ladder.Rungs; i++)
                {
                    float ry = Ladder.FirstRung + i * Ladder.RungGap; var p = Lad.World(s, ry, hx); var d = p - sh; float len = d.magnitude;
                    if (len > (air ? 1.08f : 1.0f)) { if (air || p.y > Rb.position.y + 1f || new Vector2(d.x, d.z).magnitude > .95f || len > 1.72f) continue; }
                    float sc = Vector3.Distance(p, want) + (s == 0 ? .02f : 0); if (other.OnLadder && Mathf.Abs(other.Along(Lad) - (ry + (s == 1 ? Lad.Ext : 0))) < .12f) sc += .35f; if (sc < best) { best = sc; sec = s; y = ry; x = hx; ok = true; }
                }
            return ok;
        }
        bool FindLedge(Hand h, out Vector3 at, out Rigidbody body)
        {
            at = default; body = null; var f = Fwd; var o = Rb.position + YawQ * new Vector3(h.Side * .17f, 0, 0);
            for (float d = .3f; d < .92f; d += .1f)
            {
                var top = o + f * d + Vector3.up * 2.42f; if (Physics.CheckSphere(top, .04f, Lay.Solid, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(top, Vector3.down, out var hit, 1.85f, Lay.Solid, QueryTriggerInteraction.Ignore) || hit.normal.y < .72f) continue; float up = hit.point.y - Rb.position.y; if (up < .55f) continue;
                if (hit.collider.sharedMaterial && hit.collider.sharedMaterial.dynamicFriction < .12f) return false; at = hit.point - Vector3.up * .01f; body = hit.rigidbody; if (body) at = Quaternion.Inverse(body.rotation) * (at - body.position); return true;
            }
            return false;
        }
        public void Grab(Hand h, int s, float y, float x)
        {
            var at = Lad.World(s, y, x); var rel = Lad.Rb.GetPointVelocity(at) - Rb.linearVelocity; if (rel.magnitude > 9.5f * GripScale && Planted) { h.Cool = .25f; On?.Invoke("slip", 4000); return; }
            bool first = Held == 0; if (h.On) LetGo(h, true); if (first) { SetEnd((s == 1 ? Lad.Ext : 0) + y); Climb = Standing(); setMid = Lad.Mid; setRot = Lad.Rb.rotation; if (!Grounded && Planted) Climb = true; shoulderY = 0; }
            h.Kind = Hand.Hold.Ladder; h.Sec = s; h.Y = y; h.X = x; h.Since = 0; h.Strain = 0; Attach(h, Lad.Rb, Lad.Local(s, y, x)); On?.Invoke("grab", rel.magnitude);
        }
        void Hook(Hand h, Vector3 at, Rigidbody b)
        {
            var w = b ? b.position + b.rotation * at : at; if (Rb.linearVelocity.y < -10.5f * GripScale) { h.Cool = .3f; On?.Invoke("slip", 4000); return; }
            h.Kind = Hand.Hold.Ledge; h.At = at; h.Body = b; h.Since = 0; h.Strain = 0; Attach(h, b, at); On?.Invoke("ledge", 1);
        }
        void Attach(Hand h, Rigidbody b, Vector3 local)
        {
            var j = Rb.gameObject.AddComponent<ConfigurableJoint>(); h.J = j; j.autoConfigureConnectedAnchor = false; j.connectedBody = b; j.anchor = new Vector3(0, Shoulder, 0); j.connectedAnchor = local; j.axis = Vector3.right; j.secondaryAxis = Vector3.up; j.enableCollision = true; j.configuredInWorldSpace = false; j.enablePreprocessing = false; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Limited; j.linearLimit = new SoftJointLimit { limit = Grounded ? 1.6f : 1.02f }; j.linearLimitSpring = new SoftJointLimitSpring { spring = 26000, damper = 1500 };
        }
        public void LetGo(Hand h, bool quiet = false)
        {
            if (!h.On) return; h.LastFree = h.World(Lad); if (h.J) { h.J.connectedBody = null; UnityEngine.Object.DestroyImmediate(h.J); } h.J = null; h.Kind = Hand.Hold.None; h.Body = null; h.Strain = 0; if (Held == 0) { Climb = false; if (!quiet) On?.Invoke("letgo", 0); }
        }
        void SetEnd(float along) { float a = along / Lad.Length, d = Vector3.Dot(Lad.Up, AimDir()); End = a < .36f ? 1 : a > .64f ? -1 : d >= 0 ? 1 : -1; }
        /// <summary>Is the ladder standing on something and leaning on something, without anybody's help?</summary>
        public bool Standing() => Lad.SinceFootTouch < .25f && Lad.SinceTouch < .25f && Mathf.Abs(Lad.Up.y) > .62f && Lad.Rb.linearVelocity.magnitude < .8f && Lad.Rb.angularVelocity.magnitude < .7f;
        void Posture()
        {
            if (Held == 0) { Climb = false; return; }
            if (Climb) { if (Grounded && !OnLadder && (In.Move.y < -.5f || In.Shuffle != 0 && In.Move.y < .1f || In.Extend == 0 && Vector3.Distance(Lad.Mid, setMid) > .9f || !Planted || Mathf.Abs(Lad.Up.y) < .4f)) Climb = false; else if (!Grounded && !Planted && Lad.SinceTouch > .3f) Climb = false; }
            else if (!Grounded && Planted) { Climb = true; setMid = Lad.Mid; }
            else if (Grounded && !OnLadder && Lad.Leaning > .22f && In.Move.y > .1f && In.Pitch > -30) { Climb = true; setMid = Lad.Mid; } // he put it up himself and never let go
        }

        // ------------------------------------------------------------------ legs
        void Move(float dt)
        {
            var wish = YawQ * new Vector3(In.Move.x, 0, In.Move.y); if (wish.sqrMagnitude > 1) wish.Normalize(); var v = Rb.linearVelocity; PrevV = v;
            if (Swimming) { Rb.AddForce(new Vector3(wish.x, 0, wish.z) * (Mass * 4.5f) - v * (Mass * 1.6f)); float deep = Mathf.Clamp01((WaterY - Rb.position.y - .95f) / .5f); Rb.AddForce(Vector3.up * (Mass * 9.81f * (1 + .55f * deep)) - Vector3.up * (v.y * Mass * 1.5f)); return; }
            if (Grounded && !(Climb && !OnLadder && In.Move.y > .1f && (Held == 2 || Rb.position.y > setMid.y)))
            {
                float sp = In.Heave ? RunSpeed : WalkSpeed; if (Held > 0) sp *= In.Heave ? .88f : .9f; if (OnLadder) sp *= .62f; if (In.Move.y < 0) sp *= .72f; var gv = GroundRb ? GroundRb.GetPointVelocity(Rb.position) : Vector3.zero;
                var want = Vector3.ProjectOnPlane(wish * sp, GroundN); if (want.sqrMagnitude > .01f) want = want.normalized * (wish.magnitude * sp); var a = Vector3.ProjectOnPlane(want + gv - v, GroundN) / dt * .35f - Vector3.ProjectOnPlane(Physics.gravity, GroundN); float cap = 26 * Traction + .4f; bool brake = wish.sqrMagnitude < .01f; if (!brake && Vector3.Dot(want, v - gv) >= 0) cap = 17 * Traction + .4f; a = Vector3.ClampMagnitude(a, cap);
                Rb.AddForce(a * Mass); if (GroundRb && !GroundRb.isKinematic) GroundRb.AddForceAtPosition(Vector3.ClampMagnitude(-a * Mass, 260), Rb.position); if (wish.sqrMagnitude > .1f) StepUp(wish.normalized);
            }
            else if (!L.On && !R.On) { var flat = new Vector3(v.x, 0, v.z); var push = wish * 4.2f; if (Vector3.Dot(flat, wish) > 3.4f) push = Vector3.zero; Rb.AddForce(push * Mass); }
        }
        void StepUp(Vector3 dir)
        {
            int mask = Held == 0 && Mathf.Abs(Lad.Up.y) < .7f ? Lay.Stand : Lay.Solid; var p = Rb.position; if (!Physics.SphereCast(p + new Vector3(0, .14f, 0), .09f, dir, out var h, Radius + .16f, mask, QueryTriggerInteraction.Ignore) || h.normal.y > .55f) return;
            var o = p + dir * (Radius + .14f) + new Vector3(0, .5f, 0); if (Physics.CheckSphere(o + new Vector3(0, .1f, 0), .1f, Lay.Solid, QueryTriggerInteraction.Ignore) || !Physics.Raycast(o, Vector3.down, out var t, .5f, mask, QueryTriggerInteraction.Ignore) || t.normal.y < .7f && t.collider.gameObject.layer != Lay.Ladder) return; float up = t.point.y - p.y; if (up < .02f || up > .42f) return;
            var v = Rb.linearVelocity; float need = Mathf.Sqrt(2 * 9.81f * (up + .05f)); if (v.y < need) { v.y = Mathf.Min(need, v.y + 1.1f); Rb.linearVelocity = v; }
        }
        void Jump()
        {
            if (!In.Jump || was.Jump || jumpCool > 0) return; var v = Rb.linearVelocity;
            if (Swimming) { if (FindLedge(L, out _, out _) || Physics.Raycast(Rb.position + Vector3.up * .3f, Vector3.down, 1f, Lay.Solid)) { v.y = 4.4f; Rb.linearVelocity = v; jumpCool = .5f; } return; }
            if (Grounded || SinceGround < .1f && !L.On && !R.On) { float gvy = GroundRb ? GroundRb.GetPointVelocity(Rb.position).y : 0; v.y = Mathf.Max(v.y, gvy) + (Held > 0 ? 3.05f : 3.7f); Rb.linearVelocity = v; jumpCool = .35f; if (GroundRb && !GroundRb.isKinematic) GroundRb.AddForceAtPosition(Vector3.down * 110, Rb.position, ForceMode.Impulse); Grounded = false; SinceGround = .2f; On?.Invoke("jump", Held); return; }
            if (!L.On && !R.On) return;
            // Kicking off. Whatever you were hanging from gets kicked the other way.
            var dir = YawQ * new Vector3(In.Move.x, 0, Mathf.Max(In.Move.y, In.Move.sqrMagnitude < .1f ? .6f : In.Move.y)); bool lad = Held > 0; LetGo(L, true); LetGo(R, true); var kick = Vector3.up * 2.9f + dir.normalized * 2.7f; Rb.linearVelocity = new Vector3(v.x, Mathf.Max(v.y, -1.5f), v.z) + kick; if (lad) Lad.Rb.AddForceAtPosition(-kick * 7.5f, Rb.position + Vector3.up * .5f, ForceMode.Impulse); jumpCool = .45f; L.Cool = R.Cool = .28f; On?.Invoke("jump", 2);
        }

        // ------------------------------------------------------------------ arms
        Vector3 AimDir() { float p = Mathf.Clamp(In.Pitch * 1.22f + 13, -88, 89); return Quaternion.Euler(-p, In.Yaw, 0) * Vector3.forward; }
        void Arms(float dt)
        {
            if (!L.On && !R.On) { shoulderY = 0; return; } bool hang = !Grounded; float k, d, f;
            if (Held > 0 && !Ledged && !Climb && (Grounded || !Planted))
            {   // Carrying: the grips are pulled to the chest, spread along the way the ladder is meant to point.
                float low = Mathf.Clamp01((-In.Pitch - 22) / 38); var c = YawQ * new Vector3(0, -.28f - .72f * low, .46f + .08f * low); c.y += .34f * Mathf.Clamp01((In.Pitch - 15) / 35); var dir = Lad.Up; float mean = 0; int n = 0; foreach (var h in Hands) if (h.OnLadder) { mean += h.Along(Lad); n++; } mean /= n; k = 4200; d = 560; f = (n == 2 ? 270 : 400) * Strength; var across = Lad.Rb.rotation * Vector3.right;
                foreach (var h in Hands) if (h.OnLadder) Drive(h, c + dir * Mathf.Clamp(h.Along(Lad) - mean, -.5f, .5f) + across * h.X, k, d, f, Planted ? 125 * Strength : f, k, d); return;
            }
            // Hanging: the hands stay put and the body is pulled to where it wants to be under, beside or above them.
            float top = -1e9f; foreach (var h in Hands) if (h.On) top = Mathf.Max(top, h.World(Lad).y); float press = -.27f, ahead = .40f; bool up = In.Move.y > .3f;
            if (Ledged) { ahead = .34f; if (up) press = .62f; } else if (up && !HigherRung() && Held > 0) { press = .72f; ahead = Rb.position.y + Shoulder > top + .42f ? -.5f : .3f; } else if (In.Move.y < -.3f) press = -.62f;
            var goal = top + press; if (press > .5f && !Ledged && Physics.Raycast(Rb.position + Vector3.up * .15f, Vector3.down, out var floor, .75f, Lay.Solid, QueryTriggerInteraction.Ignore) && floor.normal.y > .7f && floor.point.y > Lad.Mid.y) goal = floor.point.y + Shoulder - .06f; /* over the top: put the feet down */ float now = Rb.position.y + Shoulder; shoulderY = shoulderY == 0 ? now : Mathf.MoveTowards(shoulderY, goal, 2.7f * Strength * dt); shoulderY = Mathf.Clamp(shoulderY, now - .5f, now + .5f); Lean = Mathf.MoveTowards(Lean, In.Move.x * .42f, 2.2f * dt);
            if (Climb && Grounded && !up) { k = 1500; d = 400; f = 300; foreach (var h in Hands) if (h.On) { var rel = h.World(Lad) - (Rb.position + Vector3.up * Shoulder); Drive(h, Vector3.ClampMagnitude(rel, 1.3f), 200, 60, 120); } return; }
            int on = (L.On ? 1 : 0) + (R.On ? 1 : 0); foreach (var h in Hands)
                if (h.On) { var g = h.World(Lad); var off = new Vector3(0, g.y - shoulderY, 0) + Fwd * ahead + YawQ * Vector3.right * (h.Side * .14f - Lean); Drive(h, off, 11000, 1500, (on == 2 ? 1250 : 1850) * Strength, Climb ? 170 : 420); }
            if (Ledged && up && now > top + .30f) StartMantle();
        }
        /// <summary>Pull so that the grip ends up at this offset from the middle of the shoulders.</summary>
        void Drive(Hand h, Vector3 off, float k, float d, float f, float side = 0, float sk = 1900, float sd = 520)
        {
            var j = h.J; if (!j) return; j.connectedAnchor = h.OnLadder ? Lad.Local(h.Sec, h.Y, h.X) : h.At; var dr = new JointDrive { positionSpring = k, positionDamper = d, maximumForce = f * GripScale }; j.yDrive = dr; if (side > 0) dr = new JointDrive { positionSpring = sk, positionDamper = sd, maximumForce = side * GripScale }; j.xDrive = dr; j.zDrive = dr; j.targetPosition = off;
        }
        void Aim(float dt)
        {
            if (Held == 0) return; bool air = !Grounded; if (Climb && !In.Heave) return; if (air && Planted && !In.Heave) return; if (In.Peek) return;
            var want = AimDir() * End; var cur = Lad.Up; var w = Lad.Rb.angularVelocity; float lim = (Held == 2 ? 330 : 135) * Strength; if (In.Heave && air) lim *= 1.45f; if (air && !Planted) lim *= .6f; if (Planted && Grounded && Mathf.Min(L.Since, R.Since) < .45f) lim *= .2f; // hauling, not pointing
            var ax = Vector3.Cross(cur, want); float sn = ax.magnitude, an = Mathf.Atan2(sn, Vector3.Dot(cur, want)); ax = sn > 1e-4f ? ax / sn : YawQ * Vector3.right; var spin = w - cur * Vector3.Dot(w, cur); var t = ax * (an * 560) - spin * 165; Lad.Rb.AddTorque(Vector3.ClampMagnitude(t, lim));
            var side = Lad.Rb.rotation * Vector3.right; var flat = YawQ * Vector3.right; if (Vector3.Dot(side, flat) < 0) flat = -flat; flat = Vector3.ProjectOnPlane(flat, cur).normalized; float roll = Vector3.SignedAngle(side, flat, cur) * Mathf.Deg2Rad; Lad.Rb.AddTorque(cur * Mathf.Clamp(roll * 40 - Vector3.Dot(w, cur) * 9, -30, 30));
        }
        /// <summary>Hand over hand, for whoever would rather hold a key: the hand that is behind lets go and takes the next rung.</summary>
        void Auto(float dt)
        {
            auto -= dt; if (Held < 2) return; float dir = 0; bool climbing = Climb && Mathf.Abs(In.Move.y) > .3f && !(Grounded && In.Move.y < 0); if (climbing) dir = Mathf.Sign(In.Move.y) * (Lad.Up.y >= 0 ? 1 : -1); else if (In.Shuffle != 0) dir = Mathf.Sign(In.Shuffle) * End; if (dir == 0 || auto > 0) return;
            float a = L.Along(Lad), b = R.Along(Lad); var back = (a - b) * dir <= 0 ? L : R; var front = back == L ? R : L; float to = front.Along(Lad) + dir * Ladder.RungGap; if (climbing && In.Move.y > 0 && Rb.position.y + Shoulder < Mathf.Max(L.World(Lad).y, R.World(Lad).y) - .48f) return; if (!RungNear(to, out int s, out float y)) return; if (!climbing && Vector3.Distance(Lad.World(s, y, back.X), ShoulderAt(back.Side)) > 1.28f) return;
            Move(back, s, y); auto = climbing ? In.Move.y < 0 ? .19f : .25f : .15f;
        }
        void Move(Hand h, int s, float y) { bool c = Climb; int e = End; var sm = setMid; h.Kind = Hand.Hold.Ladder; h.Sec = s; h.Y = y; h.Since = 0; h.Strain = 0; if (h.J) h.J.connectedAnchor = Lad.Local(s, y, h.X); Climb = c; End = e; setMid = sm; On?.Invoke("grab", 0); }
        bool RungNear(float along, out int s, out float y)
        {
            s = 0; y = 0; float best = .2f; for (int q = 1; q >= 0; q--) for (int i = 0; i < Ladder.Rungs; i++) { float ry = Ladder.FirstRung + i * Ladder.RungGap; float e = Mathf.Abs(ry + (q == 1 ? Lad.Ext : 0) - along) + (q == 0 ? .03f : 0); if (e < best) { best = e; s = q; y = ry; } } return best < .2f;
        }
        void Slide(float dt)
        {
            if (In.Extend == 0 || Held == 0) return; if (!Grounded && Planted) return; // the locks hold while there is weight on them
            // Both hands go to the section that stays with us, so the other one can run.
            int stay = End > 0 ? 0 : 1; foreach (var h in Hands) if (h.OnLadder && h.Sec != stay) { float a = h.Along(Lad) - (stay == 1 ? Lad.Ext : 0); int i = Mathf.RoundToInt((a - Ladder.FirstRung) / Ladder.RungGap); if (i >= 0 && i < Ladder.Rungs && Mathf.Abs(Ladder.FirstRung + i * Ladder.RungGap - a) < .2f) Move(h, stay, Ladder.FirstRung + i * Ladder.RungGap); }
            float e = Lad.Ext + In.Extend * 1.35f * dt; if (In.Extend > 0) { var u = Lad.Up; bool tip = Physics.CheckSphere(Lad.Tip + u * .06f, .05f, Lay.Solid, QueryTriggerInteraction.Ignore), foot = Physics.CheckSphere(Lad.Foot - u * .06f, .05f, Lay.Solid, QueryTriggerInteraction.Ignore); if (tip && foot) return; }
            float b4 = Lad.Ext; Lad.SetExt(e); if (Lad.Ext != b4) On?.Invoke("extend", In.Extend);
        }

        // ------------------------------------------------------------------ mantle, falling over, getting up
        void StartMantle() { var h = L.OnLedge ? L : R; mantleRb = h.Body; mantleTo = h.World(Lad) + Fwd * .42f; if (mantleRb) mantleTo = Quaternion.Inverse(mantleRb.rotation) * (mantleTo - mantleRb.position); var o = h == L ? R : L; if (h.OnLedge) LetGo(h, true); if (o.OnLedge) LetGo(o, true); MantleT = .75f; L.Pressed = R.Pressed = false; On?.Invoke("mantle", 1); }
        void Mantling(float dt)
        {
            MantleT -= dt; var to = mantleRb ? mantleRb.position + mantleRb.rotation * mantleTo : mantleTo; var gv = mantleRb ? mantleRb.GetPointVelocity(to) : Vector3.zero; var d = to - Rb.position; var flat = new Vector3(d.x, 0, d.z); var v = gv; if (d.y > -.04f) v.y += 3.1f; else v.y = Mathf.Max(v.y, 0) - .3f; if (d.y < .2f) v += Vector3.ClampMagnitude(flat * 9, 2.6f); Rb.linearVelocity = v; PrevV = v; Arms(dt); if (d.y < 0 && flat.magnitude < .12f) MantleT = 0;
        }
        /// <summary>Something hit us, or we hit something.</summary>
        public void Hit(float dv, Vector3 n)
        {
            if (Down) { if (dv > 4) On?.Invoke("crash", dv); return; } if (dv < 7.4f) return; LetGo(L); LetGo(R); Down = true; DownFor = Mathf.Min(.8f + Mathf.Max(0, dv - 8) * .11f, 2.6f); downT = 0; MantleT = 0; Cap.sharedMaterial = Floppy; Rb.constraints = RigidbodyConstraints.None; var v = Rb.linearVelocity; var ax = Vector3.Cross(Vector3.up, v.sqrMagnitude > 1 ? v : Fwd).normalized; Rb.angularVelocity = ax * Mathf.Clamp(dv * .45f, 2, 8); On?.Invoke("crash", dv);
        }
        /// <summary>Put him back on the floor the way he was lying.</summary>
        public void Fallen(Quaternion q, Vector3 w) { Down = true; DownFor = 1; downT = 0; Cap.sharedMaterial = Floppy; Rb.constraints = RigidbodyConstraints.None; Rb.transform.rotation = q; Rb.rotation = q; Rb.angularVelocity = w; }
        void DownStep(float dt)
        {
            downT += dt; PrevV = Rb.linearVelocity; if (Swimming || Rb.position.y + .3f < WaterY) { Rb.AddForce(Vector3.up * Mass * 14 - Rb.linearVelocity * Mass * 1.6f); if (downT > .6f) { Stand(); return; } }
            if (downT > DownFor && Rb.linearVelocity.magnitude < 1.6f || downT > DownFor + 5) { Stand(); On?.Invoke("getup", 0); }
        }
        public void Stand()
        {
            if (!Down) return; Down = false; Cap.sharedMaterial = Slick; var c = Rb.worldCenterOfMass; Rb.constraints = RigidbodyConstraints.FreezeRotation; var p = c - Vector3.up * .8f; if (Physics.SphereCast(c + Vector3.up * .5f, Radius - .02f, Vector3.down, out var h, 2, Lay.Solid, QueryTriggerInteraction.Ignore)) p.y = Mathf.Max(p.y, h.point.y + .02f); Rb.rotation = Quaternion.identity; Rb.transform.SetPositionAndRotation(p, Quaternion.identity); Rb.position = p; Rb.angularVelocity = Vector3.zero;
        }
        /// <summary>While he has hold of the ladder he does not also bump into it. When he lets go it becomes solid again as soon as he is clear of it.</summary>
        void Ghosting()
        {
            bool want = Held > 0 && !(OnLadder && Grounded && Mathf.Abs(Lad.Up.y) < .6f); if (want == ghost) return; if (!want) { foreach (var c in Lad.Cols) if (Physics.ComputePenetration(Cap, Rb.position, Rb.rotation, c, c.transform.position, c.transform.rotation, out _, out _)) return; }
            ghost = want; foreach (var c in Lad.Cols) Physics.IgnoreCollision(Cap, c, want);
        }
    }
}
