# Guides for Google Flow: today's faces of Bertram, Bram, Tilly and the innkeeper, cut close, on green. py -3.14 -B guides.py
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); N=os.path.join(H,"../../../Assets/_Project/Art/Npc/")
P={"Bertram":["Bertram/Bertram_Portrait"],"Bram":["Party/Bram_Calm","Party/Bram_Firm","Party/Bram_Puzzled"],"Tilly":["Party/Tilly_Calm","Party/Tilly_Proud","Party/Tilly_Surprised"],"Innkeeper":["Innkeeper/Innkeeper_Calm","Innkeeper/Innkeeper_Curious","Innkeeper/Innkeeper_Smile"]}
for n,fs in P.items():
    o=Image.new("RGBA",(640*len(fs),640),(0,255,0,255))
    for i,f in enumerate(fs):
        im=Image.open(N+f+".png").convert("RGBA"); print(f,im.size,im.getbbox()); im=im.crop(im.getbbox()); im.thumbnail((620,620),0) if max(im.size)>620 else None
        k=620/max(im.size); im=im.resize((round(im.width*k),round(im.height*k)),0); o.alpha_composite(im,(i*640+(640-im.width)//2,640-im.height))
    o.convert("RGB").save(os.path.join(H,"source","Guide_"+n+".png"))
