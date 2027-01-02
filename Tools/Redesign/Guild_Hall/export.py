# The Guild hall's pictures for the game, from pieces/ into final/ (GuildHallBuilder copies them). py -3.14 -B export.py
import os
from PIL import Image,ImageDraw,ImageFont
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
for n,c in(("Man",bust("Man")),("Man_Left",mirror(bust("Man"))),("Woman",bust("Woman")),("Cloak_Red",low("Cloak")),("Cloak_Blue",swap(mirror(low("Cloak")))),
           ("Mail",low("Mail")),("Mail_Left",mirror(low("Mail")))): save(n,even(c))
for n in("Door_Closed","Door_Open"): save(n,I(n))
# the stone's light and its letters, white: the game colours them
g=Image.new("RGBA",(44,44),(255,255,255,0))
for r,a in((22,40),(15,86),(9,150)): ImageDraw.Draw(g).ellipse((22-r,22-r,21+r,21+r),fill=(255,255,255,a))
save("Glow",g)
font=ImageFont.truetype(os.path.join(H,"..","..","..","Assets","_Project","Fonts","Pixel","monogram.ttf"),48)
for l in "ED":
    c=Image.new("RGBA",(32,40)); d=ImageDraw.Draw(c); d.fontmode="1"; d.text((16,20),l,font=font,fill=(255,255,255,255),anchor="mm",stroke_width=2,stroke_fill=INK); save("Letter_"+l,c)
# the card, without words and portrait
c=Image.new("RGBA",(240,148),INK); d=ImageDraw.Draw(c); d.rectangle((3,3,236,144),fill=(226,212,176,255)); d.rectangle((7,7,232,140),outline=(150,48,44,255),width=2)
d.rectangle((16,36,113,133),fill=(52,78,128,255),outline=INK); save("Rank_Card",c)
for a,b in(("Clerk","Clerk"),("Man","Adventurer1"),("Woman","Adventurer2")):
    for m in("calm","surprised","smile","curious"):
        if os.path.exists(os.path.join(H,"pieces",a+"_"+m+".png")): save("Face_"+b+"_"+m,P(a+"_"+m))
