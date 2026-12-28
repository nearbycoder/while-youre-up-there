#!/usr/bin/env python3
"""Tileable lumps for clouds, water and dirt. R soft lumps, G fine grain, BA the slope of a rippled surface."""
import os, struct, zlib, numpy as np
O = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../game/Assets/Art/Noise.png'); N = 512; rng = np.random.default_rng(7)
def value(f):
    g = rng.random((f, f)); x = np.arange(N) * f / N; i = x.astype(int); t = x - i; t = t * t * t * (t * (t * 6 - 15) + 10); a = g[np.ix_(i % f, i % f)]; b = g[np.ix_(i % f, (i + 1) % f)]; c = g[np.ix_((i + 1) % f, i % f)]; d = g[np.ix_((i + 1) % f, (i + 1) % f)]; ty = t[:, None]; return (a * (1 - t) + b * t) * (1 - ty) + (c * (1 - t) + d * t) * ty
def fbm(f, o, p=.5): 
    s = sum(value(f << k) * p ** k for k in range(o)); s = (s - s.min()) / (s.max() - s.min()); r = s.argsort(axis=None).argsort().reshape(s.shape) / s.size; return s * .5 + r * .5
r = fbm(4, 6); g = fbm(16, 5, .65); h = fbm(6, 6, .55); dx = np.roll(h, -1, 1) - np.roll(h, 1, 1); dy = np.roll(h, -1, 0) - np.roll(h, 1, 0); k = .16 / max(dx.std(), dy.std()); q = lambda a: (np.clip(a, 0, 1) * 65535 + .5).astype('>u2')
# Sixteen bits a channel, because the clouds stretch this so far that eight show as steps. Written by hand: Pillow has no such mode.
im = np.dstack([q(r), q(g), q(dx * k + .5), q(dy * k + .5)]).astype('>u2'); raw = b''.join(b'\0' + im[y].tobytes() for y in range(N)); C = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
open(O, 'wb').write(b'\x89PNG\r\n\x1a\n' + C(b'IHDR', struct.pack('>IIBBBBB', N, N, 16, 6, 0, 0, 0)) + C(b'IDAT', zlib.compress(raw, 9)) + C(b'IEND', b''))
