"""poster.jpg (the trailer's still) and site/img/share.jpg (what a shared link shows)."""
import os
from PIL import Image, ImageDraw, ImageFont
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); F=lambda n,s: ImageFont.truetype(f'{R}/game/Assets/Fonts/{n}.ttf',s); L=Image.open(R+'/trailer/title.png').convert('RGBA')
def sign(im,w,x,y,a): l=L.resize((w,round(w*L.height/L.width)),Image.LANCZOS).rotate(a,Image.BICUBIC,expand=True); im.paste(l,(x,y),l)
c=Image.open(R+'/build/film/coaster/%s'%sorted(os.listdir(R+'/build/film/coaster'))[int(5.98*60)]).convert('RGB'); c.save(R+'/trailer/poster.jpg',quality=93)
h=Image.open(R+'/trailer/hero.jpg').convert('RGB').resize((1370,771),Image.LANCZOS).crop((90,115,1290,745)); sign(h,520,34,40,2.5); d=ImageDraw.Draw(h); d.text((40,556),'One lightbulb. One ladder. One mountain.',font=F('TextBold',44),fill='white',stroke_width=7,stroke_fill='#14130F'); h.save(R+'/site/img/share.jpg',quality=90)
