"""Skeleton_Arrow.png and Skeleton_Burst.png (5 cells of 56x56, middle of the oval at pixel y 42) from the effects picture: 8 screen px = 1 drawn px."""
from PIL import Image
o=Image.new("RGBA",(192,108))
for i,(x,y) in enumerate(((0,0),(96,0),(0,54),(96,54))):
    im=Image.open(f"source/Effects_{i+1}.png").convert("RGB"); q=Image.new("RGBA",(96,54))
    for a in range(96):
        for b in range(54):
            c=[im.getpixel((a*8+u,b*8+v)) for u in(3,4) for v in(3,4)]; r,g,bl=[sorted(k)[1] for k in zip(*c)]
            if not(g>r+45 and g>bl+45): q.putpixel((a,b),(r,g,bl,255))
    o.paste(q,(x,y))
px=[c[:3] for c in o.get_flattened_data() if c[3]]; t=Image.new("RGB",(len(px),1)); t.putdata(px); cols=[c for _,c in t.quantize(14,kmeans=3).convert("RGB").getcolors(99)]
o.putdata([min(cols,key=lambda k:sum((a-b)**2 for a,b in zip(k,c)))+(255,) if c[3] else (0,0,0,0) for c in o.get_flattened_data()])
a=o.crop((15,20,50,34)); a=a.crop(a.getbbox()); a.save("Skeleton_Arrow.png"); print("arrow",a.size)
s=Image.new("RGBA",(56*5,56))
for i,(cx,cy) in enumerate(((96,40.5),(160,40.5),(32,94.5),(96,94.5),(160,94.5))): s.paste(o.crop((int(cx)-28,int(cy)-42,int(cx)+28,int(cy)+14)),(i*56,0))
s.save("Skeleton_Burst.png")
