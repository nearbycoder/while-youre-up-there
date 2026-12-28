"""Vorbis without ffmpeg's help: some builds of it have no encoder."""
import subprocess, os, tempfile, soundfile as sf
def ogg(src, dst, af=None, ac=1, q=.45, sr=44100):
    t = tempfile.mktemp('.wav'); subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', src] + (['-af', af] if af else []) + ['-ar', str(sr), '-ac', str(ac), '-c:a', 'pcm_s16le', t], check=True)
    a, r = sf.read(t, dtype='float32', always_2d=True); os.remove(t)
    with sf.SoundFile(dst, 'w', r, a.shape[1], 'VORBIS', format='OGG', compression_level=1 - q) as f:
        for i in range(0, len(a), 8192): f.write(a[i:i + 8192])     # in one piece it overflows the stack on long songs
