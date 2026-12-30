# Rough guides for Flow: the small figures sitting on flat blue horse shapes (cut away later), and the three poses. 3 x 2 cells of 160x135 drawn pixels, 4 screen pixels each. py -3.14 rider_guide.py
import os
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(H,".."); A=os.path.join(R,"..","..","Assets","_Project","Art")
BLUE=(0,0,255,255); OX,OY=45,62
SEAT={"Brown":(29,21),"Grey":(29,12),"Tan":(29,20),"Black":(29,21)}
FIG={"Hero":os.path.join(A,"Character","Hero","Body_Boots.png"),"Elda":os.path.join(R,"Rank_Unconfirmed","final","Elda_Armour.png"),"Tilly":os.path.join(R,"Rank_Unconfirmed","final","Tilly.png"),"Bram":os.path.join(A,"World","Ashford","People","Guard3_Old.png")}
LEG={"Hero":((44,46,62),(120,70,40)),"Elda":((58,68,94),(40,46,66)),"Tilly":((92,60,46),(120,74,48)),"Bram":((66,54,74),(34,30,40))}
def fig(n,row): 
    c=Image.open(FIG[n]).convert("RGBA").crop((0,row*96,96,row*96+96)); q=c.load()
    for y in range(96):
        for x in range(96):
            if q[x,y][3]<200: q[x,y]=(0,0,0,0)
    return c
def oy(h): return OY+{"Grey":9,"Tan":1}.get(h,0)
def shape(h):
    i=Image.open(os.path.join(R,"Horses","final",f"Horse_{h}.png")).convert("RGBA")
    if h in("Brown","Grey"): i=i.transpose(0)
    i.putdata([BLUE if p[3]>200 else (0,0,0,0) for p in i.getdata()]); return i
def ride(g,cx,cy,h,n):
    s=SEAT[h]; X,Y=cx+OX,cy+oy(h); g.alpha_composite(shape(h),(X,Y)); sx,sy=X+s[0],Y+s[1]
    f=fig(n,2); f.paste((0,0,0,0),(0,69,96,96)); d=ImageDraw.Draw(g); c,b=LEG[n]; O=(12,8,16)
    k,t=(sx+6,sy+7),(sx+3,sy+14)
    g.alpha_composite(f,(sx-48,sy-68))
    for w,q,e in((8,O,O),(6,c,b)): d.line(((sx,sy),k),fill=q,width=w); d.line((k,t),fill=q,width=w-1); d.rectangle((t[0]-2-(w>6),t[1]-1-(w>6),t[0]+4+(w>6),t[1]+2+(w>6)),fill=e)
def save(g,n): g.convert("RGB").resize((1920,1080),0).save(os.path.join(H,"source",n))
g=Image.new("RGBA",(480,270),(0,255,0,255))
for x,y,h,n in((0,0,"Brown","Hero"),(160,0,"Grey","Elda"),(320,0,"Grey","Elda"),(0,135,"Tan","Tilly"),(160,135,"Black","Bram")): ride(g,x,y,h,n)
save(g,"Guide_Riders.png")
g=Image.new("RGBA",(480,270),(0,255,0,255)); d=ImageDraw.Draw(g)
g.alpha_composite(shape("Brown"),(45,150)); O=(12,8,16); c,b=LEG["Hero"]
def limb(p,c):
    for w,q in((7,O),(5,c)): d.line(p,fill=q,width=w)
limb(((68,172),(60,166),(54,168)),c); f=fig("Hero",2); f.paste((0,0,0,0),(0,68,96,96)); f=f.rotate(-28,0,center=(48,66)); g.alpha_composite(f,(70-48,175-66)); limb(((70,175),(66,186),(69,199)),c); d.rectangle((67,199,73,202),fill=b)
g.alpha_composite(fig("Bram",1),(192,126)); g.alpha_composite(fig("Tilly",2),(352,126))
for k,(n,r) in enumerate((("Hero",2),("Bram",1),("Tilly",2))): g.alpha_composite(fig(n,r),(32+k*160,-8))
save(g,"Guide_Poses.png")
