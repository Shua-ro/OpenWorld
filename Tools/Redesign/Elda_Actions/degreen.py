# Takes the green screen's rest out of the hero's portraits: only pixels within 7 of the edge of the figure, brightness and alpha stay.
from PIL import Image,ImageFilter
import sys
src,dst=sys.argv[1:3]; im=Image.open(src).convert("RGBA"); w,h=im.size; a=im.getchannel("A")
near=a.filter(ImageFilter.MinFilter(15)); near=near.load(); px=im.load(); n=0
for y in range(h):
    for x in range(w):
        r,g,b,al=px[x,y]
        if al==0 or near[x,y]>=250: continue
        most=(r+b)/2 if b>=r-12 else min((r+b)/2+4,g) # hair and hoodie : skin
        d=g-most
        if d<=2: continue
        lost=d*0.7 # what the eye loses with the green, given back evenly
        px[x,y]=(min(255,round(r+lost*0.9)),round(most+lost),min(255,round(b+lost*1.15)),al); n+=1
im.save(dst,optimize=True); print(n,"pixels")
