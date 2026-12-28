#!/usr/bin/env python3
"""Packs build/pbr/* (Poly Haven, CC0) into two 4x4 atlases that Unity slices into texture arrays.
   Surface.png  RGB the colour divided by its own average (so .5 grey means "exactly the tint"), A roughness
   Bump.png     RG normal, B occlusion, A height"""
import os, numpy as np
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); P = R + '/build/pbr/'; O = R + '/game/Assets/Art/'; os.makedirs(O, exist_ok=True); N = 1024
names = 'grass asphalt concrete brick siding shingle iron rust wood rock snow castle dirt bark fabric plaster'.split()
im = lambda n, m: np.asarray(Image.open(f'{P}{n}.jpg').convert(m).resize((N, N), Image.LANCZOS), np.float32) / 255
A = np.zeros((4 * N, 4 * N, 4), np.uint8); B = A.copy()
for i, n in enumerate(names):
    y, x = divmod(i, 4); s = (slice(y * N, y * N + N), slice(x * N, x * N + N)); c = im(n + '_c', 'RGB') ** 2.2; mean = c.reshape(-1, 3).mean(0); g = c / mean                      # keeps the drawing, drops the paint
    lum = g.mean(2, keepdims=True); g = lum + (g - lum) * .8; g = np.clip(g * .214, 0, 1) ** (1 / 2.2); A[s] = (np.dstack([g, im(n + '_r', 'L')]) * 255 + .5).astype(np.uint8)
    q = im(n + '_n', 'RGB'); a = im(n + '_a', 'L'); B[s] = (np.dstack([q[..., 0], q[..., 1], a, lum[..., 0].clip(0, 2) / 2]) * 255 + .5).astype(np.uint8); print(n, mean ** (1 / 2.2))
Image.fromarray(A).save(O + 'Surface.png', compress_level=3); Image.fromarray(B).save(O + 'Bump.png', compress_level=3)
