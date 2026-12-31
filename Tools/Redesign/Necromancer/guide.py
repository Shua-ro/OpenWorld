"""Guide for the necromancer's look (card 72): hero and skeleton mage as they are, four grey blocks for four designs. 384x216 drawn pixels, 5 px each, on green."""
from PIL import Image, ImageDraw
G=(0,255,0); im=Image.new("RGB",(384,216),G); d=ImageDraw.Draw(im)
h=Image.open("../Swordsman_Game/Body.png").convert("RGBA").crop((0,0,96,96)); h=h.crop(h.getbbox())
h.putalpha(h.split()[3].point(lambda a:255 if a>200 else 0)); h=h.crop(h.getbbox())
m=Image.open("../Skeletons/views/Mage_front.png")
for s,x in((h,32),(m,96)): im.paste(s,(x-s.width//2,150-s.height),s); print(s.size)
for i in range(4): x=160+i*64; d.rectangle((x-20,150-64,x+19,149),fill=(120,120,120))
im.resize((1920,1080),0).save("source/Guide_Look.png")
