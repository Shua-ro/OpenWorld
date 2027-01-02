# The Guild hall's pictures for the game, from pieces/ into final/ (GuildHallBuilder copies them). py -3.14 -B export.py
import os
from PIL import Image,ImageDraw
import hall
from hall import P,I,load,tile,put,bust,low,mirror,swap,person,WY,INK,H,T
O=os.path.join(H,"final"); os.makedirs(O,exist_ok=True)
def even(c):
    """an even width, so that the middle is on a whole pixel"""
    o=Image.new("RGBA",(c.width+c.width%2,c.height)); o.paste(c,(0,0)); return o
def save(n,c): c.save(os.path.join(O,n+".png"))
# the room without what stands in it
im=Image.new("RGBA",(640,360),(30,24,26,255))
floor=load(T,"Armour_Shop","pieces","Floor.png").crop((1,1,71,57)); tile(im,floor,0,WY,640,336)
wall=P("Wall"); tile(im,wall.crop((1,0,79,86)),0,WY-86,640,WY); ImageDraw.Draw(im).rectangle((0,0,639,WY-86),fill=(50,36,34,255))
s=Image.new("RGBA",im.size); ImageDraw.Draw(s).rectangle((0,WY,639,WY+5),fill=(24,14,18,70)); im.alpha_composite(s)
for x in(48,148,492): put(im,P("Banner"),x,92)
put(im,I("Hearth"),566,WY+4); put(im,I("Lamp"),186,66); put(im,I("Lamp"),462,66)
save("Hall_Back",im)
f=Image.new("RGBA",(640,360)); tile(f,wall.crop((1,58,79,86)),0,336,640,360); ImageDraw.Draw(f).line((0,335,639,335),fill=INK); save("Hall_Front",f)
save("Board",P("Board")); save("Counter",P("Counter"))
win=Image.new("RGBA",(28,30)); c=person("Clerk"); win.alpha_composite(c,((28-c.width)//2,2)); save("Clerk",win)
save("Crystal",even(P("Crystal").resize((11,27),0)))
tb=P("Table"); bare=tb.copy(); strip=tb.crop((4,14,14,29))
for x in range(12,102,10): bare.paste(strip,(x,14))
save("Table",tb); save("Table_Bare",bare)
# card 107: nobody seen from behind ends in a straight cut
def hem(c,y=39,deep=5):
    """the cape from row y on: it falls on over the bench and ends in a rounded, wavy hem with an outline"""
    o=Image.new("RGBA",(c.width,y+deep+2)); o.paste(c.crop((0,0,c.width,y)),(0,0)); p=o.load()
    row=[x for x in range(c.width) if p[x,y-1][3]]; l,r=row[0],row[-1]; ends={}
    for x in range(l,r+1):
        t=(x-l+.5)/(r-l+1)*2-1; ends[x]=y+round((deep-1)*(1-t*t)**.5+(1 if (x-l)%7 in(2,3,4) else 0))
    for x in range(l+1,r):
        q=p[x,y-2]
        for v in range(y-1,ends[x]): k=.8 if v>=ends[x]-1 or (x-l)%7 in(0,6) else .92; p[x,v]=tuple(int(i*k) for i in q[:3])+(255,)
    for x in range(l,r+1):
        for v in range(y-1,o.height):
            if x in(l,r): edge=v<=ends[x]
            else: edge=v==ends[x] or (v<=ends[x] and (v>ends[x-1] or v>ends[x+1]))
            if edge: p[x,v]=INK
    return o
def skirt(c,y=37):
    """the mail shirt closed below the belt: two rows of mail where the stool was, and an outline"""
    o=Image.new("RGBA",(c.width,y+4)); o.paste(c.crop((0,0,c.width,y)),(0,0)); p=o.load()
    for n,(v,cut) in enumerate(((y,3),(y+1,4),(y+2,5))):
        for x in range(cut,c.width-cut):
            e=x in(cut,c.width-cut-1); k=(78,80,90) if (x+v)%3 else (104,106,116)
            p[x,v]=INK if e or n==2 else k+(255,)
    return o
def other(c):
    """the man at the second table: older, grey hair and a full beard, a green jerkin"""
    o=c.copy(); p=o.load()
    for x in range(o.width):
        for y in range(o.height):
            r,g,b,a=p[x,y]; v=(r+g+b)/3
            if not a or v<34: continue
            skin=r>175 and g>120
            if skin and 17<=y<22 and 7<=x<=20:
                if y==17 and 10<=x<=17: continue
                p[x,y]=(146,98,82,a) if y==19 and 12<=x<=15 else (176,178,184,a) if y<20 or x<10 else (150,152,160,a); continue
            if y<22 and not skin and r>g>=b and r-b>12: k=min(1,v/92); p[x,y]=(int(70+110*k),int(72+110*k),int(78+110*k),a)
            elif y>=20 and not skin and r>b+8: k=min(1,v/110); p[x,y]=(int(36+50*k),int(44+58*k),int(40+40*k),a)
    return o
for n,c in(("Man",bust("Man")),("Man_Other",mirror(other(bust("Man")))),("Woman",bust("Woman")),("Cloak_Red",hem(P("Cloak"))),("Cloak_Blue",swap(mirror(hem(P("Cloak"))))),
           ("Mail",skirt(P("Mail"))),("Mail_Left",mirror(skirt(P("Mail"))))): save(n,even(c))
for n in("Door_Closed","Door_Open"): save(n,I(n))
# the stone's light, white: the game colours it
g=Image.new("RGBA",(44,44),(255,255,255,0))
for r,a in((22,40),(15,86),(9,150)): ImageDraw.Draw(g).ellipse((22-r,22-r,21+r,21+r),fill=(255,255,255,a))
save("Glow",g)
# the card, without words and portrait
c=Image.new("RGBA",(240,148),INK); d=ImageDraw.Draw(c); d.rectangle((3,3,236,144),fill=(226,212,176,255)); d.rectangle((7,7,232,140),outline=(150,48,44,255),width=2)
d.rectangle((16,36,113,133),fill=(52,78,128,255),outline=INK); save("Rank_Card",c)
for a,b in(("Clerk","Clerk"),("Man","Adventurer1"),("Woman","Adventurer2")):
    for m in("calm","surprised","smile","curious"):
        if os.path.exists(os.path.join(H,"pieces",a+"_"+m+".png")): save("Face_"+b+"_"+m,P(a+"_"+m))
