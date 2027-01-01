# The chosen faces (style C) in the real dialogue box, on card 86's picture of setup B, in today's colours. py -3.14 -B preview.py
import os
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
new=lambda n:Image.open(os.path.join(H,"final",f"Swordsman_{n}.png")).resize((288,288),0)
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
# real lines of the game with the faces they have there
L=[("deadpan","So... the floor."),("puzzled","Where's the bed?"),("half_smile","Thanks."),("resolute","SHOP MENU!"),("frozen_smile","...Everyone ready?")]
o=Image.new("RGB",(1920,1030+4*330),(20,18,24))
for i,(n,l) in enumerate(L):
    w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); w=box(w,"You",l,new(n)); o.paste(w.crop((0,0 if i==0 else 705,1920,1030)),(0,0 if i==0 else 1030+(i-1)*330))
o.save(os.path.join(H,"C_In_The_Box.png"))
NAMES="serious deadpan half_smile resolute puzzled wonder uneasy sorrow shocked awkward tired stunned confused scared proud frozen_smile".split()
W=Image.new("RGB",(4*380+40,4*420+10),(38,34,42))
for i,n in enumerate(NAMES): x,y=30+i%4*380,70+i//4*420; text(W,(x+6,y-62),n.replace("_"," "),(240,230,210),k=3); portrait(W,x,y,new(n),False,(47,73,123))
W.save(os.path.join(H,"C_All_16.png"))
