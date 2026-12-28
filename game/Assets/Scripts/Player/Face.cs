using UnityEngine;

namespace WYUT
{
    /// <summary>A mesh whose corners are pushed about by hand: mouths and stomachs. Only sent to the graphics card when something moved.</summary>
    public class Soft
    {
        readonly Buf b = new(); readonly Vector3[] rest; readonly int[] who; readonly float[] w; public readonly Mesh Mesh; Vector4 last;
        public Soft(string model, string node, System.Func<Vector3, float> weight) { Kit.Pour(b, model, node, Matrix4x4.identity, 0); rest = new Vector3[b.NV]; var l = new System.Collections.Generic.List<int>(); var f = new System.Collections.Generic.List<float>(); for (int i = 0; i < b.NV; i++) { rest[i] = b.V[i].P; float k = weight(rest[i]); if (k > .002f) { l.Add(i); f.Add(k); } } who = l.ToArray(); w = f.ToArray(); Mesh = b.Make(node, true); Mesh.MarkDynamic(); var bb = Mesh.bounds; bb.Expand(.12f); Mesh.bounds = bb; }
        public void Bend(Vector4 key, System.Func<Vector3, float, Vector3> move) { if ((key - last).sqrMagnitude < 1e-6f) return; last = key; for (int i = 0; i < who.Length; i++) b.V[who[i]].P = move(rest[who[i]], w[i]); Mesh.SetVertexBufferData(b.V, 0, 0, b.NV, 0, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices); }
    }
    /// <summary>
    /// What a person thinks of what is happening to them. Eyes that look at things, lids that blink, eyebrows, and a jaw that comes down. The game says how things
    /// are going (Mood) and what there is to look at; the rest follows.
    /// </summary>
    public class Face
    {
        public enum Mood { Calm, Strain, Panic, Out, Smug, Stern, Joy }
        const float Big = 1.12f; static readonly Vector3 About = new(0, .03f, -.012f); static Vector3 Up(float x, float y, float z) => About + (new Vector3(x, y, z) - About) * Big; static Vector3 Down(Vector3 p) => About + (p - About) / Big;
        readonly Transform head; readonly Transform[] eye = new Transform[2], lid = new Transform[2], brow = new Transform[2]; readonly Soft soft; readonly float mw, grin; public Mood Now; public Vector3? At; public float Talk; float jaw, lift, frown, open = 1, smile, blink, next = 2, dart, dy, dx, t; Quaternion gaze = Quaternion.identity;
        public Face(string who, Transform head, MeshFilter mf, System.Func<string, Transform, bool, Transform> part)
        {
            this.head = head; mw = who == "gary" ? .033f : .027f; grin = who == "gary" ? 5 : who == "pam" ? -2 : -4; for (int i = 0; i < 2; i++) { int s = i * 2 - 1; eye[i] = part("eye", head, false); lid[i] = part("lid", head, false); brow[i] = part("brow", head, i == 0); if (eye[i]) eye[i].localPosition = Up(.0345f * s, .193f, .079f); if (lid[i]) lid[i].localPosition = Up(.0345f * s, .193f, .079f); if (brow[i]) brow[i].localScale = new Vector3(i == 0 ? -Big : Big, Big, Big); } soft = new Soft(who, "head", Weight); mf.sharedMesh = soft.Mesh; t = who.Length * 1.7f;
        }
        static float Ramp(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        // 1 on the lower lip and the chin, 0 on the upper lip; at the corners of the mouth the one runs into the other
        float Weight(Vector3 p) { var q = Down(p); float x = Mathf.Abs(q.x), below = .1185f + grin * Mathf.Min(x, mw) * Mathf.Min(x, mw) - q.y, soft = Mathf.Lerp(.0004f, .034f, Ramp(mw * .72f, mw * 1.7f, x)), k = Ramp(0, soft, below) * Ramp(-.012f, .038f, q.z) * Ramp(.018f, .075f, q.y); if (q.y > .24f) return 0; float corner = Ramp(.030f, 0, new Vector2(x - mw, q.y - .1185f).magnitude) * Ramp(.02f, .06f, q.z); return Mathf.Max(k, corner * .02f + .003f * Ramp(.03f, .06f, q.z)); }
        Vector3 Move(Vector3 p, float w) { var q = Down(p); float x = Mathf.Abs(q.x); var h = new Vector3(q.x, .165f, -.004f); var r = Quaternion.Euler(jaw * 25, 0, 0) * (q - h) + h; float k = Weight(p); if (k < .021f) k = 0; q = Vector3.Lerp(q, r, k); float c = Ramp(.032f, 0, new Vector2(x - mw, p.y - Up(0, .1185f, 0).y).magnitude) * Ramp(.02f, .06f, q.z); q.x += Mathf.Sign(q.x) * c * (.0045f * Mathf.Abs(smile) - .003f * jaw); q.y += c * .0075f * smile; return About + (q - About) * Big; }
        static float To(float a, float b, float k, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
        public void Frame(float dt)
        {
            t += dt; Talk -= dt; (float j, float l, float f, float o, float s) = Now switch { Mood.Strain => (.10f + .06f * Mathf.Sin(t * 9), -.35f, .8f, .62f, -.7f), Mood.Panic => (.95f + .08f * Mathf.Sin(t * 23), 1, -.75f, 1.35f, -.3f), Mood.Out => (.32f, .25f, -.4f, .10f, -.5f), Mood.Smug => (0, .25f + .35f * Mathf.Sin(t * .37f), .1f, .7f, 1), Mood.Stern => (0, -.1f, .65f, .78f, -.6f), Mood.Joy => (.35f, .7f, -.2f, .9f, 1), _ => (0, .08f * Mathf.Sin(t * .7f), .12f, .86f, -.1f) };
            if (Talk > 0) { j = Mathf.Max(j, Mathf.Clamp01(.30f + .34f * Mathf.Sin(t * 21) + .22f * Mathf.Sin(t * 13.7f + 1)) * .75f); l += .25f * Mathf.Sin(t * 3.1f); } jaw = To(jaw, j, Now == Mood.Panic ? 20 : 26, dt); lift = To(lift, l, 12, dt); frown = To(frown, f, 12, dt); smile = To(smile, s, 9, dt); next -= dt; if (next < 0) { next = Now == Mood.Panic ? 3 : Random.Range(1.4f, 5.5f); blink = 1; } blink = Mathf.MoveTowards(blink, 0, dt * 6.5f); open = To(open, o, 16, dt); float shut = Mathf.Sin(blink * Mathf.PI), lids = Mathf.Lerp(Mathf.LerpUnclamped(34, -31, open), 36, shut);
            dart -= dt; if (dart < 0) { dart = Random.Range(.4f, 2.2f); dx = Random.Range(-9f, 9); dy = Random.Range(-5f, 5); } var want = Quaternion.identity; if (At is Vector3 at) { var d = Quaternion.Inverse(head.rotation) * (at - head.TransformPoint(new Vector3(0, .21f, .08f))); float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -27, 27), pit = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -22, 24); want = Quaternion.Euler(pit + dy * .25f, yaw + dx * .25f, 0); } else want = Quaternion.Euler(dy, dx, 0); if (Now == Mood.Out) want = Quaternion.Euler(-16, Mathf.Sin(t * 3) * 14, 0); gaze = Quaternion.Slerp(gaze, want, 1 - Mathf.Exp(-24 * dt)); float look = Mathf.DeltaAngle(0, gaze.eulerAngles.x);
            for (int i = 0; i < 2; i++) { int s2 = i * 2 - 1; if (eye[i]) eye[i].localRotation = gaze; if (lid[i]) lid[i].localRotation = Quaternion.Euler(lids + Mathf.Clamp(look, -14, 18) * .7f * (1 - shut), s2 * 7, s2 * -frown * 7); if (brow[i]) { brow[i].localPosition = Up(.0350f * s2, .2190f + lift * .0065f - Mathf.Max(0, frown) * .0030f, .0945f - lift * .002f); brow[i].localRotation = Quaternion.Euler(0, 0, s2 * (frown * 17 - Mathf.Max(0, lift) * 5)); } } soft.Bend(new Vector4(jaw, smile, 0, 0), Move);
        }
    }
}
