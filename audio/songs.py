#!/usr/bin/env python3
"""The music. Words by us, playing and singing by ACE-Step 1.5 XL (MIT) on this Mac. Nobody real is imitated: every piece is described by its instruments and mood.
   ACESTEP=<ACE-Step-1.5 folder> python songs.py make [names]   two takes each -> ../build/songs/<name>-<take>.wav
   python songs.py master                                       -> ../game/Assets/Resources/Music/<name>.ogg"""
import os, sys, json, subprocess
H = os.path.dirname(os.path.abspath(__file__)); RAW = f'{H}/../build/songs'; OUT = f'{H}/../game/Assets/Resources/Music'; I = ', pure instrumental, no vocals'
SONGS = {
 'title':   ('Instrumental warm golden hour folk, fingerpicked nylon guitar, soft whistled melody, light brushed drums, upright bass, gentle glockenspiel, calm, hopeful, slightly comic, suburban summer evening' + I, 84, 'G major', 90, None),
 'suburb':  ('Instrumental relaxed easy listening, soft vibraphone melody, nylon guitar, brushed snare, warm upright bass, lazy sunny neighbourhood, completely unbothered, elegant' + I, 92, 'F major', 120, None),
 'city':    ('Instrumental mellow late afternoon jazz trio, warm Rhodes electric piano, muted trumpet, walking double bass, brushed drums, rooftop sunset, cool and patient' + I, 88, 'D minor', 120, None),
 'fair':    ('Instrumental slow dreamy waltz, distant music box and calliope organ, soft accordion, wistful, faded carnival at dusk, gentle not scary' + I, 78, 'A minor', 110, None),
 'port':    ('Instrumental calm ambient sea music, slow warm accordion, soft hand drum, bowed strings, harbour lights, spacious' + I, 72, 'E minor', 110, None),
 'castle':  ('Instrumental quiet medieval lute and recorder, soft frame drum, low strings, stone halls, tender and a little proud' + I, 80, 'D dorian', 110, None),
 'alps':    ('Instrumental vast cinematic ambient, slow piano notes, high airy strings, distant alpine horn, cold clean air, lonely and beautiful' + I, 64, 'C major', 120, None),
 'tower':   ('Instrumental tense minimal ambient, low pulsing synth, sparse piano, soft bowed cymbal, storm far away, awe and dread held very quietly' + I, 60, 'B minor', 120, None),
 'win':     ('Instrumental triumphant swelling orchestral folk, nylon guitar grows into full strings and brass with choir pads, soaring melody, tears of joy, sunrise' + I, 84, 'G major', 70, None),
 'trailer': ('Instrumental cinematic trailer music that starts as gentle whistling and ukulele then grows into huge comic orchestral drums, brass and strings with metallic hits, dramatic stops, epic finale' + I, 120, 'D minor', 90, None),
 'credits': ('Warm funny folk country song, tired gentle male baritone singer, fingerpicked acoustic guitar, upright bass, harmonica, pedal steel, gang vocals in the last chorus, singalong, heartfelt and comic, clear diction', 96, 'G major', 170, '''[Verse 1]
She said the light is out, dear, it won't take you very long
So I went and got the ladder, I was whistling a song
I was halfway up the neighbours' when I felt it start to slide
And I said a word to Gary that I usually keep inside

[Chorus]
While you're up there, while you're up there
Could you check on one more thing
I can see the whole wide world from here
And I can hear the telephone ring
Five more minutes, five more minutes
I'll be home before it's late
While you're up there, while you're up there
Honey, supper's gonna wait

[Verse 2]
I have crossed a street of taxis, I have ridden on a crane
I have fallen past my own front door and started off again
I've been struck by summer lightning, I've been bitten by the cold
And her father says he'd do it, and he's seventy years old

[Chorus]
While you're up there, while you're up there
Could you check on one more thing
I can see the whole wide world from here
And I can hear the telephone ring
Five more minutes, five more minutes
I'll be home before it's late
While you're up there, while you're up there
Honey, supper's gonna wait

[Outro]
And it's only just a lightbulb
And it only took all night
And I'd climb it all again, dear
Just to leave you on a light'''),
}
def make(names, takes=2):
    import fcntl; R = os.environ['ACESTEP']; sys.path.insert(0, R); os.environ['HF_HUB_DISABLE_IMPLICIT_TOKEN'] = '1'; os.environ['TOKENIZERS_PARALLELISM'] = 'false'; os.makedirs(RAW, exist_ok=True)
    lk = os.path.expanduser('~/.cache/outrun-audio/model.lock'); fd = open(lk, 'a+') if os.path.isdir(os.path.dirname(lk)) else None
    if fd: fcntl.flock(fd, fcntl.LOCK_EX)
    from acestep.handler import AceStepHandler
    from acestep.llm_inference import LLMHandler
    from acestep.inference import GenerationParams, GenerationConfig, generate_music
    d = AceStepHandler(); d.initialize_service(project_root=R, config_path='acestep-v15-xl-turbo', device='mps', use_mlx_dit=True); m = LLMHandler(); m.initialize(checkpoint_dir=f'{R}/checkpoints', lm_model_path='acestep-5Hz-lm-4B', backend='mlx', device='mps')
    for k in range(takes):
        for n in names or SONGS:
            what, bpm, key, sec, words = SONGS[n]; f = f'{RAW}/{n}-{k}.wav'; seed = sum(map(ord, n)) * 7 + k * 1000 + 3
            if os.path.exists(f): continue
            p = GenerationParams(task_type='text2music', caption=what, lyrics=words or '[Instrumental]', instrumental=not words, vocal_language='en' if words else 'unknown', bpm=bpm, keyscale=key, timesignature='3' if n == 'fair' else '4', duration=float(sec), inference_steps=8, guidance_scale=1.0, shift=3.0, seed=seed, thinking=True, lm_temperature=.85, lm_cfg_scale=2.0, lm_top_p=.9, lm_negative_prompt='' if words else 'vocals, singing, voice, choir, humming, spoken word', use_cot_metas=False, use_cot_caption=False, use_cot_lyrics=False, use_cot_language=False, use_constrained_decoding=True)
            r = generate_music(d, m, p, GenerationConfig(batch_size=1, allow_lm_batch=False, use_random_seed=False, seeds=[seed], audio_format='wav'), save_dir=RAW)
            if r.success and r.audios: os.rename(r.audios[0]['path'], f); print('made', n, k, flush=True)
            else: print('failed', n, k, r.error, flush=True)
def master():
    os.makedirs(OUT, exist_ok=True); pick = json.load(open(f'{H}/songs.json')) if os.path.exists(f'{H}/songs.json') else {}
    for n in SONGS:
        f = f'{RAW}/{n}-{pick.get(n, 0)}.wav'
        if not os.path.exists(f): print('missing', n); continue
        subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', f, '-af', 'silenceremove=start_periods=1:start_threshold=-50dB,highpass=f=30,loudnorm=I=-18:TP=-1.5:LRA=11,areverse,silenceremove=start_periods=1:start_threshold=-50dB,afade=t=in:d=3,areverse,afade=t=in:d=.4', '-ar', '44100', '-c:a', 'libvorbis', '-q:a', '3', '-map_metadata', '-1', f'{OUT}/{n}.ogg'], check=True); print(n)
if __name__ == '__main__': make(sys.argv[2:]) if sys.argv[1:2] == ['make'] else master()
