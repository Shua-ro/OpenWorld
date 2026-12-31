"""Exact pixels of the four skeletons from the Flow pictures in source/ (4 screen px = 1 drawn px) into views/, few colours each."""
import os
from PIL import Image
os.makedirs("views",exist_ok=True)
def native(path):
    im=Image.open(path).convert("RGB"); P=im.load(); o=Image.new("RGBA",(im.width//4,im.height//4)); q=o.load()
    for y in range(o.height):
        for x in range(o.width):
            c=[P[x*4+a,y*4+b] for a in(1,2) for b in(1,2)]; r,g,b=[sorted(v)[1] for v in zip(*c)]
            if g>r+60 and g>b+60: continue
            q[x,y]=(r,g,b,255)
    clear=lambda x,y: not(0<=x<o.width and 0<=y<o.height) or not q[x,y][3]
    for x,y in [(x,y) for x in range(o.width) for y in range(o.height) if q[x,y][3] and any(clear(x+i,y+j) for i in(-1,0,1) for j in(-1,0,1))]:
        r,g,b,a=q[x,y]
        if g>(r+b)//2+4 and not(r>190 and b<150): q[x,y]=(r,(r+b)//2,b,a)   # green that ran into the edge
    return o
def clean(im,n):
    # specks: keep the pieces of 6 or more pixels
    p=im.load(); seen=set()
    for sx in range(im.width):
        for sy in range(im.height):
            if (sx,sy) in seen or not p[sx,sy][3]: continue
            st=[(sx,sy)]; seen.add((sx,sy)); part=[]
            while st:
                x,y=st.pop(); part.append((x,y))
                for i in(-1,0,1):
                    for j in(-1,0,1):
                        a,b=x+i,y+j
                        if 0<=a<im.width and 0<=b<im.height and (a,b) not in seen and p[a,b][3]: seen.add((a,b)); st.append((a,b))
            if len(part)<6:
                for x,y in part: p[x,y]=(0,0,0,0)
    im=im.crop(im.getbbox()); return im
def snap(ims,n):
    """The same few colours for every view of one figure."""
    px=[c[:3] for im in ims for c in im.getdata() if c[3]]
    s=Image.new("RGB",(len(px),1)); s.putdata(px); pal=s.quantize(n,Image.Quantize.MAXCOVERAGE if n>64 else Image.Quantize.MEDIANCUT,kmeans=3).convert("RGB")
    cols=[c for _,c in pal.getcolors(999)]; near={}
    f=lambda c: near.setdefault(c,min(cols,key=lambda k:sum((a-b)**2 for a,b in zip(k,c))))
    for im in ims: im.putdata([f(c[:3])+(255,) if c[3] else (0,0,0,0) for c in im.getdata()])
    return ims
if __name__=="__main__":
    A,B,C,D=[native(f"source/Flow1_{i}.png") for i in(1,2,3,4)]
    # A,B start at drawn y 52, C,D at y 72
    sets={"Warrior":(A,0,60),"Archer":(B,0,60),"Mage":(C,80,144),"Giant":(D,45,144)}
    for n,(im,y0,y1) in sets.items():
        v=[clean(im.crop((x,y0,x+64,y1)),6) for x in(0,64,128)]
        if n=="Warrior": v[2]=clean(im.crop((130,y0,192,y1)),6)
        snap(v,28 if n=="Giant" else 24)
        for k,m in zip(("front","side","back"),v): m.save(f"views/{n}_{k}.png"); print(n,k,m.size)
