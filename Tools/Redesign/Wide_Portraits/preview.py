"""Cuts the wide Elda out of the Flow picture (one colour per drawn pixel, no repainting) and shows her beside the wide hero in the talk box. py -3.14 -B Tools/Redesign/Wide_Portraits/preview.py"""
import os
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
green=lambda c:c[1]>max(c[0],c[2])+40
KX,OX,KY,OY=3.965,2.19,4.04,2.75   # measured: screen pixels per drawn pixel, and where the first one starts
im=Image.open(os.path.join(H,"source","Flow_1_Elda_screen.png")).convert("RGB"); p=im.load(); w=int((im.width-OX)/KX); h=int((im.height-OY)/KY); o=Image.new("RGBA",(w,h)); q=o.load()
for y in range(h):
    for x in range(w):
        v=[p[min(im.width-1,int(OX+(x+a)*KX)),min(im.height-1,int(OY+(y+b)*KY))] for a in(.35,.5,.65) for b in(.35,.5,.65)]
        c=tuple(sorted(t)[4] for t in zip(*v)); q[x,y]=(0,0,0,0) if green(c) else c+(255,)
# drawn pixels at the rim that mixed with the green ground: take the green out of the colour
for y in range(h):
    for x in range(w):
        c=q[x,y]
        if c[3] and c[1]>max(c[0],c[2])+8: q[x,y]=(c[0],max(c[0],c[2]),c[2],255)
o=o.crop(o.getbbox()); print("Elda, drawn pixels:",o.size)
W=Image.new("RGBA",(96,96)); W.paste(o,((96-o.width)//2,96-o.height)); os.makedirs(os.path.join(H,"cut"),exist_ok=True); W.save(os.path.join(H,"cut","Elda_wide_calm.png"))
def frame(f):
    """The 72x72 drawn pixels that show in the box: two empty rows over the head, as with the hero."""
    b=f.getbbox(); t=b[1]-1; x=max(0,min(24,(b[0]+b[2])//2-36)); return f.crop((x,t,x+72,t+72)).resize((288,288),0)
hero=Image.open("Tools/Redesign/Hero_Cape/cut/Wide_half_smile.png").convert("RGBA")
E,M=frame(W),frame(hero)
close=Image.open("Tools/Redesign/Elda_Portraits/faces/Elda_unimpressed.png").convert("RGBA").resize((288,288),0)
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
def shot(name,line,f,other): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); return box(w,name,line,f,other=other).crop((0,690,1920,1030))
def page(rows,out):
    o=Image.new("RGB",(1920,len(rows)*350-10),(20,18,24))
    for i,r in enumerate(rows): o.paste(r,(0,i*350))
    o.save(os.path.join(H,out))
page([shot("Elda","Both wide. She speaks.",E,M),shot("You","Both wide. He speaks.",M,E),shot("Elda","Only he is wide. She stays close, like today.",close,M)],"Side_By_Side.png")
for n,f in (("Both_Wide.png",E),("Only_Hero_Wide.png",close)): shot("Elda","What are you staring at?",f,M).save(os.path.join(H,n))
