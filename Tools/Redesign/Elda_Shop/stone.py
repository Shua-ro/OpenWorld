# The stone she straightens in part 7b: the green one from the second shelf of Cabinet_Stones, cut out. py -3.14 stone.py -> Stone.png (32 PPU)
import os
from PIL import Image
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","..","..","Assets","_Project","Art","World","EldaShop")
c=Image.open(os.path.join(A,"Cabinet_Stones.png")).convert("RGBA"); x0,y0=25,36
gem={(x,y) for x in range(9) for y in range(9) if (lambda r,g,b:g>r+15 and g>70)(*c.getpixel((x0+x,y0+y))[:3])}
o=Image.new("RGBA",(9,10))
for x,y in gem:
    for a,b in ((1,0),(-1,0),(0,1),(0,-1)):
        if (x+a,y+b) not in gem: o.putpixel((x+a,y+b),(12,15,18,255))
for p in gem: o.putpixel(p,c.getpixel((x0+p[0],y0+p[1])))
b=o.getbbox(); o=o.crop(b); o.save(os.path.join(A,"Stone.png")); print(len(gem),o.size)
