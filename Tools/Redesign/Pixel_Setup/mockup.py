"""Makes the before/after pictures of card 86 out of real 1920x1080 game screenshots. Usage: py mockup.py <name> | all | base
"base" only writes the plain setup B views, 480x270, one pixel per art pixel."""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageChops
G='Tools/Redesign/'; O=G+'Pixel_Setup/'
HUD=[(0,0,500,220),(1480,340,1920,475),(0,975,185,1080),(1405,975,1920,1080)]
# name: screenshot, boxes of the HUD that stay as they are, left top of the nearer view in art pixels
SHOTS={'gate_day':(G+'Rank_Unconfirmed/game/4_Gate_Day.png',HUD,(60,45)),
       'town_day':(G+'Rank_Unconfirmed/game/6_Back_In_Town.png',HUD+[(1610,15,1920,310)],(60,45)),
       'gate_evening':(G+'Rank_Unconfirmed/game/5_Gate_Evening.png',HUD,(60,45)),
       'shop':(G+'Elda_Shop/game/part7/5_empty_wall.png',[],(80,45))}
F=ImageFont.truetype('arialbd.ttf',34)
def offset(im):
    best=None; w,h=im.size
    for ox in range(3):
        for oy in range(3):
            s=[im.crop((ox+i,oy+j,ox+i+w-3,oy+j+h-3)).resize((w//3-1,h//3-1),Image.NEAREST) for i in(0,2) for j in(0,2)]
            d=ImageChops.difference(s[0],s[3]).convert('L'); e=ImageChops.difference(s[1],s[2]).convert('L')
            n=d.histogram()[0]+e.histogram()[0]
            if best is None or n>best[0]: best=(n,ox,oy)
    return best[1:]
def small(im):
    """One colour per art pixel: 640x360, what the camera draws with Upscale Render Texture."""
    ox,oy=offset(im); px=im.load(); o=Image.new('RGB',(640,360)); q=o.load()
    for y in range(360):
        for x in range(640): q[x,y]=px[min(1919,x*3+ox+1),min(1079,y*3+oy+1)]
    return o
def label(im,t):
    im=im.convert('RGB'); d=ImageDraw.Draw(im); w=d.textlength(t,font=F); x=(1920-w)//2-16
    d.rectangle((x,1020,x+w+32,1074),fill=(20,20,24)); d.text((x+16,1026),t,font=F,fill='white'); return im
def make(name):
    p,hud,(cx,cy)=SHOTS[name]; im=Image.open(p).convert('RGB'); assert im.size==(1920,1080),im.size
    s=small(im)
    a=s.resize((1920,1080),0)
    b=s.crop((cx,cy,cx+480,cy+270)).resize((1920,1080),0)
    c=s.resize((320,180),Image.BOX).quantize(96,method=Image.Quantize.MAXCOVERAGE,dither=0).convert('RGB').resize((1920,1080),0)
    for v in(a,b,c):
        for r in hud: v.paste(im.crop(r),r[:2])
    V=[('0',im,'TODAY'),('A',a,'A: pixel grid fixed, same view'),('B',b,'B: grid fixed, camera nearer (pixels 4 instead of 3)'),('C',c,'C: redrawn with half the pixels (rough stand-in)')]
    for k,v,t in V[1:]:
        o=Image.new('RGB',(1920,2170),(20,20,24)); o.paste(label(im,'TODAY'),(0,0)); o.paste(label(v,t),(0,1090)); o.save(f'{O}{name}_{k}.png')
    x,y=(cx+150)*3,(cy+85)*3; o=Image.new('RGB',(1930,1930),(20,20,24)) # the same spot, 4 times bigger
    for i,(k,v,t) in enumerate(V):
        n=240; box=(x+240-n//2,y+150-n//2,x+240+n//2,y+150+n//2)
        if k=='B': m=((x+240-cx*3)*4//3,(y+150-cy*3)*4//3); box=(m[0]-n//2,m[1]-n//2,m[0]+n//2,m[1]+n//2)
        z=v.crop(box).resize((960,960),0); d=ImageDraw.Draw(z); d.rectangle((0,0,d.textlength(t.split(':')[0],font=F)+24,50),fill=(20,20,24)); d.text((12,6),t.split(':')[0],font=F,fill='white')
        o.paste(z,(i%2*970,i//2*970))
    o.save(f'{O}{name}_closeup.png'); print(name,'done')
def base(name):
    p,hud,(cx,cy)=SHOTS[name]; small(Image.open(p).convert('RGB')).crop((cx,cy,cx+480,cy+270)).save(f'{O}base/{name}_480x270.png')
if __name__=='__main__':
    if sys.argv[1]=='base':
        for n in SHOTS: base(n)
        sys.exit()
    for n in (SHOTS if sys.argv[1]=='all' else sys.argv[1:]): make(n)
