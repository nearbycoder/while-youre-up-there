using UnityEngine;

namespace WYUT
{
    /// <summary>The evening. It starts golden in the suburbs and is nearly night at the top, and it only ever gets later.</summary>
    public class Air
    {
        struct Look { public float At, Elev, Azim; public Color Sun, Zen, Hor, Glow, Ground, Cloud, Dark; public float Haze, Height, Stars, Cover; }
        static Color C(uint c, float k = 1) { var q = ((Color)Mat.Rgb(c)).linear * k; q.a = 1; return q; }
        static readonly Look[] Looks =
        {
            new() { At = 0, Elev = 24, Azim = 236, Sun = C(0xFFD9A0, 4.0f), Zen = C(0x2F7CCB, 1.0f), Hor = C(0xF6DDB4, 1.08f), Glow = C(0xFFB866, 1.0f), Ground = C(0x8C7A58, .55f), Cloud = C(0xFFF3DD, 1.12f), Dark = C(0x9FAEC4, .80f), Haze = .0021f, Height = 95, Stars = 0, Cover = .42f },
            new() { At = .38f, Elev = 14, Azim = 242, Sun = C(0xFFC27C, 3.5f), Zen = C(0x3C78BC, .85f), Hor = C(0xF2D3A2, .98f), Glow = C(0xFFA850, 1.1f), Ground = C(0x86694C, .5f), Cloud = C(0xFFE3B8, 1.12f), Dark = C(0x9296B4, .74f), Haze = .0021f, Height = 95, Stars = 0, Cover = .46f },
            new() { At = .66f, Elev = 6.5f, Azim = 248, Sun = C(0xFF9148, 3.3f), Zen = C(0x34589E, .66f), Hor = C(0xF5A870, .88f), Glow = C(0xFF7A32, 1.35f), Ground = C(0x6A4A46, .42f), Cloud = C(0xFFB986, 1.08f), Dark = C(0x6E6590, .60f), Haze = .0020f, Height = 105, Stars = .05f, Cover = .48f },
            new() { At = .88f, Elev = 1.6f, Azim = 252, Sun = C(0xFF7A50, 2.3f), Zen = C(0x2A3A80, .62f), Hor = C(0xC87C96, .70f), Glow = C(0xFF6A3A, 1.1f), Ground = C(0x4A3A56, .42f), Cloud = C(0xE8788A, .85f), Dark = C(0x3F3C6E, .46f), Haze = .0019f, Height = 110, Stars = .45f, Cover = .42f },
            new() { At = 1, Elev = 9, Azim = 150, Sun = C(0x9DB4F0, 1.35f), Zen = C(0x1A2A68, .80f), Hor = C(0x6A6CB4, .74f), Glow = C(0x6A6CC0, .34f), Ground = C(0x2A2E54, .50f), Cloud = C(0x8E98D0, .72f), Dark = C(0x30386E, .60f), Haze = .0018f, Height = 110, Stars = 1, Cover = .36f },
        };
        public float T { get; private set; } = -1; public Vector3 SunDir; public Color Sun; public float Flash; public Light Lamp; public float Dusk; static readonly int[] Id = System.Array.ConvertAll(new[] { "_SunDir", "_SunCol", "_Zenith", "_Horizon", "_Glow", "_Ground", "_CloudCol", "_CloudDark", "_AirP", "_Bulb", "_BulbCol" }, Shader.PropertyToID);
        public Air(Light lamp) { Lamp = lamp; Bulb(Vector3.zero, 0); }
        public void Bulb(Vector3 at, float power, float reach = 1400) { Shader.SetGlobalVector(Id[9], new Vector4(at.x, at.y, at.z, reach)); Shader.SetGlobalVector(Id[10], new Vector4(1, .60f, .24f, power)); }
        public void Set(float t)
        {
            T = t; int i = 0; while (i < Looks.Length - 2 && t > Looks[i + 1].At) i++; ref var a = ref Looks[i]; ref var b = ref Looks[i + 1]; float k = Mathf.Clamp01((t - a.At) / (b.At - a.At)); k = k * k * (3 - 2 * k); bool night = i == Looks.Length - 2; float fl = Flash;
            // At night the sun leaves by one door and the moon comes in by the other, so the light goes through black in between.
            float el = Mathf.Lerp(a.Elev, b.Elev, k), az = Mathf.Lerp(a.Azim, b.Azim, k), dim = 1; if (night) { bool moon = k > .5f; el = moon ? Mathf.Lerp(14, 26, k * 2 - 1) : Mathf.Lerp(a.Elev, -3, k * 2); az = moon ? 150 : a.Azim; dim = Mathf.Abs(k * 2 - 1); }
            SunDir = Quaternion.Euler(-el, az, 0) * Vector3.forward; Sun = (night ? k > .5f ? b.Sun : a.Sun : Color.Lerp(a.Sun, b.Sun, k)) * dim; Color M(Color x, Color y) => Color.Lerp(x, y, k); var boom = new Color(.75f, .8f, 1f) * fl;
            Shader.SetGlobalVector(Id[0], SunDir); Shader.SetGlobalVector(Id[1], (Vector4)Sun); Shader.SetGlobalVector(Id[2], (Vector4)(M(a.Zen, b.Zen) + boom)); Shader.SetGlobalVector(Id[3], (Vector4)(M(a.Hor, b.Hor) + boom)); Shader.SetGlobalVector(Id[4], (Vector4)M(a.Glow, b.Glow)); Shader.SetGlobalVector(Id[5], (Vector4)(M(a.Ground, b.Ground) + boom * .4f)); Shader.SetGlobalVector(Id[6], (Vector4)(M(a.Cloud, b.Cloud) + boom)); Shader.SetGlobalVector(Id[7], (Vector4)(M(a.Dark, b.Dark) + boom * .6f));
            Shader.SetGlobalVector(Id[8], new Vector4(Mathf.Lerp(a.Haze, b.Haze, k), Mathf.Lerp(a.Height, b.Height, k), Mathf.Lerp(a.Stars, b.Stars, k), Mathf.Lerp(a.Cover, b.Cover, k))); Dusk = Mathf.InverseLerp(.55f, .85f, t); if (Lamp) { Lamp.transform.rotation = Quaternion.LookRotation(-SunDir); Lamp.color = Color.white; Lamp.intensity = 1; Lamp.shadowStrength = 1; }
        }
    }
}
