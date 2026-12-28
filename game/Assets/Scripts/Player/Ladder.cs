using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>
    /// The 20-foot extension ladder. One rigid body with two sections: the base, and the fly that slides along it.
    /// Local +Y runs from the feet to the tip. Every rail and every rung is a collider, so whatever it looks like it hit, it hit.
    /// </summary>
    public class Ladder
    {
        public const float Section = 3.35f, MaxExt = 2.745f, HalfWidth = .21f, RungGap = .305f, FirstRung = .15f, Mass = 16f;
        public const int Rungs = 11;
        public readonly Rigidbody Rb; public readonly Transform T; public readonly Transform Fly;
        public readonly List<Collider> Cols = new();
        /// <summary>How far the fly section is out, in metres.</summary>
        public float Ext { get; private set; }
        public float Length => Section + Ext;
        /// <summary>Seconds since it last touched something that is not the player.</summary>
        public float SinceTouch = 9; public float SinceFootTouch = 9, SinceHighTouch = 9;
        /// <summary>How long it has been leaning on something, minding its own business.</summary>
        public float Leaning;
        /// <summary>Pose before and after the last tick, for smooth drawing between ticks.</summary>
        public Vector3 P0, P1; public Quaternion Q0, Q1; public float E0;
        public static PhysicsMaterial Metal, Rubber;

        public Ladder(Transform parent)
        {
            if (!Metal) { Metal = new PhysicsMaterial("LadderMetal") { dynamicFriction = .32f, staticFriction = .38f, bounciness = .04f, bounceCombine = PhysicsMaterialCombine.Maximum }; Rubber = new PhysicsMaterial("LadderRubber") { dynamicFriction = .95f, staticFriction = 1.1f, bounciness = .05f }; }
            var g = new GameObject("Ladder") { layer = Lay.Ladder }; T = g.transform; T.SetParent(parent, false);
            Rb = g.AddComponent<Rigidbody>(); Rb.mass = Mass; Rb.linearDamping = .02f; Rb.angularDamping = .12f; Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; Rb.maxAngularVelocity = 14; Rb.solverIterations = 24; Rb.solverVelocityIterations = 6; Rb.sleepThreshold = 0; // a sleeping body reports no contacts
            var fly = new GameObject("Fly") { layer = Lay.Ladder }; Fly = fly.transform; Fly.SetParent(T, false);
            Build(T, 0); Build(Fly, .055f); SetExt(0, true); foreach (var c in Cols) c.providesContacts = true;
        }
        void Build(Transform t, float z)
        {
            foreach (int s in new[] { -1, 1 })
            {
                var r = t.gameObject.AddComponent<BoxCollider>(); r.center = new Vector3(s * HalfWidth, Section / 2, z); r.size = new Vector3(.032f, Section - .16f, .075f); r.sharedMaterial = Metal; Cols.Add(r);
                foreach (float y in new[] { .04f, Section - .04f }) { var f = t.gameObject.AddComponent<BoxCollider>(); f.center = new Vector3(s * HalfWidth, y, z); f.size = new Vector3(.05f, .08f, .09f); f.sharedMaterial = Rubber; Cols.Add(f); }
            }
            for (int i = 0; i < Rungs; i++) { var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = 0; c.radius = .019f; c.height = HalfWidth * 2; c.center = new Vector3(0, FirstRung + i * RungGap, z); c.sharedMaterial = Metal; Cols.Add(c); }
        }
        public void SetExt(float e, bool force = false)
        {
            e = Mathf.Clamp(e, 0, MaxExt); if (!force && Mathf.Approximately(e, Ext)) return; Ext = e; Fly.localPosition = new Vector3(0, e, 0);
            // Two equal rods, half the mass each.
            float m = Mass / 2, i1 = m * Section * Section / 12, d = e / 2; Rb.centerOfMass = new Vector3(0, Section / 2 + d, .027f);
            float ix = 2 * (i1 + m * d * d) + Mass * .004f, iy = Mass * HalfWidth * HalfWidth * 1.0f; Rb.inertiaTensorRotation = Quaternion.identity; Rb.inertiaTensor = new Vector3(ix, Mathf.Max(iy, ix * .035f), ix);
        }
        /// <summary>A place on the ladder: which section, how far up it, and how far to the side.</summary>
        public Vector3 Local(int sec, float y, float x) => new(x, y + (sec == 1 ? Ext : 0), sec == 1 ? .055f : 0);
        public Vector3 World(int sec, float y, float x) => Rb.position + Rb.rotation * Local(sec, y, x);
        public Vector3 Up => Rb.rotation * Vector3.up;
        public Vector3 Foot => Rb.position; public Vector3 Tip => Rb.position + Rb.rotation * new Vector3(0, Length, 0);
        public Vector3 Mid => Rb.position + Rb.rotation * new Vector3(0, Length / 2, 0);
        public float Along(Vector3 w) => (Quaternion.Inverse(Rb.rotation) * (w - Rb.position)).y;
        public void Snap() { P0 = P1 = Rb.position; Q0 = Q1 = Rb.rotation; E0 = Ext; }
        public void Teleport(Vector3 p, Quaternion q) { T.SetPositionAndRotation(p, q); Rb.position = p; Rb.rotation = q; Rb.linearVelocity = Rb.angularVelocity = Vector3.zero; SinceTouch = SinceFootTouch = 9; Snap(); }
    }
}
