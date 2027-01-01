# The town's close-up faces for the eye: today's beside the new ones, and in the real dialogue box. py -3.14 -B preview.py
import os,sys
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); os.chdir(os.path.join(H,"..","..",".."))
from cut import ORDER
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
BLUE=(47,73,123); A="Assets/_Project/Art/Npc/"
big=lambda p,r=0:Image.open(p).convert("RGBA").resize((288,288),r)
new=lambda n:big(os.path.join(H,"faces",n+".png")); him=lambda n:big(f"Tools/Redesign/Hero_Portraits/final_B/Swordsman_{n}.png")
OLD={"Bertram":"Bertram/Bertram_Portrait.png","Bram":"Party/Bram_Calm.png","Tilly":"Party/Tilly_Calm.png","Innkeeper":"Innkeeper/Innkeeper_Calm.png"}
o=Image.new("RGB",(6*380+60,4*420+10),(38,34,42))
for r,(p,ms) in enumerate(ORDER.items()):
    y=70+r*420; text(o,(36,y-62),p+" today",(200,190,170),k=3); portrait(o,30,y,big(A+OLD[p],1),False,(48,52,80))
    for i,m in enumerate(ms): x=450+i*380; text(o,(x+6,y-62),m.split("_")[1],(240,230,210),k=3); portrait(o,x,y,new(m),False,BLUE)
o.save(os.path.join(H,"All_15.png"))
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
def inbox(who,n,l,h): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); return box(w,who,l,new(n),other=him(h)).crop((0,0,1920,1030))
L=[("Bertram","Bertram_calm","That's cloth you're wearing.","awkward"),("Bram","Bram_puzzled","Who's El?","deadpan"),("Tilly","Tilly_surprised","Stops at me. Right.","tired"),("Innkeeper","Innkeeper_calm","Evening. You look like you've had a long day.","tired")]
o=Image.new("RGB",(1920,1030+3*330),(20,18,24))
for i,a in enumerate(L): w=inbox(*a); o.paste(w if i==0 else w.crop((0,705,1920,1030)),(0,0 if i==0 else 1030+(i-1)*330))
o.save(os.path.join(H,"In_The_Box.png"))
