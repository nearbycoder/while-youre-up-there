using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>Everything you hear. The ladder comes first, then the wind, then people, and the music only when it has something to add.</summary>
    public class Sound
    {
        readonly Dictionary<string, AudioClip> clips = new(); readonly List<AudioSource> pool = new(); readonly Transform root; readonly AudioSource wind, scrape, ext, charge, blower, slide, ring, voice, phoneVoice, music, music2; readonly Dictionary<string, AudioSource> amb = new(); readonly List<(AudioSource a, Mover m, float far)> movers = new(); readonly System.Random rng = new(3); float lastClang, musicRest = 6, musicGoal; string song = "", nextSong = ""; public bool Duck; float duck = 1; readonly Dictionary<string, float> last = new(); public static bool Mute;
        static readonly string[] Regs = { "suburb", "city", "site", "fair", "port", "castle", "alps", "tower", "tower" }, Songs = { "suburb", "city", "city", "fair", "port", "castle", "alps", "tower", "tower" };
        public Sound(Transform r)
        {
            root = new GameObject("Sound").transform; root.SetParent(r, false); foreach (var c in Resources.LoadAll<AudioClip>("Sfx")) clips[c.name] = c; for (int i = 0; i < 22; i++) pool.Add(Make("s" + i, null, false, 1)); wind = Make("wind", "wind", true, 0); scrape = Make("scrape", "scrape", true, 1); ext = Make("ext", "slide_out", true, 1); charge = Make("charge", "charge", false, 0); blower = Make("blower", "leafblower", true, 0); slide = Make("slide", "avalanche", true, 1); slide.maxDistance = 160; ring = Make("ring", "phone", false, 0); voice = Make("voice", null, false, 1); voice.minDistance = 6; voice.maxDistance = 90; phoneVoice = Make("phone voice", null, false, 0); music = Make("music", null, false, 0); music2 = Make("music2", null, false, 0); music.priority = 0; foreach (var n in new[] { "suburb", "city", "site", "fair", "port", "castle", "alps", "tower" }) amb[n] = Make("amb " + n, "amb_" + n, true, 0);
        }
        AudioSource Make(string n, string clip, bool loop, float space) { var g = new GameObject(n); g.transform.SetParent(root, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = loop; a.spatialBlend = space; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 3; a.maxDistance = 75; a.dopplerLevel = 0; if (clip != null && clips.TryGetValue(clip, out var c)) a.clip = c; return a; }
        public void Loop(string clip, Mover m, float vol, float far) { var a = Make("loop " + clip, clip, true, 1); a.maxDistance = far; a.volume = 0; movers.Add((a, m, vol)); }
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        public void Play(string n, Vector3 p, float vol = 1, float pitch = 1, float gap = .04f, float space = 1) { if (!clips.TryGetValue(n, out var c)) return; float t = Time.unscaledTime; if (last.TryGetValue(n, out float w) && t - w < gap) return; last[n] = t; AudioSource best = null; foreach (var a in pool) if (!a.isPlaying) { best = a; break; } if (best == null) return; best.transform.position = p; best.clip = c; best.volume = Mathf.Clamp01(vol * Prefs.I.Sfx); best.pitch = pitch * R(.95f, 1.05f); best.spatialBlend = space; best.Play(); }
        public void Flat(string n, float vol = 1, float pitch = 1) => Play(n, Vector3.zero, vol, pitch, .02f, 0);
        /// <summary>The ladder met something. Hard hits ring, soft ones tick, and what it hit colours the note.</summary>
        public void Clang(Vector3 p, float imp, float slip, string feel)
        {
            float t = Time.unscaledTime; if (imp < 1.2f) return; float loud = Mathf.Clamp01(Mathf.Log10(imp + 1) / 1.9f); if (t - lastClang < .05f + (loud < .5f ? .05f : 0)) return; lastClang = t; bool soft = feel is "grass" or "snow"; string n = soft ? imp > 14 ? "clang1" : "tink2" : imp > 34 ? rng.Next(2) == 0 ? "clang1" : "clang3" : imp > 11 ? feel == "metal" ? "clang3" : "clang2" : imp > 4 ? rng.Next(2) == 0 ? "tink1" : "tink2" : "tink1"; Play(n, p, loud * (soft ? .45f : 1), R(.9f, 1.08f) * (soft ? .8f : 1)); if (imp > 18) Play("rattle", p, loud * .6f, R(.9f, 1.1f), .3f);
        }
        float scrapeV, extV; public void Scraping(Vector3 p, float v) { scrape.transform.position = p; scrapeV = Mathf.Max(scrapeV, v); } public void Extending(Vector3 p) { ext.transform.position = p; extV = 1; }
        public void Ring(bool on) { if (on && !ring.isPlaying) { ring.volume = .8f * Prefs.I.Sfx; ring.Play(); } else if (!on && ring.isPlaying) ring.Stop(); }
        public bool Talking => voice.isPlaying || phoneVoice.isPlaying;
        public float Say(string id, Vector3? at) { var c = Resources.Load<AudioClip>("Voice/" + id); if (!c) return 2; var a = at == null ? phoneVoice : voice; a.clip = c; a.volume = Prefs.I.Voice; if (at != null) a.transform.position = at.Value; a.Play(); return c.length; }
        public void Hold(bool on) { AudioListener.pause = on; music.ignoreListenerPause = true; foreach (var a in pool) a.ignoreListenerPause = false; }
        public void Hush() { voice.Stop(); phoneVoice.Stop(); }
        public void VoiceAt(Vector3 p) => voice.transform.position = p;
        /// <summary>Asks for a song. It comes in when the last one has faded.</summary>
        public void Music(string n, bool now = false) { if (nextSong == n && !now || song == n && music.isPlaying) return; nextSong = n; if (now) musicRest = 0; }
        public void NoMusic() { nextSong = ""; song = ""; musicGoal = 0; }
        public bool Song(string n) => song == n && music.isPlaying; public float SongTime => music.isPlaying ? music.time : 0;
        void Run(AudioSource a, float vol, float pitch = 1) { a.volume = Mathf.Lerp(a.volume, vol, .12f); a.pitch = pitch; if (vol > .01f && !a.isPlaying && a.clip) a.Play(); else if (vol <= .01f && a.volume < .012f && a.isPlaying) a.Stop(); }
        public void Frame(Vector3 ear, Vector3 dad, Vector3 v, float dt, bool play, float blow, Vector3? avalanche, float chargeK, bool title)
        {
            float S = Prefs.I.Sfx; duck = Mathf.MoveTowards(duck, Talking ? .5f : 1, dt * 2); AudioListener.volume = Mute ? 0 : 1; float sp = Mathf.Clamp01((v.magnitude - 6) / 26); Run(wind, play ? sp * sp * .9f * S : 0, .8f + sp * .7f); Run(scrape, Mathf.Clamp01(scrapeV) * .5f * S, .85f + Mathf.Clamp01(scrapeV) * .3f); scrapeV = Mathf.MoveTowards(scrapeV, 0, dt * 6); Run(ext, extV * .6f * S, 1.1f); extV = Mathf.MoveTowards(extV, 0, dt * 8); Run(blower, blow * .55f * S); if (avalanche is Vector3 q) slide.transform.position = q; Run(slide, avalanche != null ? S : 0);
            if (chargeK > 0 && !charge.isPlaying && charge.clip) { charge.volume = .7f * S; charge.Play(); }
            int reg = World.RegionAt(dad); float edge = 9; for (int i = 0; i < 8; i++) { var a = amb[Regs[i]]; float y0 = World.Floors[i], y1 = i < 7 ? World.Floors[i + 1] : 999; float g = Mathf.Clamp01(1 - Mathf.Max(y0 - dad.y, dad.y - y1, 0) / edge); Run(a, g * .75f * S * (.6f + .4f * duck)); }
            foreach (var (a, m, vol) in movers) { a.transform.position = m.P1; float d = (m.P1 - ear).magnitude; Run(a, d < a.maxDistance ? vol * S : 0); }
            // music: one piece when you get somewhere new, then a good long quiet
            float M = Prefs.I.Music * .62f * (.45f + .55f * duck); if (song != "" && music.isPlaying && nextSong != song) { musicGoal = 0; if (music.volume < .01f) { music.Stop(); song = ""; } } else musicGoal = M; music.volume = Mathf.MoveTowards(music.volume, musicGoal, dt * (musicGoal < music.volume ? .35f : .5f)); if (!music.isPlaying) { if (song != "") { song = ""; musicRest = title ? 2 : R(50, 110); } musicRest -= dt; if (musicRest <= 0 && nextSong != "") { var c = Resources.Load<AudioClip>("Music/" + nextSong); if (c) { song = nextSong; music.clip = c; music.volume = song is "win" or "credits" ? M : .02f; music.Play(); } else nextSong = ""; } }
        }
        public static string SongFor(int region) => Songs[Mathf.Clamp(region, 0, 8)];
    }
}
