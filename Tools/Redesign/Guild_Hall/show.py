# Pictures 2 to 4 for the user: the crystal moment, the rank card, the faces in the talk box. py -3.14 -B show.py
import os
from PIL import Image,ImageDraw,ImageFont
import hall
H=os.path.dirname(os.path.abspath(__file__))
F=os.path.join(H,"..","..","..","Assets","_Project","Fonts","Pixel","monogram.ttf")
big,small=ImageFont.truetype(F,64),ImageFont.truetype(F,48)
hall.room()
face=lambda n: hall.P(n).resize((288,288),0)
def talk(im,name,line,f):
    d=ImageDraw.Draw(im); d.rectangle((120,730,1800,1050),fill=(28,24,32),outline=(190,170,140),width=6)
    d.rectangle((146,746,440,1040),fill=(52,78,128),outline=(190,170,140),width=4); im.paste(face(f),(149,749),face(f))
    d.text((490,780),name,font=big,fill=(240,200,110)); d.text((490,870),line,font=big,fill=(236,232,226)); return im
def view(letter=None,col=None,**k):
    im=hall.room(**k).resize((1920,1080),0).convert("RGB")
    if letter: ImageDraw.Draw(im).text((324*3,int(hall.TOPY+8)*3),letter,font=ImageFont.truetype(F,144),fill=col,anchor="mm",stroke_width=6,stroke_fill=(24,20,26))
    return im
# 2: E, then D
a=talk(view("E",(225,232,240),glow=((200,215,230),324,hall.TOPY+38)),"Clerk","Hand on the stone.","Clerk_calm")
b=talk(view("D",(130,180,255),glow=((80,130,255),324,hall.TOPY+38)),"Adventurer 1","D?","Man_curious")
o=Image.new("RGB",(1920,2170),(12,10,14)); o.paste(a,(0,0)); o.paste(b,(0,1090))
for y,t in((0,"The stone glows E ..."),(1090,"... then turns D")): ImageDraw.Draw(o).text((30,y+14),t,font=big,fill=(255,255,255))
o.resize((960,1085),0).save(os.path.join(H,"2_Crystal.png"))
# 3: the card
c=view(); c=Image.blend(c,Image.new("RGB",c.size,(10,8,12)),.6); d=ImageDraw.Draw(c)
d.rectangle((600,270,1320,710),fill=(226,212,176),outline=(24,20,26),width=8); d.rectangle((620,290,1300,690),outline=(150,48,44),width=6)
d.text((960,345),"ADVENTURERS GUILD  -  ASHFORD",font=small,fill=(78,54,45),anchor="mm")
hero=Image.open(os.path.join(H,"..","Hero_Cape","final","Swordsman_Wide_half_smile.png")) if os.path.exists(os.path.join(H,"..","Hero_Cape","final","Swordsman_Wide_half_smile.png")) else Image.open(os.path.join(H,"..","Hero_Cape","cut","approved","half_smile.png"))
hero=hero.convert("RGBA").resize((288,288),0); d.rectangle((650,380,942,672),fill=(52,78,128),outline=(24,20,26),width=4); c.paste(hero,(652,382),hero)
d.text((1130,430),"[Name]",font=big,fill=(40,30,30),anchor="mm"); d.text((1130,530),"D RANK",font=ImageFont.truetype(F,128),fill=(150,48,44),anchor="mm"); d.text((1130,630),"Gates cleared: 0",font=small,fill=(78,54,45),anchor="mm")
c.save(os.path.join(H,"3_Card.png"))
# 4: every new face
R=[("Clerk_calm","Clerk","calm"),("Clerk_surprised","Clerk","surprised"),("Clerk_smile","Clerk","smile"),("Man_calm","Adventurer 1","calm"),("Man_curious","Adventurer 1","curious"),("Woman_calm","Adventurer 2","calm"),("Woman_surprised","Adventurer 2","surprised")]
o=Image.new("RGB",(1240,1040),(28,24,32)); d=ImageDraw.Draw(o)
for i,(f,n,m) in enumerate(R):
    col,row=(i,0) if i<3 else ((i-3)%4,1 if i<5 else 2)
    if i>=5: col,row=(i-5),2
    if 3<=i<5: col,row=i-3,1
    x,y=20+col*306,20+row*340; d.rectangle((x,y,x+292,y+292),fill=(52,78,128),outline=(190,170,140),width=3); o.paste(face(f),(x+2,y+2),face(f)); d.text((x,y+296),n.replace("Adventurer ","Adv. ")+": "+m,font=ImageFont.truetype(F,40),fill=(236,232,226))
o.crop((0,0,940,1040)).save(os.path.join(H,"4_Faces.png"))
