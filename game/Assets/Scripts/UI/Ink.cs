using UnityEngine;
using UnityEngine.UIElements;

namespace WYUT
{
    /// <summary>The look of everything flat in the game: warning stickers off the side of a ladder. Heavy type, safety yellow, and little men who are having a bad day.</summary>
    public static class Ink
    {
        static Color C(uint c, float a = 1) { var q = (Color)Mat.Rgb(c); q.a = a; return q; }
        public static readonly Color Yellow = C(0xFFD100), Orange = C(0xFF6A13), Black = C(0x14130F), White = C(0xFFFDF5), Red = C(0xD7261E), Green = C(0x17754A), Alu = C(0xDCE1E3), AluDark = C(0x98A1A6), AluEdge = C(0x5F686D), Paper = C(0xFFF3A6), Blue = C(0x2456A8);
        public static Label Text(string s, float size, Color c, string font = "bold", TextAnchor at = TextAnchor.MiddleLeft)
        {
            var l = new Label(s) { pickingMode = PickingMode.Ignore }; var r = Refs.I; var f = font switch { "big" => r.Display, "hand" => r.Hand, "text" => r.Text, _ => r.TextBold }; l.style.unityFontDefinition = FontDefinition.FromFont(f); l.style.fontSize = size; l.style.color = c; l.style.unityTextAlign = at; l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0; l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0; l.style.whiteSpace = WhiteSpace.NoWrap; return l;
        }
        /// <summary>Letters that can be read on top of anything.</summary>
        public static Label Over(string s, float size, Color c, string font = "bold", TextAnchor at = TextAnchor.MiddleLeft) { var l = Text(s, size, c, font, at); l.style.textShadow = new TextShadow { offset = new Vector2(0, size * .05f), blurRadius = size * .16f, color = new Color(0, 0, 0, .95f) }; l.style.unityTextOutlineColor = new Color(.05f, .05f, .04f, .9f); l.style.unityTextOutlineWidth = Mathf.Max(.6f, size * .022f); return l; }
        /// <summary>A dark plate behind words that have to be read over white houses, snow and the sun. Letters on it need no outline.</summary>
        public static T Plate<T>(this T e, float x = 26, float y = 10) where T : VisualElement { e.style.backgroundColor = new Color(.078f, .075f, .06f, .80f); e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = 14; e.Pad(x, y); if (e is Label l) l.Plain(); return e; }
        public static Label Plain(this Label l) { l.style.unityTextOutlineWidth = 0; l.style.textShadow = StyleKeyword.None; return l; }
        /// <summary>Letters that never run over the edge: when the words are too long for the room they have, they are set smaller.</summary>
        public static Label Fit(this Label l, float room) { l.style.flexShrink = 0; float size = l.style.fontSize.value.value; string was = null; void Look() { if (l.text == was || l.panel == null) return; was = l.text; l.style.fontSize = size; float w = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x * size / Mathf.Max(1, l.resolvedStyle.fontSize); if (w > room) l.style.fontSize = Mathf.Floor(size * room / w * 10) / 10; } l.RegisterCallback<GeometryChangedEvent>(_ => Look()); l.RegisterCallback<ChangeEvent<string>>(_ => { was = null; Look(); }); return l; }
        public static T At<T>(this T e, float? l = null, float? t = null, float? r = null, float? b = null, float? w = null, float? h = null) where T : VisualElement { e.style.position = Position.Absolute; if (l != null) e.style.left = l.Value; if (t != null) e.style.top = t.Value; if (r != null) e.style.right = r.Value; if (b != null) e.style.bottom = b.Value; if (w != null) e.style.width = w.Value; if (h != null) e.style.height = h.Value; return e; }
        public static T Row<T>(this T e, float gap = 0, Align a = Align.Center) where T : VisualElement { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = a; return e; }
        public static T Fill<T>(this T e) where T : VisualElement { e.style.position = Position.Absolute; e.style.left = e.style.top = e.style.right = e.style.bottom = 0; return e; }
        public static T Dead<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static T Bg<T>(this T e, Color c, float round = 0) where T : VisualElement { e.style.backgroundColor = c; e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = round; return e; }
        public static T Edge<T>(this T e, Color c, float w) where T : VisualElement { e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c; e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = w; return e; }
        public static T Pad<T>(this T e, float x, float y) where T : VisualElement { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; return e; }
        public static T Turn<T>(this T e, float deg) where T : VisualElement { e.style.rotate = new Rotate(deg); return e; }
        public static T See<T>(this T e, bool on) where T : VisualElement { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; return e; }
        public static T Shift<T>(this T e, float x, float y) where T : VisualElement { e.style.translate = new Translate(x, y); return e; }
        public static T Add_<T>(this T e, params VisualElement[] k) where T : VisualElement { foreach (var q in k) if (q != null) e.Add(q); return e; }
        // ------------------------------------------------------------------ drawing
        public static void Poly(Painter2D p, Color c, params Vector2[] v) { p.fillColor = c; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.ClosePath(); p.Fill(); }
        public static void Box(Painter2D p, Color c, float x, float y, float w, float h, float r = 0) { p.fillColor = c; Path(p, x, y, w, h, r); p.Fill(); }
        public static void Frame(Painter2D p, Color c, float x, float y, float w, float h, float r, float line) { p.strokeColor = c; p.lineWidth = line; Path(p, x, y, w, h, r); p.Stroke(); }
        static void Path(Painter2D p, float x, float y, float w, float h, float r) { p.BeginPath(); if (r <= 0) { p.MoveTo(new(x, y)); p.LineTo(new(x + w, y)); p.LineTo(new(x + w, y + h)); p.LineTo(new(x, y + h)); } else { r = Mathf.Min(r, w / 2, h / 2); p.MoveTo(new(x + r, y)); p.ArcTo(new(x + w, y), new(x + w, y + h), r); p.ArcTo(new(x + w, y + h), new(x, y + h), r); p.ArcTo(new(x, y + h), new(x, y), r); p.ArcTo(new(x, y), new(x + w, y), r); } p.ClosePath(); }
        public static void Dot(Painter2D p, Color c, Vector2 at, float r) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }
        public static void Ring(Painter2D p, Color c, Vector2 at, float r, float w, float from = 0, float to = 360) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Butt; p.BeginPath(); p.Arc(at, r, from, to); p.Stroke(); }
        public static void Line(Painter2D p, Color c, float w, params Vector2[] v) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.Stroke(); }
        public static void Hazard(Painter2D p, float x, float y, float w, float h) { Box(p, Yellow, x, y, w, h); for (float a = -h; a < w; a += h * 1.6f) { float a0 = Mathf.Clamp(a, 0, w), a1 = Mathf.Clamp(a + h * .8f, 0, w), b0 = Mathf.Clamp(a + h, 0, w), b1 = Mathf.Clamp(a + h * 1.8f, 0, w); if (b1 <= a0) continue; Poly(p, Black, new(x + a0, y + h), new(x + a1, y + h), new(x + b1, y), new(x + b0, y)); } }
        /// <summary>The man on every warning sign. k picks the trouble he is in: 0 standing, 1 climbing, 2 falling, 3 carrying a ladder.</summary>
        public static void Man(Painter2D p, Color c, Vector2 o, float s, int k, float t = 0)
        {
            Vector2 V(float x, float y) => o + new Vector2(x, y) * s; float w = .13f * s; void L(float lw, params Vector2[] v) { for (int i = 0; i < v.Length; i++) v[i] = o + v[i] * s; Line(p, c, lw * s, v); }
            switch (k)
            {
                case 1: { float a = Mathf.Sin(t) * .06f; Dot(p, c, V(-.02f, -.80f), .105f * s); L(.21f, new(-.07f, -.56f), new(-.10f, -.36f)); L(.11f, new(-.04f, -.60f), new(.10f, -.56f), new(.20f, -.80f + a)); L(.11f, new(-.04f, -.58f), new(.08f, -.44f), new(.20f, -.58f - a)); L(.13f, new(-.09f, -.32f), new(.05f, -.24f), new(.16f, -.12f + a)); L(.13f, new(-.11f, -.32f), new(-.02f, -.12f), new(.14f, .06f - a)); break; }
                case 2: Dot(p, c, V(-.30f, -.24f), .105f * s); L(.21f, new(-.10f, -.34f), new(.10f, -.42f)); L(.11f, new(-.10f, -.36f), new(-.18f, -.56f), new(-.34f, -.62f)); L(.11f, new(-.08f, -.30f), new(-.16f, -.12f), new(-.04f, -.02f)); L(.13f, new(.12f, -.44f), new(.26f, -.58f), new(.42f, -.52f)); L(.13f, new(.12f, -.40f), new(.32f, -.34f), new(.40f, -.16f)); break;
                default: Dot(p, c, V(0, -.86f), .105f * s); L(.22f, new(0, -.62f), new(0, -.42f)); if (k == 3) { L(.10f, new(.06f, -.64f), new(.14f, -.50f), new(.04f, -.44f)); L(.10f, new(-.08f, -.64f), new(-.15f, -.48f), new(-.02f, -.42f)); } else { L(.10f, new(.10f, -.66f), new(.15f, -.36f)); L(.10f, new(-.10f, -.66f), new(-.15f, -.36f)); } L(.13f, new(.05f, -.38f), new(.07f, -.03f)); L(.13f, new(-.05f, -.38f), new(-.07f, -.03f)); break;
            }
        }
    }
    /// <summary>A picture drawn with a pen instead of loaded from a file.</summary>
    public class Pic : VisualElement
    {
        readonly System.Action<Painter2D, float, float> draw; public Pic(System.Action<Painter2D, float, float> d, float w = 0, float h = 0) { draw = d; pickingMode = PickingMode.Ignore; if (w > 0) { style.width = w; style.minWidth = w; } if (h > 0) { style.height = h; style.minHeight = h; } generateVisualContent += c => draw(c.painter2D, contentRect.width, contentRect.height); }
        public void Again() => MarkDirtyRepaint();
    }
}
