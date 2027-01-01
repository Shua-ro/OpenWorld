"""Elda's wide faces beside the hero's approved-face wide picture (his 96x96 at 3 screen pixels, hers 72x72 at 4). py -3.14 -B Tools/Redesign/Wide_Portraits/beside_hero.py"""
import os
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
A="Tools/Redesign/Hero_Cape/cut/approved/"; he=Image.open(A+"half_smile.png").convert("RGBA"); print("hero",he.size,he.getbbox()); he=he.resize((288,288),0)
her=Image.open(os.path.join(H,"cut","Elda_wide_unimpressed.png")).crop((12,16,84,88)).resize((288,288),0)
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120)); o=Image.new("RGB",(1920,690),(20,18,24))
for i,(n,l,f,g) in enumerate((("Elda","What are you staring at?",her,he),("You","Nothing.",he,her))): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); o.paste(box(w,n,l,f,other=g).crop((0,690,1920,1030)),(0,i*350))
o.save(os.path.join(H,"Beside_Hero.png"))
