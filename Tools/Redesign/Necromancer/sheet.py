"""Necromancer.png: 16 pictures of 128x128 (8 columns), all facing LEFT, feet at cell pixel y 116, from the Flow poses in source/. Few colours, one outline, soft shadow.
0 stand, 1 breath, 2-4 walk, 5 chant starts, 6-7 chant, 8 points, 9 slams, 10-11 tired, 12 hurt, 13-15 dying."""
import sys,os
sys.path.insert(0,os.path.abspath("../Skeletons"))
from cut import native
from sheets import parts,shift,outline
from PIL import Image,ImageDraw
S,F=128,116
big=Image.new("RGBA",(384,216)); P=[native(f"source/Poses_{i}.png") for i in(1,2,3,4)]
for p,a in zip(P,((0,0),(192,0),(0,108),(192,108))): big.paste(p,a)
C=[Image.new("RGBA",(S,S)) for _ in range(12)]; px=big.load()
for k in parts(big):
    x=(min(a for a,_ in k)+max(a for a,_ in k))/2; y=max(b for _,b in k); i=min(5,int(x//64))+(6 if y>=109 else 0)
    q=C[i].load(); ox=(i%6)*64+32; base=(i//6+1)*108-6
    for a,b in k:
        u,v=a-ox+S//2,b-base+F
        if 0<=u<S and 0<=v<S: q[u,v]=px[a,b]
def lower(im,y): o=im.copy(); o.paste((0,0,0,0),(0,0,S,y)); return o
stand=C[0]; belt=F-31
def step(c):
    o=lower(c,belt); t=stand.copy(); t.paste((0,0,0,0),(0,belt,S,S)); m=Image.new("RGBA",(S,S)); m.alpha_composite(o); m.alpha_composite(shift(t,0,1,0,belt+0)); return m
breath=shift(stand,0,1,0,belt)
f=[stand,breath,step(C[1]),stand,step(C[2]),C[3],C[4],shift(C[4],0,1,0,belt),C[5],C[6],C[7],shift(C[7],0,1,0,F-20),C[8],C[9],C[10],C[11]]
f=[k.copy() for k in f]
col=[c[:3] for k in f for c in k.get_flattened_data() if c[3]]; q=Image.new("RGB",(len(col),1)); q.putdata(col)
cols=[c for _,c in q.quantize(26,Image.Quantize.MEDIANCUT,kmeans=3).convert("RGB").getcolors(999)]; near={}
g=lambda c: near.setdefault(c,min(cols,key=lambda k:sum((a-b)**2 for a,b in zip(k,c))))
out=Image.new("RGBA",(S*8,S*2))
for i,k in enumerate(f):
    k.putdata([g(c[:3])+(255,) if c[3] else (0,0,0,0) for c in k.get_flattened_data()]); outline(k,min(cols,key=sum))
    if i<13:
        s=Image.new("RGBA",(S,S)); ImageDraw.Draw(s).ellipse((S//2-20,F-6,S//2+19,F+4),fill=(0,0,0,70)); s.alpha_composite(k); k=s
    out.paste(k,(i%8*S,i//8*S))
out.save("Necromancer.png")
bg=Image.new("RGBA",out.size,(64,78,94,255)); bg.alpha_composite(out); bg.convert("RGB").save("source/look_sheet.png")
