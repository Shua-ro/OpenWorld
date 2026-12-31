"""Guide for Google Flow: the hero from three sides, four times, on green (384x216 drawn pixels, 5 px each). The giant's places are plain blocks."""
from PIL import Image, ImageDraw
G=(0,255,0)
body=Image.open("../Swordsman_Game/Body.png").convert("RGBA")
cell=lambda r,c=0: body.crop((c*96,r*96,c*96+96,r*96+96))
im=Image.new("RGB",(384,216),G); d=ImageDraw.Draw(im)
views=[cell(0),cell(2),cell(3)]
for i in range(9):
    f=views[i%3]; b=f.getbbox(); s=f.crop(b)
    x=(i%6)*64+32; y=100 if i<6 else 208
    s2=Image.new("RGBA",s.size); s2.paste(s,(0,0),s.split()[3].point(lambda a:255 if a>200 else 0))
    im.paste(s2,(x-s.width//2,y-s.height),s2.split()[3])
    if i<3: print(s.size)
for i in range(3):
    x=(i+3)*64+32; d.rectangle((x-22,208-80,x+21,207),fill=(120,120,120))
im.resize((1920,1080),0).save("source/Guide_Concept.png")
im.resize((1152,648),0).save("source/Guide_small.png")
