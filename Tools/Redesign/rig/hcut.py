from PIL import Image
import cut3
g=cut3.cells('13.webp');p=g.load()
for y in range(72):
    for x in range(128):
        r,G,b,_=p[x,y]
        if G-max(r,b)>70: p[x,y]=(0,0,0,0)
        elif G-max(r,b)>14: p[x,y]=(r,max(r,b)+6,b,255)
v=[]
for a,b in((0,43),(43,86),(86,128)):
    c=g.crop((a,0,b,72));c=c.crop(c.getbbox());print(c.size,cut3.snap(c,24));v.append(c)
from collections import Counter
pal=Counter(q[:3] for c in v for q in c.get_flattened_data() if q[3])
keep=[];m={}
for k,_ in pal.most_common():
    n=min(keep,key=lambda z:sum(abs(i-j) for i,j in zip(z,k)),default=None)
    if n and sum(abs(i-j) for i,j in zip(n,k))<24: m[k]=n
    else: keep.append(k);m[k]=k
CH='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz'
for i,c in enumerate(v):
    for y in range(c.height):
        for x in range(c.width):
            q=c.getpixel((x,y))
            if q[3]: c.putpixel((x,y),m[q[:3]]+(255,))
    c.save(f'hero2/v{i}.png');print('view',i,c.size)
    for y in range(12,c.height): print('%2d '%y+''.join(CH[keep.index(c.getpixel((x,y))[:3])] if c.getpixel((x,y))[3] else '.' for x in range(c.width)))
print({CH[i]:'%02x%02x%02x'%k for i,k in enumerate(keep)})
