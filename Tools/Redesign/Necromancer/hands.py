"""BoneHands.png: 5 cells of 56x56, the crack's middle at pixel (28, 42), from source/Hands_*.png. 8 screen px = 1 drawn px, few colours."""
from PIL import Image
o=Image.new("RGBA",(192,108))
for i,(x,y) in enumerate(((0,0),(96,0),(0,54),(96,54))):
    im=Image.open(f"source/Hands_{i+1}.png").convert("RGB"); q=Image.new("RGBA",(96,54))
    for a in range(96):
        for b in range(54):
            c=[im.getpixel((a*8+u,b*8+v)) for u in(3,4) for v in(3,4)]; r,g,bl=[sorted(k)[1] for k in zip(*c)]
            if not(g>r+45 and g>bl+45): q.putpixel((a,b),(r,g,bl,255))
    o.paste(q,(x,y))
px=[c[:3] for c in o.get_flattened_data() if c[3]]; t=Image.new("RGB",(len(px),1)); t.putdata(px); cols=[c for _,c in t.quantize(14,kmeans=3).convert("RGB").getcolors(99)]
o.putdata([min(cols,key=lambda k:sum((a-b)**2 for a,b in zip(k,c)))+(255,) if c[3] else (0,0,0,0) for c in o.get_flattened_data()])
s=Image.new("RGBA",(280,56))
for i,(cx,cy) in enumerate(((32,41),(96,41),(160,41),(64,95),(128,95))): s.paste(o.crop((cx-28,cy-42,cx+28,cy+14)),(i*56,0))
s.save("BoneHands.png")
