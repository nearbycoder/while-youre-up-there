using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace WYUT
{
    /// <summary>Turns mice, keyboards, gamepads and thumbs into the one thing the simulation understands.</summary>
    public class Keys
    {
        public enum Dev { Mouse, Pad, Touch, Track }
        public Dev Now = Dev.Mouse; public Inp I; public bool Answer, Decline, Pause, Back; public float BackHeld; public bool Any, Fake; bool togL, togR; public Thumbs Thumbs = new(); bool keepL, keepR; Vector2 arrows; float scroll; Vector2 lookV; public Vector2 LookRate;
        /// <summary>A trackpad has one place to press and no way to press it twice at once. So with a trackpad nothing is held down: a click shuts both hands or opens them, Z and X do one hand each, and the arrow keys swing the ladder too.</summary>
        bool Track => Now == Dev.Mouse && Prefs.I.Pointer == 2; public int Preview;
        /// <summary>Whose buttons to draw. The same as Now, except that a mouse and a trackpad look different.</summary>
        public Dev Show => Now == Dev.Mouse && (Preview > 0 ? Preview : Prefs.I.Pointer) == 2 ? Dev.Track : Now;
        /// <summary>Hands stay the way you put them, instead of closing only while something is held down.</summary>
        public bool Latch => Now == Dev.Touch || Track || Prefs.I.Toggle;
        public Keys() { if (Application.isMobilePlatform) Now = Dev.Touch; }
        public void Face(float yaw, float pitch = 0) { I.Yaw = yaw; I.Pitch = pitch; }
        public void LetGo() { togL = togR = keepL = keepR = false; I.Left = I.Right = false; Thumbs.L = Thumbs.R = false; }
        /// <summary>After a break or a reload the hands are as they were. Without latching, a hand stays shut until its button has been pressed once: nobody can hold down a button while clicking on "Back to it".</summary>
        public void Keep(bool l, bool r) { LetGo(); if (Now == Dev.Touch) { Thumbs.L = l; Thumbs.R = r; } else if (Latch) { togL = l; togR = r; } else { keepL = l; keepR = r; } I.Left = l; I.Right = r; }
        /// <summary>A hand that was torn off is open, and has to be shut again on purpose.</summary>
        public void Open(bool l, bool r) { if (l) togL = Thumbs.L = false; if (r) togR = Thumbs.R = false; }
        public void Frame(float dt, bool play)
        {
            if (Fake) return; var P = Prefs.I; var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; var t = Touchscreen.current; Answer = Decline = Pause = Any = false;
            if (t != null) foreach (var q in t.touches) if (q.press.wasPressedThisFrame) { Now = Dev.Touch; Any = true; }
            if (g != null && (g.leftStick.ReadValue().magnitude > .4f || g.rightStick.ReadValue().magnitude > .4f || g.leftTrigger.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame || g.dpad.ReadValue().magnitude > .5f)) { Now = Dev.Pad; Any = true; }
            if (k != null && k.anyKey.wasPressedThisFrame || m != null && (m.leftButton.wasPressedThisFrame && Now != Dev.Touch || m.rightButton.wasPressedThisFrame)) { Now = Dev.Mouse; Any = true; } else if (m != null && Now == Dev.Pad && m.delta.ReadValue().sqrMagnitude > 900) Now = Dev.Mouse;
            if (k != null) { Pause |= k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame; } if (g != null) Pause |= g.startButton.wasPressedThisFrame; if (Thumbs.PauseHit) { Pause = true; Thumbs.PauseHit = false; }
            if (!play) { I.Move = Vector2.zero; I.Extend = I.Shuffle = 0; I.Jump = I.Heave = I.Peek = false; return; }
            var mv = Vector2.zero; var look = Vector2.zero; float ext = 0, shuf = 0; bool trk = Track; bool jump = false, heave = false, peek = false, l = false, r = false, back = false;
            if (k != null) { var ar = new Vector2((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0), (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0)); mv.x += (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0); mv.y += (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0); if (!trk) mv += ar; else { arrows = new Vector2(ar.x == 0 ? 0 : Mathf.MoveTowards(arrows.x, ar.x, dt * 3.2f), ar.y == 0 ? 0 : Mathf.MoveTowards(arrows.y, ar.y, dt * 3.2f)); look += arrows * (115 * P.Sens * dt); } ext += (k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0); shuf += (k.rKey.isPressed ? 1 : 0) - (k.fKey.isPressed ? 1 : 0); jump |= k.spaceKey.isPressed; heave |= k.leftShiftKey.isPressed; peek |= k.leftAltKey.isPressed || k.cKey.isPressed; Answer |= k.tKey.wasPressedThisFrame; Decline |= k.gKey.wasPressedThisFrame; back |= k.backspaceKey.isPressed; l |= k.jKey.isPressed || k.zKey.isPressed; r |= k.kKey.isPressed || k.xKey.isPressed; }
            if (m != null && Now != Dev.Touch) { var d = m.delta.ReadValue(); if (Cursor.lockState == CursorLockMode.Locked) { d = Vector2.ClampMagnitude(d, 260); look += d * ((trk ? .12f : .085f) * P.Sens); l |= m.leftButton.isPressed; r |= m.rightButton.isPressed; peek |= m.middleButton.isPressed; float s = m.scroll.ReadValue().y; if (s != 0 && !trk) scroll = Mathf.Clamp(scroll + Mathf.Sign(s) * .16f, -.5f, .5f); } }
            if (scroll != 0) { shuf += Mathf.Sign(scroll); scroll = Mathf.MoveTowards(scroll, 0, dt); }
            if (g != null) { mv += g.leftStick.ReadValue(); var s = g.rightStick.ReadValue(); float q = s.magnitude; if (q > .08f) look += s / q * Mathf.Pow(Mathf.InverseLerp(.08f, 1, q), 1.7f) * (190 * P.Sens * dt); l |= g.leftTrigger.isPressed; r |= g.rightTrigger.isPressed; ext += (g.rightShoulder.isPressed ? 1 : 0) - (g.leftShoulder.isPressed ? 1 : 0); shuf += (g.dpad.up.isPressed ? 1 : 0) - (g.dpad.down.isPressed ? 1 : 0); jump |= g.buttonSouth.isPressed; heave |= g.buttonWest.isPressed || g.leftStickButton.isPressed; peek |= g.buttonNorth.isPressed; Answer |= g.dpad.right.wasPressedThisFrame; Decline |= g.dpad.left.wasPressedThisFrame; back |= g.selectButton.isPressed; }
            if (trk && Now == Dev.Mouse)
            {
                bool click = m != null && Cursor.lockState == CursorLockMode.Locked && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame); if (click) togL = togR = !(togL && togR);
                if (k != null) { if (k.zKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame) togL = !togL; if (k.xKey.wasPressedThisFrame || k.kKey.wasPressedThisFrame) togR = !togR; } l = togL; r = togR;
            }
            else if (P.Toggle) { bool dl = m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked || k != null && (k.jKey.wasPressedThisFrame || k.zKey.wasPressedThisFrame) || g != null && g.leftTrigger.wasPressedThisFrame, dr = m != null && m.rightButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked || k != null && (k.kKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame) || g != null && g.rightTrigger.wasPressedThisFrame; if (dl) togL = !togL; if (dr) togR = !togR; l = togL; r = togR; }
            if (Now == Dev.Touch) { Thumbs.Frame(t); mv += Thumbs.Move; look += Thumbs.Look * (P.Sens * .17f); l |= Thumbs.L; r |= Thumbs.R; jump |= Thumbs.Jump; heave |= Thumbs.Heave; ext += Thumbs.Extend; shuf += Thumbs.Shuffle; Answer |= Thumbs.Answer; Decline |= Thumbs.Decline; peek |= Thumbs.Peek; Thumbs.Answer = Thumbs.Decline = false; }
            if (l) keepL = false; if (r) keepR = false; if (jump) keepL = keepR = false; l |= keepL; r |= keepR;
            I.Move = Vector2.ClampMagnitude(mv, 1); I.Extend = Mathf.Clamp(ext, -1, 1); I.Shuffle = Mathf.Clamp(shuf, -1, 1); I.Jump = jump; I.Heave = heave; I.Peek = peek; I.Left = l; I.Right = r; I.Yaw += look.x; I.Pitch = Mathf.Clamp(I.Pitch + look.y * (P.Invert ? -1 : 1), -78, 74); BackHeld = back || Thumbs.Back ? BackHeld + dt : 0; LookRate = look / Mathf.Max(dt, .001f);
        }
    }
    /// <summary>The touch controls: where they are, who is touching them. The HUD draws them from this.</summary>
    public class Thumbs
    {
        /// <summary>The size of the picture when a test draws one without a screen.</summary>
        public static Vector2Int Test; static float Wide => Test.x > 0 ? Test.x : Screen.width; static float High => Test.x > 0 ? Test.y : Screen.height;
        public class Spot { public string Id; public Vector2 At; public float R; public bool Down, Hide; public int Finger = -1; }
        public readonly Spot[] Spots = { new() { Id = "L" }, new() { Id = "R" }, new() { Id = "jump" }, new() { Id = "heave" }, new() { Id = "out" }, new() { Id = "in" }, new() { Id = "up" }, new() { Id = "down" }, new() { Id = "pause" }, new() { Id = "peek" }, new() { Id = "back", Hide = true } };
        public Vector2 Move, Look, Stick, Nub; public bool L, R, Jump, Heave, PauseHit, Answer, Decline, Peek, Back; public float Extend, Shuffle; int stick = -1, look = -1; public bool Moving => stick >= 0;
        /// <summary>Sizes come from the short side of the screen; positions from the corners, inside the notch.</summary>
        public void Layout()
        {
            float h = Mathf.Min(High, Wide * .62f), u = h / 100; var s = Test.x > 0 ? new Rect(0, 0, Test.x, Test.y) : Screen.safeArea; Vector2 br = new(s.xMax, s.yMin), bl = new(s.xMin, s.yMin); void P(int i, Vector2 at, float r) { Spots[i].At = at; Spots[i].R = r * u; }
            P(0, br + new Vector2(-46, 17) * u, 11.5f); P(1, br + new Vector2(-19, 17) * u, 11.5f); P(2, br + new Vector2(-11, 41) * u, 8); P(3, bl + new Vector2(13, 47) * u, 7.5f); P(4, br + new Vector2(-29, 41) * u, 7); P(5, br + new Vector2(-45, 41) * u, 7); P(6, br + new Vector2(-29, 57) * u, 6); P(7, br + new Vector2(-43, 57) * u, 6); P(8, new Vector2(s.xMax - 9 * u, s.yMax - 9 * u), 6); P(9, br + new Vector2(-11, 58) * u, 6); P(10, bl + new Vector2(33, 52) * u, 7.5f); Stick = bl + new Vector2(23, 23) * u; StickR = 15 * u;
        }
        public float StickR;
        public void Frame(Touchscreen t)
        {
            Layout(); Look = Vector2.zero; if (t == null) { Nub = Stick; return; } foreach (var s in Spots) s.Down = false; bool st = false, lk = false;
            foreach (var q in t.touches)
            {
                int id = q.touchId.ReadValue(); bool on = q.press.isPressed; if (id == 0 || !on && !q.press.wasReleasedThisFrame) continue; var p = q.position.ReadValue();
                if (q.press.wasPressedThisFrame) { Spot hit = null; float best = 1.18f; foreach (var s in Spots) { if (s.Hide) continue; float d = (p - s.At).magnitude / s.R; if (d < best) { best = d; hit = s; } } if (hit != null) { hit.Finger = id; if (hit.Id == "L") L = !L; if (hit.Id == "R") R = !R; if (hit.Id == "pause") PauseHit = true; } else if (p.x < Wide * .42f && stick < 0) { stick = id; Nub = p; } else if (look < 0) look = id; }
                if (!on) { foreach (var s in Spots) if (s.Finger == id) s.Finger = -1; if (stick == id) stick = -1; if (look == id) look = -1; continue; }
                foreach (var s in Spots) if (s.Finger == id) s.Down = true; if (id == stick) { st = true; Nub = p; } if (id == look || Array(Spots, id)) { lk = true; Look += q.delta.ReadValue() * (1080f / Mathf.Max(1, High)); }
            }
            if (!st) { stick = -1; Move = Vector2.zero; Nub = Stick; } else { var d = Nub - Stick; float m = d.magnitude / StickR; Move = m < .12f ? Vector2.zero : d.normalized * Mathf.Clamp01(m); if (m > 1) Nub = Stick + d.normalized * StickR; } if (!lk) look = -1; bool D(int i) => Spots[i].Down; Jump = D(2); Heave = D(3); Extend = (D(4) ? 1 : 0) - (D(5) ? 1 : 0); Shuffle = (D(6) ? 1 : 0) - (D(7) ? 1 : 0); Peek = D(9); Back = D(10) && !Spots[10].Hide;
        }
        /// <summary>A thumb that is holding a hand button can still turn the head by sliding.</summary>
        static bool Array(Spot[] s, int id) { foreach (var q in s) if (q.Finger == id && q.Id is "L" or "R" && q.Finger == id) return true; return false; }
    }
}
