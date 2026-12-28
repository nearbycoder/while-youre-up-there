using System;
using UnityEngine;

namespace WYUT
{
    /// <summary>Settings. Kept apart from the climb, so that starting again does not turn the music back on.</summary>
    [Serializable]
    public class Prefs
    {
        public float Music = .7f, Sfx = .9f, Voice = 1, Sens = 1, Fov = 64, Shake = 1, TextSize = 1; public bool Invert, Toggle, Subs = true, Timer, Hints = true, LadderMark = true, Phone = true; public int Quality = -1;
        /// <summary>What steers on a computer: 0 nobody has asked yet, 1 a mouse, 2 a trackpad.</summary>
        public int Pointer;
        // streamer mode
        public string Twitch = "", YtKey = "", YtVideo = ""; public bool Stream; public float Cool = 45; public bool[] Allow = { true, true, true, true, true, true, true, true }; public bool Votes;
        static Prefs it; public static Prefs I { get { if (it == null) { it = new Prefs(); try { var s = PlayerPrefs.GetString("prefs", ""); if (s != "") JsonUtility.FromJsonOverwrite(s, it); } catch { } if (it.Allow == null || it.Allow.Length != 8) it.Allow = new[] { true, true, true, true, true, true, true, true }; } return it; } }
        public void Save() { PlayerPrefs.SetString("prefs", JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
    }
}
