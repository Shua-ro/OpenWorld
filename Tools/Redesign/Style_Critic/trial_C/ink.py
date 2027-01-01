"""Trial of direction C, "Ink and shadow": the south gate of Ashford. Every pixel is one of a few flat colours: no blur, no blending. Ground, wall and shadows are drawn here; props and people are today's sprites cut down to few tones. Pixel setup B (480x270, shown 4x). Usage: py -B ink.py (from the repo root)"""
import sys
sys.dont_write_bytecode=True; sys.path[:0]=['Tools/Redesign/Style_Critic/trial','Tools/Redesign/Ashford_South','Tools/Redesign/Ashford_Town']
import random
from PIL import Image,ImageDraw,ImageFilter,ImageChops as C
import quiet as Q, south as S, groundart as G
OUT='Tools/Redesign/Style_Critic/trial_C/'; W,H=480,270; CX,CY=Q.CAMS['gate']; OX,OY=round(CX*32-240),round(S.Y(CY)-135)
INK=(24,20,36); DUSK=(74,64,86); PAVE=(196,180,150); PAVE2=(164,146,122); STONE=(176,170,166); STONE2=(122,114,124); GRASS=(112,120,52); GRASS2=(66,76,46); ACC=(122,58,150); ACC2=(214,164,72)
lum=lambda c:(.299*c[0]+.587*c[1]+.114*c[2])/255
hard=lambda m,t:m.point(lambda v:255*(v>t))
view=lambda m:m.crop((OX,OY,OX+W,OY+H))
def few(im,k,person=False):
    """a sprite in k flat colours and ink; people's lower right side falls into ink"""
    a=hard(im.getchannel('A'),200); rgb=Image.new('RGB',im.size,INK); rgb.paste(im.convert('RGB'),(0,0),a); q=rgb.quantize(k+1,method=Image.Quantize.MAXCOVERAGE,dither=0).convert('RGB'); o=Image.new('RGBA',im.size); s,d,A=q.load(),o.load(),a.load(); b=a.getbbox(); w,h=b[2]-b[0],b[3]-b[1]
    for y in range(im.height):
        for x in range(im.width):
            if not A[x,y]: continue
            c=s[x,y]; u,v=(x-b[0])/w,(y-b[1])/h; side=person and u+.45*v>.92 and v>.52
            if lum(c)<(.20 if person else .24) or (side and lum(c)<.36): c=INK
            elif not person: c=tuple(min(255,int(t*1.18)) for t in c)
            else: c=tuple(min(255,int(t*1.06)) for t in c)
            d[x,y]=c+(255,)
    return o
def paving():
    """where the road is, and a few whole stones of it"""
    got=[]; old=Q.OLD[0]
    def pave(g,tile,field,*a,**k): m=old(g,tile,field,*a,**k); got.append((m,tile)); return m
    G.pave=pave; S.ground.cache_clear(); S.T.ground.cache_clear(); S.ground(); G.pave=old
    m,tile=next((m,t) for m,t in got if m.size==S.Z); road=m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(3))
    some=C.multiply(hard(G.noise(S.Z,46,12),166),m.filter(ImageFilter.MaxFilter(5))); dummy=Image.new('RGB',S.Z); st=old(dummy,tile,some,Image.new('L',S.Z),34,1,False)
    return road,C.multiply(C.subtract(st.filter(ImageFilter.MaxFilter(3)),st),road)
def fall(m,im,x,y,sx=.62,sy=.34):
    """the outline of a thing lying on the ground to the lower right"""
    a=im.getchannel('A'); b=a.getbbox(); A=a.load(); p=m.load()
    for v in range(b[1],b[3]):
        up=b[3]-v
        for u in range(b[0],b[2]):
            if A[u,v]>200:
                X,Yy=int(x+u+up*sx),int(y+b[3]-1+up*sy)
                for e in(0,1):
                    if 0<=X+e<W and 0<=Yy<H: p[X+e,Yy]=255
def marks(d,box,seed,n,c):
    """a few stones, drawn as corners only"""
    r=random.Random(seed); x0,y0,x1,y1=box; seen=[]
    for _ in range(n*6):
        if len(seen)>=n: break
        y=y0+4+9*r.randrange(max(1,(y1-y0-8)//9)); x=r.randrange(x0+3,max(x0+4,x1-16)); w=r.randrange(9,15)
        if any(abs(x-a)<20 and abs(y-b)<9 for a,b in seen): continue
        seen.append((x,y)); d.line((x,y,x+w,y),fill=c); d.line((x+w,y,x+w,y+6),fill=c); 
        if r.random()<.5: d.line((x+w-6,y+7,x+w,y+7),fill=c)
def battle(d,x0,x1,y,h=14,step=21,gap=8):
    n=max(1,round((x1-x0+gap)/step)); a=(x1-x0+gap)/n
    for k in range(n):
        l=round(x0+k*a); r=round(x0+k*a+a-gap)-1; d.rectangle((l-1,y-1,r+1,y+h),fill=INK); d.rectangle((l,y,r,y+h),fill=STONE); d.rectangle((r-4,y+3,r,y+h),fill=INK)
def tower(d,x0,y0,w,flag=True):
    """lit on the left, one solid black side on the right"""
    x1=x0+w; battle(d,x0+1,x1-1,y0); d.rectangle((x0-2,y0+14,x1+1,H),fill=INK); d.rectangle((x0-1,y0+15,x1,y0+18),fill=STONE); d.rectangle((x0,y0+21,x1-1,H),fill=STONE)
    edge=x0+round(w*.60); d.polygon([(edge+5,y0+21),(x1-1,y0+21),(x1-1,H),(edge-4,H)],fill=INK); d.rectangle((x1-3,y0+21,x1-3,H),fill=DUSK)
    marks(d,(x0,y0+24,edge-4,H),x0,7,STONE2); marks(d,(edge+4,y0+30,x1-3,H),x0+9,3,DUSK)
    if flag:
        m=x0+w//2; d.rectangle((m-12,y0+42,m+12,y0+45),fill=INK); d.polygon([(m-10,y0+46),(m+10,y0+46),(m+10,y0+84),(m,y0+94),(m-10,y0+84)],fill=INK); d.polygon([(m-9,y0+46),(m+3,y0+46),(m-2,y0+90),(m-9,y0+83)],fill=ACC); d.line((m-9,y0+50,m+3,y0+50),fill=ACC2); d.line((m-7,y0+84,m,y0+91),fill=ACC2)
def curtain(d,x0,x1,y,seed,shade):
    d.rectangle((x0,y-1,x1,H),fill=INK); d.rectangle((x0,y,x1,y+5),fill=STONE); d.rectangle((x0,y+8,x1,y+24),fill=DUSK); battle(d,x0+2,x1,y+10,12); d.rectangle((x0,y+24,x1,y+28),fill=STONE); d.rectangle((x0,y+31,x1,H),fill=STONE); marks(d,(x0,y+33,x1,H),seed,max(3,(x1-x0)//22),STONE2)
    if shade: d.polygon([(x0,y),(x0+22,y),(x0+52,H),(x0,H)],fill=INK)
def scene():
    road,some=map(view,paving()); g=Image.new('RGB',(W,H),GRASS); dark=view(hard(G.noise(S.Z,120,5,3),150)); g.paste(GRASS2,(0,0),dark); rim=road.filter(ImageFilter.MaxFilter(5)); g.paste(INK,(0,0),rim); g.paste(PAVE,(0,0),road); g.paste(PAVE2,(0,0),some); d=ImageDraw.Draw(g); R=random.Random(4)
    for _ in range(26):
        x,y=R.randrange(W),R.randrange(70,H)
        if not rim.getpixel((x,y)): [d.line((x+a,y+b,x+a,y-3),fill=INK if dark.getpixel((x,y)) else GRASS2) for a,b in((0,0),(2,1),(4,0))]
    L=[]
    for x,y,im,n in S.things()+[(8.1,27.0,S.who(S.ELDA),'Person'),(11.3,27.1,S.who('Village_Guards/Sprites/Guard3_Old.png'),'Person')]:
        if n in('Castle','Gate','House'): continue
        if n=='Person': im=im.crop((0,0,96,S.feet(im)+2)) if im.height==96 else im
        if n in('Shrub','Flower_Box') and S.Y(y)-OY<20: continue      # only their feet would show at the upper edge
        L.append((y,round(x*32-im.width/2)-OX,round(S.Y(y)-im.height)-OY+(2 if n=='Person' else 0),im,n))
    m=Image.new('L',(W,H)); e=ImageDraw.Draw(m)
    for y,px,py,im,n in L:
        if n.startswith(('Tree','Bush')): e.ellipse((px+im.width*.15,py+im.height-8,px+im.width*1.25,py+im.height+9),fill=255)
        elif n not in('Railing','Boat','Pillar'): fall(m,im,px,py-(4 if n=='Person' else 2))
    e.polygon([(0,0),(150,0),(150,16),(128,38),(106,16),(92,16),(92,30),(82,30),(82,18),(66,34),(40,56),(14,32),(0,24)],fill=255)      # roofs of the houses behind the camera's upper edge
    e.polygon([(330,0),(W,0),(W,22),(440,22),(424,40),(400,20),(330,10)],fill=255)
    g.paste(INK,(0,0),C.multiply(m,C.invert(road))); g.paste(DUSK,(0,0),C.multiply(m,road))
    for y,px,py,im,n in sorted(L,key=lambda t:t[0]):
        i=few(im,15 if n=='Person' else 9 if n.startswith('Flower') else 6,n=='Person'); g.paste(i.convert('RGB'),(px,py),i.getchannel('A'))
    d=ImageDraw.Draw(g); gate=S.castle(True)[-1]; w=gate[2].width; gx=round(gate[0]*32-w/2)-OX; gy=round(S.Y(gate[1])-gate[2].height)-OY; m0=gx+w//2
    curtain(d,0,gx,gy+84,3,False); curtain(d,gx+w,W,gy+84,5,True); curtain(d,gx+80,gx+w-80,gy+40,8,True)
    a=gy+94                                                                  # top of the opening
    d.ellipse((m0-51,a-11,m0+51,a+95),fill=INK); d.ellipse((m0-49,a-9,m0+49,a+93),fill=STONE); d.ellipse((m0-42,a-1,m0+42,a+85),fill=INK); d.rectangle((m0-7,a-15,m0+7,a),fill=INK); d.polygon([(m0-6,a-14),(m0+6,a-14),(m0+4,a),(m0-4,a)],fill=STONE)
    import math
    for k in range(1,8): t=math.pi*k/8; d.line((m0+43*math.cos(t),a+42-43*math.sin(t),m0+49*math.cos(t),a+42-51*math.sin(t)),fill=INK)
    for x in range(m0-36,m0+40,9): d.line((x,a+44-round(max(0,40**2-(x-m0)**2)**.5),x,H),fill=DUSK)
    for y in range(a+12,H,11): r=round(max(0,41**2-(a+42-y)**2)**.5); d.line((m0-r,y,m0+r,y),fill=DUSK)
    tower(d,gx,gy,80); tower(d,gx+w-80,gy,80); return g
if __name__=='__main__':
    t=Q.scene(None,'gate'); c=scene(); c.save(OUT+'ink_480x270.png'); print('colours today',len(t.getcolors(10**6)),'ink',len(c.getcolors(10**6)))
    a=Image.new('RGB',(1920,2280))
    for j,(n,i,f) in enumerate((('TODAY',t,'today'),('C: INK AND SHADOW',c,'ink'))): k=Q.label(i.resize((1920,1080),0),n); k.save(OUT+f+'.png'); a.paste(k,(0,1140*j))
    a.save(OUT+'Today_And_Ink.png')
