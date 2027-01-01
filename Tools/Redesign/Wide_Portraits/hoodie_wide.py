"""Puts the hero's 16 APPROVED close-ups (../Hero_Portraits/final_B/), every pixel unchanged, on a wide HOODIE body that faces the same way (source/body_hoodie/, the originals from Flow, 1024x1024). For talks before the armour scene. Saves cut/hoodie/ (96x96), Hoodie_All_16.png and Hoodie_In_The_Box.png. py -3.14 -B Tools/Redesign/Wide_Portraits/hoodie_wide.py"""
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(H,"town_wide.py"),encoding="utf8").read().replace("__file__",repr(os.path.join(H,"town_wide.py"))); exec(src[:src.index("if __name__")])
FACES=os.path.join(H,"..","Hero_Portraits","final_B")
# body: picture pixels per drawn pixel, picture pixel where the close-up's left top corner falls, column and row where the close-up starts, faces
BODY={"front":(8.135,313.3,235.0,24,20,"resolute sorrow stunned proud frozen_smile"),
 "right":(8.98,338.1,206.8,30,20,"serious deadpan puzzled shocked confused"),
 "tilt":(8.77,332.9,214.6,30,20,"half_smile uneasy tired"),
 "scared":(9.07,335.5,205.3,30,20,"scared"),
 "left":(8.435,296.6,240.9,18,20,"wonder awkward")}
ORDER="serious deadpan half_smile resolute puzzled wonder uneasy sorrow shocked awkward tired stunned confused scared proud frozen_smile".split()
def close(n):
    """The approved close-up. Only in "scared" his hood stood higher than on the body, so the cloth beside face and neck is taken off there and comes from the drawing."""
    i=Image.open(os.path.join(FACES,f"Swordsman_{n}.png")).convert("RGBA").resize((48,48),0)
    if n=="scared":
        q=i.load()
        for y in range(28,48):
            s=[x for x in range(48) if q[x,y][:3] in SKIN]; [q.__setitem__((x,y),(0,0,0,0)) for x in range(48) if not s[0]<=x<=s[-1]+1]
    if n=="confused":  # the user wanted him clueless, not annoyed: eyes, brows and mouth of the approved cape face, which lies 1 right and 9 down of this one, in the colours of the close-ups
        q=i.load(); w=Image.open(os.path.join(H,"..","Hero_Cape","final","Swordsman_Wide_confused.png")).convert("RGBA").load(); L=[(lab(c),c) for c in {c[:3] for m in ("confused","serious","wonder") for c in Image.open(os.path.join(FACES,f"Swordsman_{m}.png")).convert("RGBA").get_flattened_data() if c[3]} if c not in ((97,96,101),(56,59,67))]+[(lab((201,218,228)),(201,218,228))]  # without the two greys of the hood, with the pale grey of "scared" for the shade on the eye whites
        for x0,y0,x1,y1 in ((12,11,39,24),(20,33,31,40)):
            for y in range(y0,y1):
                for x in range(x0,x1):
                    c=w[x+29,y+11]
                    if c[3] and q[x,y][3] and not(y<17 and max(c[:3])<110 and max(q[x,y][:3])<125): l=lab(c[:3]); q[x,y]=min(L,key=lambda t:sum((u-v)**2 for u,v in zip(t[0],l)))[1]+(255,)
    return i
SKIN={(201,218,228),(125,156,196),(253,250,242)}
def opened(b): return Image.open(os.path.join(H,"source","body_hoodie",b+".jpg")).convert("RGB")
def cloth(_c=[]):
    """The 8 main greys of the hoodie, the same for all bodies."""
    if not _c:
        i=opened("front").crop((287,710,743,1014)); q=i.quantize(8,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE); p=q.getpalette()[:24]; _c.extend(tuple(p[j:j+3]) for j in range(0,24,3))
    return _c
def body(b):
    k,x0,y0,OX,OY,f=BODY[b]; im=opened(b); p=im.load(); W,T=im.size; o=Image.new("RGBA",(96,96)); q=o.load()
    F=[(lab(c),c) for c in {c[:3] for c in close(f.split()[0]).get_flattened_data() if c[3]}]; C=[(lab(c),c) for c in cloth()]
    for y in range(96):
        for x in range(96):
            X=x0+(x-OX)*k; Y=y0+(y-OY)*k
            if not(0<=X<W-k and 0<=Y): continue
            Y=min(Y,T-1-k); v=[p[int(X+a*k),int(Y+c*k)] for a in(.35,.5,.65) for c in(.35,.5,.65)]; c=tuple(sorted(t)[4] for t in zip(*v))
            if c[1]>max(c[0],c[2])+40: continue
            if c[1]>max(c[0],c[2])+8: c=(c[0],(c[0]+c[2])//2,c[2])
            l=lab(c); q[x,y]=min([t for t in F+C if t[1][0]<=t[1][2]] if y>OY+48 else F+C if y>=OY+34 else [t for t in F if y>OY+2 and OX<x<OX+47 or y>OY+26 or t[1][0]<=t[1][2]],key=lambda t:sum((u-v)**2*w for u,v,w in zip(t[0],l,(1,2,2))))[1]+(255,)
    return biggest(o)
def make(b,n):
    OX,OY=BODY[b][3:5]; t=body(b); g=close(n).load(); q=t.load()
    for y in range(48):
        for x in range(48):
            if g[x,y][3]: q[x+OX,y+OY]=g[x,y]
            elif 1<y<46 and 1<x<46 and not(n=="scared" and y>27): q[x+OX,y+OY]=(0,0,0,0)
    return t
if __name__=="__main__":
    D=os.path.join(H,"cut","hoodie"); os.makedirs(D,exist_ok=True); page=Image.new("RGB",(4*380+30,4*410+10),(38,34,42))
    for b,v in BODY.items():
        for n in v[5].split():
            t=make(b,n); t.save(os.path.join(D,n+".png")); g=close(n); OX,OY=v[3:5]
            print(n,"changed close-up pixels:",sum(g.getpixel((x,y))!=t.getpixel((x+OX,y+OY)) for x in range(48) for y in range(48) if g.getpixel((x,y))[3]),t.getbbox())
    big=lambda p:Image.open(p).convert("RGBA").resize((288,288),0); h=lambda n:big(os.path.join(D,n+".png"))
    for i,n in enumerate(ORDER): x,y=30+i%4*380,70+i//4*410; text(page,(x+6,y-60),n.replace("_"," "),(240,230,210),k=3); portrait(page,x,y,h(n),False,(47,73,123))
    page.save(os.path.join(H,"Hoodie_All_16.png"))
    C=os.path.join(H,"cut"); e=lambda n:big(os.path.join(C,"approved",n+".png")); t=lambda n:big(os.path.join(C,"town",n+".png"))
    scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120)); o=Image.new("RGB",(1920,4*350-10),(20,18,24))  # all lines are made up
    for i,(w,l,f,g) in enumerate([("Elda","You stare at walls a lot.",e("unimpressed"),h("deadpan")),("You","Sure. Dusk. Got it.",h("half_smile"),t("Bram_calm")),("Tilly","I had it under control.",t("Tilly_proud"),h("wonder")),("You","The blade stays with me.",h("resolute"),t("Bertram_appraising"))]):
        s=Image.new("RGB",(1920,1080)); s.paste(scene,(0,0)); o.paste(box(s,w,l,f,other=g).crop((0,690,1920,1030)),(0,i*350))
    o.save(os.path.join(H,"Hoodie_In_The_Box.png"))
