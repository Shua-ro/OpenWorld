"""Puts Elda's APPROVED close-up faces, every pixel unchanged, on a wide body that faces the same way (source/body/, the originals from Flow, 1024x1024). Saves cut/approved/ (96x96), Approved_Wide.png. py -3.14 -B Tools/Redesign/Wide_Portraits/approved_wide.py"""
import os,sys
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(H,"cut.py"),encoding="utf8").read(); exec(src[:src.index("def phase(")])
FACES=os.path.join(H,"..","Elda_Portraits","faces")
# body: picture pixels per drawn pixel, picture pixel where the close-up's left top corner falls (measured with the close-up named in BODY_OF)
GRID={"front_jacket":(10.549,253.6,221.2),"front_low":(12.017,215.2,192.4),"side_jacket":(10.291,263.1,245.8),"side_low":(10.488,261.8,233.4),"back":(10.433,262.6,193.7),"front_armour":(10.7,254.3,246.2),"side_armour":(12.234,194.1,163.2)}
USES={"front_jacket":"unimpressed commanding determined anxious","front_low":"hidden_shadow","side_jacket":"polite_smile sad cold sweet_smile","side_low":"hidden_tears","back":"hidden_back","front_armour":"armour_dry armour_glare","side_armour":"armour_quiet armour_smile"}
BODY_OF={n:b for b,v in USES.items() for n in v.split()}
OX=24; start_row=lambda b:23 if "armour" in b else 20  # where the close-up starts; the same for all faces in one outfit
def wide_body(b):
    """The drawing at one colour per drawn pixel, 96x96, and the row where the close-up starts."""
    k,x0,y0=GRID[b]; p=Image.open(os.path.join(H,"source","body",b+".jpg")).convert("RGB").load(); OY=start_row(b); o=Image.new("RGBA",(96,96)); q=o.load()
    for y in range(96):
        for x in range(96):
            X=x0+(x-OX)*k; Y=y0+(y-OY)*k
            if not(0<=X<1024-k and 0<=Y): continue
            Y=min(Y,1023-k)  # the last row goes on where the drawing is 1 to 3 rows short
            v=[p[int(X+a*k),min(1023,int(Y+c*k))] for a in(.35,.5,.65) for c in(.35,.5,.65)]; c=tuple(sorted(t)[4] for t in zip(*v))
            if c[1]>max(c[0],c[2])+40: continue
            if c[1]>max(c[0],c[2])+8: c=(c[0],max(c[0],c[2]),c[2])
            q[x,y]=fixed(c,1)+(255,)
    if b=="front_low":  # only its hat; the rest is the jacket of the other front faces
        r=wide_body("front_jacket")[0]; r.paste((0,0,0,0),(0,0,96,OY+24)); r.paste(o.crop((0,0,96,OY+24)),(0,0)); o=r
    return o,OY
def make(n):
    t,OY=wide_body(BODY_OF[n]); f=Image.open(os.path.join(FACES,f"Elda_{n}.png")).convert("RGBA").resize((48,48),0); g=f.load(); q=t.load()
    for y in range(48):
        for x in range(48):
            if g[x,y][3]: q[x+OX,y+OY]=g[x,y]
            elif y<46 and 0<x<47: q[x+OX,y+OY]=(0,0,0,0)
    return t
if __name__=="__main__":
    os.makedirs(os.path.join(H,"cut","approved"),exist_ok=True); L=[n for n in NAMES if n in BODY_OF]; page=Image.new("RGB",(5*380+40,(len(L)+4)//5*410+10),(38,34,42))
    for i,n in enumerate(L):
        t=make(n); t.save(os.path.join(H,"cut","approved",n+".png")); x,y=30+i%5*380,70+i//5*410
        text(page,(x+6,y-60),n.replace("_"," "),(240,230,210),k=3); portrait(page,x,y,t.resize((288,288),0),False,(47,73,123))
    page.save(os.path.join(H,"Approved_Wide.png"))
    for n in L:
        a=Image.open(os.path.join(FACES,f"Elda_{n}.png")).convert("RGBA").resize((48,48),0); t=Image.open(os.path.join(H,"cut","approved",n+".png")); oy=start_row(BODY_OF[n])
        print(n,"changed close-up pixels:",sum(a.getpixel((x,y))!=t.getpixel((x+OX,y+oy)) for x in range(48) for y in range(48) if a.getpixel((x,y))[3]),t.getbbox(),end="; ")
    scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120)); big=lambda p:Image.open(p).convert("RGBA").resize((288,288),0)
    hero=big("Tools/Redesign/Hero_Cape/final/Swordsman_Wide_half_smile.png"); R=[("commanding","Do not touch anything."),("sad","I should have told you."),("armour_dry","That strap is held on by hope.")]; o=Image.new("RGB",(1920,3*350-10),(20,18,24))  # the line under "sad" is made up
    for i,(n,l) in enumerate(R): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); o.paste(box(w,"Elda",l,big(os.path.join(H,"cut","approved",n+".png")),other=hero).crop((0,690,1920,1030)),(0,i*350))
    o.save(os.path.join(H,"Approved_In_The_Box.png"))
