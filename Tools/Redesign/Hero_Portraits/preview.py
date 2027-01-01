# Each direction in the real dialogue box, on card 86's picture of pixel setup B, in today's colours, with his face of today beside the new ones. py -3.14 -B preview.py
import os
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))  # lighter behind him: his hair is darker now
BLUE=(47,73,123)
TODAY=Image.open("Assets/_Project/Art/Character/Portraits/Swordsman_Faces.png").convert("RGBA").crop((0,0,400,400)).resize((288,288),Image.BILINEAR,reducing_gap=2)
new=lambda d,m:Image.open(os.path.join(H,"faces",f"{d}_{m}.png")).resize((288,288),0)
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
# all lines are in the game already
for d,title in(("A_Bust","A: head and shoulders"),("B_Close","B: close-up"),("C_Sprite","C: like his small figure")):
    w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); w=box(w,"You","So... the floor.",new(d,"unimpressed")).crop((0,0,1920,1030))
    o=Image.new("RGB",(1920,1030+440),(38,34,42)); o.paste(w,(0,0))
    row=[("Now",TODAY,(48,52,80))]+[(t,new(d,m),BLUE) for t,m in(("Calm","calm"),("Unimpressed","unimpressed"),("Half smile","half_smile"),("Determined","determined"))]
    for i,(t,f,b) in enumerate(row): x=30+i*380; text(o,(x+6,1040),t,(240,230,210),k=3); portrait(o,x,1110,f,False,b)
    o.save(os.path.join(H,d+".png"))
