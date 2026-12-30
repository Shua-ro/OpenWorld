# Cuts the four horses out of the Flow screen copies, one colour per drawn pixel (32 per tile), into final/. py -3.14 cut.py
import os,sys
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode=True; sys.path.insert(0,os.path.join(H,"..","Ashford_Town"))
from cut import flat
os.makedirs(os.path.join(H,"final"),exist_ok=True)
def phase(P,w,h):
    best=None
    for a in range(4):
        for b in range(4):
            s=0
            for y in range(b,h-4,4):
                for x in range(a,w-4,4):
                    p,q=P[x,y],P[x+3,y+3]; s+=sum(abs(p[i]-q[i]) for i in(0,1,2))
            if best is None or s<best[0]: best=(s,a,b)
    return best
def native(name):
    im=Image.open(os.path.join(H,"source",name)).convert("RGB"); P=im.load(); s,ax,ay=phase(P,*im.size); print(name,s,ax,ay)
    w,h=(im.width-ax)//4,(im.height-ay)//4; o=Image.new("RGBA",(w,h)); q=o.load()
    for y in range(h):
        for x in range(w):
            r,g,b=[sorted(v)[1] for v in zip(*[P[ax+x*4+i,ay+y*4+j] for i in(1,2) for j in(1,2)])]
            q[x,y]=(0,0,0,0) if g>r+60 and g>b+60 else (r,g,b,255)
    s=o.copy().load()
    for x in range(w):
        for y in range(h):
            r,g,b,a=q[x,y]
            if a and g>max(r,b)+2 and any(not(0<=x+i<w and 0<=y+j<h) or s[x+i,y+j][3]==0 for i in(-1,0,1) for j in(-1,0,1)): q[x,y]=(r,(r+b)//2,b,255)
    return o
for f,l,r in(("Flow_Horses_Top.png","Horse_Brown","Horse_Black"),("Flow_Horses_Bottom.png","Horse_Grey","Horse_Tan")):
    n=native(f); m=100
    for k,name in((n.crop((0,0,m,n.height)),l),(n.crop((m,0,n.width,n.height)),r)):
        # only the biggest piece: no stray specks
        P=k.load(); seen=set(); big=[]
        for x in range(k.width):
            for y in range(k.height):
                if P[x,y][3] and (x,y) not in seen:
                    st=[(x,y)]; seen.add((x,y)); c=[]
                    while st:
                        u,v=st.pop(); c.append((u,v))
                        for i in(-1,0,1):
                            for j in(-1,0,1):
                                t=(u+i,v+j)
                                if 0<=t[0]<k.width and 0<=t[1]<k.height and t not in seen and P[t][3]: seen.add(t); st.append(t)
                    if len(c)>len(big): big=c
        o=Image.new("RGBA",k.size); Q=o.load()
        for c in big: Q[c]=P[c]
        o=flat(o.crop(o.getbbox()),10); o.save(os.path.join(H,"final",name+".png")); print(name,o.size,len(o.getcolors(9999)))
# The soft shadow on the ground, as people have it in their pictures: 3 pixels below the hooves
from PIL import ImageDraw
for n in("Brown","Black","Grey","Tan"):
    p=os.path.join(H,"final",f"Horse_{n}.png"); i=Image.open(p); w,h=i.size; o=Image.new("RGBA",(w+4,h+3)); x0,x1=(12,60) if n in("Brown","Grey") else (6,54)
    ImageDraw.Draw(o).ellipse((x0,h-6,x1,h+2),fill=(20,18,30,84)); o.alpha_composite(i,(2,0)); o.save(p)
