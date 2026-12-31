"""1_Skeletons.png: the four skeletons beside the hero on the dungeon's floor; top at game size (x2), below big."""
from PIL import Image, ImageDraw, ImageFont
import random
random.seed(3); F=lambda s: ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf",s)
T=Image.open("../../../Assets/_Project/Art/World/Dungeon/dungeon_tiles.png").convert("RGBA")
def floor(w,h,u=96,wall=True):
    o=Image.new("RGBA",(w,h))
    for y in range(0,h,u):
        for x in range(0,w,u):
            c=T.crop((random.randrange(8)*32,64,0,0)[:2]+(0,0)) if 0 else None
            k=random.randrange(8); c=T.crop((k*32,64,k*32+32,96)); o.paste(c.resize((u,u),0),(x,y))
    if wall:
        for x in range(0,w,u):
            k=(x//u)%16; o.paste(T.crop((k*32,0,k*32+32,64)).resize((u,u*2),0),(x,0))
    return Image.alpha_composite(o,Image.new("RGBA",o.size,(8,14,34,90)))
hero=Image.open("../Swordsman_Game/Body.png").convert("RGBA").crop((0,0,96,96)); hero=hero.crop(hero.getbbox())
N=["Warrior","Archer","Mage","Giant"]; V=["front","side","back"]
v={(n,k):Image.open(f"views/{n}_{k}.png") for n in N for k in V}
def put(o,s,x,y,z): 
    ImageDraw.Draw(sh:=Image.new("RGBA",o.size)).ellipse((x-s.width*z*.36,y-4*z,x+s.width*z*.36,y+3*z),fill=(0,0,0,90)); o.alpha_composite(sh)
    b=s.resize((s.width*z,s.height*z),0); o.alpha_composite(b,(int(x-b.width/2),int(y-b.height)))
if __name__=="__main__":
    W=1536; top=floor(W,384); d=0
    for s,x in((hero,170),(v["Warrior","front"],420),(v["Archer","front"],680),(v["Mage","front"],940),(v["Giant","front"],1270)): put(top,s,x,330,2)
    low=floor(W,960,96,False)
    for i,n in enumerate(N):
        for j,k in enumerate(V):
            z=5 if n!="Giant" else 5
            put(low,v[n,k],(i%2)*768+130+j*(250 if n!="Giant" else 250),440 if i<2 else 930,z)
    o=Image.new("RGBA",(W,384+960+90),(20,22,30,255)); d=ImageDraw.Draw(o)
    d.text((16,8),"Real size next to the hero",font=F(26),fill="white"); o.paste(top,(0,45)); d.text((16,384+52),"Close up: front, side, back",font=F(26),fill="white"); o.paste(low,(0,384+90)); 
    o.convert("RGB").save("1_Skeletons.png")
