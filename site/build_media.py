"""Makes the pictures, loops and fonts of the website out of the filmed shots (build/film), the stills in trailer/ and the trailer (build/trailer): python site/build_media.py"""
import os, subprocess as sp, concurrent.futures as cf
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); S=R+'/site'; run=lambda *a: sp.run(a,check=True)
LOOPS={'suburb':('porch',.6,4.8,1),'town':('street',1.0,4.0,1),'site':('planks',.4,5.4,1),'fair':('coaster',5.0,3.6,1),'port':('ship',1.3,3.8,1.08),'castle':('catapult',3.05,3.9,1.15),'alps':('avalanche',2.6,4.2,1),'tower':('towerfall',.2,5.2,1.2),'leaving':('leaving',0,3.6,1),'gary':('gary',.3,4.6,1)}
def loop(k):
    n,a,d,g=LOOPS[k]; f=f"scale=1280:-2:flags=lanczos,fps=30,eq=gamma={g}"; src=['-framerate','60','-start_number',str(round(a*60)),'-i',f'{R}/build/film/{n}/%05d.jpg','-t',str(d)]
    run('ffmpeg','-y','-v','error',*src,'-vf',f,'-an','-c:v','libx264','-preset','veryslow','-crf','27','-pix_fmt','yuv420p','-movflags','+faststart',f'{S}/media/{k}.mp4'); mid={'fair':1.1,'castle':2.7,'tower':1.7,'alps':1.9,'leaving':.9}.get(k,d*.4)
    run('ffmpeg','-y','-v','error',*src[:4],'-start_number',str(round((a+mid)*60)),*src[4:6],'-frames:v','1','-vf',f"scale=1280:-2:flags=lanczos,eq=gamma={g}",f'{S}/media/{k}.png'); run('cwebp','-quiet','-q','80',f'{S}/media/{k}.png','-o',f'{S}/media/{k}.webp'); os.remove(f'{S}/media/{k}.png')
def pic(a,b,w,q): run('ffmpeg','-y','-v','error','-i',a,'-vf',f'scale={w}:-2:flags=lanczos',b+'.png'); run('cwebp','-quiet','-q',str(q),b+'.png','-o',b); os.remove(b+'.png')
def font(k): run(os.environ.get('PYFT','pyftsubset'),f'{R}/game/Assets/Fonts/{k}.ttf','--unicodes=U+0020-007E,U+00A0-00FF,U+2013,U+2014,U+2018,U+2019,U+201C,U+201D,U+2026,U+2191,U+2193','--flavor=woff2','--layout-features=*',f'--output-file={S}/fonts/{k}.woff2')
if __name__=='__main__':
    with cf.ThreadPoolExecutor(8) as ex:
        js=[ex.submit(loop,k) for k in LOOPS]
        for a,b,w,q in (('hero.jpg','hero.webp',2560,80),('hero.jpg','hero-s.webp',1440,78),('herop.jpg','hero-tall.webp',1080,78),('dark.jpg','dark.webp',2000,80),('litw.jpg','lit.webp',2000,80),('title.png','logo.webp',1400,90)): js.append(ex.submit(pic,f'{R}/trailer/{a}',f'{S}/img/{b}',w,q))
        for k in ('Display','TextBold','Text','Hand'): js.append(ex.submit(font,k))
        if os.path.exists(R+'/build/trailer/trailer.mp4'): js.append(ex.submit(run,'ffmpeg','-y','-v','error','-i',R+'/build/trailer/trailer.mp4','-c:v','libx264','-preset','slower','-crf','25','-maxrate','4M','-bufsize','9M','-c:a','aac','-b:a','160k','-movflags','+faststart',S+'/media/trailer.mp4')); js.append(ex.submit(pic,R+'/trailer/poster.jpg',S+'/img/poster.webp',1600,82))
        for j in js: j.result()
