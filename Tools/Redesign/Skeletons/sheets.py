"""Animation sheets of the skeletons: cuts the pose pictures in source/, snaps them to few colours, adds the small in-between steps by moving pixels.
Sheet: 8 columns (stand, breath, walk 1, walk 2, walk 3, wind-up, strike, hurt), rows Down, Right, Up, and row 4 = falling apart (3). Cells 96, giant 144. Feet at cell pixel y FOOT."""
import os
from PIL import Image, ImageDraw
from cut import native
from pose_guides import views
EM=[(255,206,96),(240,130,40),(255,150,40),(200,80,30)]
def big(n):
    """The whole picture in drawn pixels, from its screen parts."""
    g=n=="Giant"; o=Image.new("RGBA",(480,270) if g else (384,216))
    P=[native(f"source/{n}_{i}.png") for i in range(1,7 if g else 5)]
    if g: at=[(0,0),(192,0),(384,0),(0,135),(192,135),(384,135)]
    else:
        at=[(0,36),(192,36),(0,120),(192,120)]
        P[0]=P[0].crop((0,0,192,72)); P[1]=P[1].crop((0,0,192,72))
    for p,a in zip(P,at): o.paste(p,a)
    return o
def parts(im):
    p=im.load(); seen=set(); out=[]
    for sx in range(im.width):
        for sy in range(im.height):
            if (sx,sy) in seen or not p[sx,sy][3]: continue
            st=[(sx,sy)]; seen.add((sx,sy)); part=[]
            while st:
                x,y=st.pop(); part.append((x,y))
                for i in(-1,0,1):
                    for j in(-1,0,1):
                        q=(x+i,y+j)
                        if 0<=q[0]<im.width and 0<=q[1]<im.height and q not in seen and p[q][3]: seen.add(q); st.append(q)
            out.append(part)
    return [k for k in out if len(k)>=4]
def poses(n):
    """12 poses, each on a canvas of its cell's middle: (picture, x of the cell's middle, y of the feet line)."""
    im=big(n); cw,ch=im.width//6,im.height//2; C=[Image.new("RGBA",im.size) for _ in range(12)]; p=im.load()
    for k in parts(im):
        x=(min(a for a,_ in k)+max(a for a,_ in k))/2; y=max(b for _,b in k)
        i=min(5,int(x//cw))+(6 if y>=ch+1 else 0); q=C[i].load()
        for a in k: q[a]=p[a]
    return C,cw,ch
def shift(im,dx,dy,y0,y1):
    """Move the rows y0..y1 of a cell."""
    o=im.copy(); s=im.crop((0,y0,im.width,y1)); o.paste((0,0,0,0),(0,y0,im.width,y1)); t=Image.new("RGBA",im.size); t.paste(s,(dx,y0+dy)); o.alpha_composite(t); return o
def outline(k,dark):
    """The dark pixels of the edge get one colour, so the outline does not flicker between two poses."""
    p=k.load(); S=k.width; e=[(x,y) for x in range(S) for y in range(S) if p[x,y][3] and sum(p[x,y][:3])<240 and any(not(0<=a<S and 0<=b<S) or not p[a,b][3] for a,b in((x+1,y),(x-1,y),(x,y+1),(x,y-1)))]
    for q in e: p[q]=dark
def make(n):
    S=144 if n=="Giant" else 96; F=S-24 if n=="Giant" else 76; C,cw,ch=poses(n); V=views(n); H=22 if n=="Giant" else 9
    rows=[]
    for v in range(3):
        s=V[v]; feet=[x for x in range(s.width) for y in range(s.height-3,s.height) if s.getpixel((x,y))[3]]
        if n=="Mage": feet=[x for x in range(s.width) for y in range(s.height-6,s.height-2) if s.getpixel((x,y))[3] and (6<x<26 or v==1 and x<24 or v==2 and x>8)]
        if n=="Warrior" and v==0: feet=[x for x in feet if x<21]
        mid=(min(feet)+max(feet)+1)//2; stand=Image.new("RGBA",(S,S)); stand.paste(s,(S//2-mid,F-s.height)); off=mid-s.width//2
        def cell(i):
            c=C[i]; bot=(i//6+1)*ch-6; x0=(i%6)*cw+cw//2+off; b=c.getbbox(); o=Image.new("RGBA",(S,S))
            o.paste(c.crop((x0-S//2,0,x0+S//2,c.height)).crop((0,bot-F,S,bot-F+S)),(0,0)); return o
        wind,hit,walk=cell(v),cell(3+v),cell(6+v)
        hip=F-H; breath=shift(stand,0,1,0,hip)
        hurt=shift(shift(stand,-1 if v==1 else 1,0,0,hip),-1 if v==1 else 1,1,0,hip-(24 if n=="Giant" else 8))
        if v==1: w=[walk,stand,walk]
        elif n=="Giant": w=[shift(walk,1,1,0,hip),stand,shift(stand,-1,1,0,hip)]
        else:
            m=S//2; r=8 if n!="Mage" else 9; h=6 if n!="Mage" else 5; two=walk.copy(); legs=walk.crop((m-r,F-h,m+r,F+2)).transpose(Image.Transpose.FLIP_LEFT_RIGHT); two.paste(legs,(m-r,F-h)); w=[walk,stand,two]
        rows.append([stand,breath,*w,wind,hit,hurt])
    mid=0; s=V[0]; death=[]
    for i in(9,10,11):
        c=C[i]; b=c.getbbox(); o=Image.new("RGBA",(S,S)); x0=(i%6)*cw+cw//2; bot=2*ch-6
        o.paste(c.crop((x0-S//2,bot-F,x0+S//2,bot-F+S)),(0,0)); death.append(o)
    rows.append(death)
    px=[c[:3] for r in rows for f in r for c in f.get_flattened_data() if c[3]]; q=Image.new("RGB",(len(px),1)); q.putdata(px)
    cols=[c for _,c in q.quantize(26,Image.Quantize.MEDIANCUT,kmeans=3).convert("RGB").getcolors(999)]+(EM if n=="Mage" else [])
    near={}; f=lambda c: near.setdefault(c,min(cols,key=lambda k:sum((a-b)**2 for a,b in zip(k,c))))
    out=Image.new("RGBA",(S*8,S*4)); sh={"Giant":(24,6),"Mage":(12,4)}.get(n,(10,3))
    for y,r in enumerate(rows):
        for x,k in enumerate(r):
            k.putdata([f(c[:3])+(255,) if c[3] else (0,0,0,0) for c in k.get_flattened_data()])
            outline(k,min(cols,key=sum))
            if y<3: g=Image.new("RGBA",k.size); ImageDraw.Draw(g).ellipse((S//2-sh[0],F-1-sh[1],S//2+sh[0]-1,F-1+sh[1]),fill=(0,0,0,70)); g.alpha_composite(k); k=g
            out.paste(k,(x*S,y*S))
    out.save(f"Skeleton_{n}.png"); return out
if __name__=="__main__":
    for n in("Warrior","Archer","Mage","Giant"):
        o=make(n); z=2 if n!="Giant" else 1; bg=Image.new("RGBA",o.size,(64,78,94,255)); bg.alpha_composite(o); bg.resize((o.width*z,o.height*z),0).convert("RGB").save(f"source/look_{n}.png")
