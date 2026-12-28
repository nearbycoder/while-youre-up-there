using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// Everything that is physical, stepped by hand a hundred times a second. The game calls Tick from its frame loop; the test robots call it as fast as
    /// the computer can, which is how they get through an evening of falling off things in a minute.
    /// </summary>
    public class Sim : IDisposable
    {
        public const float Dt = .01f;
        public readonly Transform Root; public readonly Ladder Lad; public readonly Dad Dad; public readonly List<Mover> Movers = new(); public double Time; public long Ticks;
        /// <summary>Wind on the skin, in metres a second. The weather and the audience both write to it.</summary>
        public Func<Vector3, Vector3> Wind; public float WaterY = -999;
        /// <summary>What hit what, where, and how hard: "ladder" or "dad", impulse in newton seconds, whether it was sliding.</summary>
        public Action<string, Vector3, float, float, Collider> OnHit; public Action<Sim> Before;
        float dadImp; Vector3 dadN; readonly Dictionary<EntityId, int> who = new();

        public Sim(Transform root)
        {
            Root = root; Physics.simulationMode = SimulationMode.Script; Physics.gravity = new Vector3(0, -9.81f, 0); Physics.defaultSolverIterations = 16; Physics.defaultSolverVelocityIterations = 4; Physics.defaultContactOffset = .008f; Physics.bounceThreshold = 1.2f; Physics.defaultMaxDepenetrationVelocity = 4; Physics.autoSyncTransforms = false;
            Lad = new Ladder(root); Dad = new Dad(root, Lad); who[Lad.Rb.GetEntityId()] = 1; who[Dad.Rb.GetEntityId()] = 2; Physics.ContactEvent += Contact;
        }
        public void Dispose() { Physics.ContactEvent -= Contact; }
        void Contact(PhysicsScene s, NativeArray<ContactPairHeader>.ReadOnly hs)
        {
            for (int i = 0; i < hs.Length; i++)
            {
                var h = hs[i]; who.TryGetValue(h.bodyEntityId, out int a); who.TryGetValue(h.otherBodyEntityId, out int b); if (a == 0 && b == 0) continue; bool lad = a == 1 || b == 1, dad = a == 2 || b == 2;
                for (int k = 0; k < h.pairCount; k++)
                {
                    ref readonly var p = ref h.GetContactPair(k); if (p.isCollisionExit || p.contactCount == 0) continue; ref readonly var c = ref p.GetContactPoint(0); var at = c.position; float imp = p.impulseSum.magnitude; var other = a != 0 ? p.otherCollider : p.collider;
                    if (lad && !dad) { Lad.SinceTouch = 0; float y = Lad.Along(at); if (y < .5f || y > Lad.Length - .5f) Lad.SinceFootTouch = 0; if (imp > .25f) { var v = Lad.Rb.GetPointVelocity(at); var n = c.normal; float slip = (v - n * Vector3.Dot(v, n)).magnitude; OnHit?.Invoke("ladder", at, imp, slip, other); } }
                    if (dad && !lad) { dadImp += imp; dadN = c.normal; if (imp > 60) OnHit?.Invoke("dad", at, imp, 0, other); }
                }
            }
        }
        public void Tick(Inp i)
        {
            Time += Dt; Ticks++; Before?.Invoke(this); foreach (var m in Movers) m.Tick(Time); var L = Lad; var D = Dad; L.P0 = L.P1; L.Q0 = L.Q1; L.E0 = L.Ext; D.P0 = D.P1; D.Q0 = D.Q1; L.SinceTouch += Dt; L.SinceFootTouch += Dt; D.WaterY = WaterY;
            D.Step(i, Dt); Outside(); dadImp = 0; var v0 = D.Rb.linearVelocity; Physics.Simulate(Dt);
            var dv = D.Rb.linearVelocity - v0 - Physics.gravity * Dt; float hit = Mathf.Min(dadImp / Dad.Mass, dv.magnitude + 1); if (hit > 3) D.Hit(hit, dadN); L.P1 = L.Rb.position; L.Q1 = L.Rb.rotation; D.P1 = D.Rb.position; D.Q1 = D.Rb.rotation;
        }
        void Outside()
        {   // wind and water
            var L = Lad.Rb; if (Lad.Foot.y < WaterY || Lad.Tip.y < WaterY)
                for (int k = 0; k < 5; k++) { var p = Vector3.Lerp(Lad.Foot, Lad.Tip, k / 4f); if (p.y > WaterY) continue; float deep = Mathf.Clamp01((WaterY - p.y) / .3f); var v = L.GetPointVelocity(p); L.AddForceAtPosition((Vector3.up * (Ladder.Mass * 9.81f * 1.35f * deep) - v * 14) / 5, p); }
            if (Wind == null) return; var w = Wind(Dad.Pos + Vector3.up); if (w.sqrMagnitude > .3f) { float drag = Dad.Grounded ? .55f : .85f; var r = w - Dad.Rb.linearVelocity; Dad.Rb.AddForce(r * r.magnitude * drag); }
            w = Wind(Lad.Mid); if (w.sqrMagnitude > .3f) { var u = Lad.Up; for (int k = -1; k <= 1; k += 2) { var p = Lad.Mid + u * (k * Lad.Length * .27f); var r = w - L.GetPointVelocity(p); r -= u * Vector3.Dot(r, u); L.AddForceAtPosition(r * r.magnitude * (.045f * Lad.Length / 2), p); } }
        }
    }
}
