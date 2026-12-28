// Twitch chat for the browser build. Reads only; no account, no token.
mergeInto(LibraryManager.library, {
  $chat: { ws: null, buf: '', dead: false },
  ChatOpen__deps: ['$chat'],
  ChatOpen: function (c) { var ch = UTF8ToString(c); try { if (chat.ws) chat.ws.close(); } catch (e) {} chat.buf = ''; chat.dead = false; var w = chat.ws = new WebSocket('wss://irc-ws.chat.twitch.tv:443'); w.onopen = function () { w.send('NICK justinfan' + Math.floor(10000 + Math.random() * 89999)); w.send('JOIN #' + ch); }; w.onmessage = function (e) { if (chat.ws === w && chat.buf.length < 200000) chat.buf += e.data + '\n'; }; w.onclose = w.onerror = function () { if (chat.ws === w) chat.dead = true; }; },
  ChatClose__deps: ['$chat'],
  ChatClose: function () { var w = chat.ws; chat.ws = null; chat.buf = ''; try { if (w) w.close(); } catch (e) {} },
  ChatSend__deps: ['$chat'],
  ChatSend: function (s) { try { if (chat.ws && chat.ws.readyState === 1) chat.ws.send(UTF8ToString(s)); } catch (e) {} },
  ChatRead__deps: ['$chat'],
  ChatRead: function () { var s = chat.buf; chat.buf = ''; if (!s && chat.dead) { chat.dead = false; s = '\u0001'; } var n = lengthBytesUTF8(s) + 1, p = _malloc(n); stringToUTF8(s, p, n); return p; }
});
