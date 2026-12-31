"""2_Animations.gif: the necromancer's moves on the dungeon floor, at three times the game's pixels: stand, walk, raise, grave fire, bone hands, tired, hurt, fade, dying."""
import sys,os
here=os.getcwd(); sys.path.insert(0,os.path.abspath("../Skeletons")); os.chdir("../Skeletons")
from preview1 import floor,hero
bg=floor(1050,560,96,False); W=Image=None
from PIL import Image,ImageDraw,ImageFont
war,arc,burst=[Image.open(f"Skeleton_{n}.png") for n in("Warrior","Archer","Burst")]; os.chdir(here)
N=Image.open("Necromancer.png"); H=Image.open("BoneHands.png"); Z=3; Fo=ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf",24)
NX,NY=760,400; HX,HY=270,420
def cell(s,i,S,cols): return s.crop((i%cols*S,i//cols*S,i%cols*S+S,i//cols*S+S))
def put(o,p,x,y,cx,cy,z=Z,a=1.0):
    b=p.resize((p.width*z,p.height*z),0)
    if a<1: b.putalpha(b.split()[3].point(lambda v:int(v*a)))
    x,y=int(x-cx*z),int(y-cy*z); o.alpha_composite(b,(max(0,x),max(0,y)),(max(0,-x),max(0,-y)))
def oval(o,x,y,rx,ry,fill,full=True):
    g=Image.new("RGBA",o.size); d=ImageDraw.Draw(g); d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=(200,50,30,60),outline=(255,90,50,230),width=3)
    d.ellipse((x-rx*fill,y-ry*fill,x+rx*fill,y+ry*fill),fill=(230,70,40,110)); o.alpha_composite(g)
out=[];ms=[]
def frame(label,pose,t,draw=None,alpha=1.0,nx=NX):
    o=bg.copy(); ImageDraw.Draw(o).text((14,8),label,font=Fo,fill="white")
    if draw: draw(o,0)
    put(o,hero,HX,HY,hero.width//2,hero.height); put(o,cell(N,pose,128,8),nx,NY,64,116,a=alpha)
    if draw: draw(o,1)
    out.append(o.convert("RGB").quantize(128)); ms.append(t)
for _ in range(2): frame("Stands",0,450); frame("Stands",1,450)
for k in range(8): frame("Walks",(2,3,4,3)[k%4],170,nx=NX-k*6)
spots=[(470,330,war),(560,470,war),(430,500,arc)]
def marks(f):
    def d(o,l):
        if l==0: [oval(o,x,y,48,26,f) for x,y,_ in spots]
    return d
def rise(i):
    def d(o,l):
        if l==1:
            for x,y,s in spots: put(o,cell(s,24+i,96,8) if i>=0 else cell(s,0,96,8),x,y,48,76)
    return d
frame("Raises the dead",5,250); 
for k in range(8): frame("Raises the dead: hit him enough and it fails",6+k%2,170,marks(k/7))
for i in(2,1,0,-1): frame("Raises the dead",5 if i>=0 else 0,170 if i>=0 else 700,rise(i))
fx=[(270,425),(330,470),(230,480)]
def fire(n):
    def d(o,l):
        for j,(x,y) in enumerate(fx):
            k=n-j*3
            if 0<=k<4 and l==0: oval(o,x,y,66,42,k/3)
            if 4<=k<9 and l==1: put(o,burst.crop(((k-4)*56,0,(k-4)*56+56,56)),x,y,28,42)
    return d
for n in range(15): frame("Grave fire: three circles, one after another",8,140,fire(n))
def line(n):
    def d(o,l):
        if n<5 and l==0:
            g=Image.new("RGBA",o.size); q=ImageDraw.Draw(g); q.rectangle((150,372,690,448),fill=(200,50,30,60),outline=(255,90,50,230),width=3); q.rectangle((690-540*n/4,372,690,448),fill=(230,70,40,110)); o.alpha_composite(g)
        if n>=5 and l==1:
            for j in range(5):
                k=n-5-j
                if 0<=k<5: put(o,H.crop((k*56,0,k*56+56,56)),620-j*105,425,28,42,z=3)
    return d
for n in range(14): frame("Bone hands: along a marked line",9 if n>=4 else 8,140,line(n))
for a in(1,.7,.4,.15): frame("Fades away to another corner...",0,90,alpha=a)
for a in(.15,.4,.7,1): frame("...and comes back tired",10,90,alpha=a,nx=600)
for _ in range(3): frame("Tired: time to hit him",10,350,nx=600); frame("Tired: time to hit him",11,350,nx=600)
frame("Hurt",12,220,nx=600); frame("Tired: time to hit him",10,300,nx=600)
frame("Dies",12,250,nx=600); frame("Dies",13,350,nx=600); frame("Dies",14,350,nx=600); frame("Dies",15,1800,nx=600)
out[0].save("2_Animations.gif",save_all=True,append_images=out[1:],duration=ms,loop=0); print(len(out),sum(ms)/1000,os.path.getsize("2_Animations.gif")//1000)
v=Image.new("RGB",(2100,1120))
for i,k in enumerate((15,23,33,47)): v.paste(out[k].convert("RGB"),(i%2*1050,i//2*560))
v.save("source/g.png")
