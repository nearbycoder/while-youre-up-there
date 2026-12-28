#!/usr/bin/env python3
"""Turns the game's display font into outlines the workshop can cut signs from: models/letters.py  (needs fontTools; writes models/letters.blood)"""
import os
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen
R = os.path.dirname(os.path.abspath(__file__)); f = TTFont(R + '/../game/Assets/Fonts/Display.ttf'); gs = f.getGlyphSet(); cm = f.getBestCmap(); cap = getattr(f['OS/2'], 'sCapHeight', 0) or 700
def flat(ch):
    pen = DecomposingRecordingPen(gs); gs[cm[ord(ch)]].draw(pen); out, cur, at = [], [], (0, 0)
    for op, a in pen.value:
        if op == 'moveTo': cur = [a[0]]; at = a[0]
        elif op == 'lineTo': cur.append(a[0]); at = a[0]
        elif op == 'qCurveTo':
            p = list(a); q = []
            for i in range(len(p) - 1): q.append((p[i], ((p[i][0] + p[i + 1][0]) / 2, (p[i][1] + p[i + 1][1]) / 2) if i < len(p) - 2 else p[i + 1]))
            for c, e in q:
                n = 4
                for k in range(1, n + 1): t = k / n; cur.append(tuple((1 - t) ** 2 * at[d] + 2 * t * (1 - t) * c[d] + t * t * e[d] for d in (0, 1)))
                at = e
        elif op == 'curveTo':
            for k in range(1, 7): t = k / 6; cur.append(tuple((1 - t) ** 3 * at[d] + 3 * t * (1 - t) ** 2 * a[0][d] + 3 * t * t * (1 - t) * a[1][d] + t ** 3 * a[2][d] for d in (0, 1)))
            at = a[2]
        elif op in ('closePath', 'endPath'):
            c = []
            for p in cur:
                if not c or abs(p[0] - c[-1][0]) + abs(p[1] - c[-1][1]) > 3: c.append(p)
            if abs(c[0][0] - c[-1][0]) + abs(c[0][1] - c[-1][1]) <= 3: c.pop()
            if len(c) > 2: out.append(c)
    return out
def thin(c, tol):
    # Douglas-Peucker round a ring, from its two furthest corners
    def cut(q):
        if len(q) < 3: return q
        (ax, ay), (bx, by) = q[0], q[-1]; L = ((bx - ax) ** 2 + (by - ay) ** 2) ** .5 or 1; d = [abs((bx - ax) * (ay - y) - (ax - x) * (by - ay)) / L for x, y in q[1:-1]]; m = max(range(len(d)), key=d.__getitem__)
        return [q[0], q[-1]] if d[m] < tol else cut(q[:m + 2])[:-1] + cut(q[m + 1:])
    j = max(range(len(c)), key=lambda i: (c[i][0] - c[0][0]) ** 2 + (c[i][1] - c[0][1]) ** 2)
    return cut(c[:j + 1])[:-1] + cut(c[j:] + c[:1])[:-1]
area = lambda c: sum(c[i - 1][0] * c[i][1] - c[i][0] * c[i - 1][1] for i in range(len(c))) / 2
def inside(p, c):
    r = False
    for i in range(len(c)):
        a, b = c[i - 1], c[i]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]: r = not r
    return r
P, C, G = [], [], []                                                  # points; contours: start, count, is a hole of the one before; glyphs: char, advance, first contour, count
for ch in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!?&'.,-#$/:%+":
    if ord(ch) not in cm: print('no', ch); continue
    cs = [q for q in (thin(c, cap * .009) for c in flat(ch)) if len(q) > 2]; cs.sort(key=lambda c: -abs(area(c))); outs = []
    for c in cs:
        for o in outs:
            if inside(c[0], o[0]): o.append(c); break
        else: outs.append([c])
    g0 = len(C)
    for o in outs:
        for k, c in enumerate(o):
            if (area(c) < 0) == (k == 0): c = c[::-1]
            C.append((len(P) // 2, len(c), int(k > 0)))
            for x, y in c: P += [x / cap, y / cap]
    G.append((ord(ch), gs[cm[ord(ch)]].width / cap, g0, len(C) - g0))
arr = lambda n, t, v: f'priv const {n}: [{t}; {len(v)}] = [' + ', '.join(v) + ']\n'
open(R + '/letters.blood', 'w').write('/// The display font as outlines, one cap height tall. Written by models/letters.py.\nnamespace bloodshot.wyut\n' + arr('LP', 'f32', [f'{v:.4f}' for v in P]) + arr('LC', 'u64', [str(v) for c in C for v in c]) + arr('LG', 'u64', [str(v) for g in G for v in (g[0], g[2], g[3])]) + arr('LW', 'f32', [f'{g[1]:.4f}' for g in G]) + '''
priv fn find(c: u64) -> Option<u64> { for i in 0..LW.len { if LG[i * 3] == c { return .Some(i) } }; .None }
pub fn text_width(s: str) -> f32 { let w = 0.0f32; for b in std.bytes.of_str(s) { match find(b.to_u64()) { .Some { value } => { w += LW[value] }, .None => { w += 0.34 } } }; w }
/// Words, cut out of a sheet: centred on x, standing on y = 0, h tall, front towards +Z.
pub fn text(s: str, h: f32, depth: f32, bevel: f32) -> bloodshot.Mesh3D {
    let m = mesh(); let x = -text_width(s) * 0.5
    for b in std.bytes.of_str(s) { match find(b.to_u64()) { .Some { value } => { put(mut m, glyph(value, h, depth, bevel), at(x * h, 0.0, 0.0)); x += LW[value] }, .None => { x += 0.34 } } }
    m
}
pub fn glyph(i: u64, h: f32, depth: f32, bevel: f32) -> bloodshot.Mesh3D {
    let m = mesh(); let c = LG[i * 3 + 1]; let end = c + LG[i * 3 + 2]
    while c < end {
        let outer = ring_of(c, h); let holes: Vec<Vec<bloodshot.Point2>> = []; c += 1
        while c < end && LC[c * 3 + 2] == 1 { holes.push(ring_of(c, h)); c += 1 }
        put(mut m, bloodshot.Mesh3D.extrude_polygon(outer.view_of(), holes.view_of(), bloodshot.ExtrudeOptions { depth, bevel, bevel_segments: 1u32, centered: true }), at(0.0, 0.0, 0.0))
    }
    m
}
priv fn ring_of(c: u64, h: f32) -> Vec<bloodshot.Point2> { let o: Vec<bloodshot.Point2> = []; let a = LC[c * 3]; for k in a..(a + LC[c * 3 + 1]) { o.push(bloodshot.Point2 { x: LP[k * 2] * h, y: LP[k * 2 + 1] * h }) }; o }
/// Every letter as a node of its own ("A:0.62" carries how far to move on), for signs the game writes itself.
pub fn letters() -> Model { let m = Model { name: "letters" }; for i in 0..LW.len { m.add("${LG[i * 3]}:${LW[i]}", "white", glyph(i, 1.0, 0.12, 0.0)) }; m }
'''); print(len(G), 'glyphs', len(P) // 2, 'points')
