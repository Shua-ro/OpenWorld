"""Guide for the necromancer's 12 poses: the approved deer skull look in every cell, feet on one line. 384x216 drawn pixels, 5 px each."""
from PIL import Image
s=Image.open("source/look4.png"); o=Image.new("RGB",(384,216),(0,255,0))
for i in range(12): o.paste(s,((i%6)*64+32-s.width//2,(i//6+1)*108-6-s.height),s)
o.resize((1920,1080),0).save("source/Guide_Poses.png")
