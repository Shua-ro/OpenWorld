"""Cuts Elda's 15 wide faces out of the screen reads (one colour per drawn pixel, no repainting) and shows each one under its close-up. py -3.14 -B Tools/Redesign/Wide_Portraits/cut.py"""
import os,cmath
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
NAMES="unimpressed polite_smile commanding determined sad cold anxious sweet_smile hidden_shadow hidden_tears hidden_back armour_quiet armour_dry armour_smile armour_glare".split()
K=576/164  # screen pixels per drawn pixel: a sheet is 164 drawn pixels wide and was read at 576
import sys,json; sys.path.insert(0,"Tools/Redesign/Palette")
from palette import lab
def rgb(c): return tuple(int(c.lstrip("#")[i:i+2],16) for i in(0,2,4)) if isinstance(c,str) else tuple(c)
SET=json.load(open("Tools/Redesign/Elda_Portraits/colours.json")); SET=[rgb(c) for c in (SET if isinstance(SET,list) else [c for v in SET.values() for c in (v if isinstance(v,list) and not isinstance(v[0],int) else [v])])]+[(54,91,96),(46,78,85)]  # the 44 of her close-ups and two teals for the jacket, which hardly shows there
LAB=[(lab(c),c) for c in SET]
CALM=.80  # the screen read makes colours stronger than they are; measured against the close-ups
def fixed(c):
    """The nearest colour of the set."""
    l=lab(c); l=(l[0],l[1]*CALM,l[2]*CALM); return min(LAB,key=lambda t:sum((u-v)**2*w for u,v,w in zip(t[0],l,(1,2,2))))[1]
def phase(d): z=sum(v*cmath.exp(2j*cmath.pi*(i+1)/K) for i,v in enumerate(d)); return (cmath.phase(z)/2/cmath.pi*K)%K
def cut(n):
    im=Image.open(os.path.join(H,"source","screen",n+".png")).convert("RGB"); p=im.load(); W,Hh=im.size
    df=lambda a,b:sum(abs(i-j) for i,j in zip(a,b))
    ox=phase([sum(df(p[x,y],p[x+1,y]) for y in range(Hh)) for x in range(W-1)]); oy=phase([sum(df(p[x,y],p[x,y+1]) for x in range(W)) for y in range(Hh-1)])
    w,h=int((W-ox)/K),int((Hh-oy)/K); o=Image.new("RGBA",(w,h)); q=o.load()
    for y in range(h):
        for x in range(w):
            v=[p[int(ox+(x+a)*K),int(oy+(y+b)*K)] for a in(.35,.5,.65) for b in(.35,.5,.65)]; c=tuple(sorted(t)[4] for t in zip(*v))
            if c[1]>max(c[0],c[2])+40 or y<2: continue
            if c[1]>max(c[0],c[2])+8: c=(c[0],max(c[0],c[2]),c[2])   # takes the green of the ground out of rim pixels
            q[x,y]=fixed(c)+(255,)
    b=o.getbbox(); return o.crop(b),(round(ox,2),round(oy,2))
if __name__=="__main__":
    os.makedirs(os.path.join(H,"cut"),exist_ok=True); page=Image.new("RGB",(5*380+40,3*720+10),(38,34,42)); F72={}
    for i,n in enumerate(NAMES):
        o,ph=cut(n); print(n,o.size,ph); w=Image.new("RGBA",(96,96)); w.paste(o,((96-o.width)//2,96-o.height)); w.save(os.path.join(H,"cut",f"Elda_wide_{n}.png"))
        f=w.crop((12,16,84,88)).resize((288,288),0); c=Image.open(f"Tools/Redesign/Elda_Portraits/faces/Elda_{n}.png").convert("RGBA").resize((288,288),0)
        x,y=30+i%5*380,60+i//5*720; text(page,(x+6,y-58),n.replace("_"," "),(240,230,210),k=3); portrait(page,x,y,c,False,(47,73,123)); portrait(page,x,y+330,f,False,(47,73,123))
    page.save(os.path.join(H,"All_15_Wide.png"))
    scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120)); wide=lambda p:Image.open(p).convert("RGBA").crop((12,16,84,88)).resize((288,288),0)
    hero=wide("Tools/Redesign/Hero_Cape/cut/Wide_half_smile.png"); L=[("unimpressed","What are you staring at?"),("commanding","Do not touch anything."),("armour_dry","That strap is held on by hope.")]; o=Image.new("RGB",(1920,3*350-10),(20,18,24))
    for i,(n,l) in enumerate(L): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); o.paste(box(w,"Elda",l,wide(os.path.join(H,"cut",f"Elda_wide_{n}.png")),other=hero).crop((0,690,1920,1030)),(0,i*350))
    o.save(os.path.join(H,"In_The_Box.png"))
