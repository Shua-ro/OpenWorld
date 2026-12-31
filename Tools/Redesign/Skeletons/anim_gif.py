"""2_Animations.gif: every skeleton from the front and the side: stand, walk, attack (with arrow and burst), hurt, fall apart."""
from PIL import Image, ImageDraw, ImageFont
from preview1 import floor
import random; random.seed(3)
N=["Warrior","Archer","Mage","Giant"]; Z=3; Fo=ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf",20)
sh={n:Image.open(f"Skeleton_{n}.png") for n in N}; arrow=Image.open("Skeleton_Arrow.png"); burst=Image.open("Skeleton_Burst.png")
def fr(n,c,r):
    S=144 if n=="Giant" else 96; return sh[n].crop((c*S,r*S,c*S+S,r*S+S)),S,S-24 if n=="Giant" else 76
X=[130,380,690,1010]; bg=floor(1200,760,96,False); seq=[]
#   label, column, ms
for _ in range(2): seq+=[("Stand",0,500),("Stand",1,400)]
for _ in range(3): seq+=[("Walk",c,150) for c in(2,3,4,3)]
for _ in range(2): seq+=[("Attack",5,350),("Attack",5,350)]+[("Attack",6,90)]*5+[("Stand",0,350)]
seq+=[("Hurt",7,160),("Stand",0,300)]+[("Death",("d",0),160),("Death",("d",1),160),("Death",("d",2),1300)]
out=[];ms=[];k=0;prev=None
for lab,c,t in seq:
    k=k+1 if (c==6 and prev==6) else 0; prev=c
    im=bg.copy(); d=ImageDraw.Draw(im); d.text((14,8),lab,font=Fo,fill="white")
    for j,row in enumerate((0,1)):
        y=(350,720)[j]
        for n,x in zip(N,X):
            p,S,F=fr(n,c[1],3) if isinstance(c,tuple) else fr(n,c,row)
            b=p.resize((S*Z,S*Z),0); im.alpha_composite(b,(max(0,x-S*Z//2),y-F*Z),(max(0,S*Z//2-x),0))
            if n=="Archer" and c==6 and j==1: a=arrow.resize((arrow.width*Z//1*1,arrow.height*Z),0); im.alpha_composite(a,(x+30+k*28,y-55))
            if n=="Mage" and c==6 and j==1: 
                e=burst.crop((k*56,0,k*56+56,56)); e=e.resize((252,252),0); im.alpha_composite(e,(x+25,y-190))
    out.append(im.convert("RGB").quantize(128)); ms.append(t)
out[0].save("2_Animations.gif",save_all=True,append_images=out[1:],duration=ms,loop=0); print(len(out))
out[-1].convert("RGB").save("source/g1.png"); 
i=[n for n,s in enumerate(seq) if s[1]==6][2]; w=[n for n,s in enumerate(seq) if s[1]==5][0]
v=Image.new("RGB",(1200,1520)); v.paste(out[w].convert("RGB"),(0,0)); v.paste(out[i].convert("RGB"),(0,760)); v.save("source/g2.png")
