"""Cuts the trailer: python edit.py [preview]   needs build/film (trailer/shots.py), build/songs/trailer-0.wav (120 bpm, first beat at .46 s), PIL and numpy.  -> build/trailer/trailer.mp4 and poster.jpg
Everything changes on a beat. The music stops when he lies in the snow and comes back, four bars earlier in the song, when the light goes on."""
import os, sys, math, json, subprocess, functools
import numpy as np
from multiprocessing import Pool
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); PRE='preview' in sys.argv; W,H,FPS=(640,360,20) if PRE else (1920,1080,60); K=W/1920; END=88.0; OUT=R+'/build/trailer'; os.makedirs(OUT,exist_ok=True)
FD,FB,FH=[R+'/game/Assets/Fonts/'+f for f in ('Display.ttf','TextBold.ttf','Hand.ttf')]; YEL,INK,PAPER=(255,209,0),(20,19,15),(255,248,230)
font=functools.lru_cache(None)(lambda f,s: ImageFont.truetype(f,max(8,round(s*K))))
# start, shot, second of the shot, speed, brightness
CUTS=[(0,'home',.3,1,1),(2.96,'tilt',.35,1.2,1),(7.96,'#SHE SAID IT WOULD TAKE|FIVE MINUTES.',0,1,1),(9.46,'porch',.9,1.15,1),(10.96,'street',1.15,1,1),(12.96,'planks',.9,1,1),(14.46,'#THAT WAS SEVEN|HOURS AGO.',0,1,1),
 (15.96,'crane',1.4,1.1,1),(17.96,'escape',3.2,1.1,1.25),(19.46,'track',.8,1.1,1),(20.96,'wheel',6,1.5,1),(22.46,'ship',1.5,1,1.1),(25.96,'bridge',0,1.1,1.1),(27.96,'garysnow',.6,1,1),(29.96,'tower',.4,1.15,1.1),
 (32.96,'gary',.5,1,1),(35.46,'leaving',.25,1,1),(38.46,'#NO|CHECKPOINTS.',0,1,1),(39.96,'#IT SAVES EXACTLY|WHERE YOU ARE.|EVEN MID-FALL.',0,1,1),
 (41.96,'coaster',5.55,1,1),(44.46,'cranefall',.95,1,1),(46.96,'gully',1.15,1,1.15),(48.21,'gully',3.35,1,1.5),(49.46,'garyfall',.5,1,1.3),(51.46,'bridgefall',1.4,1,1.2),(54.96,'keepfall',1.05,1,1.35),(56.46,'catapult',2.75,1.15,1.25),
 (59.96,'avalanche',3.5,1,1),(61.96,'zap',.55,.9,1.15),(63.46,'towerfall',.95,1,1.15),(65.46,'towerfall',3.05,.72,1.35),(68.96,'lit',.9,1,1),(72.96,'under',2.0,1.15,1),(77.96,'!title',0,1,1)]
SAY=[(.75,'doug_start_0','Doug'),(10.0,'wife_early_1','Your wife'),(23.0,'wife_mid_4','Your wife'),(28.1,'gary_places_5','Gary'),(33.2,'gary_watch_1','Gary'),(36.1,'gary_ladder_0','Gary'),(37.2,'doug_lost_0','Doug'),(49.7,'gary_fall_2','Gary'),(66.1,'wife_high_4','Your wife'),(71.2,'doug_done_0','Doug'),(74.6,'wife_bulb_0','Your wife'),(84.1,'gary_end_0','Gary')]
# sound effects: when, which, how loud, speed
FX=[(0,'amb_suburb',.5,1),(1.3,'step_grass0',.5,1),(1.8,'step_grass2',.5,1),(2.0,'rattle',.35,1),(3,'wind',.35,1),(7.9,'clang1',.8,.8),(9.6,'clang2',.35,1),(9.5,'phone',.0,1),(11.9,'horn_car',.6,1),(12.0,'traffic',.4,1),(13.2,'crane',.3,1),(14.4,'clang1',.8,.7),
 (16.2,'step_wood0',.4,1),(19.6,'step_wood1',.4,1),(21,'crowd',.3,1),(22.5,'horn_ship',.5,1),(23.4,'clang3',.3,1),(26.1,'step0',.4,1),(28.0,'beer',.6,1),(30.2,'tink1',.4,1),(30.9,'tink2',.4,1),(33,'amb_suburb',.4,1),(35.2,'beer',.4,1),(36.35,'scrape',.8,1),(37.75,'clang2',.7,.8),(38.4,'clang1',.9,.75),(39.9,'clang1',.9,.65),
 (41.9,'coaster',.8,1),(42.35,'thud',1,1),(42.45,'yell',.8,1),(45.3,'yell',.6,1.1),(46.45,'thud',1,.9),(46.55,'clang2',.8,.8),(47.3,'yell',.7,.95),(48.4,'thud2',.9,1),(48.9,'grunt2',.8,1),(49.2,'clang3',.6,.8),(52.0,'yell',.8,1),(53.55,'boing',.8,1.1),(54.5,'thud',1,.85),(54.6,'clang1',.7,.8),(55.5,'yell',.6,1.15),(56.7,'clang3',.8,.6),(57.0,'yell',.9,.9),
 (59.9,'avalanche',.9,1),(61.9,'thunder',1,1),(61.92,'charge',.8,1),(62.1,'yell',.7,1.2),(64.0,'yell',.5,1),(65.42,'thud',1.1,.8),(65.5,'clang2',.5,.7),(65.5,'amb_alps',.8,1),(67.6,'grunt3',.7,1),(69.5,'bulb_turn',.8,1),(70.0,'bulb_on',1.1,1),(77.9,'clang1',.8,.7),(81.9,'clang2',.6,.7)]
B=lambda s: s*K
def fit(d,t,f,size,room):
    while d.textlength(t,font=font(f,size))>B(room): size-=2
    return size
def sign(lines,w=1640,h=860,first=None):
    """A road sign with bolts, the game's own kind."""
    im=Image.new('RGBA',(round(B(w)),round(B(h))),(0,0,0,0)); d=ImageDraw.Draw(im); r=lambda a,b,c,e,q,f:d.rounded_rectangle([B(a),B(b),B(c),B(e)],B(q),fill=f); r(0,0,w,h,54,INK); r(14,14,w-14,h-14,42,YEL); r(34,34,w-34,h-34,28,INK); r(48,48,w-48,h-48,18,YEL)
    y0,y1=B(h-122),B(h-70); z=y1-y0; st=Image.new('RGBA',(round(B(w-160)),round(z)),YEL); e=ImageDraw.Draw(st); x=-z*2
    while x<st.width+z: e.polygon([(x,z),(x+z*.8,z),(x+z*1.8,0),(x+z,0)],fill=INK); x+=z*1.6
    im.paste(st,(round(B(80)),round(y0)))
    big=[fit(d,t,FD,300,w-190) for t in lines]; room=h-118-150; tot=sum(z*1.0 for z in big); q=min(1,room/tot); y=92+(room-tot*q)/2
    for t,z in zip(lines,big): z=int(z*q); d.text((B(w/2),B(y+z*.5)),t,font=font(FD,z),fill=INK,anchor='mm'); y+=z
    for bx,by in ((86,86),(w-86,86),(86,h-150),(w-86,h-150)): d.ellipse([B(bx-13),B(by-13),B(bx+13),B(by+13)],fill=(120,116,104)); d.line([B(bx-8),B(by-5),B(bx+8),B(by+5)],fill=INK,width=max(1,round(B(4))))
    return im
_sig={}
def card(txt,t,bg):
    if txt not in _sig: _sig[txt]=sign(txt.split('|'))
    s=_sig[txt]; k=1+.38*math.exp(-t*16)*math.cos(t*24)+.012*t; a=3.2*math.exp(-t*5)*math.cos(t*19)-1.1; m=s.rotate(a,Image.BICUBIC,expand=True).resize([round(v*k) for v in s.rotate(a,expand=True).size],Image.LANCZOS); im=bg.copy(); im.paste(m,((W-m.width)//2,(H-m.height)//2),m); return im
def shot(n,s,g=1):
    d=f'{R}/build/film/{n}'; i=min(max(int(s*60),0),len(LIST[n])-1); im=Image.open(f'{d}/{LIST[n][i]}').convert('RGB')
    if im.size!=(W,H): im=im.resize((W,H),Image.BILINEAR)
    if g!=1: im=im.point([min(255,round(255*(v/255)**(1/g))) for v in range(256)]*3)
    return im
LIST={n:sorted(os.listdir(f'{R}/build/film/{n}')) for n in {c[1] for c in CUTS if c[1][0] not in '#!'}|{'under','tilt'}}
_bg={}
def back(n,s,dark):
    if (n,s) not in _bg: _bg[n,s]=Image.blend(shot(n,s).filter(ImageFilter.GaussianBlur(B(16))),Image.new('RGB',(W,H),INK),dark)
    return _bg[n,s]
def out(t): return 1-(1-min(max(t,0),1))**3
LOGO=None
def title(t):
    """The sign swings in from its top edge; under it, what it runs on."""
    global LOGO
    im=shot('under',min(2+(5+t)*1.15,12.9)).filter(ImageFilter.GaussianBlur(B(3+4*out(t)))); im=Image.blend(im,Image.new('RGB',(W,H),(16,10,30)),.30*out(t*2))
    if LOGO is None: LOGO=Image.open(R+'/trailer/title.png').convert('RGBA'); LOGO=LOGO.resize((round(B(1080)),round(B(1080)*LOGO.height/LOGO.width)),Image.LANCZOS)
    a=9*math.exp(-t*2.0)*math.cos(t*6.4); m=LOGO.rotate(a,Image.BICUBIC,expand=True,center=(LOGO.width/2,0)) if abs(a)>.02 else LOGO; y=B(48)-B(700)*(1-out(t*3)); im.paste(m,(round((W-m.width)/2),round(y)),m); d=ImageDraw.Draw(im)
    def line(s,f,z,y,c,t0):
        k=out((t-t0)*4)
        if k<=0: return
        d.text((W/2,B(y+40*(1-k))),s,font=font(f,z),fill=c,anchor='mm',stroke_width=round(B(8)),stroke_fill=INK)
    line('Free. Play it right now in your browser.',FB,64,742,PAPER,2.0); line('Mac    Windows    Linux    Android    iPhone and iPad',FB,46,830,YEL,4.0); line('nearbycoder.github.io/while-youre-up-there',FB,40,904,PAPER,4.5)
    return im
TEXT={l['id']:l['text'] for l in json.load(open(R+'/audio/lines.json'))}; dur=functools.lru_cache(None)(lambda i:float(subprocess.run(['ffprobe','-v','error','-show_entries','format=duration','-of','csv=p=0',f'{R}/game/Assets/Resources/Voice/{i}.ogg'],capture_output=True,text=True).stdout))
def note(im,t):
    """Her note, stuck to the picture for the first three seconds."""
    k=out((t-.15)*5)*(1-out((t-2.75)*6)) if t<2.96 else 0
    if k<=0: return
    n=Image.new('RGBA',(round(B(620)),round(B(470))),(0,0,0,0)); d=ImageDraw.Draw(n); d.rectangle([B(16),B(18),B(604),B(456)],fill=(0,0,0,90)); d.rectangle([B(8),B(6),B(596),B(446)],fill=(255,241,150)); d.rectangle([B(8),B(6),B(596),B(60)],fill=(247,226,116))
    for i,s in enumerate(('CHANGE LIGHTBULB','(TOP OF MOUNTAIN)','5 MIN MAX')): d.text((B(44),B(100+i*108)),s,font=font(FH,fit(d,s,FH,66,510)),fill=INK)
    n=n.rotate(3+14*(1-k),Image.BICUBIC,expand=True); im.paste(n,(round(B(1190)),round(B(80)-B(620)*(1-k))),n)
def caption(im,t):
    for s,i,who in SAY:
        e=s+max(dur(i),1.2)+.45
        if s-.05<=t<e:
            d=ImageDraw.Draw(im); y=B(968 if s<77 else 1010); z=58 if s<77 else 48; f=font(FB,z)
            a=who+':  '; w=d.textlength(a,font=f); tot=w+d.textlength(TEXT[i],font=f); x=(W-tot)/2; st=dict(font=f,anchor='lm',stroke_width=round(B(8)),stroke_fill=INK); d.text((x,y),a,fill=YEL,**st); d.text((x+w,y),TEXT[i],fill=(255,255,255),**st); return
def frame(j):
    t=j/FPS; i=max(k for k,c in enumerate(CUTS) if c[0]<=t+1e-6); s0,n,a,v,g=CUTS[i]; u=t-s0
    if n[0]=='#': im=card(n[1:],u,back('tilt',5.5,.45) if t<20 else back('leaving',4,.5))
    elif n=='!title': im=title(u)
    else: im=shot(n,a+u*v,g)
    if n=='zap' and u<.22: im=Image.blend(im,Image.new('RGB',(W,H),(236,232,255)),(1-u/.22)*(.95 if int(u*30)%3!=1 else .35))
    note(im,t); caption(im,t)
    if t<.3: im=Image.blend(Image.new('RGB',(W,H)),im,t/.3)
    if t>END-1.0: im=Image.blend(im,Image.new('RGB',(W,H)),min(1,(t-END+1.0)/.9))
    return im.tobytes()
SR=48000
def load(f,sp=1): x=np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f,'-af',f'asetrate={int(48000*sp)},aresample=48000' if sp!=1 else 'anull','-ac','2','-ar','48000','-f','f32le','-'],capture_output=True).stdout,np.float32).reshape(-1,2).copy() if sp==1 else np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f,'-af',f'aresample=48000,asetrate={int(48000*sp)},aresample=48000','-ac','2','-f','f32le','-'],capture_output=True).stdout,np.float32).reshape(-1,2).copy(); return x
def sound():
    N=int(END*SR); mix=np.zeros((N,2),np.float32); m=load(R+'/build/songs/trailer-0.wav'); mus=np.zeros_like(mix); cut=int(65.46*SR); mus[:cut]=m[:cut]; back=int(69.96*SR); src=int(61.96*SR); L=min(N-back,len(m)-src); mus[back:back+L]=m[src:src+L]
    f=int(.03*SR); mus[cut-f:cut]*=np.linspace(1,0,f)[:,None]; mus[back:back+200]*=np.linspace(0,1,200)[:,None]; t=np.arange(N)/SR; duck=np.ones(N,np.float32); voice=np.zeros_like(mix)
    def put(b,x,at,g):
        i=int(at*SR); L=min(len(x),N-i)
        if L>0: b[i:i+L]+=x[:L]*g
    for s,i,_ in SAY: x=load(f'{R}/game/Assets/Resources/Voice/{i}.ogg'); x*=.20/max(1e-4,np.sqrt(np.mean(x[np.abs(x).max(1)>.02]**2))); put(voice,x,s,1); e=s+len(x)/SR; duck=np.minimum(duck,1-.66*np.clip(np.minimum((t-s+.18)/.15,(e+.25-t)/.25),0,1))
    end=[c[0] for c in CUTS]+[END]
    for s,i,g,sp in FX:
        if g<=0: continue
        x=load(f'{R}/game/Assets/Resources/Sfx/{i}.ogg',sp)
        if i.startswith('amb') or i in ('coaster','wind','traffic','crowd','avalanche','crane'): e=min(q for q in end if q>s+.3)+(2.6 if i=='wind' else .15); x=x[:int((e-s)*SR)]; k=min(len(x)//2,int(.25*SR)); x[-k:]*=np.linspace(1,0,k)[:,None]
        put(mix,x,s,g*.62)
    mix+=voice*1.15+mus*.62*duck[:,None]; mix[-SR:]*=np.linspace(1,0,SR)[:,None]; mix=np.tanh(mix*1.0); raw=OUT+'/mix.f32'; mix.astype(np.float32).tofile(raw); return raw
def gain(raw):
    """One level for the whole thing, so that the quiet part stays quiet."""
    import re; e=subprocess.run(['ffmpeg','-f','f32le','-ar','48000','-ac','2','-i',raw,'-af','ebur128','-f','null','-'],capture_output=True,text=True).stderr; return round(-13.6-float(re.findall(r'I:\s+(-?[\d.]+) LUFS',e)[-1]),2)
if __name__=='__main__':
    a=sound(); dst=OUT+('/preview.mp4' if PRE else '/trailer.mp4'); p=subprocess.Popen(['ffmpeg','-y','-v','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(FPS),'-i','-','-f','f32le','-ar','48000','-ac','2','-i',a,'-map','0:v','-map','1:a','-af',f'volume={gain(a)}dB,alimiter=limit=.87:attack=3:release=80:level=0','-c:v','libx264','-preset','slow','-crf','20' if not PRE else '24','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:a','aac','-b:a','224k','-movflags','+faststart','-shortest',dst],stdin=subprocess.PIPE)
    with Pool(12) as q:
        for b in q.imap(frame,range(int(END*FPS)),chunksize=8): p.stdin.write(b)
    p.stdin.close(); print(dst,'ok' if p.wait()==0 else 'FAILED')
