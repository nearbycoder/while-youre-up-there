using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace WYUT
{
    /// <summary>The menus are one long ladder leaning on the left of the picture. Every choice is a rung, going deeper is going down, and the man on the warning sign climbs to whatever you are pointing at.</summary>
    public class Menu : VisualElement
    {
        class Item { public string Name; public Action Go; public Func<string> Val; public Action<int> Nudge; public Func<float> Bar; public Action<float> Put; public TextField Field; public VisualElement E; public Label L, V; public Pic P; }
        const float Gap = 82, W = 700, Rung = 60; readonly Game G; readonly VisualElement tilt, page; readonly Pic ladder, man; readonly List<Item> items = new(); int sel; public string Page = ""; readonly Stack<string> trail = new(); float slide, from, manY, rep, blink, open; VisualElement head; float top; Vector2 mouse; bool typing; float built;
        public Menu(Game g)
        {
            G = g; this.Fill().Dead(); var shade = new Pic((p, w, h) => { for (int i = 0; i < 24; i++) Ink.Box(p, new Color(.03f, .03f, .05f, .05f), 0, 0, w * .62f * (1 - i / 24f), h); }).Fill(); Add(shade); tilt = new VisualElement().Dead().At(150, 0, null, 0, W); tilt.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100)); tilt.Turn(3.2f); Add(tilt); ladder = new Pic(Rails).At(-40, -Gap * 14, null, -Gap * 14, W + 80); tilt.Add(ladder); page = new VisualElement().Dead().Fill(); tilt.Add(page); man = new Pic((p, w, h) => Ink.Man(p, Ink.Yellow, new(w * .56f, h * .90f), h * .92f, 1, manY * .07f), 110, 130).At(-104, 0); man.style.translate = new Translate(0, 0); tilt.Add(man);
        }
        void Rails(Painter2D p, float w, float h)
        {
            for (float y = Gap / 2; y < h; y += Gap) { Ink.Box(p, Ink.AluEdge, 30, y - Rung / 2 + 5, w - 60, Rung - 4); Ink.Box(p, Ink.Alu, 30, y - Rung / 2, w - 60, Rung - 5); Ink.Box(p, Ink.White, 30, y - Rung / 2, w - 60, 5); } foreach (float x in new[] { 0, w - 40 }) { Ink.Box(p, Ink.AluEdge, x, 0, 40, h); Ink.Box(p, Ink.AluDark, x + 2, 0, 36, h); Ink.Box(p, Ink.Alu, x + 7, 0, 20, h); for (float y = Gap / 2; y < h; y += Gap) { Ink.Dot(p, Ink.AluEdge, new(x + 17, y), 7); Ink.Dot(p, Ink.White, new(x + 16, y - 1), 4.5f); } }
        }
        public bool Shown => Page != ""; public void Close() { Page = ""; G.Keys.Preview = 0; trail.Clear(); this.See(false); typing = false; }
        public void Open(string p, bool deeper = false) { if (deeper && Page != "") trail.Push(Page); else if (!deeper) trail.Clear(); from = Page == "" ? -Gap * 9 : deeper ? Gap * 12 : -Gap * 12; slide = 0; Page = p; Build(); this.See(true); }
        public bool Back() { if (typing) { Blur_(); return true; } if (trail.Count == 0) return false; var p = trail.Pop(); G.Snd.Flat("tink2", .5f, .9f); from = -Gap * 12; slide = 0; Page = p; Build(); return true; }
        // ------------------------------------------------------------------ what is on the rungs
        Action then;
        /// <summary>Before the first climb on a computer: a mouse has two buttons and a trackpad has not, and the game cannot see which one it is.</summary>
        void Climb(Action go) { if (Prefs.I.Pointer > 0 || G.Keys.Now != Keys.Dev.Mouse) go(); else { then = go; Open("hold", true); } }
        void Point(int p) { var P = Prefs.I; if (P.Pointer != p) { P.Pointer = p; G.Ui.Forget(); } P.Save(); }
        void Do(string n, Action go) => items.Add(new Item { Name = n, Go = go }); void Sub(string n, string p) => Do(n, () => Open(p, true));
        void Flag(string n, Func<bool> get, Action<bool> set, string yes = "On", string no = "Off") { Item i = null; i = new Item { Name = n, Val = () => get() ? yes : no, Nudge = _ => { set(!get()); Prefs.I.Save(); } }; i.Go = () => i.Nudge(1); items.Add(i); }
        void Bar(string n, Func<float> get, Action<float> set, float lo, float hi, Func<float, string> say) => items.Add(new Item { Name = n, Val = () => say(get()), Bar = () => Mathf.InverseLerp(lo, hi, get()), Put = k => { set(Mathf.Lerp(lo, hi, Mathf.Round(k * 20) / 20)); Prefs.I.Save(); }, Nudge = d => { set(Mathf.Clamp(get() + d * (hi - lo) / 20, lo, hi)); Prefs.I.Save(); } });
        void Type(string n, Func<string> get, Action<string> set, bool hide = false) { var f = new TextField { value = get(), isPasswordField = hide }; f.style.marginLeft = f.style.marginRight = f.style.marginTop = f.style.marginBottom = 0; var i = new Item { Name = n, Field = f }; f.RegisterValueChangedCallback(e => { set(e.newValue); Prefs.I.Save(); }); f.RegisterCallback<FocusInEvent>(_ => typing = true); f.RegisterCallback<FocusOutEvent>(_ => typing = false); i.Go = () => f.Focus(); items.Add(i); }
        void Build()
        {
            var P = Prefs.I; built = G.Ui?.High ?? 0; items.Clear(); page.Clear(); head = null; string title = null; void Hands() => Flag("Hands", () => P.Toggle, v => P.Toggle = v, "Press to swap", "Hold to grip"); static string Pc(float v) => Mathf.RoundToInt(v * 100) + "%"; bool web = Application.platform == RuntimePlatform.WebGLPlayer, phone = Application.isMobilePlatform;
            switch (Page)
            {
                case "title": if (Run.Exists) { Do("Keep climbing", () => Climb(G.Continue)); Sub("Start over", "sure"); } else { Do("Change the lightbulb", () => Climb(() => G.NewGame(false))); Do("Supervised climb", () => Climb(() => G.NewGame(true))); } Sub("Controls", "controls"); Sub("Settings", "settings"); Sub("Streamer mode", "stream"); if (!web && !phone) Do("Quit", Application.Quit); break;
                case "sure": { title = "START OVER?"; var r = Run.Load(); Do(r != null ? $"Forget {Mathf.Max(0, r.Dad.P.y - 2):0} m and start again" : "Start again", () => Climb(() => G.NewGame(false))); Do("Start again, supervised", () => Climb(() => G.NewGame(true))); Do("No. Keep climbing", () => Climb(G.Continue)); Do("Back", () => Back()); break; }
                case "hold": title = "MOUSE OR TRACKPAD?"; Do("I have a trackpad", () => { Point(2); then(); }); Do("I have a mouse", () => { Point(1); then(); }); Do("Back", () => Back()); break;
                case "pause": title = "BREAK TIME"; Do("Back to it", () => G.Pause(false)); if (G.CanReturn) Do("Back to the checkpoint", () => { G.Pause(false); G.Keys.BackHeld = 1; G.ReturnNow(); }); Sub("Controls", "controls"); Sub("Settings", "settings"); Sub("Streamer mode", "stream"); Do("Save and climb down", G.Title); break;
                case "settings": title = "SETTINGS"; Bar("Music", () => P.Music, v => P.Music = v, 0, 1, Pc); Bar("Sounds", () => P.Sfx, v => P.Sfx = v, 0, 1, Pc); Bar("Voices", () => P.Voice, v => P.Voice = v, 0, 1, Pc); Bar("Look speed", () => P.Sens, v => P.Sens = v, .2f, 3, v => v.ToString("0.0")); Bar("Field of view", () => P.Fov, v => P.Fov = v, 50, 95, v => v.ToString("0") + "°"); Bar("Camera shake", () => P.Shake, v => P.Shake = v, 0, 1, Pc); if (!web && !phone) Flag("Picture", () => P.Quality <= 0, v => { P.Quality = v ? 0 : 1; QualitySettings.SetQualityLevel(P.Quality, true); }, "Best", "Fast"); Sub("More", "more"); Do("Back", () => Back()); break;
                case "controls": title = "CONTROLS"; if (!phone && G.Keys.Now != Keys.Dev.Touch) Flag("I am using", () => P.Pointer == 2, v => { Point(v ? 2 : 1); Build(); }, "A trackpad", "A mouse"); if (P.Pointer != 2) Hands(); Flag("Look up and down", () => P.Invert, v => P.Invert = v, "Flipped", "Normal"); Bar("Look speed", () => P.Sens, v => P.Sens = v, .2f, 3, v => v.ToString("0.0")); Do("Back", () => Back()); break;
                case "more": title = "MORE SETTINGS"; if (P.Pointer != 2) Hands(); Flag("Look up and down", () => P.Invert, v => P.Invert = v, "Flipped", "Normal"); Flag("Subtitles", () => P.Subs, v => P.Subs = v); Flag("Hints", () => P.Hints, v => { P.Hints = v; if (v) G.Ui.Forget(); }); Flag("Show me the ladder", () => P.LadderMark, v => P.LadderMark = v); Flag("Phone calls", () => P.Phone, v => P.Phone = v, "She calls", "Silenced"); Flag("Run clock", () => P.Timer, v => P.Timer = v); Bar("Text size", () => P.TextSize, v => P.TextSize = v, .8f, 1.3f, Pc); Do("Back", () => Back()); break;
                case "stream": title = "STREAMER MODE"; Flag("Chat can bother me", () => P.Stream, v => P.Stream = v); Type("Twitch channel", () => P.Twitch, v => P.Twitch = v); Type("YouTube video", () => P.YtVideo, v => P.YtVideo = v); Type("YouTube API key", () => P.YtKey, v => P.YtKey = v, true); Bar("Wait between", () => P.Cool, v => P.Cool = Mathf.Round(v), 5, 205, v => v.ToString("0") + " s"); Sub("What chat can do", "allow"); Do("Back", () => Back()); break;
                case "allow": title = "CHAT CAN SEND"; for (int k = 0; k < 8; k++) { int q = k; Flag(G.Str.Acts[k].Name, () => P.Allow[q], v => P.Allow[q] = v, G.Str.Acts[k].Cmd, "No"); } Do("Back", () => Back()); break;
                case "credits": title = "PAPERWORK"; Do("Back to the bottom", G.Title); break;
            }
            float n = items.Count * Gap, headH = title == null ? 390 : 104; float H = G.Ui == null ? 1080 : G.Ui.High; top = Mathf.Max(headH + 24, title == null ? H - n - 56 : (H - n - headH) / 2 + headH); if (Page == "credits") top = H - n - 50; head = title == null ? Name_() : Plate(title); head.At(title == null ? -6 : 60, Mathf.Max(8, top - headH - 14)); page.Add(head);
            for (int i = 0; i < items.Count; i++) Make(items[i], i); sel = Mathf.Clamp(Page == "sure" ? 2 : 0, 0, items.Count - 1); Paint();
        }
        VisualElement Plate(string s) { var e = new VisualElement().Dead().Bg(Ink.Black, 6).Pad(34, 6); e.style.height = 96; e.style.justifyContent = Justify.Center; e.Edge(Ink.Yellow, 6); e.Add(Ink.Text(s, 60, Ink.Yellow, "big").Fit(560)); e.Turn(-1.6f); return e; }
        /// <summary>The name of the game, as the sticker nobody reads.</summary>
        public static VisualElement Name_()
        {
            var e = new VisualElement().Dead(); e.style.width = 712; e.style.height = 390; e.Turn(-2.4f); e.Add(new Pic((p, w, h) => { Ink.Box(p, new Color(0, 0, 0, .35f), 8, 12, w, h, 18); Ink.Box(p, Ink.Black, 0, 0, w, h, 18); Ink.Box(p, Ink.Yellow, 9, 9, w - 18, h - 18, 11); Ink.Hazard(p, 24, h - 52, w - 48, 28); Ink.Man(p, Ink.Black, new(w - 104, 152), 172, 2); for (int s = 0; s < 2; s++) Ink.Line(p, Ink.Black, 8, new(w - 264 + s * 34, 200), new(w - 172 + s * 34, 40)); for (int i = 0; i < 5; i++) { float k = .12f + i * .19f; Ink.Line(p, Ink.Black, 6, new(w - 264 + 92 * k, 200 - 160 * k), new(w - 230 + 92 * k, 200 - 160 * k)); } }).Fill()); void L(string s, float y, float z) => e.Add(Ink.Text(s, z, Ink.Black, "big").At(30, y)); L("WHILE", 4, 108); L("YOU'RE", 98, 108); L("UP THERE", 192, 118); return e;
        }
        void Make(Item it, int i)
        {
            var e = it.E = new VisualElement().At(0, top + i * Gap + (Gap - Rung) / 2, null, null, W, Rung - 5).Row(); e.style.paddingLeft = 34; e.style.paddingRight = 26; it.P = new Pic((p, w, h) => { bool on = items.IndexOf(it) == sel; if (on) { Ink.Box(p, Ink.Yellow, 0, 0, w, h); Ink.Box(p, new Color(1, .93f, .55f), 0, 0, w, 5); } }).Fill(); e.Add(it.P); it.L = Ink.Text(it.Name, 38, Ink.Black, "big").Fit(it.Bar != null ? 300 : it.Field != null ? 300 : it.Val != null ? 385 : 636); e.Add(it.L); var gap = new VisualElement().Dead(); gap.style.flexGrow = 1; e.Add(gap);
            if (it.Bar != null) { var b = new Pic((p, w, h) => { float k = it.Bar(); for (int q = 0; q < 10; q++) Ink.Box(p, q < Mathf.RoundToInt(k * 10) ? Ink.Black : new Color(0, 0, 0, .22f), q * w / 10, h * .5f - 13, w / 10 - 5, 26); }, 190, Rung - 6) { name = "bar" }; b.style.marginRight = 16; e.Add(b); }
            if (it.Val != null) { it.V = Ink.Text(it.Val(), 32, Ink.Black, "big", TextAnchor.MiddleRight).Fit(it.Bar != null ? 100 : 235); it.V.style.minWidth = it.Bar != null ? 92 : 60; e.Add(it.V); }
            if (it.Field != null) { var f = it.Field; f.style.width = 320; f.style.height = 44; f.style.fontSize = 26; var inp = f.Q(TextField.textInputUssName); if (inp != null) { inp.Bg(Ink.White, 4).Edge(Ink.Black, 3); inp.style.color = Ink.Black; inp.style.paddingLeft = 10; inp.style.unityFontDefinition = FontDefinition.FromFont(Refs.I.TextBold); } e.Add(f); }
            e.RegisterCallback<PointerEnterEvent>(v => { if (G.Keys.Now == Keys.Dev.Mouse && items.IndexOf(it) != sel) Pick(items.IndexOf(it)); }); e.RegisterCallback<PointerDownEvent>(v => { int k = items.IndexOf(it); if (k != sel) Pick(k); if (it.Field != null) return; if (it.Bar != null) { var b = e.Q("bar"); var q = b.WorldToLocal(v.position); if (q.x > -30) it.Put(Mathf.Clamp01(q.x / b.contentRect.width)); Done(it); } else Press(it); v.StopPropagation(); }); e.RegisterCallback<PointerMoveEvent>(v => { if (it.Bar == null || (v.pressedButtons & 1) == 0) return; var b = e.Q("bar"); var q = b.WorldToLocal(v.position); if (q.x > -30) { it.Put(Mathf.Clamp01(q.x / b.contentRect.width)); it.V.text = it.Val(); b.MarkDirtyRepaint(); } }); page.Add(e);
        }
        void Done(Item it) { if (it.V != null) it.V.text = it.Val(); it.E.Q("bar")?.MarkDirtyRepaint(); G.Snd.Flat("tink1", .5f, 1.2f); }
        void Press(Item it) { if (it.Go == null) return; G.Snd.Flat(it.Nudge != null ? "tink1" : "clang2", .45f, 1.2f); var p = Page; it.Go(); if (p == Page && it.V != null) Done(it); }
        void Pick(int i) { sel = (i + items.Count) % items.Count; G.Snd.Flat(sel % 2 == 0 ? "tink1" : "tink2", .35f, 1.1f); Paint(); }
        void Paint() { G.Keys.Preview = Page == "hold" ? sel == 1 ? 1 : 2 : 0; foreach (var i in items) i.P.MarkDirtyRepaint(); } void Blur_() { foreach (var i in items) i.Field?.Blur(); typing = false; }
        public bool Typing => typing; public void Test(int i) => Pick(i);
        public void Frame(float dt)
        {
            if (!Shown) return; if (Mathf.Abs(G.Ui.High - built) > 2 && !typing) Build(); slide = Mathf.MoveTowards(slide, 1, dt * 2.4f); float k = 1 - Mathf.Pow(1 - slide, 3); float off = from * (1 - k); page.Shift(0, off); ladder.Shift(0, Mathf.Repeat(off + top + 7000 * Gap, Gap)); float want = top + sel * Gap + Gap / 2 - 92; float was = manY; manY = slide < .3f && manY == 0 ? want : Mathf.Lerp(manY, want, 1 - Mathf.Exp(-13 * dt)); man.Shift(0, manY); if (Mathf.Abs(manY - was) > .2f) man.Again(); if (items.Count == 0 || typing) { if (typing && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Blur_(); return; }
            int dy = 0, dx = 0; bool ok = false, back = false; var b = Keyboard.current; var g = Gamepad.current; if (b != null) { dy += (b.downArrowKey.isPressed || b.sKey.isPressed ? 1 : 0) - (b.upArrowKey.isPressed || b.wKey.isPressed ? 1 : 0); dx += (b.rightArrowKey.isPressed || b.dKey.isPressed ? 1 : 0) - (b.leftArrowKey.isPressed || b.aKey.isPressed ? 1 : 0); ok |= b.enterKey.wasPressedThisFrame || b.spaceKey.wasPressedThisFrame || b.numpadEnterKey.wasPressedThisFrame; back |= b.backspaceKey.wasPressedThisFrame; }
            if (g != null) { var s = g.leftStick.ReadValue(); dy += (g.dpad.down.isPressed || s.y < -.55f ? 1 : 0) - (g.dpad.up.isPressed || s.y > .55f ? 1 : 0); dx += (g.dpad.right.isPressed || s.x > .6f ? 1 : 0) - (g.dpad.left.isPressed || s.x < -.6f ? 1 : 0); ok |= g.buttonSouth.wasPressedThisFrame; back |= g.buttonEast.wasPressedThisFrame; }
            if (dx == 0 && dy == 0) rep = 0; else { bool go = rep == 0; rep += dt; if (rep > .42f) { rep -= .11f; go = true; } if (go) { if (dy != 0) Pick(sel + (dy > 0 ? 1 : -1)); else if (items[sel].Nudge != null) { items[sel].Nudge(dx > 0 ? 1 : -1); Done(items[sel]); } } } if (ok) Press(items[sel]); else if (back) G.Ui.Back();
        }
    }
}
