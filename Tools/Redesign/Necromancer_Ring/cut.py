"""Cuts the four ring designs out of the Flow picture (source/Ring_1..4.png, 10.5 px per drawn pixel, about 42 x 50), makes them 34 tall for a 36x36 icon
and draws 2_Amethyst_Rings.png: big, and in the bag's size beside icons that are in the game. Run: python -B cut.py"""
from PIL import Image,ImageDraw,ImageFont
P,H=10.5,34
def green(c): return c[1]>150 and c[1]-max(c[0],c[2])>60
def native(i):
    im=Image.open(f"source/Ring_{i}.png").convert("RGB"); n=Image.new("RGBA",(50,60)); w,z=im.size
    on=[(x,y) for y in range(0,z,2) for x in range(0,w,2) if not green(im.getpixel((x,y)))]; x0,y0=min(x for x,_ in on)-P,min(y for _,y in on)-P
    for y in range(60):
        for x in range(50):
            px=[im.getpixel((min(w-1,max(0,int(x0+(x+.5)*P+a))),min(z-1,max(0,int(y0+(y+.5)*P+b))))) for a in(-2,0,2) for b in(-2,0,2)]
            c=tuple(sorted(p[k] for p in px)[4] for k in range(3))
            if not green(c): n.putpixel((x,y),c+(255,))
    return n.crop(n.getbbox())
def small(n,H=H):
    """The drawn outline comes off, every new pixel takes the most common tone under it, then an outline in the ring's own dark tone goes around it."""
    edge=lambda im,x,y: any(not(0<=a<im.width and 0<=b<im.height) or not im.getpixel((a,b))[3] for a,b in((x-1,y),(x+1,y),(x,y-1),(x,y+1)))
    rim=[(x,y) for y in range(n.height) for x in range(n.width) if n.getpixel((x,y))[3] and edge(n,x,y)]
    dark=tuple(sorted(n.getpixel(p)[k] for p in rim)[len(rim)//3] for k in range(3)); dark=(dark[0],min(dark[1],(dark[0]+dark[2])//2),dark[2]); n=n.copy() # no green from the background
    for p in rim: n.putpixel(p,(0,0,0,0))
    n=n.crop(n.getbbox()); own=[c[:3] for c in n.get_flattened_data() if c[3]]; q=Image.new("RGB",(len(own),1)); q.putdata(own)
    tones=[c for _,c in q.quantize(14,Image.Quantize.MEDIANCUT,kmeans=3).convert("RGB").getcolors(999)]; near=lambda c:min(tones,key=lambda t:sum((a-b)**2 for a,b in zip(t,c)))
    k=n.height/(H-2); W=round(n.width/k); o=Image.new("RGBA",(W+2,H))
    for y in range(H-2):
        for x in range(W):
            w={}
            for v in range(int(y*k),min(n.height,int((y+1)*k)+1)):
                for u in range(int(x*k),min(n.width,int((x+1)*k)+1)):
                    c=n.getpixel((u,v)); r=max(0,min(u+1,(x+1)*k)-max(u,x*k))*max(0,min(v+1,(y+1)*k)-max(v,y*k)); c=near(c[:3]) if c[3] else None; w[c]=w.get(c,0)+r
            if w.get(None,0)<sum(w.values())*.5: w.pop(None,None); o.putpixel((x+1,y+1),max(w,key=w.get)+(255,))
    e=o.copy()
    for y in range(H):
        for x in range(W+2):
            if not o.getpixel((x,y))[3] and any(0<=a<W+2 and 0<=b<H and o.getpixel((a,b))[3] for a,b in((x-1,y),(x+1,y),(x,y-1),(x,y+1))): e.putpixel((x,y),dark+(255,))
    c=Image.new("RGBA",(36,36)); c.paste(e,((36-W-2)//2,(36-H)//2)); return c
F=lambda s:ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf",s)
names=("1  Silver","2  Bone","3  Raw crystal","4  Antlers"); A="../../../Assets/_Project/Art/Items/"
S=Image.new("RGB",(1480,640),(38,38,46)); d=ImageDraw.Draw(S)
def put(im,x,y,k): b=im.resize((im.width*k,im.height*k),0); S.paste(b,(x,y),b)
for i,t in enumerate(names):
    s=small(native(i+1)); s.save(f"source/icon_{i+1}.png"); put(s,20+i*365,30,9); d.text((130+i*365,360),t,font=F(28),fill="white")
d.text((24,420),"In the bag's size, beside gear that is in the game",font=F(24),fill="white")
row=[Image.open(f"source/icon_{i}.png") for i in(1,2,3,4)]+[Image.open(A+f).convert("RGBA") for f in("Armour/WornLeatherCap.png","Armour/WornLeatherVest.png","HealthPotion.png","Materials/SwallowedIron.png")]
for i,s in enumerate(row):
    d.rectangle((24+i*140,470,144+i*140,590),fill=(27,22,34),outline=(236,226,210),width=3); k=3; put(s,84+i*140-s.width*k//2,530-s.height*k//2,k)
S.save("2_Amethyst_Rings.png")
# In the game: number 4, smaller, so that it has room in its slot (user: "a bit too big inside the box of inventory")
small(native(4),28).save("AmethystRing.png")
