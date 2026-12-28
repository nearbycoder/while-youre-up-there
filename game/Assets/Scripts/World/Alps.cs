using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    public partial class World
    {
        /// <summary>Every 46 seconds the mountain clears its throat. The front of it runs from the top to the castle wall in six.</summary>
        public const double SlideEvery = 46, SlideRun = 6.5; public static double SlideT(double t) => t % SlideEvery; public readonly List<Mover> Boulders = new(), Chairs = new(); const float SlideX = -7.5f;
        static readonly Vector2[] Fall = { new(289, 172), new(282, 168), new(272, 159), new(262, 150), new(253, 145.4f), new(248, 140.6f), new(242, 140), new(234, 137), new(228, 131), new(222, 116), new(214, 108.6f), new(205, 107) };
        static float FallY(float z) { for (int i = 1; i < Fall.Length; i++) if (z >= Fall[i].x) { var a = Fall[i - 1]; var b = Fall[i]; return Mathf.Lerp(b.y, a.y, (z - b.x) / (a.x - b.x)); } return Fall[^1].y; }
        public static Vector3 SlideAt(double t) { float k = Mathf.Clamp01((float)(SlideT(t) / SlideRun)), z = Mathf.Lerp(290, 206, k * (.55f + .45f * k)); return new Vector3(SlideX, FallY(z), z); }
        public static bool Sliding(double t) => SlideT(t) < SlideRun;
        /// <summary>Gusts on the ledge: three seconds of trying to kill you, four of pretending it was not.</summary>
        public static float Gust(double t) { float p = (float)(t % 7.4); return p < 2.8f ? Mathf.Sin(p / 2.8f * Mathf.PI) : 0; }
        static readonly Vector3 LiftA = new(30, 139.4f, 235), LiftB = new(30, 173.2f, 291); const double LiftLap = 72;
        static (Vector3, Quaternion) Chair(double t, float off) { double k = (t / LiftLap + off) % 1; Vector3 p; float yaw; var side = E(1.7f, 0, 0); if (k < .46) { p = Vector3.Lerp(LiftA, LiftB, (float)(k / .46)) - side; yaw = 0; } else if (k < .5) { float a = (float)((k - .46) / .04) * Mathf.PI; p = LiftB + E(-Mathf.Cos(a) * 1.7f, 0, Mathf.Sin(a) * 1.7f); yaw = a * Mathf.Rad2Deg; } else if (k < .96) { p = Vector3.Lerp(LiftB, LiftA, (float)((k - .5) / .46)) + side; yaw = 180; } else { float a = (float)((k - .96) / .04) * Mathf.PI; p = LiftA + E(Mathf.Cos(a) * 1.7f, 0, -Mathf.Sin(a) * 1.7f); yaw = 180 + a * Mathf.Rad2Deg; } return (p, Quaternion.Euler(4 * Mathf.Sin((float)t * 1.3f + off * 20), yaw, 0)); }
        void Alps()
        {
            const string A = "Alps"; var pack = new Mat(Mat.Snow, 0xE6ECF6, .28f); var face = new Mat(Mat.Rock, 0x77737A, .2f); var hut = new Mat(Mat.Wood, 0x6A4326, .25f);
            // a shelf of snow with rock under it: the drip edge sticks out a little so that a ladder has something to lean on
            void Shelf(float x0, float x1, float z0, float z1, float y, float deep, string feel = "snow") { G.Span(x0, y - .5f, z0, x1, y, z1, pack, .09f, true, feel); G.Span(x0 + .1f, y - deep, z0 + .25f, x1 - .1f, y - .5f, z1, face, .12f); for (float x = x0 + 1; x < x1; x += R(1.6f, 3.4f)) G.Model("rock" + Rng.Next(3), E(x, y - R(1.2f, deep * .8f), z0 + .62f), Quaternion.Euler(R(-20, 20), R(0, 360), R(-20, 20)), new Vector3(R(.7f, 1.5f), R(.8f, 1.8f), .55f)); for (float x = x0 + .7f; x < x1 - .5f; x += R(.5f, 1.5f)) { float l = R(.2f, .8f); S.Rod(E(x, y - .46f, z0 + .07f), E(x, y - .46f - l, z0 + .08f), .05f, Ice, .004f, 5, false); } }
            Shelf(-40, -24.2f, 230, 243, 136, 9); Shelf(-19, 37, 230, 243, 136, 9);
            // the ramp: too slippery to walk, with a log at the bottom for whoever thinks of using it
            float rz0 = 240.4f, rz1 = 245.4f; Shelf(-40, -24.2f, rz1, 253, 139.2f, 4); Shelf(-19.4f, 15, 243.4f, 253, 139.2f, 4); { var a = E(-32, 136, rz0); var b = E(-32, 139.2f, rz1); var d = b - a; G.Box((a + b) / 2 - Quaternion.LookRotation(d) * Vector3.up * .3f, new Vector3(15.4f, .6f, d.magnitude), Ice, Quaternion.LookRotation(d), .03f, true, "ice"); G.Rod(E(-36, 136.10f, rz0 - .5f), E(-28, 136.10f, rz0 - .5f), .17f, Mat.By["bark"], -1, 9, true, "wood"); }
            // the crevasse has walls
            for (float z = 230; z < 253; z += 3.2f) for (float yy = 134; yy > 112; yy -= 4) { foreach (int s in new[] { -1, 1 }) G.Model("rock" + Rng.Next(3), E(-21.7f + s * 3.4f, yy, z), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(1.8f, 2.6f)); } G.Span(-24.6f, 112, 230, -24.0f, 135.5f, 253, new Mat(Mat.Snow, 0x9CC4E0, .7f, 0, 0, .4f), .02f, true, "ice"); G.Span(-19.6f, 112, 230, -19.0f, 135.5f, 253, new Mat(Mat.Snow, 0x9CC4E0, .7f, 0, 0, .4f), .02f, true, "ice"); { var a = E(-21.8f, 128, 254); var b = E(-21.8f, 108.3f, 224); G.Box((a + b) / 2 - Vector3.up * .3f, new Vector3(5.4f, .6f, (b - a).magnitude), Ice, Quaternion.LookRotation(b - a), 0, true, "ice"); }
            Shelf(-3, 14, 251.6f, 257.2f, 143.6f, 5); // the second shelf
            Shelf(4, 12.6f, 257.2f, 264, 148, 5); // the third, which stops
            Shelf(-20.4f, 4, 262.5f, 264, 148, 5); Shelf(-30, -20.4f, 256.8f, 264, 148, 5); // the ledge, and the relief at the end of it
            Shelf(-32, -15, 264, 269.8f, 152.4f, 5); Shelf(-28, 21, 269.8f, 275.6f, 157, 5); G.Span(-13, 156.7f, 270.2f, -7.4f, 157.02f, 275.6f, Ice, .02f, true, "ice");
            // two shelves joined by a long drift you can simply walk up, if it lets you
            Shelf(-9, 7, 275.6f, 280.6f, 161.4f, 5); { var a = E(16, 157, 274.2f); var b = E(4, 161.5f, 274.2f); var d = b - a; G.Box((a + b) / 2 - Quaternion.LookRotation(d) * Vector3.up * .5f, new Vector3(2.6f, 1, d.magnitude), pack, Quaternion.LookRotation(d), .1f, true, "snow"); G.Span(.6f, 160.9f, 272.9f, 4.05f, 161.4f, 275.7f, pack, .08f, true, "snow"); }
            Shelf(-7, 8, 280.6f, 286.2f, 165.8f, 5); Shelf(-11, 13, 286.2f, 306, 170, 5);
            for (int i = 0; i < 46; i++) { float x = R(-39, 39), z = R(231, 311); float y = z < 243 ? 136 : z < 253 ? 139.2f : z < 257 ? 143.6f : z < 264 ? 148 : z < 269.8f ? 152.4f : z < 275.6f ? 157 : z < 280.6f ? 161.4f : z < 286 ? 165.8f : 170; if (x > -36 && x < 22 && z < 292 || Mathf.Abs(x - 30) < 5) continue; if (i % 3 == 0) G.Model("rock" + i % 3, E(x, y, z), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(.6f, 1.6f)); else Tree(x, z, y, R(.6f, 1.1f), "pine_snow"); }
            // a hut nobody has been in since the nineties
            G.Span(16, 136, 238.4f, 22, 138.6f, 242.6f, hut, .04f, true, "wood"); G.Prism(new Vector2[] { new(15.4f, 237.8f), new(15.4f, 243.2f), new(22.6f, 243.2f), new(22.6f, 237.8f) }, 138.6f, 140.6f, pack, pack, true, "snow", .25f); S.Span(18.4f, 136, 238.34f, 19.6f, 138, 238.42f, Dark, .01f, false); S.Model("sawhorse", E(24, 136, 238), 30, 1, 0, true);

            // the avalanche: a dozen snowballs with ambitions
            for (int i = 0; i < 12; i++) { int k = i; float ox = ((i * 5) % 12 - 5.5f) * .78f, lag = (i * 7 % 5) * .11f, r = .75f + (i * 3 % 4) * .2f; Boulders.Add(Move("snowball", g => { g.Rod(E(-r * .7f, 0, 0), E(r * .7f, 0, 0), r, pack, r * .8f, 9, true, "snow"); g.Box(Vector3.zero, Vector3.one * r * 1.3f, pack, Quaternion.Euler(30, 40, 10), .2f, false); }, t => { double p = SlideT(t) - lag; if (p < 0 || p > SlideRun) return (E(SlideX + ox, 176, 330 + k * 3), Quaternion.identity); var a = SlideAt(t - lag); float hop = Mathf.Abs(Mathf.Sin((float)p * 5 + k)) * .7f; return (E(SlideX + ox, a.y + r * .8f + hop, a.z), Quaternion.Euler((float)p * -520, k * 30, 0)); })); }
            G.Rod(E(SlideX - 6.2f, 139.2f, 244.2f), E(SlideX - 6.2f, 142.4f, 244.2f), .06f, Rusty, -1, 6); S.Box(E(SlideX - 6.2f, 142, 244.12f), new Vector3(1.0f, 1.0f, .05f), Mat.By["yellow"], Quaternion.Euler(0, 0, 45), .01f, false);

            // the lift
            for (int i = 0; i < 9; i++) { float o = i / 9f; Chairs.Add(Move("chair", g => g.Model("chairlift", Vector3.zero, 0, 1, 0, false), t => Chair(t, o))); var m = Chairs[^1]; void Bar(Vector3 c, Vector3 s) { var h = new GameObject("c") { layer = Lay.Mover }; h.transform.SetParent(m.Rb.transform, false); h.transform.localPosition = c; var b = h.AddComponent<BoxCollider>(); b.size = s; b.sharedMaterial = Phys.Get("wood"); } Bar(E(0, -2.1f, .1f), new Vector3(1.5f, .1f, .62f)); Bar(E(0, -1.75f, -.24f), new Vector3(1.5f, .55f, .08f)); Bar(E(0, -1f, -.2f), new Vector3(.08f, 2, .08f)); }
            for (int i = 0; i < 5; i++) { float k = (i + .5f) / 5; var p = Vector3.Lerp(LiftA, LiftB, k); float gy = Ground(p.x, p.z); G.Rod(E(p.x, gy - 1, p.z), E(p.x, p.y + .5f, p.z), .26f, Galv, .16f, 10); G.Beam(p + E(-2.1f, .35f, 0), p + E(2.1f, .35f, 0), .2f, .24f, Galv, false); } foreach (int s in new[] { -1, 1 }) S.Rod(LiftA + E(s * 1.7f, .06f, 0), LiftB + E(s * 1.7f, .06f, 0), .02f, Mat.By["black"], -1, 5, false); foreach (var p in new[] { LiftA, LiftB }) { G.Rod(p + E(0, .05f, 0), p + E(0, .3f, 0), 1.75f, Yell, -1, 24, false); G.Rod(p + E(0, -3.6f, 0), p, .3f, Galv, -1, 10); }

            LocalWind = p => { var w = Vector3.zero; double t = Sim.Time; if (p.y > 147 && p.y < 152.2f && p.x > -20.6f && p.x < 4.5f && p.z > 261) w += new Vector3(-1.2f, 0, -9.0f) * Gust(t); if (p.y > 171 && p.z > 284) w += new Vector3(Mathf.Sin((float)t * .21f), 0, Mathf.Cos((float)t * .13f) * .5f) * Mathf.Lerp(2.5f, 6.5f, Mathf.InverseLerp(174, 197, p.y)); if (Sliding(t)) { var a = SlideAt(t); if (Mathf.Abs(p.x - SlideX) < 6 && Mathf.Abs(p.z - a.z) < 4.5f && p.y < a.y + 4) w += new Vector3(0, 3, -21); } return w; };

            Plan(A, "the ice ramp", E(-32, 136, 233), 0, E(-32.6f, 136, 233.4f), 0, 0, E(-32, 139.2f, 247.4f), b => Seq(b.PickUp(), b.Bridge(E(-32, 136, rz0 + .1f), E(-32, 139.2f, rz1 + .1f), .3f), b.Cross(E(-32, 139.2f, rz1 + .1f), 1.1f), b.Retrieve(E(-32, 139.2f, rz1 + .1f), N)));
            Plan(A, "the crevasse", E(-29, 139.2f, 248.6f), 90, E(-29.4f, 139.2f, 248), 90, 0, E(-17.6f, 139.2f, 248.4f), b => Seq(b.PickUp(), b.Bridge(E(-24.2f, 139.2f, 248.4f), E(-19.4f, 139.2f, 248.4f)), b.Cross(E(-19.4f, 139.2f, 248.4f)), b.Retrieve(E(-19.4f, 139.2f, 248.4f), Ea)));
            Plan(A, "the avalanche", E(-16.6f, 139.2f, 247), 90, E(-17, 139.2f, 246.4f), 90, 0, E(4, 139.2f, 247), b => Seq(b.PickUp(), b.WaitFor(() => SlideT(b.S.Time) is > 7 and < 38, "the avalanche to go by", 60, 0, 90), b.WalkTo(E(4, 139.2f, 247), .4f, true, 90)));
            void Up(string name, float x, float z, float y0, float y1) => Plan(A, name, E(x, y0, z - 3), 0, E(x - .4f, y0, z - 3), 0, 0, E(x, y1, z + 1.2f), b => Seq(b.PickUp(), b.Lean(E(x, y1, z), N), b.ClimbOver(E(x, y1, z), N), b.Hoist(E(x, y1, z), N)));
            Up("the second shelf", 8, 251.6f, 139.2f, 143.6f); Up("the third shelf", 8, 257.2f, 143.6f, 148);
            Plan(A, "the windy ledge", E(7, 148, 261), 270, E(7, 148, 260.4f), 90, 0, E(-24, 148, 261), b => Seq(b.PickUp(), b.GripAt(1.7f), b.WalkTo(E(5, 148, 263.1f), .12f), b.Face(270, 0), b.WaitFor(() => b.S.Time % 7.4 is > 2.7 and < 2.9, "the wind to drop", 20, 0, 270), b.WalkTo(E(-7, 148, 263.2f), .3f, true, 270), b.WaitFor(() => b.S.Time % 7.4 is > 2.7 and < 2.9, "the next one", 20, 0, 270), b.WalkTo(E(-21.6f, 148, 263.2f), .3f, true, 270), b.WalkTo(E(-24.6f, 148, 260.4f), .2f)));
            Up("the fourth shelf", -25, 264, 148, 152.4f); Up("the fifth shelf", -22, 269.8f, 152.4f, 157);
            Plan(A, "the drift", E(-18, 157, 273), 90, E(-18, 157, 272.4f), 90, 0, E(2, 161.4f, 278), b => Seq(b.PickUp(), b.WalkTo(E(-15, 157, 272), .2f), b.WaitFor(() => SlideT(b.S.Time) is > 7 and < 38, "the avalanche to go by", 60, 0, 90), b.WalkTo(E(17.6f, 157, 271.6f), .3f, true, null, 0, 24), b.WalkTo(E(17.4f, 157, 274.2f), .15f), b.Face(270, 16), b.WalkTo(E(3.4f, 161.4f, 274.2f), .2f, false, 270, 14), b.WalkTo(E(2, 161.4f, 277.6f), .2f)));
            Up("the sixth shelf", 0, 280.6f, 161.4f, 165.8f); Up("the summit field", 0, 286.2f, 165.8f, 170);
        }
    }
}
