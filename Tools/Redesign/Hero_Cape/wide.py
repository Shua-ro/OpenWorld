"""Cuts the hero's 16 wide faces from the screen reads in source/Wide_*.png, saves them in cut/wide/, makes Wide_Faces.png (all 16) and Size_1.png and Size_2.png (two ways to show them, beside Elda). py -3.14 -B Tools/Redesign/Hero_Cape/wide.py"""
import os
H=os.path.dirname(os.path.abspath(__file__)); s=open(os.path.join(H,"preview.py"),encoding="utf8").read(); exec(s[:s.index("# close-up")])
NAMES="serious deadpan half_smile resolute puzzled wonder uneasy sorrow shocked awkward tired stunned confused scared proud frozen_smile".split()
K=340/99
FACE={}
def diff(u,v): return sum(sum(abs(a-b) for a,b in zip(c,d)) for c,d in zip(u.crop((0,62,96,96)).get_flattened_data(),v.crop((0,62,96,96)).get_flattened_data()))/(96*34*3)
def face(name,ox):
    q=cut(name,K,ox,0); w=Image.new("RGBA",(96,96)); w.paste(q.crop((0,q.height-96,86,q.height)),(6,0)); return w
left=face("Wide_serious_deadpan",0)
STEP=min((x/4 for x in range(1196,1236)),key=lambda x:diff(left,face("Wide_serious_deadpan",x))); print("step",STEP)
for i in range(0,16,2):
    for n,ox in zip(NAMES[i:],(0,STEP)): FACE[n]=face("Wide_"+NAMES[i]+"_"+NAMES[i+1],ox); FACE[n].save(os.path.join(H,"cut","wide",f"{n}.png"))
print({n:round(diff(FACE[n],left),1) for n in NAMES})  # how much the cloak and steel differ from the first face
S=Image.new("RGB",(4*300,4*318),(20,18,24)); d=ImageDraw.Draw(S)
for i,n in enumerate(NAMES):
    x,y=i%4*300+6,i//4*318+6; t=Image.new("RGBA",(96,96),(47,73,123,255)); t.alpha_composite(FACE[n]); S.paste(t.resize((288,288),0).convert("RGB"),(x,y)); d.text((x+4,y+292),n,(230,230,230))
S.save(os.path.join(H,"Wide_Faces.png"))
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
elda=Image.open("Tools/Redesign/Wide_Portraits/cut/Elda_wide_calm.png").convert("RGBA").crop((12,15,84,87))
for k,c in((1,(0,0,96,96)),(2,(14,0,86,72))):
    o=Image.new("RGB",(1000,5*330),(20,18,24))
    for i,(f,who,l) in enumerate(((elda,"Elda","Elda, wide."),)+tuple((FACE[n].crop(c),"You",n.replace("_"," ").capitalize()+".") for n in("serious","half_smile","shocked","scared"))):
        w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); w=box(w,who,l,f.resize((288,288),0)); o.paste(w.crop((0,705,1000,1030)),(0,i*330))
    o.save(os.path.join(H,f"Size_{k}.png"))
