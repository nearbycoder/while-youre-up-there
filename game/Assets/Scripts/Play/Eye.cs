using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WYUT
{
    /// <summary>The camera: behind him and a little over the shoulder, kept out of walls, and slower than he is when he falls so you can watch him go.</summary>
    public class Eye
    {
        public readonly Camera C; public readonly Transform T; Vector3 pivot, vel; float dist = 5, shake, fov = 64, hide; public bool Film; public Quaternion Rot; public Vector3 Pivot => pivot;
        public Eye(bool lite) { var g = new GameObject("Eye"); g.tag = "MainCamera"; C = g.AddComponent<Camera>(); T = g.transform; C.nearClipPlane = .08f; C.farClipPlane = 2500; C.allowHDR = true; C.clearFlags = CameraClearFlags.Skybox; var u = C.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.None; g.AddComponent<AudioListener>(); }
        public void Shake(float k) => shake = Mathf.Min(1, Mathf.Max(shake, k) + k * .2f);
        public void Snap(Vector3 p) { pivot = p + Vector3.up * 1.5f; vel = Vector3.zero; dist = 5; }
        public void Frame(float dt, Vector3 p, Vector3 v, in Inp i, Dad d, Ladder l)
        {
            float t = Time.unscaledTime; bool fall = !d.Grounded && v.y < -7 && !d.L.On && !d.R.On; var want = p + Vector3.up * (d.Down ? .7f : 1.5f) + (d.Carrying ? Vector3.up * .15f : Vector3.zero); float k = fall ? 9 : 16; pivot = Vector3.Lerp(pivot, want, 1 - Mathf.Exp(-k * dt)); if ((pivot - want).sqrMagnitude > 900) pivot = want;
            float pit = i.Pitch > 0 ? i.Pitch * .56f : i.Pitch * .86f; pit -= 7; var q = Quaternion.Euler(-pit, i.Yaw, 0); float side = d.Climb || d.Hanging ? .75f : .42f, full = d.Held > 0 ? 5.6f + l.Ext * .55f : 4.6f; if (fall) full = 7; if (d.Climb) full = 5.4f; var right = q * Vector3.right * side; var at = pivot;
            if (Physics.SphereCast(pivot, .16f, right.normalized, out var hs, side, Lay.Solid, QueryTriggerInteraction.Ignore)) right *= Mathf.Max(0, hs.distance - .02f) / side; at += right; float free = full; free = Clear(at, q * Vector3.back, full); dist = free < dist ? Mathf.Lerp(dist, free, 1 - Mathf.Exp(-22 * dt)) : Mathf.Lerp(dist, free, 1 - Mathf.Exp(-3.2f * dt)); if (dist > free + .5f) dist = free + .5f;
            var pos = at + q * Vector3.back * dist + Vector3.up * (Mathf.Clamp01(1 - dist / 2.6f) * .55f); shake = Mathf.MoveTowards(shake, 0, dt * 1.7f); float s = shake * shake * Prefs.I.Shake; var sh = new Vector3(Mathf.PerlinNoise(t * 27, 1) - .5f, Mathf.PerlinNoise(t * 31, 5) - .5f, 0) * s; T.position = pos + q * sh * .5f; Rot = q; T.rotation = q * Quaternion.Euler(sh.y * 7, sh.x * 7, sh.x * 5); fov = Mathf.Lerp(fov, Prefs.I.Fov + Mathf.Clamp(v.magnitude - 6, 0, 22) * .75f, 1 - Mathf.Exp(-4 * dt)); C.fieldOfView = fov;
        }
        static readonly RaycastHit[] hits = new RaycastHit[24];
        /// <summary>How far back it can go. Poles and posts do not count: better one in the picture for a moment than a camera that jumps.</summary>
        static float Clear(Vector3 at, Vector3 dir, float full) { int n = Physics.SphereCastNonAlloc(at, .2f, dir, hits, full, Lay.Solid, QueryTriggerInteraction.Ignore); float best = full; for (int i = 0; i < n; i++) { if (Thin(hits[i].collider)) continue; best = Mathf.Min(best, Mathf.Max(.5f, hits[i].distance - .05f)); } return best; }
        static bool Thin(Collider c) { if (c is CapsuleCollider k) return k.radius < .3f; if (c is not BoxCollider b) return false; var s = b.size; int t = 0; for (int i = 0; i < 3; i++) if (s[i] < .42f) t++; return t > 1; }
        /// <summary>Is this in the picture (roughly), and is nothing in front of it?</summary>
        public bool Sees(Vector3 p, float margin = .05f) { var v = C.WorldToViewportPoint(p); if (v.z < 0 || v.x < -margin || v.x > 1 + margin || v.y < -margin || v.y > 1 + margin) return false; return !Physics.Linecast(T.position, p, Lay.Solid, QueryTriggerInteraction.Ignore); }
    }
}
