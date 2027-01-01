"""Puts the APPROVED close-ups of Bram, Tilly, Bertram and the innkeeper, every pixel unchanged, on a wide body that faces the same way (source/body_town/, the originals from Flow, 1024x1024). Saves cut/town/ (96x96), Town_All_15.png and Town_In_The_Box.png. py -3.14 -B Tools/Redesign/Wide_Portraits/town_wide.py"""
import os,json
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(H,"cut.py"),encoding="utf8").read(); exec(src[:src.index("def phase(")])
TOWN=os.path.join(H,"..","Town_Portraits"); SETS=json.load(open(os.path.join(TOWN,"colours.json")))
# body: picture pixels per drawn pixel, picture pixel where the close-up's left top corner falls, column and row where the close-up starts, whether it is a screen read (its colours are Display P3 and are turned back to sRGB), faces
BODY={"bram_side":(10.053,302.5,235.8,26,20,False,"Bram_calm Bram_puzzled"),
 "bram_front":(10.611,257.6,191.5,24,20,False,"Bram_firm Bram_fond"),
 "tilly_front":(10.502,246.1,174.2,24,20,False,"Tilly_calm Tilly_flat Tilly_happy Tilly_surprised"),
 "tilly_side":(10.012,278.9,221.3,26,20,False,"Tilly_proud"),
 "bertram_right":(11.016,264.4,206.2,24,22,False,"Bertram_calm Bertram_approving"),
 "bertram_left":(10.632,238.0,235.5,24,22,False,"Bertram_appraising"),
 "inn_side":(11.0,261.1,178.3,25,20,False,"Innkeeper_calm Innkeeper_curious Innkeeper_smile")}
OLD={"Bram":"Party/Bram_Calm","Tilly":"Party/Tilly_Calm","Bertram":"Bertram/Bertram_Portrait","Innkeeper":"Innkeeper/Innkeeper_Calm"}
def colours(who,_c={}):
    """The 44 of the close-ups and the 20 main ones of the clothes in the old chest-up portrait: steel, apron and dress hardly show in a close-up."""
    if who not in _c:
        i=Image.open(f"Assets/_Project/Art/Npc/{OLD[who]}.png").convert("RGBA"); w,h=i.size; L=[i.getpixel((x,y)) for y in range(int(h*.62),h,2) for x in range(0,w,2)]; L=[c[:3] for c in L if c[3]>250]; t=Image.new("RGB",(len(L),1)); t.putdata(L)
        q=t.quantize(20,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE); pal=q.getpalette()[:60]; S=[tuple(c) for c in SETS[who]]+[tuple(pal[j:j+3]) for j in range(0,60,3)]; _c[who]=[(lab(c),c) for c in S]
    return _c[who]
def biggest(o):
    """Only the figure: takes away loose specks, such as the mouse pointer in a screen read."""
    q=o.load(); left={(x,y) for x in range(96) for y in range(96) if q[x,y][3]}; best=set()
    while left:
        st=[left.pop()]; g=set(st)
        while st:
            x,y=st.pop()
            for n in ((x+a,y+b) for a in(-1,0,1) for b in(-1,0,1)):
                if n in left: left.remove(n); g.add(n); st.append(n)
        best=max(best,g,key=len)
    for x in range(96):
        for y in range(96):
            if (x,y) not in best: q[x,y]=(0,0,0,0)
    return o
def srgb(c):
    """A Display P3 colour as the screen shows it, back as sRGB."""
    r,g,b=[v/255/12.92 if v<=10 else ((v/255+.055)/1.055)**2.4 for v in c]; L=(1.2249*r-.2247*g,-.042*r+1.0419*g,-.0197*r-.0786*g+1.0979*b)
    return tuple(round(255*(12.92*v if v<=.0031308 else 1.055*v**(1/2.4)-.055)) for v in (min(1,max(0,v)) for v in L))
def body(b,who):
    k,x0,y0,OX,OY,s,_=BODY[b]; im=Image.open(os.path.join(H,"source","body_town",b+".jpg")).convert("RGB"); p=im.load(); W,T=im.size; o=Image.new("RGBA",(96,96)); q=o.load(); L=colours(who)
    for y in range(96):
        for x in range(96):
            X=x0+(x-OX)*k; Y=y0+(y-OY)*k
            if not(0<=X<W-k and 0<=Y): continue
            Y=min(Y,T-1-k); v=[p[int(X+a*k),int(Y+c*k)] for a in(.35,.5,.65) for c in(.35,.5,.65)]; c=tuple(sorted(t)[4] for t in zip(*v)); c=srgb(c) if s else c
            if c[1]>max(c[0],c[2])+40: continue
            if c[1]>max(c[0],c[2])+8: c=(c[0],(c[0]+c[2])//2,c[2])
            l=lab(c); q[x,y]=min(L if y>=OY+44 else L[:44],key=lambda t:sum((u-v)**2*w for u,v,w in zip(t[0],l,(1,2,2))))[1]+(255,)
    return biggest(o)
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
    O=[n for w in ("Bram","Tilly","Bertram","Innkeeper") for v in BODY.values() for n in v[6].split() if n.startswith(w)]; page=Image.new("RGB",(4*380+30,4*410+10),(38,34,42)); row={}
    for n in O:
        w=n.split("_")[0]; i=row.get(w,0); row[w]=i+1; x,y=30+i*380,70+list(row).index(w)*410; text(page,(x+6,y-60),n.replace("_"," "),(240,230,210),k=3); portrait(page,x,y,Image.open(os.path.join(H,"cut","town",n+".png")).resize((288,288),0),False,(47,73,123))
    page.save(os.path.join(H,"Town_All_15.png"))
    big=lambda p:Image.open(p).convert("RGBA").resize((288,288),0); C=os.path.join(H,"cut"); hero=big("Tools/Redesign/Hero_Cape/final/Swordsman_Wide_half_smile.png"); elda=big(os.path.join(C,"approved","unimpressed.png")); t=lambda n:big(os.path.join(C,"town",n+".png"))
    scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120)); R=[("Bram","The gate shuts at dusk.","Bram_calm",hero),("Tilly","I had it under control.","Tilly_proud",elda),("Bertram","Show me the blade first.","Bertram_appraising",hero),("Innkeeper","You look tired, dear.","Innkeeper_smile",hero)]; o=Image.new("RGB",(1920,4*350-10),(20,18,24))  # all lines are made up
    for i,(n,l,f,g) in enumerate(R): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); o.paste(box(w,n,l,t(f),other=g).crop((0,690,1920,1030)),(0,i*350))
    o.save(os.path.join(H,"Town_In_The_Box.png"))
