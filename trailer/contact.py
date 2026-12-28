"""One row per filmed shot, a picture every half second with its time on it: contact.py out.jpg name[:from] ..."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); F=ImageFont.truetype(R+'/game/Assets/Fonts/Text.ttf',26); W,H,N=256,144,8; rows=[]
for a in sys.argv[2:]:
    n,_,t=a.partition(':'); t=float(t or 0); d=f'{R}/build/film/{n}'; fs=sorted(os.listdir(d)); ts=[t+i*.5 for i in range(200) if (t+i*.5)*60<len(fs)][:N*2]
    for k in range(0,len(ts),N):
        im=Image.new('RGB',(W*N,H))
        for i,s in enumerate(ts[k:k+N]):
            p=Image.open(f'{d}/{fs[int(s*60)]}').resize((W,H)); ImageDraw.Draw(p).text((4,2),(n+' ' if i==0 else '')+f'{s:g}',font=F,fill='#ffe14d',stroke_width=3,stroke_fill='black'); im.paste(p,(W*i,0))
        rows.append(im)
o=Image.new('RGB',(W*N,H*len(rows))); [o.paste(r,(0,H*i)) for i,r in enumerate(rows)]; o.save(sys.argv[1],quality=88)
