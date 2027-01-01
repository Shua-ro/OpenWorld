"""Cuts the Flow pictures of the hero's cape to real pixels and makes the preview pictures (portraits in the real talk box, small figure beside today's). No repainting. py -3.14 -B Tools/Redesign/Hero_Cape/preview.py"""
import os
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
green=lambda c:c[1]>max(c[0],c[2])+40
def cut(name,k,ox,oy):
    """One colour per drawn pixel: the middle one of nine samples; green becomes clear."""
    im=Image.open(os.path.join(H,"source",name+".png")).convert("RGB"); p=im.load(); w=int((im.width-ox)/k); h=int((im.height-oy)/k); o=Image.new("RGBA",(w,h)); q=o.load()
    for y in range(h):
        for x in range(w):
            v=[p[min(im.width-1,int(ox+(x+a)*k)),min(im.height-1,int(oy+(y+b)*k))] for a in(.3,.5,.7) for b in(.3,.5,.7)]
            c=tuple(sorted(t)[4] for t in zip(*v)); q[x,y]=(0,0,0,0) if green(c) else c+(255,)
    return o
def parts(o):
    """The separate figures of a sheet, left to right."""
    a=o.getchannel("A"); col=[a.crop((x,0,x+1,o.height)).getbbox() is not None for x in range(o.width)]; out=[]; s=None
    for x,f in enumerate(col+[False]):
        if f and s is None: s=x
        if not f and s is not None:
            if x-s>8: q=o.crop((s,0,x,o.height)); out.append(q.crop(q.getbbox()))
            s=None
    return out
os.makedirs(os.path.join(H,"cut"),exist_ok=True)
# close-up: 48 drawn pixels, as today's faces
c=cut("Flow_4_Close_Cape_screen",3.155,2.4,2.1); c=c.crop((0,0,c.width//2,c.height//2)); l,t,r,b=c.getbbox(); m=(c.crop((0,0,c.width,t+30)).getbbox()); x=(m[0]+m[2])//2-24
close=c.crop((x,b-48,x+48,b)).resize((96,96),0)
bust=[]
for q in parts(cut("Flow_5_Bust_Cape_screen",3.42,3.0,3.0)):
    print("bust",q.size); w=Image.new("RGBA",(96,96)); w.paste(q,((96-q.width)//2,96-q.height)); bust.append(w)
small=parts(cut("Flow_6_Small_Figure_screen",4.73,4.0,3.75)); print("small",[q.size for q in small])
# the screen read dulls and greens the colours: every pixel takes the nearest of today's figure's colours or of these for cloak, steel and leather
import sys; sys.path.insert(0,"Tools/Redesign/Palette")
from palette import lab
rgb=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4))
HEAD=[rgb(h) for h in "fcdab1 eba482 ab6858 6f3635 2a1c1b 1e2532 272d40 354053 55667b fdfaf2 616065".split()]
WEAR=[rgb(h) for h in "181a24 222a44 2f3b60 415281 2a2b33 4a4e58 747984 a9adb3 2a1c1b 5f3026 824530 fcdab1 eba482".split()]
def dress(q,steel):  # steel: the columns where armour may show; elsewhere it is cloak
    o=q.copy(); z=o.load()
    for y in range(q.height):
        for x in range(q.width):
            c=z[x,y]
            if not c[3]: continue
            c=c[:3]; edge=any(not(0<=x+i<q.width and 0<=y+j<q.height) or not q.getpixel((x+i,y+j))[3] for i,j in((1,0),(-1,0),(0,1),(0,-1)))
            if edge and c[1]>=max(c[0],c[2]): z[x,y]=(WEAR if y>20 else HEAD)[0 if y>20 else 5]+(255,); continue
            row=HEAD if y<=20 else WEAR if steel[0]<=x<=steel[1] else [t for t in WEAR if t not in WEAR[4:8]]; l=lab(c); z[x,y]=min(row,key=lambda t:sum((u-v)**2*w for u,v,w in zip(lab(t),l,(1,2,2))))+(255,)
    return o
small=[dress(q,z) for q,z in zip(small,((6,17),(9,21),(99,99)))]
close.save(os.path.join(H,"cut","Close_serious.png"))
for n,q in zip(("serious","half_smile"),bust): q.save(os.path.join(H,"cut",f"Wide_{n}.png"))
for n,q in zip(("front","side","back"),small): q.save(os.path.join(H,"cut",f"Small_{n}.png"))
# portraits in the talk box
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
now=Image.open("Tools/Redesign/Hero_Portraits/final_B/Swordsman_serious.png").convert("RGBA")
o=Image.new("RGB",(1920,3*330),(20,18,24))
for i,(f,l) in enumerate(((now,"Today."),(close,"1. Close, like today."),(bust[1],"2. Wider, the cape shows."))):
    w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); w=box(w,"You",l,(f.crop((12,15,84,87)) if f is bust[1] else f).resize((288,288),0)); o.paste(w.crop((0,705,1920,1030)),(0,i*330))
o.save(os.path.join(H,"Portrait_In_The_Box.png"))
# small figure: today's above, new below, on the town's ground
B=Image.open("Assets/_Project/Art/Character/Hero/Body_Boots.png").convert("RGBA")
g=Image.new("RGBA",(150,112),(122,112,84,255))
for i,row in enumerate((0,2,3)):
    a=B.crop((0,row*96,96,row*96+96)); g.alpha_composite(a.crop((24,30,72,80)),(i*50+1,2))
    s=small[i]; g.alpha_composite(s,(i*50+25-s.width//2,106-s.height))
g.resize((900,672),0).convert("RGB").save(os.path.join(H,"Small_Figure.png"))
