# Cuts the four Flow pictures (source/) into pieces/: green taken out, back to drawn pixels. py -3.14 -B cut.py
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); P=os.path.join(H,"pieces"); os.makedirs(P,exist_ok=True)
def green(r,g,b): return g>max(r,b)+60 and g>140
def native(name,w,h):
    """one drawn pixel = the median of the middle of its square"""
    S=Image.open(os.path.join(H,"source",name)).convert("RGB"); p=S.load(); o=Image.new("RGBA",(w,h)); q=o.load(); k=S.width/w
    for y in range(h):
        for x in range(w):
            v=[p[min(S.width-1,int((x+a)*k)),min(S.height-1,int((y+b)*k))] for a in(.3,.5,.7) for b in(.3,.5,.7)]
            r,g,b=(sorted(c)[4] for c in zip(*v))
            if green(r,g,b): continue
            if g>max(r,b)+12: g=max(r,b)                     # green light on the outline
            q[x,y]=(r,g,b,255)
    return o
def blobs(im,least):
    a=im.getchannel("A").load(); seen=set(); out=[]
    for y in range(im.height):
        for x in range(im.width):
            if a[x,y] and (x,y) not in seen:
                st=[(x,y)]; seen.add((x,y)); pts=[]
                while st:
                    cx,cy=st.pop(); pts.append((cx,cy))
                    for i in(-2,-1,0,1,2):
                        for j in(-2,-1,0,1,2):
                            n=(cx+i,cy+j)
                            if 0<=n[0]<im.width and 0<=n[1]<im.height and n not in seen and a[n]: seen.add(n); st.append(n)
                if len(pts)>least:
                    xs,ys=zip(*pts); m=Image.new("RGBA",im.size); mp=m.load(); ip=im.load()
                    for pt in pts: mp[pt]=ip[pt]
                    box=(min(xs),min(ys),max(xs)+1,max(ys)+1); out.append((box,m.crop(box)))
    return out
def rows(L,split): return sorted((b for b in L if b[0][1]<split),key=lambda b:b[0][0]),sorted((b for b in L if b[0][1]>=split),key=lambda b:b[0][0])
def flat(c,n):
    a=c.getchannel("A"); o=c.convert("RGB").quantize(n,method=Image.Quantize.MEDIANCUT,kmeans=3,dither=0).convert("RGBA"); o.putalpha(a); return o
def save(c,n): c.save(os.path.join(P,n+".png")); print(n,c.size)
top,low=rows(blobs(native("Hall.jpg",384,216),60),100)
for n,(b,c) in zip(("Counter","Wall","Banner"),top): save(flat(c,24),n)
for n,(b,c) in zip(("Table","Board","Crystal","Card"),low): save(flat(c,24),n)
top,low=rows(blobs(native("People.jpg",384,216),60),100)
for n,(b,c) in zip(("Clerk","Man","Woman","Cloak","Mail"),low): save(flat(c,24),n)
# faces: one scale for each sheet, feet of the bust on the lower edge of a 96x96 cell
def faces(sheet,names):
    big=blobs(native(sheet,672,378),800); big.sort(key=lambda b:b[0][0]); assert len(big)==len(names),len(big)
    k=min(1,94/max(b[1].height for b in big),96/max(b[1].width for b in big))
    S=Image.open(os.path.join(H,"source",sheet)); w=round(672*k); h=round(378*k)
    small=blobs(native(sheet,w,h),200); small.sort(key=lambda b:b[0][0])
    for n,(b,c) in zip(names,small):
        o=Image.new("RGBA",(96,96)); o.alpha_composite(c,((96-c.width)//2,96-c.height)); save(flat(o,44),n)
faces("Clerk_Faces.jpg",("Clerk_calm","Clerk_surprised","Clerk_smile"))
faces("Adventurer_Faces.jpg",("Man_calm","Man_curious","Woman_calm","Woman_surprised"))
