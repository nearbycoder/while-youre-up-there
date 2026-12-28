#!/usr/bin/env python3
"""Draws the warning signs: the icon, the logo and the men on them, from the same numbers the game uses (Scripts/UI/Ink.cs). python3 tools/art.py   -> art/*.svg, game icon, site pictures"""
import os, subprocess, sys, tempfile, math
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); Y,K,O='#FFD100','#14130F','#FF6A13'
CH=os.environ.get('CHROME','/Applications/Google Chrome.app/Contents/MacOS/Google Chrome')
def man(k,x,y,s,c=K,extra=''):
    q=[]; dot=lambda a,b,r:q.append(f'<circle cx="{x+a*s:.1f}" cy="{y+b*s:.1f}" r="{r*s:.1f}" fill="{c}"/>')
    def L(w,*p): q.append(f'<polyline points="{" ".join(f"{x+a*s:.1f},{y+b*s:.1f}" for a,b in p)}" fill="none" stroke="{c}" stroke-width="{w*s:.1f}" stroke-linecap="round" stroke-linejoin="round"/>')
    if k=='climb': dot(-.02,-.80,.105); L(.21,(-.07,-.56),(-.10,-.36)); L(.11,(-.04,-.60),(.10,-.56),(.20,-.80)); L(.11,(-.04,-.58),(.08,-.44),(.20,-.58)); L(.13,(-.09,-.32),(.05,-.24),(.16,-.12)); L(.13,(-.11,-.32),(-.02,-.12),(.14,.06))
    elif k=='fall': dot(-.30,-.24,.105); L(.21,(-.10,-.34),(.10,-.42)); L(.11,(-.10,-.36),(-.18,-.56),(-.34,-.62)); L(.11,(-.08,-.30),(-.16,-.12),(-.04,-.02)); L(.13,(.12,-.44),(.26,-.58),(.42,-.52)); L(.13,(.12,-.40),(.32,-.34),(.40,-.16))
    else: dot(0,-.86,.105); L(.22,(0,-.62),(0,-.42)); L(.10,(.10,-.66),(.15,-.36)); L(.10,(-.10,-.66),(-.15,-.36)); L(.13,(.05,-.38),(.07,-.03)); L(.13,(-.05,-.38),(-.07,-.03))
    return ''.join(q)
def ladder(x0,y0,x1,y1,wx,n,w,r,c=K):
    q=[]; ln=lambda a,b,d,e,t:q.append(f'<line x1="{a:.1f}" y1="{b:.1f}" x2="{d:.1f}" y2="{e:.1f}" stroke="{c}" stroke-width="{t}" stroke-linecap="round"/>')
    ln(x0,y0,x1,y1,w); ln(x0+wx,y0,x1+wx,y1,w)
    for i in range(n): k=.10+i*(.82/(n-1)); a,b=x0+(x1-x0)*k,y0+(y1-y0)*k; ln(a,b,a+wx,b,r)
    return ''.join(q)
def hazard(x,y,w,h,i): return f'<clipPath id="hz{i}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/></clipPath><g clip-path="url(#hz{i})">'+''.join(f'<polygon fill="{K}" points="{a:.0f},{y+h} {a+h*.8:.0f},{y+h} {a+h*1.8:.0f},{y} {a+h:.0f},{y}"/>' for a in [x-h+j*h*1.6 for j in range(int(w/h/1.6)+3)])+'</g>'
def bulb(x,y,s):
    ray=''.join(f'<line x1="{x+math.cos(a)*s*1.55:.1f}" y1="{y+math.sin(a)*s*1.55:.1f}" x2="{x+math.cos(a)*s*2.05:.1f}" y2="{y+math.sin(a)*s*2.05:.1f}" stroke="{K}" stroke-width="{s*.26:.1f}" stroke-linecap="round"/>' for a in [math.radians(d) for d in (90,45,135,0,180)])
    return f'<circle cx="{x}" cy="{y}" r="{s}" fill="#FFFDF5" stroke="{K}" stroke-width="{s*.28:.1f}"/><rect x="{x-s*.52:.1f}" y="{y-s*1.75:.1f}" width="{s*1.04:.1f}" height="{s*.85:.1f}" rx="{s*.16:.1f}" fill="{K}"/>'+ray
def icon(round_=True):
    r=214 if round_ else 0; b=f'<rect width="1024" height="1024" rx="{r}" fill="{K}"/><rect x="38" y="38" width="948" height="948" rx="{max(0,r-36)}" fill="{Y}"/>' if round_ else f'<rect width="1024" height="1024" fill="{Y}"/>'
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">{b}{ladder(134,872,404,152,150,7,46,34)}{man("fall",704,736,540)}</svg>'
def droid(mono): return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">'+('' if mono else f'<rect width="1024" height="1024" fill="{Y}"/>')+f'<g transform="translate(200 200) scale(.61)">{ladder(134,872,404,152,150,7,46,34)}{man("fall",704,736,540)}</g></svg>'
def logo():
    """The title sign, as Menu.cs hangs it on the ladder."""
    import base64; b=base64.b64encode(open(R+'/game/Assets/Fonts/Display.ttf','rb').read()).decode(); w,h=712,390; t=lambda q,y,z:f'<text x="34" y="{y}" font-family="WD" font-size="{z}" fill="{K}">{q}</text>'
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 728 408"><style>@font-face{{font-family:WD;src:url(data:font/ttf;base64,{b})}}</style><rect x="8" y="12" width="{w}" height="{h}" rx="18" fill="#000" opacity=".35"/><rect width="{w}" height="{h}" rx="18" fill="{K}"/><rect x="9" y="9" width="{w-18}" height="{h-18}" rx="11" fill="{Y}"/>{hazard(24,h-52,w-48,28,1)}{t("WHILE",108,108)}{t("YOU’RE",204,108)}{t("UP THERE",304,118)}{ladder(w-264,200,w-172,40,34,5,8,6)}{man("fall",w-104,152,172)}</svg>'
def shot(svg,out,w,h):
    with tempfile.TemporaryDirectory() as t:
        p=t+'/a.html'; open(p,'w').write(f'<style>*{{margin:0}}svg{{display:block;width:{w}px;height:{h}px}}</style>{svg}'); subprocess.run([CH,'--headless=new','--disable-gpu',f'--user-data-dir={t}/c','--hide-scrollbars','--default-background-color=00000000',f'--window-size={w},{h}',f'--screenshot={out}','file://'+p],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
if __name__=='__main__':
    os.makedirs(R+'/art',exist_ok=True); T=R+'/game/Assets/WebGLTemplates/Ladder/TemplateData'
    open(R+'/art/icon.svg','w').write(icon()); open(R+'/art/icon-full.svg','w').write(icon(False))
    for k in ('climb','fall','stand'): open(f'{R}/art/man-{k}.svg','w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-60 -110 120 125">{man(k,0,0,100,Y)}</svg>')
    shot(icon(),R+'/game/Assets/Art/Icon.png',1024,1024); shot(icon(False),R+'/game/Assets/Art/IconFull.png',1024,1024); shot(droid(False),R+'/game/Assets/Art/IconDroid.png',1024,1024); shot(droid(True),R+'/game/Assets/Art/IconMono.png',1024,1024)
    shot(logo(),R+'/trailer/title.png',2184,1224)
    for n,s,full in (('favicon',64,1),('touch-icon',180,0),('app-icon',512,0)): shot(icon(bool(full)),f'{T}/{n}.png',s,s)
