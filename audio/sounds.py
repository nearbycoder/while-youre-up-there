#!/usr/bin/env python3
"""Every noise in the game, made on this Mac with MOSS-SoundEffect v2 (Apache 2.0).
   python sounds.py make [names]   three takes each -> ../build/sounds/<name>-<take>.wav
   python sounds.py rank           CLAP listens to every take and picks the one that sounds most like its description -> picks.json
   python sounds.py master         trimmed, levelled, looped -> ../game/Assets/Resources/Sfx/<name>.ogg"""
import os, sys, json, subprocess
import numpy as np, soundfile as sf
H = os.path.dirname(os.path.abspath(__file__)); RAW = f'{H}/../build/sounds'; OUT = f'{H}/../game/Assets/Resources/Sfx'; SR = 44100; L = 'loop'
NO = 'music, melody, background music, speech, talking, singing, heavy reverb, distortion, clipping'
# name: (description, seconds to make, seconds to keep or 'loop', loudness)
S = {
 # the ladder
 'clang1': ('A long aluminium extension ladder dropped flat on concrete, one loud ringing metallic clang with rattling rungs, close and dry', 4, 2.4, .95),
 'clang2': ('Aluminium ladder hitting a brick wall, single bright hollow metallic clank with a short ring, close and dry', 3, 1.6, .9),
 'clang3': ('Hollow aluminium tube struck hard against steel, single resonant metallic ring, close and dry', 3, 2.0, .9),
 'tink1': ('Light tap of an aluminium ladder rung on metal, single small bright metallic tink, close and dry', 2, .7, .7),
 'tink2': ('Aluminium ladder foot set down gently on concrete, single soft metallic clack, close and dry', 2, .7, .7),
 'rattle': ('Aluminium extension ladder shaken, loose sections rattling and jingling, close and dry', 4, 1.5, .8),
 'scrape': ('Aluminium ladder dragged slowly across concrete, continuous harsh metallic scraping and squealing, steady, close', 8, L, .5),
 'slide_out': ('Aluminium extension ladder being extended, ratcheting metallic clicks as the section slides over the rung locks, steady, close', 6, L, .5),
 'lock': ('Extension ladder rung lock snapping into place, two quick solid metallic clicks, close and dry', 2, .5, .8),
 'splash_ladder': ('Metal ladder falling flat into a swimming pool, big splash with a hollow metallic clank', 4, 2.5, .9),
 # the man
 'grab': ('Hand slapping firmly around a metal pipe and gripping it, single short dull metallic pat, close and dry', 2, .35, .6),
 'step': ('Single footstep of a sneaker on concrete, close and dry', 3, 'steps', .5),
 'step_metal': ('Single footstep of a sneaker on a metal grating walkway, hollow metallic, close and dry', 3, 'steps', .5),
 'step_grass': ('Single footstep on grass and leaves, soft, close and dry', 3, 'steps', .5),
 'step_wood': ('Single footstep of a sneaker on wooden boards, hollow, close and dry', 3, 'steps', .5),
 'step_snow': ('Single footstep crunching in fresh snow, close and dry', 3, 'steps', .5),
 'thud': ('Heavy body falling onto the ground, single deep dull thud with cloth rustle, close and dry', 2, .9, .95),
 'thud2': ('Heavy sack of flour dropped on a wooden floor, single deep thump, close and dry', 2, .8, .9),
 'grunt1': ('Middle-aged man grunting with effort as he lifts something heavy, one short grunt, close and dry', 2, .8, .7),
 'grunt2': ('Middle-aged man saying oof as he is hit in the stomach, one short pained grunt, close and dry', 2, .8, .7),
 'grunt3': ('Man straining and groaning quietly while pulling himself up, one short effort sound, close and dry', 2, 1.0, .6),
 'yell': ('Man yelling in surprise as he falls a long way, fading into the distance', 4, 2.6, .8),
 'splash': ('Heavy man falling into a swimming pool, one big splash', 3, 2.2, .9),
 'cloth': ('Quick rustle of cotton clothing, single movement, close and dry', 2, .5, .4),
 # the world
 'amb_suburb': ('Quiet suburban street in the late afternoon, birds singing, distant lawn mower, faint sprinkler, gentle breeze, peaceful', 20, L, .30),
 'amb_city': ('Busy downtown street from a rooftop, distant traffic hum, occasional car horn, city drone', 20, L, .32),
 'amb_site': ('Construction site in the distance, faint hammering, generator hum, cable creaking in the wind', 20, L, .30),
 'amb_fair': ('Abandoned carnival at dusk, slow creaking metal, loose tarpaulin flapping, faint wind through empty rides', 20, L, .30),
 'amb_port': ('Harbour ambience, water lapping against steel hulls, seagulls, creaking ropes, distant ship horn', 20, L, .32),
 'amb_castle': ('Wind blowing through the stone halls of an old empty castle, crows in the distance, hollow', 20, L, .30),
 'amb_alps': ('Cold wind howling over a snowy mountain ridge, steady gusts', 20, L, .38),
 'amb_tower': ('Strong high altitude wind humming through a steel radio mast, guy wires singing, low electrical hum', 20, L, .38),
 'wind': ('Rushing wind in the ears while falling fast, steady loud airflow', 10, L, .5),
 'crane': ('Tower crane slewing slowly, electric motor hum with steel creaks, steady', 10, L, .4),
 'wheel': ('Old Ferris wheel turning slowly, rhythmic rusty squeaks and motor hum, steady', 10, L, .4),
 'coaster': ('Roller coaster train passing by fast on steel track, loud rushing roar and rattle', 6, 4.5, .8),
 'traffic': ('Car driving past on a city street, single pass by, close', 5, 3.5, .7),
 'horn_car': ('Angry car horn, two short honks, close', 2, 1.2, .7),
 'horn_ship': ('Large cargo ship horn, one long deep blast across a harbour', 6, 4.5, .8),
 'engine': ('Diesel gantry crane motor running steadily, low hum', 8, L, .4),
 'boing': ('Trampoline bounce, single springy boing with stretched fabric and creaking springs, close', 2, 1.0, .85),
 'stone': ('Heavy stone slab grinding and tipping, low rumble of rock on rock', 5, 3.0, .85),
 'avalanche': ('Avalanche roaring down a mountain, deep rumbling rush of snow, steady', 12, L, .6),
 'thunder': ('Loud close thunder crack followed by a long rolling rumble', 8, 6.0, .95),
 'charge': ('Electrical charge building up, rising static crackle and hum', 4, 2.6, .7),
 'ice': ('Ice cracking under weight, sharp crackle', 3, 1.4, .8),
 'crowd': ('Small crowd of people murmuring quietly outdoors, curious, no clear words', 8, L, .35),
 'leafblower': ('Petrol leaf blower running at full power, loud steady whine and airflow, close', 8, L, .5),
 'beer': ('Beer can opening, crisp crack and fizz, close and dry', 2, 1.3, .7),
 # the phone and the bulb
 'phone': ('Mobile phone vibrating on a hard surface with a cheerful simple marimba ringtone', 5, 3.4, .6),
 'phone_down': ('Short soft beep of a phone call ending', 2, .5, .5),
 'bulb_turn': ('Light bulb being unscrewed from a metal socket, one short squeaky twist, close and dry', 2, .5, .6),
 'bulb_on': ('Heavy industrial light switched on, big electrical clunk followed by a warm steady hum', 4, 3.0, .95),
 'bulb_drop': ('Small glass light bulb bouncing on metal without breaking, light glassy clinks', 3, 1.6, .7),
}
def make(names, takes=3, steps=45):
    import fcntl; os.environ['TORCHDYNAMO_DISABLE'] = '1'; os.environ['PYTORCH_ENABLE_MPS_FALLBACK'] = '1'; os.makedirs(RAW, exist_ok=True)
    lk = os.path.expanduser('~/.cache/outrun-audio/model.lock'); fd = open(lk, 'a+') if os.path.isdir(os.path.dirname(lk)) else None
    if fd: fcntl.flock(fd, fcntl.LOCK_EX)      # one heavy audio model at a time on this machine
    import torch
    from moss_soundeffect_v2 import MossSoundEffectPipeline
    d = 'mps' if torch.backends.mps.is_available() else 'cpu'; p = MossSoundEffectPipeline.from_pretrained('OpenMOSS-Team/MOSS-SoundEffect-v2.0', torch_dtype=torch.bfloat16, device=d, token=False, local_files_only=True); p.vae.to(dtype=torch.float32)
    for k in range(takes):
        for n in names or S:
            f = f'{RAW}/{n}-{k}.wav'; what, sec, _, _ = S[n]
            if os.path.exists(f): continue
            a = p(prompt=what, seconds=float(sec), num_inference_steps=steps, cfg_scale=4.0, sigma_shift=5.0, seed=sum(map(ord, n)) * 10 + k, negative_prompt=NO, max_inference_seconds=max(10, int(sec) + 1)); sf.write(f, a[0, 0].detach().cpu().float().numpy(), p.sample_rate, subtype='PCM_16'); print(n, k, flush=True)
            if d == 'mps': torch.mps.empty_cache()
if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['make']: make(a[1:])
    else:
        sys.path.insert(0, H); import finish; (finish.rank if a[:1] == ['rank'] else finish.master)()
