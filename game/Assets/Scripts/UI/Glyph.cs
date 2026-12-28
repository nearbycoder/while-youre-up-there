using UnityEngine;
using UnityEngine.UIElements;

namespace WYUT
{
    /// <summary>A picture of the thing you are supposed to press, for whatever you are holding: keys, a mouse, a gamepad, or your own thumbs.</summary>
    public class Glyph : VisualElement
    {
        public string Kind { get; private set; } readonly float s; Label text; public bool Down;
        public Glyph(string kind, float size) { s = size; pickingMode = PickingMode.Ignore; style.height = s; style.flexShrink = 0; text = Ink.Text("", s * .42f, Ink.Black, "big", TextAnchor.MiddleCenter).Fill(); Add(text); generateVisualContent += Draw; Set(kind); }
        static string Name(string k) => k switch { "space" => "SPACE", "shift" => "SHIFT", "back" => "BACK", "esc" => "ESC", _ => k.ToUpperInvariant() };
        public void Set(string kind) { if (Kind == kind) return; Kind = kind; bool key = kind.StartsWith("k:"); string n = key ? Name(kind[2..]) : kind is "LT" or "RT" or "LB" or "RB" or "A" or "B" or "X" or "Y" ? kind : ""; text.text = n; float w = key && n.Length > 1 ? s * (.62f + n.Length * .23f) : kind.StartsWith("mouse") ? s * .74f : kind is "track" or "click" or "arrows" ? s * 1.3f : kind is "LB" or "RB" ? s * 1.3f : s; style.width = w; style.minWidth = w; text.style.fontSize = s * (key ? n.Length > 1 ? .30f : .48f : kind.Length == 2 ? .36f : .54f); text.style.color = kind is "A" or "B" or "X" or "Y" ? Ink.White : key ? Ink.Black : Ink.White; text.style.paddingBottom = key ? s * .10f : 0; text.style.paddingTop = kind is "LT" or "RT" ? s * .16f : 0; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = contentRect.width, h = contentRect.height; Vector2 m = new(w / 2, h / 2); var dark = new Color(.10f, .10f, .11f); var grey = new Color(.27f, .28f, .30f); var hi = Ink.Yellow; if (Kind.StartsWith("k:")) { Ink.Box(p, new Color(.45f, .44f, .41f), 0, h * .06f, w, h * .94f, h * .2f); Ink.Box(p, Ink.White, h * .03f, 0, w - h * .06f, h * .86f, h * .17f); return; }
            switch (Kind)
            {
                case "mouse": case "mouseL": case "mouseR": case "wheel": case "mousemove":
                    Ink.Box(p, dark, 0, 0, w, h, w * .5f); Ink.Box(p, Ink.White, w * .07f, w * .07f, w * .86f, h - w * .14f, w * .43f); float cut = h * .44f; if (Kind is "mouseL" or "mouseR") { int d = Kind == "mouseL" ? -1 : 1; p.fillColor = Ink.Orange; p.BeginPath(); p.MoveTo(new(m.x + d * w * .03f, cut)); p.LineTo(new(m.x + d * w * .03f, w * .07f)); p.LineTo(new(m.x + d * w * .06f, w * .07f)); p.ArcTo(new(m.x + d * w * .43f, w * .07f), new(m.x + d * w * .43f, cut), w * .36f); p.LineTo(new(m.x + d * w * .43f, cut)); p.ClosePath(); p.Fill(); }
                    Ink.Line(p, dark, w * .06f, new(w * .07f, cut), new(w * .93f, cut)); Ink.Line(p, dark, w * .06f, new(m.x, w * .07f), new(m.x, cut)); Ink.Box(p, Kind == "wheel" ? Ink.Orange : dark, m.x - w * .09f, h * .14f, w * .18f, h * .22f, w * .09f); if (Kind == "mousemove") { Tri(p, Ink.Orange, new(m.x, h * .56f), h * .10f, 0); Tri(p, Ink.Orange, new(m.x, h * .86f), h * .10f, 180); } break;
                case "track": case "click":
                    Ink.Box(p, dark, 0, h * .06f, w, h * .88f, h * .16f); Ink.Box(p, Ink.White, h * .06f, h * .12f, w - h * .12f, h * .76f, h * .11f);
                    if (Kind == "click") { Ink.Dot(p, Ink.Orange, m, h * .15f); Ink.Ring(p, Ink.Orange, m, h * .25f, h * .06f); } else { Ink.Dot(p, dark, m, h * .11f); foreach (var (v, a) in new[] { (Vector2.down, 0f), (Vector2.up, 180f), (Vector2.left, -90f), (Vector2.right, 90f) }) Tri(p, Ink.Orange, m + new Vector2(v.x * h * .36f, v.y * h * .25f), h * .09f, a); } break;
                case "arrows": { float u = h * .47f, x0 = m.x - u * 1.5f; foreach (var (x, y, a) in new[] { (1, 0, 0f), (0, 1, -90f), (1, 1, 180f), (2, 1, 90f) }) { float l = x0 + x * u, t = y * u + h * .03f; Ink.Box(p, new Color(.45f, .44f, .41f), l + 1.5f, t + 2, u - 3, u - 2, u * .2f); Ink.Box(p, Ink.White, l + 1.5f, t, u - 3, u - 5, u * .2f); Tri(p, Ink.Black, new(l + u / 2, t + u * .45f), u * .20f, a); } break; }
                case "A": case "B": case "X": case "Y": Ink.Dot(p, dark, m, h * .5f); Ink.Dot(p, Kind switch { "A" => new Color(.18f, .55f, .18f), "B" => new Color(.78f, .16f, .13f), "X" => new Color(.12f, .37f, .75f), _ => new Color(.72f, .50f, .02f) }, m, h * .44f); break;
                case "LT": case "RT": { int d = Kind == "LT" ? 1 : -1; p.fillColor = dark; p.BeginPath(); float a = d > 0 ? w * .06f : w * .94f, b = d > 0 ? w * .94f : w * .06f; p.MoveTo(new(b, h * .96f)); p.LineTo(new(b, h * .30f)); p.BezierCurveTo(new(b, h * .02f), new(a + d * w * .3f, h * .0f), new(a + d * w * .12f, h * .30f)); p.LineTo(new(a, h * .96f)); p.ClosePath(); p.Fill(); p.strokeColor = Ink.White; p.lineWidth = h * .05f; p.Stroke(); break; }
                case "LB": case "RB": Ink.Box(p, dark, h * .03f, h * .2f, w - h * .06f, h * .6f, h * .22f); Ink.Frame(p, Ink.White, h * .03f, h * .2f, w - h * .06f, h * .6f, h * .22f, h * .05f); break;
                case "LS": case "RS": case "LSup": Ink.Dot(p, dark, m, h * .5f); Ink.Ring(p, Ink.White, m, h * .44f, h * .04f); var o = Kind == "LSup" ? new Vector2(0, -h * .10f) : Vector2.zero; Ink.Dot(p, grey, m + o, h * .27f); Ink.Ring(p, Ink.White, m + o, h * .27f, h * .04f); if (Kind == "LSup") Tri(p, Ink.Orange, m + o, h * .13f, 0); break;
                case "dup": case "ddown": case "dleft": case "dright": case "dud": { Ink.Dot(p, dark, m, h * .5f); float a = h * .13f, b = h * .38f; Ink.Box(p, Ink.White, m.x - a, m.y - b, a * 2, b * 2, a * .4f); Ink.Box(p, Ink.White, m.x - b, m.y - a, b * 2, a * 2, a * .4f); foreach (var (n, v) in new[] { ("dup", Vector2.down), ("ddown", Vector2.up), ("dleft", Vector2.left), ("dright", Vector2.right) }) if (n == Kind || Kind == "dud" && v.x == 0) Ink.Box(p, Ink.Orange, m.x + v.x * h * .26f - a, m.y + v.y * h * .26f - a, a * 2, a * 2, a * .4f); break; }
                case "view": Ink.Dot(p, dark, m, h * .5f); Ink.Ring(p, Ink.White, m, h * .45f, h * .04f); Ink.Frame(p, Ink.White, w * .27f, h * .30f, w * .32f, h * .26f, 2, h * .05f); Ink.Frame(p, Ink.White, w * .41f, h * .44f, w * .32f, h * .26f, 2, h * .05f); break;
                case "start": Ink.Dot(p, dark, m, h * .5f); Ink.Ring(p, Ink.White, m, h * .45f, h * .04f); for (int i = -1; i < 2; i++) Ink.Line(p, Ink.White, h * .07f, new(w * .3f, m.y + i * h * .15f), new(w * .7f, m.y + i * h * .15f)); break;
                default: Ink.Dot(p, new Color(.08f, .08f, .08f, .8f), m, h * .5f); Ink.Ring(p, Ink.White, m, h * .47f, h * .05f); Icon(p, Kind, m, h, Ink.White); break;
            }
        }
        public static void Tri(Painter2D p, Color c, Vector2 at, float r, float deg) { var q = Quaternion.Euler(0, 0, deg); Vector2 V(float x, float y) => at + (Vector2)(q * new Vector3(x, y)); Ink.Poly(p, c, V(0, -r), V(r * .95f, r * .7f), V(-r * .95f, r * .7f)); }
        /// <summary>What the touch buttons have on them.</summary>
        public static void Icon(Painter2D p, string k, Vector2 m, float h, Color c)
        {
            Vector2 V(float x, float y) => m + new Vector2(x, y) * h; switch (k)
            {
                case "L": case "R": { int d = k == "L" ? 1 : -1; Ink.Box(p, c, m.x - h * .17f, m.y - h * .02f, h * .34f, h * .26f, h * .09f); for (int i = 0; i < 4; i++) Ink.Line(p, c, h * .075f, V(-.13f + i * .087f, .04f), V(-.13f + i * .087f, -.20f + (i is 0 or 3 ? .05f : 0))); Ink.Line(p, c, h * .08f, V(.14f * d, .12f), V(.27f * d, -.02f)); break; }
                case "Lc": case "Rc": { int d = k == "Lc" ? 1 : -1; Ink.Box(p, c, m.x - h * .19f, m.y - h * .12f, h * .38f, h * .32f, h * .11f); for (int i = 0; i < 3; i++) Ink.Line(p, new Color(0, 0, 0, .8f), h * .025f, V(-.08f + i * .087f, -.10f), V(-.08f + i * .087f, .03f)); Ink.Line(p, c, h * .09f, V(.17f * d, .08f), V(.05f * d, .10f)); break; }
                case "jump": Tri(p, c, V(0, -.11f), h * .19f, 0); Ink.Box(p, c, m.x - h * .07f, m.y - h * .02f, h * .14f, h * .16f); Ink.Line(p, c, h * .06f, V(-.18f, .24f), V(.18f, .24f)); break;
                case "heave": foreach (int i in new[] { 0, 1 }) Ink.Line(p, c, h * .08f, V(-.16f + i * .18f, -.17f), V(.0f + i * .18f, 0), V(-.16f + i * .18f, .17f)); break;
                case "out": case "in": { float e = k == "out" ? .14f : .02f; for (int s = -1; s < 2; s += 2) { Ink.Line(p, c, h * .045f, V(s * .10f - .09f, .24f), V(s * .10f - .09f, -.10f - e)); } for (int i = 0; i < 4; i++) Ink.Line(p, c, h * .04f, V(-.19f, .18f - i * .1f - e * .2f * i), V(.01f, .18f - i * .1f - e * .2f * i)); Tri(p, Ink.Yellow, V(.18f, k == "out" ? -.12f : .12f), h * .11f, k == "out" ? 0 : 180); Ink.Line(p, Ink.Yellow, h * .06f, V(.18f, -.10f), V(.18f, .10f)); break; }
                case "up": case "down": Tri(p, c, V(0, 0), h * .22f, k == "up" ? 0 : 180); break; case "pause": Ink.Box(p, c, m.x - h * .16f, m.y - h * .18f, h * .11f, h * .36f, 2); Ink.Box(p, c, m.x + h * .05f, m.y - h * .18f, h * .11f, h * .36f, 2); break;
                case "peek": p.strokeColor = c; p.lineWidth = h * .055f; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; foreach (float lid in new[] { -.30f, .30f }) { p.BeginPath(); p.MoveTo(V(-.28f, 0)); for (int step = 1; step <= 10; step++) { float u = step * .1f; p.LineTo(V(-.28f + .56f * u, 2 * u * (1 - u) * lid)); } p.Stroke(); } p.lineCap = LineCap.Butt; Ink.Dot(p, c, m, h * .09f); break;
                case "yell": Ink.Poly(p, c, V(-.24f, -.07f), V(-.10f, -.07f), V(.10f, -.20f), V(.10f, .20f), V(-.10f, .07f), V(-.24f, .07f)); foreach (float a in new[] { -.12f, 0, .12f }) Ink.Line(p, c, h * .05f, V(.17f, a), V(.27f, a * 1.6f)); break;
                case "stick": Ink.Ring(p, c, m, h * .27f, h * .05f); Ink.Dot(p, c, m, h * .14f); break; case "swipe": Ink.Line(p, c, h * .06f, V(-.24f, 0), V(.24f, 0)); Tri(p, c, V(-.24f, 0), h * .10f, -90); Tri(p, c, V(.24f, 0), h * .10f, 90); break;
                case "call": case "hang": Phone(p, c, m, h * .5f, k == "hang" ? 135 : 0); break;
            }
        }
        public static void Phone(Painter2D p, Color c, Vector2 m, float r, float deg) { var q = Quaternion.Euler(0, 0, deg - 45); Vector2 V(float x, float y) => m + (Vector2)(q * new Vector3(x, y)) * r; p.strokeColor = c; p.lineWidth = r * .22f; p.lineCap = LineCap.Butt; p.BeginPath(); p.MoveTo(V(-.46f, .12f)); p.BezierCurveTo(V(-.40f, -.24f), V(.40f, -.24f), V(.46f, .12f)); p.Stroke(); Ink.Line(p, c, r * .30f, V(-.44f, .10f), V(-.42f, .20f)); Ink.Line(p, c, r * .30f, V(.44f, .10f), V(.42f, .20f)); }
        /// <summary>What to press for this, on what you have.</summary>
        public static string[] For(string act, Keys.Dev d) => d switch
        {
            Keys.Dev.Pad => act switch { "grab" => new[] { "LT", "RT" }, "L" => new[] { "LT" }, "R" => new[] { "RT" }, "go" => new[] { "LSup" }, "look" => new[] { "RS" }, "out" => new[] { "RB" }, "in" => new[] { "LB" }, "walk" => new[] { "dud" }, "up" => new[] { "dup" }, "jump" => new[] { "A" }, "heave" => new[] { "X" }, "peek" => new[] { "Y" }, "answer" => new[] { "dright" }, "decline" => new[] { "dleft" }, "back" => new[] { "view" }, _ => new[] { "start" } },
            Keys.Dev.Touch => act switch { "grab" => new[] { "L", "R" }, "L" => new[] { "L" }, "R" => new[] { "R" }, "go" => new[] { "stick" }, "look" => new[] { "swipe" }, "out" => new[] { "out" }, "in" => new[] { "in" }, "walk" => new[] { "up", "down" }, "up" => new[] { "up" }, "jump" => new[] { "jump" }, "heave" => new[] { "heave" }, "peek" => new[] { "peek" }, "answer" => new[] { "call" }, "decline" => new[] { "hang" }, "back" => new[] { "yell" }, _ => new[] { "pause" } },
            Keys.Dev.Track when act is "grab" or "L" or "R" or "look" or "walk" or "up" => act switch { "grab" => new[] { "click" }, "L" => new[] { "k:Z" }, "R" => new[] { "k:X" }, "look" => new[] { "track", "arrows" }, "walk" => new[] { "k:R", "k:F" }, _ => new[] { "k:R" } },
            _ => act switch { "grab" => new[] { "mouseL", "mouseR" }, "L" => new[] { "mouseL" }, "R" => new[] { "mouseR" }, "go" => new[] { "k:W" }, "look" => new[] { "mousemove" }, "out" => new[] { "k:E" }, "in" => new[] { "k:Q" }, "walk" => new[] { "wheel" }, "up" => new[] { "wheel" }, "jump" => new[] { "k:space" }, "heave" => new[] { "k:shift" }, "peek" => new[] { "k:C" }, "answer" => new[] { "k:T" }, "decline" => new[] { "k:G" }, "back" => new[] { "k:back" }, _ => new[] { "k:esc" } }
        };
    }
}
