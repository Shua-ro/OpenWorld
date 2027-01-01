"""Puts the APPROVED close-ups of Bram (later Tilly, Bertram and the innkeeper), every pixel unchanged, on a wide body that faces the same way (source/body_town/). Saves cut/town/ (96x96) and Town_Sample.png. py -3.14 -B Tools/Redesign/Wide_Portraits/town_wide.py"""
import os,json
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(H,"cut.py"),encoding="utf8").read(); exec(src[:src.index("def phase(")])
TOWN=os.path.join(H,"..","Town_Portraits"); SETS=json.load(open(os.path.join(TOWN,"colours.json")))
# body: picture pixels per drawn pixel, picture pixel where the close-up's left top corner falls, column and row where the close-up starts, colour strength (below 1 for a screen read), faces
BODY={"bram_side":(5.92,179.5,140.0,26,20,.8,"Bram_calm")}
def body(b,who):
    k,x0,y0,OX,OY,s,_=BODY[b]; im=Image.open(os.path.join(H,"source","body_town",b+".png")).convert("RGB"); p=im.load(); W,T=im.size; o=Image.new("RGBA",(96,96)); q=o.load(); L=[(lab(tuple(c)),tuple(c)) for c in SETS[who]]
    for y in range(96):
        for x in range(96):
            X=x0+(x-OX)*k; Y=y0+(y-OY)*k
            if not(0<=X<W-k and 0<=Y): continue
            Y=min(Y,T-1-k); v=[p[int(X+a*k),int(Y+c*k)] for a in(.35,.5,.65) for c in(.35,.5,.65)]; c=tuple(sorted(t)[4] for t in zip(*v))
            if c[1]>max(c[0],c[2])+40: continue
            if c[1]>max(c[0],c[2])+8: c=(c[0],max(c[0],c[2]),c[2])
            l=lab(c); l=(l[0],l[1]*s,l[2]*s); q[x,y]=min(L,key=lambda t:sum((u-v)**2*w for u,v,w in zip(t[0],l,(1,2,2))))[1]+(255,)
    return o
def close(n): return Image.open(os.path.join(TOWN,"faces",n+".png")).convert("RGBA").resize((48,48),0)
def make(b,n):
    OX,OY=BODY[b][3:5]; t=body(b,n.split("_")[0]); g=close(n).load(); q=t.load()
    for y in range(48):
        for x in range(48):
            if g[x,y][3]: q[x+OX,y+OY]=g[x,y]
            elif 1<y<46 and 1<x<46: q[x+OX,y+OY]=(0,0,0,0)
    return t
if __name__=="__main__":
    os.makedirs(os.path.join(H,"cut","town"),exist_ok=True)
    for b,v in BODY.items():
        for n in v[6].split():
            t=make(b,n); t.save(os.path.join(H,"cut","town",n+".png")); g=close(n); OX,OY=v[3:5]
            print(n,"changed close-up pixels:",sum(g.getpixel((x,y))!=t.getpixel((x+OX,y+OY)) for x in range(48) for y in range(48) if g.getpixel((x,y))[3]),t.getbbox())
    big=lambda p:Image.open(p).convert("RGBA").resize((288,288),0); C=os.path.join(H,"cut"); hero=big("Tools/Redesign/Hero_Cape/final/Swordsman_Wide_half_smile.png"); elda=big(os.path.join(C,"approved","unimpressed.png")); bram=big(os.path.join(C,"town","Bram_calm.png"))
    scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120)); R=[("Bram","The gate shuts at dusk.",bram,hero),("Elda","We will be quick.",elda,bram)]; o=Image.new("RGB",(1920,690),(20,18,24))  # both lines are made up
    for i,(n,l,f,g) in enumerate(R): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); o.paste(box(w,n,l,f,other=g).crop((0,690,1920,1030)),(0,i*350))
    o.save(os.path.join(H,"Town_Sample.png"))
    row=Image.new("RGB",(3*380+20,390),(38,34,42))
    for i,(n,f) in enumerate((("You",hero),("Elda",elda),("Bram",bram))): text(row,(36+i*380,10),n,(240,230,210),k=3); portrait(row,30+i*380,65,f,False,(47,73,123))
    row.save(os.path.join(H,"Town_Sample_Row.png"))
