import random,sys
from PIL import Image,ImageDraw
R="Assets/_Project/Art/"; op=lambda p:Image.open(R+p).convert("RGBA")
random.seed(4); FLIP=True
g=op("World/GatePlace/Gate_Place_Ground.png")
W,H=640,360
im=Image.new("RGBA",(W,H))
# grass taken from the lower left of the gate place, road turned sideways
grass=g.crop((0,420,220,640))
for x in range(0,W,220):
    for y in range(0,H,220):
        im.paste(grass if (x//220+y//220)%2==0 else grass.transpose(0),(x,y))
road=g.crop((230,300,400,620)).transpose(Image.ROTATE_90)
for x in range(-20,W,320): im.alpha_composite(road.crop((0,0,320,170)) if x>=0 else road.crop((20,0,320,170)),(max(x,0),118))
tl,ts,bu=op("World/Ashford/Tree_Large.png"),op("World/Ashford/Tree_Small.png"),op("World/Ashford/Bush.png")
def put(i,x,y,m=0):
    i=i.transpose(0) if m else i
    im2=Image.new("RGBA",(W,H)); im2.paste(i,(int(x-i.width/2),int(y-i.height))); im.alpha_composite(im2)
for y,step,off in((38,58,10),(70,64,40),(104,70,0)):
    for x in range(off,W+40,step): put(tl if random.random()<.7 else ts,x+random.randint(-9,9),y+random.randint(-6,6),random.random()<.5)
def cell(p,row): return op(p).crop((0,row*96,96,row*96+96))
def rider(h,p,x,y):
    horse=op("World/Horses/Horse_%s.png"%h); horse=horse if h in ("Tan","Black") and FLIP else horse.transpose(0)
    put(horse,x,y)
    c=cell(p,2).crop((0,0,96,78 if 0 else 72)); b=c.getbbox(); c=c.crop(b)
    im.alpha_composite(c,(int(x-c.width/2-2),int(y-30-c.height+4)))
P="Npc/Party/"
for a in sorted([("Tan",P+"Tilly.png",500,186),("Black","World/Ashford/People/Guard3_Old.png",420,222),("Grey",P+"Elda_Armour.png",250,186),("Brown","Character/Hero/Body_Boots.png",170,222)],key=lambda a:a[3]):
    try: rider(*a)
    except FileNotFoundError as e: print(e)
for x in range(20,W,90): put(bu if random.random()<.4 else tl,x+random.randint(-20,20),350+random.randint(0,40))
im=im.convert("RGB").resize((1920,1080),0)
d=ImageDraw.Draw(im,"RGBA"); d.rectangle((50,805,1870,1030),fill=(214,197,184,235),outline=(60,50,50),width=4)
d.text((90,840),"conversation box, as in every talk",fill=(50,40,40),font_size=40)
im.save(sys.argv[1])


