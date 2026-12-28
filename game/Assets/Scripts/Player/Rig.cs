using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>A person: stiff pieces from the workshop hung on a skeleton that is worked out fresh every frame. No keyframes anywhere.</summary>
    public class Rig
    {
        public const float UpLen = .29f, LoLen = .265f, Thigh = .43f, Shin = .42f, HipW = .098f, HipH = .945f, ShW = .205f, ShH = .455f, NeckH = .50f;
        public readonly Transform Root, Torso, Head; public readonly Transform[] Up = new Transform[2], Lo = new Transform[2], Hand = new Transform[2], Open = new Transform[2], Th = new Transform[2], Sh = new Transform[2], Ft = new Transform[2]; public readonly List<Renderer> Skins = new(); public readonly string Who; public readonly Face Face; readonly Soft belly; Vector3 swing, swingV, was, wasV; bool set;
        public Rig(Transform root, string who, Material mat)
        {
            Root = root; Who = who; Transform P(string node, Transform parent, bool flip = false) { if (!Kit.Has(who, node)) return null; var g = new GameObject(node); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = Kit.Mesh(who, node); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Skins.Add(r); if (flip) g.transform.localScale = new Vector3(-1, 1, 1); return g.transform; }
            Torso = P("torso", root); Head = P("head", root); for (int i = 0; i < 2; i++) { bool f = i == 1; Up[i] = P("uparm", root, f); Lo[i] = P("forearm", root, f); Hand[i] = P("hand", root, f); Open[i] = P("handopen", root, f); Th[i] = P("thigh", root, f); Sh[i] = P("shin", root, f); Ft[i] = P("foot", root, f); }
            P("stache", Head); P("watch", Lo[0]); P("ringc", Hand[0]); P("ringo", Open[0]); Face = new Face(who, Head, Head.GetComponent<MeshFilter>(), P); if (who == "doug") { belly = new Soft(who, "torso", p => { float k = Mathf.Clamp01(1 - new Vector3(p.x / .27f, (p.y - .10f) / .25f, (p.z - .13f) / .20f).magnitude); return k * k * (3 - 2 * k); }); Torso.GetComponent<MeshFilter>().sharedMesh = belly.Mesh; }
        }
        /// <summary>His stomach has its own opinion about sudden stops.</summary>
        public void Jiggle(float dt) { if (belly == null) return; var at = Torso.position; if (!set || (at - was).sqrMagnitude > 4) { set = true; was = at; wasV = Vector3.zero; } var v = (at - was) / dt; var a = Vector3.ClampMagnitude((v - wasV) / dt, 60); was = at; wasV = v; var l = Quaternion.Inverse(Torso.rotation) * a; swingV += (-swing * 330 - swingV * 9 - l * .55f) * dt; swing = Vector3.ClampMagnitude(swing + swingV * dt, .055f); belly.Bend(swing * 40, (p, w) => p + swing * w); }
        /// <summary>Two bones to a point. Returns the joint in the middle.</summary>
        public static Vector3 Bend(Vector3 a, ref Vector3 end, float l0, float l1, Vector3 pole)
        {
            var d = end - a; float len = d.magnitude, max = (l0 + l1) * .9985f; if (len < 1e-4f) { d = Vector3.down; len = .01f; } if (len > max) { end = a + d / len * max; len = max; } var u = (end - a).normalized; float c = Mathf.Clamp((l0 * l0 + len * len - l1 * l1) / (2 * l0 * len), -1, 1), s = Mathf.Sqrt(1 - c * c); var p = Vector3.ProjectOnPlane(pole, u); p = p.sqrMagnitude < 1e-5f ? Vector3.ProjectOnPlane(Vector3.forward, u).normalized : p.normalized; return a + u * (l0 * c) + p * (l0 * s);
        }
        static void Bone(Transform t, Vector3 a, Vector3 b, Vector3 front) { var d = (a - b).normalized; var f = Vector3.ProjectOnPlane(front, d); if (f.sqrMagnitude < 1e-5f) f = Vector3.ProjectOnPlane(Vector3.up, d); t.SetPositionAndRotation(a, Quaternion.LookRotation(f.normalized, d)); }
        /// <summary>His arms are longer than they ought to be when he really needs them to be.</summary>
        public void Reach(int i, Vector3 sh, Vector3 to, Vector3 pole, Quaternion hand, bool open) { float need = (to - sh).magnitude / ((UpLen + LoLen) * .985f), k = Mathf.Clamp(need, 1, 1.75f); if (k > 1.001f) { var end = sh + Vector3.ClampMagnitude(to - sh, (UpLen + LoLen) * k); var mid = Vector3.Lerp(sh, end, UpLen / (UpLen + LoLen)); Up[i].localScale = Lo[i].localScale = new Vector3(i == 1 ? -1 : 1, k, 1); Bone(Up[i], sh, mid, pole); Bone(Lo[i], mid, end, pole); Set(i, end, hand, open); } else { Up[i].localScale = Lo[i].localScale = new Vector3(i == 1 ? -1 : 1, 1, 1); Arm(i, sh, to, pole, hand, open); } }
        void Set(int i, Vector3 to, Quaternion hand, bool open) { Hand[i].SetPositionAndRotation(to, hand); Open[i].SetPositionAndRotation(to, hand); if (Hand[i].gameObject.activeSelf == open) { Hand[i].gameObject.SetActive(!open); Open[i].gameObject.SetActive(open); } }
        public void Arm(int i, Vector3 sh, Vector3 to, Vector3 pole, Quaternion hand, bool open) { var e = Bend(sh, ref to, UpLen, LoLen, pole); var mid = (sh + to) / 2 - e; Bone(Up[i], sh, e, mid); Bone(Lo[i], e, to, mid); Set(i, to, hand, open); }
        public void Leg(int i, Vector3 hip, Vector3 ankle, Vector3 pole, Quaternion foot) { var k = Bend(hip, ref ankle, Thigh, Shin, pole); Bone(Th[i], hip, k, k - (hip + ankle) / 2 + pole * .02f); Bone(Sh[i], k, ankle, k - (hip + ankle) / 2 + pole * .02f); Ft[i].SetPositionAndRotation(ankle, foot); }
        /// <summary>Standing about.</summary>
        public void Rest() { Pose(Root.position + Root.rotation * new Vector3(0, HipH, 0), Root.rotation, Root.rotation, Root.rotation); }
        public void Pose(Vector3 hip, Quaternion torso, Quaternion head, Quaternion body)
        {
            Torso.SetPositionAndRotation(hip, torso); Head.SetPositionAndRotation(hip + torso * new Vector3(0, NeckH, -.005f), head); for (int i = 0; i < 2; i++) { int s = i * 2 - 1; var sh = hip + torso * new Vector3(s * ShW, ShH, -.01f); var to = hip + body * new Vector3(s * .315f, -.055f, .05f); Arm(i, sh, to, body * new Vector3(s * .5f, 0, -1), body * Quaternion.Euler(0, s * -8, s * 5), true); Leg(i, hip + torso * new Vector3(s * HipW, -.03f, 0), Root.position + Root.rotation * new Vector3(s * .12f, .09f, 0), body * new Vector3(s * .25f, 0, 1), body * Quaternion.Euler(0, s * 9, 0)); }
        }
    }
}
