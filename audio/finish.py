"""Chooses between the takes and finishes them. Used by sounds.py rank | master."""
import os, json, subprocess, numpy as np, soundfile as sf
from sounds import S, RAW, OUT, SR, L, H
from scipy.signal import resample_poly
from math import gcd
from ogg import ogg
PICK = f'{H}/picks.json'
def load(p, sr=SR):
    a, r = sf.read(p, dtype='float32', always_2d=True); a = a.mean(1); g = gcd(r, sr); return resample_poly(a, sr // g, r // g).astype(np.float32) if r != sr else a
def level(a, w): n = max(1, len(a) // w); return np.sqrt((a[:n * w].reshape(n, w) ** 2).mean(1) + 1e-12)
def rank():
    """CLAP listens to every take and says how much it sounds like what was asked for; silence, clipping and late starts cost points."""
    import torch; from transformers import ClapModel, ClapProcessor
    M = 'laion/larger_clap_general'; m = ClapModel.from_pretrained(M, local_files_only=True).eval(); p = ClapProcessor.from_pretrained(M, local_files_only=True); pick = {}
    for n, (what, sec, keep, _) in S.items():
        best = (-9, 0)
        for k in range(3):
            f = f'{RAW}/{n}-{k}.wav'
            if not os.path.exists(f): continue
            a = load(f, 48000)
            with torch.no_grad(): o = m(**p(text=[what], audio=[a], sampling_rate=48000, return_tensors='pt', padding=True)); s = float(torch.nn.functional.cosine_similarity(o.text_embeds, o.audio_embeds))
            r = level(a, 480); pk = np.abs(a).max(); s -= .3 * (pk < .03) + .1 * (float((np.abs(a) > .985).mean()) > .002); on = np.argmax(r > r.max() * .15) / 100
            if keep != L: s -= .04 * max(0, on - .5)
            else: s -= .12 * float(r.std() / r.mean())
            if s > best[0]: best = (s, k)
        pick[n] = best[1]; print(f'{n:14} take {best[1]}  {best[0]:.3f}', flush=True)
    json.dump(pick, open(PICK, 'w'), indent=1)
def hit(a, sec):
    r = level(a, SR // 200); i = int(np.argmax(r > r.max() * .12)); a = a[max(0, i * (SR // 200) - SR // 250):][:int(sec * SR)].copy(); f = min(len(a), int(.06 * SR)) if len(a) < SR * .8 else int(min(len(a) * .35, SR * .6)); a[-f:] *= np.linspace(1, 0, f) ** 1.6; a[:64] *= np.linspace(0, 1, 64); return a
def loop(a):
    a = a[int(.25 * SR):-int(.25 * SR)]; r = level(a, SR // 4); k = np.repeat(np.clip(np.median(r) / np.maximum(r, 1e-4), .5, 1.8), SR // 4); k = np.convolve(np.pad(k, SR // 4, mode='edge'), np.ones(SR // 2) / (SR // 2), 'same')[SR // 4:-SR // 4]; a = a[:len(k)] * k[:len(a)]; f = min(len(a) // 4, int(1.2 * SR)); t = np.linspace(0, np.pi / 2, f); b = a[:-f].copy(); b[:f] = a[:f] * np.sin(t) + a[-f:] * np.cos(t); return b
def steps(a):
    """Footsteps come as a short walk: cut out up to four good single ones."""
    w = SR // 100; r = level(a, w); out = []; q = r.copy()
    while len(out) < 4:
        i = int(np.argmax(q)); 
        if q[i] < r.max() * .3: break
        out.append(a[max(0, i - 4) * w:(i + 22) * w].copy()); q[max(0, i - 25):i + 26] = 0
    for b in out: f = len(b) // 2; b[-f:] *= np.linspace(1, 0, f) ** 1.5; b[:80] *= np.linspace(0, 1, 80)
    return out
def write(n, a, loud):
    a = a - a.mean(); a = a / max(1e-4, np.abs(a).max()) * loud; t = f'{RAW}/_{n}.wav'; sf.write(t, a, SR, subtype='PCM_16'); ogg(t, f'{OUT}/{n}.ogg'); os.remove(t)
def master():
    os.makedirs(OUT, exist_ok=True); pick = json.load(open(PICK)) if os.path.exists(PICK) else {}
    for n, (what, sec, keep, loud) in S.items():
        f = f'{RAW}/{n}-{pick.get(n, 0)}.wav'
        if not os.path.exists(f): print('missing', n); continue
        a = load(f)
        if keep == 'steps':
            for i, b in enumerate(steps(a)): write(f'{n}{i}', b, loud)
        else: write(n, loop(a) if keep == L else hit(a, keep), loud)
        print(n, end=' ', flush=True)
