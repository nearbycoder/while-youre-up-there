#!/usr/bin/env python3
"""Records every line on this Mac with Qwen3-TTS (Apache 2.0). Whisper listens to each take and the best one is kept.
   python voice.py cast     audition the voices in cast.py, three takes each, and keep the clearest -> voices/<who>.wav
   python voice.py [who..]  record what is missing -> ../build/voice/<id>.wav
   python voice.py master   loudness, phone filter, ogg -> ../game/Assets/Resources/Voice/<id>.ogg"""
import sys, os, json, re, difflib, subprocess
import numpy as np, soundfile as sf
H = os.path.dirname(os.path.abspath(__file__)); RAW = f'{H}/../build/voice'; REF = f'{H}/voices'; OUT = f'{H}/../game/Assets/Resources/Voice'; sys.path.insert(0, H)
from cast import CAST
DESIGN, CLONE, EAR = 'mlx-community/Qwen3-TTS-12Hz-1.7B-VoiceDesign-bf16', 'mlx-community/Qwen3-TTS-12Hz-1.7B-Base-bf16', 'mlx-community/whisper-large-v3-turbo'; SR = 24000
norm = lambda s: re.sub(r'[^a-z0-9 ]', '', s.lower().replace("’", "'").replace('okay', 'ok')).split()
def hear(a):
    import mlx_whisper
    return mlx_whisper.transcribe(np.interp(np.arange(0, len(a) / SR, 1 / 16000), np.arange(len(a)) / SR, a).astype(np.float32), path_or_hf_repo=EAR, language='en', temperature=0.0, condition_on_previous_text=False)['text'].strip()
def trim(a):
    w = SR // 100; n = len(a) // w; r = np.sqrt((a[:n * w].reshape(n, w) ** 2).mean(1) + 1e-12); on = np.where(r > max(.004, r.max() * .02))[0]
    if not len(on): return a
    a = a[max(0, (on[0] - 3) * w):min(len(a), (on[-1] + 15) * w)].copy(); f = min(len(a) // 4, 240); a[:f] *= np.linspace(0, 1, f); a[-f:] *= np.linspace(1, 0, f); return a
def score(a, text):
    h = hear(a); q = difflib.SequenceMatcher(None, ' '.join(norm(text)), ' '.join(norm(h)), autojunk=False).ratio(); d = len(a) / SR; cps = len(text) / max(d, .1)
    if d > 1.5 and not 6 < cps < 24: q -= .2
    if len(text) < 16 and d > 3: q -= .3
    return q, h
def cast():
    import mlx.core as mx; from mlx_audio.tts.utils import load_model
    m = load_model(DESIGN); os.makedirs(REF, exist_ok=True)
    for who, (desc, line) in CAST.items():
        if os.path.exists(f'{REF}/{who}.wav'): continue
        best = None
        for seed in (11, 12, 13, 14):
            mx.random.seed(seed); a = trim(np.concatenate([np.array(x.audio, dtype=np.float32) for x in m.generate_voice_design(text=line, instruct=desc, language='english')])); q, h = score(a, line); sf.write(f'{RAW}/cast_{who}_{seed}.wav', a, SR); print(who, seed, round(q, 3), f'{len(a)/SR:.1f}s', flush=True)
            if best is None or q > best[0] + .005: best = (q, a)
        sf.write(f'{REF}/{who}.wav', best[1], SR)
def record(only):
    import mlx.core as mx; from mlx_audio.tts.utils import load_model
    m = load_model(CLONE); L = json.load(open(f'{H}/lines.json')); LOG = f'{RAW}/log.json'; log = json.load(open(LOG)) if os.path.exists(LOG) else {}
    for l in L:
        p = f"{RAW}/{l['id']}.wav"; t = l['text']
        if only and l['who'] not in only or os.path.exists(p) and log.get(l['id'], {}).get('text') == t: continue
        best = None
        for go in range(4):
            mx.random.seed(100 + go * 7 + len(t)); a = trim(np.concatenate([np.array(r.audio, dtype=np.float32).reshape(-1) for r in m.generate(text=t, ref_audio=f"{REF}/{l['who']}.wav", ref_text=CAST[l['who']][1], lang_code='english', temperature=[.8, .9, .7, .95][go], max_tokens=int(len(t) * 1.8 + 80))])); q, h = score(a, t)
            if best is None or q > best[0]: best = (q, a, h)
            if q > .97: break
        sf.write(p, best[1], SR); log[l['id']] = dict(text=t, q=round(best[0], 3), heard=best[2]); json.dump(log, open(LOG, 'w'), indent=1); print(l['id'], round(best[0], 3), best[2], flush=True)
def master():
    os.makedirs(OUT, exist_ok=True)
    for l in json.load(open(f'{H}/lines.json')):
        p = f"{RAW}/{l['id']}.wav"
        if not os.path.exists(p): print('missing', l['id']); continue
        phone = l['who'] in ('wife', 'walt'); f = ('highpass=f=320,lowpass=f=3400,acompressor=threshold=-22dB:ratio=4:attack=4:release=80,volume=2dB,' if phone else 'highpass=f=70,acompressor=threshold=-20dB:ratio=2.5:attack=6:release=120,') + 'loudnorm=I=-17:TP=-1.5:LRA=7'
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', p, '-af', f, '-ar', '44100', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '4', f"{OUT}/{l['id']}.ogg"], check=True)
if __name__ == '__main__':
    os.makedirs(RAW, exist_ok=True); a = sys.argv[1:]
    cast() if a == ['cast'] else master() if a == ['master'] else record(a)
