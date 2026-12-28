(function () {
  "use strict";
  var $ = function (s, e) { return (e || document).querySelector(s); }, $$ = function (s) { return [].slice.call(document.querySelectorAll(s)); };
  var c = $("#climb"), root = document.documentElement, body = document.body, man = $("#man b"), up = $("#man .up"), still = matchMedia("(prefers-reduced-motion: reduce)");
  c.focus({ preventScroll: true });

  // how high you are: each part of the page knows its height on the mountain, and between two parts it is somewhere in between
  var parts = $$("[data-y]"), last = 0, vel = 0, lastT = 0, falling = false;
  function height() {
    var line = c.clientHeight * .62, a = null, b = null;
    for (var i = 0; i < parts.length; i++) { var r = parts[i].getBoundingClientRect(), m = (r.top + r.bottom) / 2, y = +parts[i].dataset.y; if (m >= line) { if (!a || m < a[0]) a = [m, y]; } else if (!b || m > b[0]) b = [m, y]; }
    if (!a) return b[1]; if (!b) return a[1]; return a[1] + (b[1] - a[1]) * (a[0] - line) / (a[0] - b[0]);
  }
  function look() {
    var s = -c.scrollTop, now = performance.now(); vel = (s - last) / Math.max(8, now - lastT); lastT = now; last = s;
    root.style.setProperty("--climb", s % 58 + "px"); up.style.transform = "scaleX(" + (Math.floor(s / 58) % 2 ? -1 : 1) + ")"; man.textContent = Math.round(height()) + " m";
    if (!falling) body.classList.toggle("falling", vel < -5 && !still.matches);
  }
  var due = false; c.addEventListener("scroll", function () { if (!due) { due = true; requestAnimationFrame(function () { due = false; look(); }); } }, { passive: true });
  setInterval(function () { if (!falling && performance.now() - lastT > 140) body.classList.remove("falling"); }, 120);
  addEventListener("resize", look); look();

  // everybody scrolls down first
  var wrong = $(".wrong"), dad = 0;
  function no() { if (c.scrollTop < -4 || performance.now() < dad) return; dad = performance.now() + 700; wrong.classList.remove("no"); void wrong.offsetWidth; wrong.classList.add("no"); }
  c.addEventListener("wheel", function (e) { if (e.deltaY > 0) no(); }, { passive: true });
  addEventListener("keydown", function (e) { if (/^(ArrowDown|PageDown|End| )$/.test(e.key) && !/BUTTON|A|SUMMARY|VIDEO/.test(e.target.tagName)) no(); });

  // links inside the page climb there
  $$('a[href^="#"]').forEach(function (a) { a.addEventListener("click", function (e) { var t = $(a.getAttribute("href")); if (!t) return; e.preventDefault(); t.scrollIntoView({ behavior: still.matches ? "auto" : "smooth", block: t.offsetHeight > innerHeight ? "start" : "center" }); }); });

  // short films run only while you can see them
  var seen = new IntersectionObserver(function (es) { es.forEach(function (e) { var v = e.target; if (e.isIntersecting) { if (!v.src) v.src = v.dataset.src; if (!still.matches) { var p = v.play(); if (p) p.catch(function () { }); } } else if (v.src) v.pause(); }); }, { root: c, rootMargin: "12% 0px" });
  $$("video[data-src]").forEach(function (v) { seen.observe(v); if (still.matches) v.controls = true; });

  var film = $(".screen video"), play = $("#play"); film.controls = false; play.addEventListener("click", function () { film.play(); });
  film.addEventListener("play", function () { film.controls = true; play.hidden = true; film.focus(); }); film.addEventListener("ended", function () { film.controls = false; play.hidden = false; film.load(); });

  // the download for this machine stands out
  var ua = navigator.userAgent, os = /Android/.test(ua) ? "android" : /iPhone|iPad|iPod/.test(ua) || /Mac/.test(ua) && navigator.maxTouchPoints > 1 ? "ios" : /Mac/.test(ua) ? "mac" : /Win/.test(ua) ? "windows" : /Linux|X11/.test(ua) && !/CrOS/.test(ua) ? "linux" : "", li = os && $('li[data-os="' + os + '"]');
  if (li) { li.classList.add("yours"); if (os !== "ios") $("#mine").textContent = "Get it for " + $("b", li).textContent; }

  // the bulb
  function hear(f) { try { var a = new Audio("media/" + f + ".m4a"); a.volume = .8; var p = a.play(); if (p) p.catch(function () { }); } catch (e) { } }
  var sw = $("#switch"); sw.addEventListener("click", function () { if (body.classList.contains("lit")) return; body.classList.add("lit"); sw.setAttribute("aria-pressed", "true"); hear("bulb"); });
  // and the way back: the whole page, at the speed of a man without a ladder
  $("#down").addEventListener("click", function () {
    var t = $("#download"), goal = c.scrollTop + t.getBoundingClientRect().top - Math.max(0, (innerHeight - t.offsetHeight) / 2); hear("fall");
    if (still.matches) { c.scrollTop = goal; return; }
    var from = c.scrollTop, t0 = performance.now(); falling = true; body.classList.add("falling");
    (function step(now) { var k = Math.min(1, Math.max(0, (now - t0) / 2550)); c.scrollTop = from + (goal - from) * k * k; if (k < 1) return requestAnimationFrame(step); falling = false; body.classList.remove("falling"); body.classList.add("thud"); setTimeout(function () { body.classList.remove("thud"); }, 520); })(t0);
  });
})();
