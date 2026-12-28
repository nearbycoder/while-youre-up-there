using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    public partial class World
    {
        /// <summary>The top of everything, where the bulb goes.</summary>
        public static readonly Vector3 BulbAt = new(0, 201.35f, 301.3f), LastPlate = new(0, 196.4f, 300.2f);
        /// <summary>Lightning picks the tallest thing around. For the last few metres that is an aluminium ladder. The hair on your arms stands up 2.6 s before.</summary>
        public const double ZapEvery = 25, ZapWarn = 2.6; public static double ZapIn(double t) => ZapEvery - t % ZapEvery; public System.Action<Vector3> Zapped; public bool Storm = true;
        public static float Charge(double t) => Mathf.Clamp01(1 - (float)(ZapIn(t) / ZapWarn));
        void Tower()
        {
            const string A = "Tower"; var red = new Mat(Mat.Iron, 0xC23A26, .4f, .1f, 0, .7f); var wht = new Mat(Mat.Iron, 0xE8E4DA, .4f, .1f, 0, .7f); const float z0 = 292.4f, zc = 296.8f, z1 = 301.2f;
            G.Span(-5, 169.6f, 291, 5, 170.02f, 303, Conc, .04f); foreach (int sx in new[] { -1, 1 }) foreach (float z in new[] { z0, z1 }) for (int i = 0; i < 6; i++) { float a = 170 + i * 4.4f; var c = i % 2 == 0 ? red : wht; G.Beam(E(sx * 2.9f, a, z), E(sx * 2.9f, a + 4.4f, z), .26f, .26f, c); S.Beam(E(sx * 2.9f, a, z0), E(sx * 2.9f, a + 4.4f, z1), .08f, .08f, c, false); if (i < 5) S.Beam(E(sx * 2.9f, a + 4.4f, z0), E(sx * 2.9f, a, z1), .08f, .08f, c, false); }
            // half a floor at a time, first one side, then the other
            for (int l = 1; l <= 5; l++) { float y = 170 + l * 4.4f; bool north = l % 2 == 1; float a = north ? zc : z0 - .2f, b = north ? z1 + .2f : zc; if (l == 5) a = 295.6f; float w = l == 1 ? 3.05f : 2.0f; G.Span(-w, y - .12f, a, w, y, b, Galv, .02f, true, "metal"); if (l > 1) foreach (float e in new[] { a + .1f, b - .1f }) G.Beam(E(-2.9f, y - .2f, e), E(2.9f, y - .2f, e), .12f, .14f, red, false); if (l < 3) { float e = north ? b - .05f : a + .05f; Rail(E(-w, y, e), E(w, y, e), wht); } foreach (int s in new[] { -1, 1 }) if (l < 2) Rail(E(s * 3, y, a), E(s * 3, y, b), wht); }
            // the last plate: two metres and a bit, no rail, nothing under it
            var P = LastPlate; G.Span(P.x - 1.15f, P.y - .12f, P.z - 1.15f - .6f, P.x + 1.15f, P.y, P.z + 1.15f, Galv, .02f, true, "metal"); foreach (int s in new[] { -1, 1 }) { G.Beam(E(s * 2.9f, 196.2f, z1), E(s * 1.1f, 196.2f, z1), .16f, .16f, red); G.Beam(E(s * 1.05f, 192, z1), E(s * 1.05f, 196.3f, z1), .14f, .14f, red); G.Beam(E(s * 1.05f, 196.2f, z1), E(s * 1.05f, 196.2f, P.z - 1.7f), .12f, .12f, red); }
            G.Rod(E(BulbAt.x, P.y, BulbAt.z - .06f), E(BulbAt.x, BulbAt.y - .34f, BulbAt.z - .06f), .085f, wht, .07f, 12, true, "metal"); G.Rod(E(BulbAt.x, BulbAt.y - .34f, BulbAt.z - .06f), E(BulbAt.x, BulbAt.y - .12f, BulbAt.z - .06f), .13f, Mat.By["brass"], .10f, 14, true, "metal"); S.Rod(E(BulbAt.x, BulbAt.y - .13f, BulbAt.z), E(BulbAt.x, BulbAt.y - .02f, BulbAt.z), .062f, Mat.By["brass"], .042f, 18, false); S.Rod(E(BulbAt.x, BulbAt.y - .03f, BulbAt.z), E(BulbAt.x, BulbAt.y + .015f, BulbAt.z), .040f, Mat.By["black"], .036f, 18, false);
            // dishes that turn, because nobody told them to stop
            for (int i = 0; i < 3; i++) { int k = i; float y = new[] { 178.8f, 187.6f, 192f }[i]; bool north = i == 2; float cz = north ? z1 - .4f : z0 + .4f; var at = E(i == 1 ? 3.6f : -3.6f, y + 1.7f, cz); double per = 9 + i * 1.7; Move("dish", g => { g.Rod(E(0, -.2f, 0), E(0, .2f, 0), .16f, Steel, -1, 10); g.Beam(E(0, 0, 0), E(2.5f, 0, 0), .12f, .12f, Steel, true, "metal"); g.Model("dish", E(2.9f, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one * .9f, 0, false); g.Rod(E(2.7f, 0, 0), E(3.1f, 0, 0), .85f, Trim, .85f, 14, true, "metal"); }, t => (at, Quaternion.Euler(0, (float)(t / per * 360 % 360) * (k % 2 * 2 - 1), 0))); G.Beam(E(at.x, y - .1f, cz), E(at.x, y + 1.5f, cz), .16f, .16f, Steel); G.Beam(E(at.x, y - .06f, cz), E(Mathf.Sign(at.x) * 2.9f, y - .06f, cz), .16f, .12f, Steel); } foreach (var (x, y, q) in new[] { (3.2f, 184f, 90f), (-3.2f, 189, 250), (3.2f, 176, 120), (0, 194, 180) }) S.Model("dish", E(x, y, y > 193 ? z0 - .3f : zc), q, .8f);
            for (int s = 0; s < 4; s++) { var g = E((s & 1) * 26 - 13, 170, zc + (s >> 1) * 26 - 13); S.Rod(E((s & 1) * 5.8f - 2.9f, 191.6f, (s >> 1) == 0 ? z0 : z1), g, .018f, Mat.By["black"], -1, 4, false); G.Span(g.x - .5f, 169.8f, g.z - .5f, g.x + .5f, 170.5f, g.z + .5f, Conc, .05f); } G.Span(8, 170, 298, 13, 172.8f, 303, new Mat(Mat.Siding, 0xB9BDB4, .2f), .04f); G.Span(7.7f, 172.8f, 297.7f, 13.3f, 173.1f, 303.3f, new Mat(Mat.Snow, 0xE6ECF6, .3f), .06f, true, "snow"); S.Model("door", E(10.2f, 170, 297.99f), Quaternion.Euler(0, 180, 0), new Vector3(.95f, .82f, 1), 0x5A6A70); Plant(8.4f, 173.1f, 299, 10.2f, 174.1f, 300.6f); S.Box(E(-2.9f, 172.2f, 292.22f), new Vector3(1.3f, .9f, .04f), Mat.By["yellow"], null, .01f, false); S.Text("DANGER", E(-2.9f, 172.42f, 292.19f), So, .22f, Mat.By["black"], .05f); S.Text("YOU ARE THE", E(-2.9f, 172.14f, 292.19f), So, .125f, Mat.By["black"], .05f); S.Text("TALLEST THING HERE", E(-2.9f, 171.94f, 292.19f), So, .088f, Mat.By["black"], .05f);
            Hooks.Add(s =>
            {
                if (!Storm || s.Dad.Pos.y < 173 && s.Lad.Mid.y < 173) return; double left = ZapIn(s.Time); if (left > Sim.Dt) return; var top = s.Lad.Tip.y > s.Lad.Foot.y ? s.Lad.Tip : s.Lad.Foot; if (top.y < 173.5f || top.z < 280) return; Zapped?.Invoke(top); if (s.Dad.Held > 0) { foreach (var h in s.Dad.Hands) if (h.OnLadder) { s.Dad.LetGo(h, true); h.Cool = .7f; h.Torn = true; } s.Dad.On?.Invoke("zap", 1); s.Dad.Rb.linearVelocity += Vector3.back * .8f + Vector3.up * .6f; }
            });
            bool Calm(Bot b) => ZapIn(b.S.Time) > ZapEvery - 1.5;
            for (int l = 1; l <= 5; l++) { float y = 170 + l * 4.4f; bool north = l % 2 == 1; var dir = north ? N : So; float ez = l == 5 ? 295.6f : zc; float sx = l == 3 ? 1.4f : l == 5 ? -1.2f : 0; if (l == 4) sx = 1; Plan(A, "tower " + l, E(sx - .8f, y - 4.4f, zc - dir.z * 2.6f), north ? 0 : 180, E(sx - .2f, y - 4.4f, zc - dir.z * 2.2f), 90, 0, E(sx, y, zc + dir.z * 1.4f), b => Seq(b.WaitFor(() => Calm(b), "the lightning", 40, 0, north ? 0 : 180), b.PickUp(), b.Lean(E(sx, y, ez), dir), b.ClimbOver(E(sx, y, ez), dir), b.Hoist(E(sx, y, ez), dir)), 3.5f); }
            Plan(A, "the last plate", E(0, 192, 298), 0, E(.5f, 192, 298), 90, 0, E(0, P.y, P.z), b => Seq(b.WaitFor(() => Calm(b), "the lightning", 40, 0, 0), b.PickUp(), b.WalkTo(E(0, 192, 296.7f), .15f, false, 0, 30), b.Lean(E(0, P.y, P.z - 1.75f), N), b.ClimbOver(E(0, P.y, P.z - 1.75f), N, .9f), b.Hoist(E(0, P.y, P.z - 1.75f), N, true)), 2);
        }
    }
}
