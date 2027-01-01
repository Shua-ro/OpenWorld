# Guide for Google Flow: Elda's own face of today, cut close, beside her armour faces, on green. py -3.14 -B guides.py
import os,glob
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(H,"../../../Assets/_Project/Art/")
def on(o,im,box,at,size): o.alpha_composite(im.convert("RGBA").crop(box).resize((size,size),0),at)
S=Image.open(R+"Npc/Elda/Elda_Expressions.png"); w,h=S.width//6,S.height//2
o=Image.new("RGBA",(1920,1080),(0,255,0,255))
for i,c in enumerate((0,4)):  # polite smile, unimpressed
    on(o,S,(c*w+100,20,c*w+440,360),(20+i*960,80),920)
o.convert("RGB").save(os.path.join(H,"source","Guide_Elda_Face.png"))
A=Image.new("RGBA",(2000,520),(0,255,0,255))
for i,f in enumerate(sorted(glob.glob(R+"**/Elda_Armour_[DGQS]*.png",recursive=True))):
    im=Image.open(f).convert("RGBA"); print(os.path.basename(f),im.size); im.thumbnail((500,500),0); A.alpha_composite(im,(i*500,10))
A.convert("RGB").save(os.path.join(H,"source","Guide_Elda_Armour.png"))
