# Guide for Google Flow: the Guild hall's new pieces as plain blocks, 384x216 drawn pixels x5 on green. py -3.14 guides.py
import os,sys
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); T=os.path.join(H,"..")
sys.path.insert(0,os.path.join(T,"Armour_Shop")); import guides as A
INK=A.INK; O1,O2,O3,O4=(52,34,28),(84,56,42),(116,78,54),(150,106,72); ST1,ST2,ST3=(84,80,78),(116,112,106),(146,140,130)
RED,GOLD,PAPER,DARK=(150,48,44),(214,170,80),(226,212,176),(26,20,22)
s=A.G()
# the counter with six windows (five shuttered), 240x84
s.p(4,4,244,16,O2,INK)
for i in range(6):
    x=4+i*40; s.p(x,16,x+40,52,O3,INK)
    s.p(x+6,20,x+34,50,DARK if i==2 else O1,INK)
    if i!=2: [s.p(x+8,y,x+32,y+3,O2,INK) for y in range(24,48,6)]
s.p(2,52,246,60,O4,INK); s.p(4,60,244,88,O2,INK); [s.p(10+i*40,66,38+i*40,82,O3,INK) for i in range(6)]
# grey stone wall with a timber beam, 80x86
s.p(256,4,336,90,ST2,INK)
for j in range(9):
    for i in range(-1,5):
        x=256+i*20+(j%2)*10; s.p(max(x,256),4+j*9,min(x+20,336),13+j*9,(ST2,ST3,ST1)[(i+j)%3],(70,66,64)) if min(x+20,336)>max(x,256) else None
s.p(256,4,336,12,O2,INK); s.p(256,60,336,66,O2,INK)
# red banner with a gold four-point star, 28x60
s.p(346,4,378,9,O3,INK); s.p(348,9,376,58,RED,INK); s.d.polygon([(348,57),(362,68),(375,57)],fill=RED,outline=INK); s.d.polygon([(362,20),(365,30),(372,33),(365,36),(362,46),(359,36),(352,33),(359,30)],fill=GOLD)
# long table with a bench in front and behind, 110x52
s.p(14,108,116,116,O2,INK); s.p(8,120,122,138,O4,INK); s.p(12,138,20,152,O2,INK); s.p(110,138,118,152,O2,INK); s.p(14,150,116,158,O3,INK); [s.p(x,122,x+8,132,ST3,INK) for x in(30,64,94)]
# notice board with three papers, 64x48
s.p(136,108,200,156,O3,INK); s.p(140,112,196,152,O2); [s.p(144+i*18,116+(i%2)*3,158+i*18,140+(i%2)*3,PAPER,INK) for i in range(3)]
# crystal on a small brass foot, 16x22
s.d.polygon([(232,110),(240,122),(236,134),(228,134),(224,122)],fill=(176,196,214),outline=INK); s.p(222,134,242,140,GOLD,INK)
# rank card, 30x20
s.p(262,116,292,136,PAPER,INK); s.p(266,120,274,132,O3,INK); [s.p(278,y,288,y+2,ST1) for y in(121,126,131)]
s.im.resize((1920,1080),0).save(os.path.join(H,"source","Hall_Base.png"))

# The people: finished townspeople (top row, for the style), and what to draw under them: the clerk standing, four adventurers sitting (2 face us, 2 from behind).
SKIN,HAIR=(236,188,156),(74,48,34)
def sit(x,y,body,back):
    s.p(x-9,y-16,x+9,y,body,INK); s.e(x-10,y-34,x+10,y-14,HAIR if back else SKIN); 
    if not back: s.p(x-10,y-34,x+10,y-28,HAIR,INK); s.p(x-5,y-24,x-3,y-22,INK); s.p(x+3,y-24,x+5,y-22,INK)
    s.p(x-12,y,x+12,y+6,O3,INK); s.p(x-10,y+6,x+10,y+12,(60,62,74),INK)
s=A.G()
for f,x in(("Ashford_Town/People/Market_Woman.png",60),("Ashford_Town/People/Worker.png",140),("Armour_Shop/final/Bertram.png",220),("Ashford_Town/People/Gentleman.png",300)):
    c=Image.open(os.path.join(T,f)).convert("RGBA").crop((0,0,96,96)); c.putalpha(c.getchannel("A").point(lambda v:255 if v>200 else 0)); s.im.paste(c,(x-48,10),c)
s.p(50,148,70,192,(70,96,112),INK); s.e(50,128,70,150,SKIN); s.p(49,126,71,135,HAIR,INK)                          # the clerk
for x,body,back in((130,(112,80,60),False),(180,(90,104,80),False),(240,(128,70,58),True),(300,(92,96,112),True)): sit(x,172,body,back)
s.im.resize((1920,1080),0).save(os.path.join(H,"source","People_Base.png"))
