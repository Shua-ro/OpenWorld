"""1_Looks.png: the four looks for the necromancer beside the hero and the giant skeleton, game size (x2) on top, big below."""
import sys,os
sys.path.insert(0,os.path.abspath("../Skeletons"))
from cut import native,clean
here=os.getcwd(); os.chdir("../Skeletons")
from preview1 import floor,put,hero,v,F
os.chdir(here)
from PIL import Image,ImageDraw
L=[clean(native(f"source/Look_{i}.png").crop((x,0,x+64,100)),6) for i in(1,2) for x in(0,64)]
for i,l in enumerate(L): l.save(f"source/look{i+1}.png"); print(l.size)
W=1536; os.chdir("../Skeletons"); top=floor(W,400); low=floor(W,480,96,False); os.chdir(here)
for s,x in zip((hero,*L,v["Giant","front"]),(140,390,640,890,1140,1390)): put(top,s,x,350,2)
for i,s in enumerate(L): put(low,s,195+i*382,450,5)
o=Image.new("RGBA",(W,1010),(20,22,30,255)); d=ImageDraw.Draw(o)
d.text((16,6),"Game size: hero, the four looks, the giant skeleton",font=F(26),fill="white"); o.paste(top,(0,45)); o.paste(low,(0,530))
for i,t in enumerate(("1  Black robe","2  Ragged hood","3  Undertaker","4  Deer skull")): d.text((195+i*382-85,475),t,font=F(28),fill="white")
o.convert("RGB").save("1_Looks.png")
