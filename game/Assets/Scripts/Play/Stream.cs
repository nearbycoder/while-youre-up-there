using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace WYUT
{
    /// <summary>
    /// Streamer mode. Reads chat (Twitch without logging in, YouTube with your own key) and lets it do eight things to you, each with a cooldown, each with
    /// a switch. It only ever reads. F1 to F8 do the same things for somebody sitting next to you.
    /// </summary>
    public class Stream
    {
        public class Act { public string Cmd, Name, What; public float Ready, Till, Len; public Act(string c, string n, string w, float len) { Cmd = c; Name = n; What = w; Len = len; } public bool On => Till > Time.time; }
        public readonly Act[] Acts = { new("!wind", "Leaf Blower", "a gust from behind", 3), new("!hoa", "HOA Complaint", "Gary comes to have a look", 26), new("!butter", "Butterfingers", "hands slip more easily", 14), new("!rush", "Rush Hour", "twice the traffic", 45), new("!call", "Incoming Call", "it is your wife", 6), new("!cheer", "Encouragement", "a crowd. They say nothing", 40), new("!dad", "Dad Strength", "lifts with his back", 20), new("!osha", "OSHA Inspection", "somebody writes it all down", 70) };
        readonly Game G; public string State = "off"; public Action<string, string> Did; float blowT; Vector3 blow; readonly Queue<(string who, string text)> inbox = new(); string joined = ""; float retry; readonly object gate = new();
        public Stream(Game g) { G = g; }
        public Vector3 Wind => blowT > 0 ? blow * Mathf.Sin(Mathf.Clamp01(blowT / 3) * Mathf.PI) : Vector3.zero; public float Blowing => blowT > 0 ? 1 : 0;
        public bool Try(int i, string who)
        {
            var a = Acts[i]; if (!Prefs.I.Allow[i] || Time.time < a.Ready || G.Now != Game.Mode.Play || G.R.Stage is > 0 and < 4) return false; a.Ready = Time.time + Mathf.Max(a.Len, Prefs.I.Cool); a.Till = Time.time + a.Len; Did?.Invoke(who, a.Name); G.Snd.Flat("tink1", .8f, 1.4f); var d = G.S.Dad;
            switch (i) { case 0: blowT = 3; blow = Quaternion.Euler(0, d.Yaw + UnityEngine.Random.Range(-50, 50), 0) * Vector3.forward * 14; break; case 1: G.Folk.Hoa(); break; case 4: G.Folk.Ring(); break; case 5: G.Folk.Crowd(a.Len); break; case 7: G.Folk.Osha(a.Len); break; } return true;
        }
        public void Frame(float dt)
        {
            blowT -= dt; if (blowT > 0) G.Fx.Leaves(G.S.Dad.Pos + Vector3.up - blow * .15f, blow, 1); var d = G.S.Dad; d.GripScale = Acts[2].On ? .5f : 1; d.Strength = Acts[6].On ? 1.6f : 1; G.W.Rush = Acts[3].On; if (!Prefs.I.Stream) { if (joined != "") Leave(); return; }
            var k = UnityEngine.InputSystem.Keyboard.current; if (k != null) for (int i = 0; i < 8; i++) if (k[UnityEngine.InputSystem.Key.F1 + i].wasPressedThisFrame) Try(i, "The couch");
            string ch = Clean(Prefs.I.Twitch); if (ch != joined && (retry -= dt) <= 0) { Leave(); if (ch != "") Join(ch); } Pump(); lock (gate) while (inbox.Count > 0) { var (who, text) = inbox.Dequeue(); text = text.Trim().ToLowerInvariant(); for (int i = 0; i < 8; i++) if (text == Acts[i].Cmd || text.StartsWith(Acts[i].Cmd + " ")) { Try(i, who); break; } } Tube(dt);
        }
        static string Clean(string s) { s = (s ?? "").Trim().ToLowerInvariant(); int i = s.LastIndexOf('/'); if (i >= 0) s = s[(i + 1)..]; var o = ""; foreach (char c in s) if (c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') o += c; return o.Length > 25 ? o[..25] : o; }
        void Heard(string raw)
        {   // :name!name@name.tmi.twitch.tv PRIVMSG #channel :text
            foreach (var l in raw.Split('\n')) { var s = l.Trim('\r', ' '); if (s.StartsWith("PING")) { Send("PONG :tmi.twitch.tv"); continue; } if (s.Contains(" 366 ")) State = "listening to #" + joined; int p = s.IndexOf(" PRIVMSG #", StringComparison.Ordinal); if (p < 0 || s[0] != ':') continue; int b = s.IndexOf('!'); int c = s.IndexOf(" :", p, StringComparison.Ordinal); if (b < 1 || c < 0) continue; var who = Name(s[1..b]); var tx = s[(c + 2)..]; Lines++; lock (gate) if (inbox.Count < 200) inbox.Enqueue((who, tx.Length > 60 ? tx[..60] : tx)); }
        }
        public int Lines; static string Name(string s) { var o = ""; foreach (char c in s) if (char.IsLetterOrDigit(c) || c == '_' || c == ' ') o += c; return o.Length > 24 ? o[..24] : o; }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ChatOpen(string channel); [DllImport("__Internal")] static extern void ChatClose(); [DllImport("__Internal")] static extern void ChatSend(string s); [DllImport("__Internal")] static extern string ChatRead();
        void Join(string ch) { joined = ch; retry = 8; State = "connecting"; ChatOpen(ch); } void Leave() { if (joined != "") ChatClose(); joined = ""; State = "off"; } void Send(string s) => ChatSend(s); void Pump() { if (joined == "") return; var s = ChatRead(); if (string.IsNullOrEmpty(s)) return; if (s == "\u0001") { joined = ""; State = "lost the connection, trying again"; retry = 8; } else Heard(s); }
#else
        ClientWebSocket ws; CancellationTokenSource stop; volatile bool lost;
        void Join(string ch) { joined = ch; retry = 8; State = "connecting"; lost = false; stop = new CancellationTokenSource(); ws = new ClientWebSocket(); _ = Listen(ws, ch, stop.Token); }
        async Task Listen(ClientWebSocket w, string ch, CancellationToken c)
        {
            try { await w.ConnectAsync(new Uri("wss://irc-ws.chat.twitch.tv:443"), c).ConfigureAwait(false); foreach (var s in new[] { "NICK justinfan" + new System.Random().Next(10000, 99999), "JOIN #" + ch }) await w.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(s + "\r\n")), WebSocketMessageType.Text, true, c).ConfigureAwait(false); var b = new byte[16384]; while (!c.IsCancellationRequested && w.State == WebSocketState.Open) { var r = await w.ReceiveAsync(new ArraySegment<byte>(b), c).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) break; Heard(Encoding.UTF8.GetString(b, 0, r.Count)); } } catch (Exception) { }
            if (!c.IsCancellationRequested) lost = true;
        }
        void Leave() { if (joined == "") return; try { stop?.Cancel(); ws?.Dispose(); } catch { } joined = ""; State = "off"; } void Send(string s) { try { ws?.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(s + "\r\n")), WebSocketMessageType.Text, true, CancellationToken.None); } catch { } } void Pump() { if (lost) { lost = false; joined = ""; State = "lost the connection, trying again"; retry = 8; } }
#endif
        // ------------------------------------------------------------------ YouTube: needs the streamer's own API key, because Google wants one
        float ytWait; string ytChat = "", ytPage = "", ytFor = ""; UnityEngine.Networking.UnityWebRequest req; public string YtState = "";
        [Serializable] class YtA { public It[] items = null; public string nextPageToken = ""; public int pollingIntervalMillis = 0; [Serializable] public class It { public Live liveStreamingDetails = null; public Sn snippet = null; public Au authorDetails = null; } [Serializable] public class Live { public string activeLiveChatId = ""; } [Serializable] public class Sn { public string displayMessage = ""; } [Serializable] public class Au { public string displayName = ""; } }
        void Tube(float dt)
        {
            var P = Prefs.I; string key = P.YtKey.Trim(), vid = P.YtVideo.Trim(); int e = vid.LastIndexOfAny(new[] { '=', '/' }); if (e >= 0) vid = vid[(e + 1)..]; if (key == "" || vid == "") { YtState = ""; return; } if (vid + key != ytFor) { ytFor = vid + key; ytChat = ytPage = ""; ytWait = 0; req?.Dispose(); req = null; }
            if (req != null) { if (!req.isDone) return; bool first = ytPage == "" && ytChat != ""; if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) { YtState = "YouTube said no (" + req.responseCode + ")"; ytWait = 30; } else try { var a = JsonUtility.FromJson<YtA>(req.downloadHandler.text); if (ytChat == "") { ytChat = a.items != null && a.items.Length > 0 && a.items[0].liveStreamingDetails != null ? a.items[0].liveStreamingDetails.activeLiveChatId ?? "" : ""; YtState = ytChat == "" ? "that video has no live chat" : "listening to YouTube"; ytWait = ytChat == "" ? 30 : 0; } else { ytPage = a.nextPageToken ?? ""; ytWait = Mathf.Max(5, a.pollingIntervalMillis / 1000f); if (!first && a.items != null) foreach (var i in a.items) if (i.snippet != null) lock (gate) inbox.Enqueue((Name(i.authorDetails?.displayName ?? "Somebody"), i.snippet.displayMessage ?? "")); } } catch { ytWait = 30; } req.Dispose(); req = null; return; }
            if ((ytWait -= dt) > 0) return; string E(string s) => UnityEngine.Networking.UnityWebRequest.EscapeURL(s); req = UnityEngine.Networking.UnityWebRequest.Get(ytChat == "" ? $"https://www.googleapis.com/youtube/v3/videos?part=liveStreamingDetails&id={E(vid)}&key={E(key)}" : $"https://www.googleapis.com/youtube/v3/liveChat/messages?part=snippet,authorDetails&maxResults=200&liveChatId={E(ytChat)}&pageToken={E(ytPage)}&key={E(key)}"); req.SendWebRequest();
        }
        public void Close() => Leave();
    }
}
