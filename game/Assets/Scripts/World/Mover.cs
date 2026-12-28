using System;
using UnityEngine;

namespace WYUT
{
    /// <summary>A part of the world that moves on rails: a crane, a gondola, a bus. Its pose depends on the clock and nothing else, so it can be learned.</summary>
    public class Mover
    {
        public readonly Rigidbody Rb; public readonly Func<double, (Vector3, Quaternion)> Path; public Vector3 P0, P1; public Quaternion Q0, Q1; public string Name; bool first = true; public Transform View;
        public void Draw(float k) { if (View) View.SetPositionAndRotation(Vector3.Lerp(P0, P1, k), Quaternion.Slerp(Q0, Q1, k)); }
        public Mover(GameObject g, Func<double, (Vector3, Quaternion)> path)
        {
            Name = g.name; Path = path; Rb = g.GetComponent<Rigidbody>(); if (!Rb) Rb = g.AddComponent<Rigidbody>(); Rb.isKinematic = true; Rb.useGravity = false; Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var (p, q) = path(0); g.transform.SetPositionAndRotation(p, q); Rb.position = p; Rb.rotation = q; P0 = P1 = p; Q0 = Q1 = q;
        }
        public void Jump(double t) { var (p, q) = Path(t); Rb.transform.SetPositionAndRotation(p, q); Rb.position = p; Rb.rotation = q; P0 = P1 = p; Q0 = Q1 = q; }
        public void Tick(double t) { P0 = P1; Q0 = Q1; var (p, q) = Path(t); if (first || (p - P1).sqrMagnitude > 9) { first = false; Rb.position = p; Rb.rotation = q; Rb.transform.SetPositionAndRotation(p, q); P0 = p; Q0 = q; } else { Rb.MovePosition(p); Rb.MoveRotation(q); } P1 = p; Q1 = q; }
    }
}
