# Cuts the Flow screen copies in source/ (4 screen pixels per drawn pixel) into final/. Horses and riders share one 96x80 cell: drawn at the same place they fit. py -3.14 sprites.py
import os
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(H,".."); S=os.path.join(H,"source"); F=os.path.join(H,"final"); A=os.path.join(R,"..","..","Assets","_Project","Art")
CW,CH=96,80
def key(c):
    r,g,b=c
    if g>r+60 and g>b+60: return "g"
    if b>105 and b>r*1.6+25 and b>g*1.6+25: return "b"
def native(name):
    im=Image.open(os.path.join(S,name)).convert("RGB"); P=im.load(); w,h=im.width//4,im.height//4; o=Image.new("RGBA",(w,h)); q=o.load(); K={}
    for y in range(h):
        for x in range(w):
            v=[P[x*4+i,y*4+j] for i in(1,2) for j in(1,2)]; c=tuple((sorted(t)[1]+sorted(t)[2])//2 for t in zip(*v)); K[x,y]=key(c); q[x,y]=(0,0,0,0) if K[x,y] else c+(255,)
    for (x,y),k in K.items():
        if k: continue
        r,g,b,a=q[x,y]; N={K.get((x+i,y+j)) for i in(-1,0,1) for j in(-1,0,1)}
        if "g" in N and "b" in N and r<75 and max(g,b)>80: q[x,y]=(0,0,0,0); continue
        if "g" in N: g=min(g,max(r,b)+2)
        if "b" in N: b=min(b,max(g,(r+g)//2)+8)
        q[x,y]=(r,g,b,255)
    return o
def big(k):
    P=k.load(); seen=set(); m=[]
    for x in range(k.width):
        for y in range(k.height):
            if P[x,y][3] and (x,y) not in seen:
                st=[(x,y)]; seen.add((x,y)); c=[]
                while st:
                    u,v=st.pop(); c.append((u,v))
                    for t in((u+i,v+j) for i in(-1,0,1) for j in(-1,0,1)):
                        if 0<=t[0]<k.width and 0<=t[1]<k.height and t not in seen and P[t][3]: seen.add(t); st.append(t)
                if len(c)>len(m): m=c
    o=Image.new("RGBA",k.size); Q=o.load()
    for t in m: Q[t]=P[t]
    return o
D=lambda a,b:2*(a[0]-b[0])**2+4*(a[1]-b[1])**2+3*(a[2]-b[2])**2
def pal(im):
    n={}
    for c in im.getdata():
        if c[3]>200: n[c[:3]]=n.get(c[:3],0)+1
    return n
def snap(im,p):
    m={}
    def f(c):
        if not c[3]: return (0,0,0,0)
        if c not in m: m[c]=min(p,key=lambda a:D(a,c))+(255,)
        return m[c]
    im.putdata([f(c) for c in im.getdata()]); return im
def cell(im,x,y,w=CW,h=CH):
    o=Image.new("RGBA",(w,h)); o.paste(im,(x,y)); return o
def ground(w,h):
    o=Image.new('RGBA',(w,h)); ImageDraw.Draw(o).ellipse((w-61,h-9,w-13,h-1),fill=(20,18,30,84)); return o
def shadow(im):
    o=im.copy(); o.putdata([c if 0<c[3]<200 else (0,0,0,0) for c in o.getdata()]); return o
def solid(im):
    o=im.copy(); o.putdata([c if c[3]>200 else (0,0,0,0) for c in o.getdata()]); return o
DY={"Brown":0,"Black":0,"Tan":1,"Grey":9}
def horse(n):
    o=Image.open(os.path.join(R,"Horses","final",f"Horse_{n}.png")).convert("RGBA")
    return o.transpose(0) if n in("Brown","Grey") else o
def trot(n):
    o=horse(n); b=solid(o); p=list(pal(b)); im=native(f"Flow_Trot_{n}.png"); w=im.width//3; out=Image.new("RGBA",(CW*6,CH)); X,Y=17+4,4+DY[n]+16; q=b.load(); d=-DY[n]; off=[]
    for k in range(6):
        c=big(im.crop((k%3*w,k//3*66,k%3*w+w,k//3*66+66))); c=snap(c,p); C=c.load()
        best=min(((sum(D(q[x,y],C[x+17+i,y+4+DY[n]+j]) for x in range(20,60,2) for y in range(2 if n!="Grey" else 0,26+d,2) if q[x,y][3] and 0<=x+17+i<w and C[x+17+i,y+4+DY[n]+j][3]),abs(i)+abs(j),i,j) for i in(-1,0,1) for j in(-1,0,1))); off.append(best[2:])
        f=Image.new("RGBA",(CW,CH)); f.alpha_composite(ground(*o.size),(X,Y)); f.alpha_composite(cell(c,4-best[2],16-best[3]))
        # the approved head, saddle and back over it: the same in every frame
        t=Image.new("RGBA",b.size); T=t.load()
        for x in range(b.width):
            for y in range(b.height):
                if q[x,y][3] and ((x>=14 and y<=26+d) or (21<=x<=38 and y<=36+d) or (x>=48 and y<=24+(d if n!='Grey' else 0))): T[x,y]=q[x,y]
        L=f.load()
        for x in range(b.width):
            for y in range(0,25):
                if x>=20 and (y<20+d or (x>=(51 if n!='Grey' else 53) and y<=22)) and q[x,y][3]==0: L[X+x,Y+y]=(0,0,0,0)
        f.alpha_composite(t,(X,Y)); out.paste(f,(k*CW,0))
    print(n,off); return out
SHEET={"Hero":(os.path.join(A,"Character","Hero","Body_Boots.png"),),"Elda":(os.path.join(R,"Rank_Unconfirmed","final","Elda_Armour.png"),),"Tilly":(os.path.join(R,"Rank_Unconfirmed","final","Tilly.png"),),"Bram":(os.path.join(A,"World","Ashford","People","Guard3_Old.png"),)}
def sheet(n): return Image.open(SHEET[n][0]).convert("RGBA").crop((0,0,288,384))
def person(im,n,legs=None):
    amber=lambda c:c[0]>200 and c[1]>150 and c[2]<150 and c[0]-c[2]>90
    o=big(im); r=o.copy(); o=snap(o,[c for c,v in pal(sheet(n)).items() if v>3 or(n=="Bram" and amber(c))])
    if legs: # the hero's trousers and boots without the blue of his hair, Bram's lantern without skin colours
        w=pal(sheet(n)); low=snap(r,[c for c in w if amber(c) or c[0]<150] if n=="Bram" else list(pal(sheet(n).crop((0,69,96,76))))+[c for c in w if max(c)-min(c)<22 and w[c]>3]); o.putdata([l if l[3] and legs(k%o.width,k//o.width) else c for k,(c,l) in enumerate(zip(o.getdata(),low.getdata()))])
    return o
def rider(name,src,k,n,hand):
    c=native(src).crop((k%3*90,k//3*96,k%3*90+90,k//3*96+96)); P=c.load(); hx,hy=hand
    for x in range(90):
        for y in range(96):
            if x>=hx and y>=hy and not(n=="Bram" and x==SPEAR): P[x,y]=(0,0,0,0)
    if n=="Bram":
        for y in range(hy,53+12):
            for x in(SPEAR-1,SPEAR,SPEAR+1):
                u=P[x,40]; P[x,y]=u if u[3] else P[x,y]
    m=cell(person(c,n,{"Hero":lambda x,y:y>=51,"Bram":lambda x,y:y>=48 and x<52}.get(n)),-3+4,-28+16+2)
    # in the saddle, not on it: its raised back and front cover the rider
    h=WITH[n]; B=horse(h).load(); M=m.load()
    for x in(*range(20,27),*range(34,39)):
        for y in range(0,(19 if x<30 else 18)-DY[h]):
            if B[x,y][3]>200: M[21+x,20+DY[h]+y]=(0,0,0,0)
    return m
WITH={"Hero":"Brown","Elda":"Grey","Tilly":"Tan","Bram":"Black"}
SPEAR=61
if __name__=="__main__":
    os.makedirs(F,exist_ok=True); sv=lambda i,n:(i.save(os.path.join(F,n+".png")),print(n,i.size,i.getbbox()))
    for n in DY:
        sv(trot(n),"Trot_"+n); o=horse(n); s=Image.new("RGBA",(CW,CH)); s.alpha_composite(o,(21,20+DY[n])); sv(s,"Stand_"+n)
    sv(rider("Hero","Flow_Riders.png",0,"Hero",(57,51)),"Ride_Hero"); sv(rider("Elda","Flow_Riders.png",1,"Elda",(57,50)),"Ride_Elda"); sv(rider("Elda","Flow_Riders.png",2,"Elda",(57,50)),"Ride_Elda_Look")
    sv(rider("Tilly","Flow_Riders_Tilly.png",3,"Tilly",(56,51)),"Ride_Tilly"); sv(rider("Bram","Flow_Riders.png",4,"Bram",(58,48)),"Ride_Bram")
    p=native("Flow_Poses.png"); sv(cell(person(p.crop((0,72,90,144)),"Hero",lambda x,y:x<39 and y>=18),2+4,-3+16),"Down_Hero")
    for k,n,r,f in((1,"Bram",1,"Bram_Sleeve"),(2,"Tilly",2,"Tilly_Strap")):
        o=shadow(sheet(n).crop((0,r*96,96,r*96+96))); o.alpha_composite(cell(person(p.crop((k*90,72,k*90+90,144)),n,(lambda x,y:y>=45) if n=="Bram" else None),-2,17,96,96)); sv(o,f)
    r=Image.open(os.path.join(S,"Flow_Road.png")).convert("RGB"); g=Image.new("RGBA",(640,360)); G=g.load(); q=r.load()
    for y in range(360):
        for x in range(640): G[x,y]=q[min(1343,int((x+.5)*2.1)),min(755,int((y+.5)*2.1))]+(255,)
    P=[(77,84,36),(93,97,38),(107,109,41),(119,118,49),(131,130,58),(122,103,74),(101,85,60),(130,111,80),(152,130,100),(222,206,150),(66,72,32)]
    sv(snap(g,P).convert("RGB"),"Ride_Road")
