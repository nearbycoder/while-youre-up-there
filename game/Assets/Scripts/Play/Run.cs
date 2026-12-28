using System;
using UnityEngine;

namespace WYUT
{
    /// <summary>One attempt at the lightbulb: everything that has to be the same when you come back tomorrow, including how fast you were falling.</summary>
    [Serializable]
    public class Run
    {
        [Serializable] public struct Body { public Vector3 P, V, W; public Quaternion Q; }
        [Serializable] public struct Grip { public int Kind, Sec; public float Y, X; public Vector3 At; }
        /// <summary>0 going up, 1 the old bulb is out, 2 wrong one tried, 3 right one in hand, 4 lit and on the way back, 5 done.</summary>
        public int Stage; public bool Supervised; public double Clock; public float Time; public float Best = 2; public int BestRegion; public Body Dad, Lad; public float Ext, Yaw, Pitch; public bool Down; public Grip L, R; public Body[] Things; public double Fired = -99;
        // for the certificate
        public int Falls, LadderFalls, Calls, Declined, Jumps, Violations, Zaps, Returns, Swims; public float Longest, LadderLongest, Climbed, TopTime; public float[] Splits = new float[9]; public int Point; public int Told; public int Side = -1;
        const string Key = "run"; public static bool Exists => PlayerPrefs.HasKey(Key); public static void Forget() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
        public static Run Load() { try { var r = JsonUtility.FromJson<Run>(PlayerPrefs.GetString(Key)); return r != null && r.Lad.Q.w * r.Lad.Q.w + r.Lad.Q.x * r.Lad.Q.x + r.Lad.Q.y * r.Lad.Q.y + r.Lad.Q.z * r.Lad.Q.z > .5f && !float.IsNaN(r.Dad.P.x) ? r : null; } catch { return null; } }
        public static float BestTime { get => PlayerPrefs.GetFloat("best", 0); set => PlayerPrefs.SetFloat("best", value); }

        static Body Take(Rigidbody b) => new() { P = b.position, Q = b.rotation, V = b.linearVelocity, W = b.angularVelocity };
        static void Give(Rigidbody b, in Body s) { b.transform.SetPositionAndRotation(s.P, s.Q); b.position = s.P; b.rotation = s.Q; b.linearVelocity = s.V; b.angularVelocity = s.W; }
        public void Store(Sim s, World w)
        {
            Clock = s.Time; Dad = Take(s.Dad.Rb); Lad = Take(s.Lad.Rb); Ext = s.Lad.Ext; Yaw = s.Dad.In.Yaw; Pitch = s.Dad.In.Pitch; Down = s.Dad.Down; Fired = w.Fired; Grip G(Hand h) => new() { Kind = (int)h.Kind, Sec = h.Sec, Y = h.Y, X = h.X, At = h.On ? h.World(s.Lad) : default }; L = G(s.Dad.L); R = G(s.Dad.R); Things = new Body[w.Things.Count]; for (int i = 0; i < Things.Length; i++) Things[i] = Take(w.Things[i].Rb); PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save();
        }
        public void Restore(Sim s, World w)
        {
            s.Time = Clock; w.Fired = Fired; s.Lad.SetExt(Ext, true); s.Dad.Teleport(Dad.P, Yaw); s.Lad.Teleport(Lad.P, Lad.Q); foreach (var m in w.Movers) m.Jump(Clock); if (Things != null && Things.Length == w.Things.Count) for (int i = 0; i < Things.Length; i++) { World.Put(w.Things[i], Things[i].P, Things[i].Q); Give(w.Things[i].Rb, Things[i]); }
            Physics.SyncTransforms(); Give(s.Lad.Rb, Lad); s.Dad.In = new Inp { Yaw = Yaw, Pitch = Pitch, Left = L.Kind > 0, Right = R.Kind > 0 }; s.Dad.Rb.linearVelocity = Dad.V; if (Down) s.Dad.Fallen(Dad.Q, Dad.W); void H(Hand h, Grip g) { if (g.Kind == 1) s.Dad.Grab(h, g.Sec, g.Y, g.X); } H(s.Dad.L, L); H(s.Dad.R, R);
        }
        public string Clocked(float t) => t < 3600 ? $"{(int)t / 60}:{(int)t % 60:00}.{(int)(t * 100) % 100:00}" : $"{(int)t / 3600}:{(int)t / 60 % 60:00}:{(int)t % 60:00}";
    }
}
