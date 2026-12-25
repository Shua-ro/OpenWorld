# The small things of the calm story: teapot, cup, ledger, notice, the table without tea, the bread table in town, and Elda walking with
# her sword up. Pot, cup and table come from the shop's own Table.png, the sword from her approved cells. py props.py -> Assets (32 PPU; Elda 48)
import os, random
from PIL import Image
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","..","..","..")
A=os.path.join(R,"Assets","_Project","Art","World","EldaShop",""); T=os.path.join(R,"Assets","_Project","Art","World","Ashford",""); N=os.path.join(R,"Assets","_Project","Art","Npc","Elda","")
rgb=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4))+(255,)
P={k:rgb(v) for k,v in dict(K="3a2418",W="f9e9d2",C="e6d2b7",S="bda285",G="e3bf82",g="b18a55",t="8a4b1f",T="a8642c",
 B="694832",b="533b14",O="24130a",L="7e5a3c",P="eedcb2",p="d1ae73",q="c29759",i="5a4030",r="8c3a2e",
 w="6d4835",v="9d6e4a",u="b17b5a",d="4a2723",x="1a0b10",o="c98a4a",n="e0ab66",m="a0622f",h="f2cd8c",y="8f8f98",z="c9ccd2").items()}
def art(name,rows,folder=A):
    w=max(map(len,rows)); im=Image.new("RGBA",(w,len(rows)))
    for y,row in enumerate(rows):
        for x,c in enumerate(row):
            if c!=".": im.putpixel((x,y),P[c])
    if name: im.save(folder+name+".png")
    return im
pot=art("Teapot",[
".......K.......",
"......KCK......",
".....KWWCK.....",
".K...KGCCSKKKK.",
"KWK.KGggggKWWWK",
"KKWKSCCCCSSKKCK",
".KCCCWCCCCSKKCK",
".KSCCWCCCCSKSK.",
"..KSCCCCCCSSK..",
"...KSSCCCSSK...",
"....KSSSSSK....",
"...KGgSgSgK....",
"....KKKKKK....."])
big=Image.new("RGBA",(21,21)); big.paste(pot,(3,4)); k=16
big=big.resize((21*k,21*k),0).rotate(32,Image.NEAREST).resize((21,21),Image.NEAREST); big=big.crop(big.getbbox()); big.save(A+"Teapot_Pour.png"); print("pour",big.size)
cup=["...KKKKK..","..KCCCWWK.","KCCGttTGK.","KCKCCCWSK.",".KCgCCSSK.","..KKSSSKSK",".KWCSSSSWK","..KKKKKKK."]
art("Cup",cup); art("Cup_Empty",[r.replace("t","S").replace("T","C") for r in cup])
# In his hand, with the arm up from his side: the cup in the upper right corner.
P.update(a=rgb("8b7f7b"),A=rgb("6d6462"),k=rgb("2f2a2e"),e=rgb("f0c39b"),E=rgb("c98d6c"))
art("Cup_Hand",[".......KKKKK.","......KCCCWWK","......KGttTGK","......KCCCWSK","......kgCCSSK",".....keeEKSK.","...kkaeek....","..kaaaAk.....",".kaaaAk......",".kaAAk.......","..kkk........"]); art("Saucer",["..KKKKKKK.",".KWCCCCWWK","..KKKKKKK."])
art("Tea_Stream",["T"]*8)
led=Image.open(A+"Ledger.png").convert("RGBA")
names=led.copy()                                   # names on both pages, every one crossed out but the last
for side,x0 in((0,3),(1,15)):
    for j in range(4):
        y=2+j*2
        for x in range(x0,x0+7-(j*3+side)%3): names.putpixel((x,y),P["i"])
        if not(side and j==3):
            for x in range(x0-1,x0+8): 
                if (x+j)%3!=2: names.putpixel((x,y),P["r"])
names.save(A+"Ledger_Names.png")
art("Ledger_Closed",[
"OOOOOOOOOOOOOOOOOOOO",
"OqBBBBBBBBBBBBBBBBqO",
"OBBLLLLLLLLLLLLLLBBO",
"OBBLBBBBppppBBBBLBBO",
"OBBLBBBBBBBBBBBBLBBO",
"OBBLLLLLLLLLLLLLLBBO",
"OqBBBBBBBBBBBBBBBBqO",
"ObbbbbbbbbbbbbbbbbbO",
"OPPPPPPPPPPPPPPPPPPO",
"OpPpPpPpPpPpPpPpPppO",
"OOOOOOOOOOOOOOOOOOOO"])
art("Notice",[
"........O........",
"OOOOOOOOzOOOOOOOO",
"OPPPPPPPyPPPPPPPO",
"OPPPPPPPPPPPPPPPO",
"OPPiiiiPiiiiPiiPO".replace("PiiPO","PiPPO"),
"OPPiiiiPiiiiPiPPO",
"OPPPPPPPPPPPPPPPO",
"OPPPPPrrrrrPPPPPO",
"OPPPPPrrrrrPPPPPO",
"OPPPPPPPPPPPPPPPO",
"OPPiiPiiiPiiPiPPO",
"OPPPPPPPPPPPPPPPO",
"OPPiiiPiiPiiiPPPO",
"OPPPPPPPPPPPPPPPO",
"OPPiPiiiPiiPPPPPO",
"OPPPPPPPPPPPPPPPO",
"OpPPPPPPPPPPPPppO",
"OppppppppppppppOO",
"OOOOOOOOOOOOOOO.."])
# the table without its tea: the left half of its outline mirrored, its own wood inside
t=Image.open(A+"Table.png").convert("RGBA"); e=t.copy(); random.seed(3)
wood=[t.getpixel((x,y)) for x in range(14,42) for y in(15,16)]
top={x:next(y for y in range(20) if t.getpixel((x,y))[3]) for x in range(0,25)}
edge=t.getpixel((20,4))
for x in range(15,41):
    a=top[min(x,48-x)]
    for y in range(0,15):
        if y<a: e.putpixel((x,y),(0,0,0,0))
        elif y==a: e.putpixel((x,y),edge)
        else: e.putpixel((x,y),random.choice(wood))
e.save(A+"Table_Empty.png")
# town: eight loaves on a tray, on a small table
loaf=["..mmmm..",".mnhhnm.","mnohhonm","monnnnom",".mmmmmm."]
im=Image.new("RGBA",(40,26))
def put(rows,x0,y0):
    for y,row in enumerate(rows):
        for x,c in enumerate(row):
            if c!=".": im.putpixel((x0+x,y0+y),P[c])
put(["."+"x"*38+"."]+["x"+"p"+"q"*36+"p"+"x"]+["xq"+"P"*36+"qx"]*9+["x"+"p"*38+"x"]+["x"+"g"*38+"x"]+["x"*40],0,2)
put(["xwvvvvvuvvvvvvvvvvvvvuvvvvvvvvvvvvuvvvwx"]*2+["xddddddddddddddddddddddddddddddddddddddx"]+["."+"x"*38+"."],0,16)
for x0 in(2,33): put(["xvwwx"]*5+["xxxxx"],x0,20)
for j in range(2):
    for i in range(4): put(loaf,2+i*9,3+j*5)
im.save(T+"Bread_Table.png")
# her walk towards us with the sword up: what cell 3 of Elda_Sword has and cell 0 has not, laid on each step
sw=Image.open(N+"Elda_Sword.png").convert("RGBA"); wk=Image.open(N+"Elda_Walk.png").convert("RGBA"); C=96
a,b=(sw.crop((i*C,0,i*C+C,C)) for i in(0,3)); head=lambda im:im.getbbox()[1]
out=Image.new("RGBA",(C*6,C))
half=C//2-9
for i in range(6):
    c=wk.crop(((3+i)*C,0,(4+i)*C,C)); dy=head(c)-head(a)
    for y in range(C):
        for x in range(C):
            if a.getpixel((x,y))!=b.getpixel((x,y)) and 0<=y+dy<C: c.putpixel((x,y+dy),b.getpixel((x,y)))
    out.paste(c,(i*C,0))
out.save(N+"Elda_Walk_Sword.png")
# Sitting, only ever seen as a dark shape in the night: her side view down to the waist, turned to him, then a lap and the skirt's hem.
sd=wk.crop((0,C,C,2*C)); b=sd.getbbox(); sit=Image.new("RGBA",(C,C)); W=b[1]+27
sit.paste(sd.crop((0,0,C,W)),(0,76-13-W))
for y in range(63,74):
    l,r=(37,57) if y<66 else (36,58) if y<72 else (38,56)
    for x in range(l,r): sit.putpixel((x,y),(60,60,70,255))
for x in list(range(41,46))+list(range(48,53)):
    for y in(74,75): sit.putpixel((x,y),(60,60,70,255))
sit.save(N+"Elda_Sit.png")
# She takes the notice down: from behind with one arm up, then the sheet in her hands (its back to us), then folded.
up=wk.crop((0,3*C,C,4*C)); D=rgb("17323a"); Q=rgb("1f5a60"); q2=rgb("2b757a"); h1=rgb("f6c9a4"); h2=rgb("d99a78")
for y in range(60,67):                                                   # that hand no longer hangs down
    for x in range(55,60):
        if up.getpixel((x,y))[3] and (x>56 or sum(up.getpixel((x,y))[:3])>330): up.putpixel((x,y),(0,0,0,0) if x>56 else Q)
back=up.copy(); arm=Image.new("RGBA",(C,C))
for i,row in enumerate((
"......DDD.",
".....DhhhD",
".....DhkhD",
"....DDkkD.",
"....DQqD..",
"...DQqqD..",
"...DQqD...",
"..DQqqD...",
".DQQqD....",
"DQQqqD....",
"QQQqD.....",
"QQQqD.....",
"DQQD......")):
    for j,ch in enumerate(row):
        if ch!=".": arm.putpixel((55+j,38+i),{"D":D if i>3 else rgb("5a3428"),"h":h1,"k":h2,"Q":Q,"q":q2}[ch])
up=Image.new("RGBA",(C,C)); up.alpha_composite(arm); up.alpha_composite(back)
up.save(N+"Elda_Reach.png")
P.update(H=h1,J=h2)
art("Notice_Held",[
".OOOOOOOOOOOOO.",
".OPPPPPPPPPPPO.",
".OPPPPPPPPPPPO.",
".OPPPPPPPPPPPO.",
".OPPPPPPPPPPpO.",
".OPPPPPPPPPPpO.",
"KHPPPPPPPPPPPHK",
"KHJPPPPPPPPPJHK",
".KOPPPPPPPPpOK.",
".OpppppppppppO.",
".OOOOOOOOOOOOO."])
art("Notice_Folded",[
"..OOOOOOO..",
".KOPPPpPOK.",
"KHOPPPpPOHK",
"KHJPPPpPJHK",
".KOPpppPOK.",
"..OOOOOOO.."])
