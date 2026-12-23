"""Draws the clearing pieces. Run from anywhere: python build.py [preview only path]"""
import os,sys,random
from math import *
from PIL import Image,ImageDraw
HERE=os.path.dirname(os.path.abspath(__file__));RIG=os.path.join(HERE,'..','rig');ROOT=os.path.join(HERE,'..','..','..')
sys.path.insert(0,RIG);os.chdir(RIG)
import hrig as R,hswing as H
_b=Image.open(HERE+'/../Swordsman_Game/Body.png').convert('RGBA').crop((0,0,96,96));SHC=max((c for c in _b.getcolors(9999) if 0<c[1][3]<255),default=(0,(20,20,40,90)))[1]
SHB=Image.eval(_b.getchannel('A'),lambda v:255 if 0<v<255 else 0).getbbox();SHB=(SHB[0],SHB[1],SHB[2]-1,SHB[3]-1);print('shadow',SHC,SHB)
C=R.C;PROPS=Image.open(ROOT+'/Assets/_Project/Art/Tiles/TopdownBasic/TX Props.png').convert('RGBA')
def save(im,n): im.save(f'{HERE}/{n}.png');return im
def halo(im,col,al):
    """soft light around the lines, in two flat steps"""
    o=Image.new('RGBA',im.size);p=im.load();q=o.load();w,h=im.size
    for y in range(h):
        for x in range(w):
            if p[x,y][3]: continue
            d=min((abs(i)+abs(j) for i in(-2,-1,0,1,2) for j in(-2,-1,0,1,2) if 0<=x+i<w and 0<=y+j<h and p[x+i,y+j][3]),default=9)
            if d<=2: q[x,y]=col+(al if d==1 else al//2,)
    o.alpha_composite(im);return o
# ---------------------------------------------------------------- magic circle, 48 PPU
def circle():
    w,h,sq=170,128,.72;cx,cy=w/2-.5,h/2-.5;im=Image.new('RGBA',(w,h));px=im.load();d=ImageDraw.Draw(im)
    A=(200,202,250,255);B=(150,152,226,255)
    P=lambda r,a:(cx+r*cos(a),cy+r*sin(a)*sq)
    def line(p,q,c): d.line([tuple(round(v) for v in p),tuple(round(v) for v in q)],fill=c)
    pts=[P(56,radians(22.5+45*k)) for k in range(8)]
    for k in range(8): line(pts[k],pts[(k+3)%8],B)
    def ring(r,t,c):
        for y in range(h):
            for x in range(w):
                dx,dy=x-cx,(y-cy)/sq;e=hypot(dx,dy)
                if e and abs(e-r)<=t/2*hypot(dx,dy/sq)/e: px[x,y]=c
    ring(80,2.1,A);ring(75.5,1,B);ring(56,1.7,A);ring(22,1,B)
    G=['04,00 00,30 30,32 32,02 02,34','00,04 30,34 02,32','04,00 00,12 12,30 30,34','00,34 30,04','04,00 04,34 00,34','10,14 10,32 14,32','00,30 30,04 04,34','00,04 00,32 32,04','10,14 01,31 03,33','04,10 10,34 02,32','00,30 30,00 00,34 04,30','00,03 03,34 30,34 00,30']
    n=24
    for k in range(n):
        a=2*pi*k/n-pi/2
        for s in G[(k*5+k//12)%12].split():
            u,v=s.split(',');q=[]
            for t in(u,v):
                gx,gy=(int(t[0])-1.5)*2.4,(int(t[1])-2)*2.9
                q.append(P(65.8-gy,a+gx/65.8))
            line(q[0],q[1],A)
    return halo(im,(112,116,214),76)
# ---------------------------------------------------------------- warp stone, 32 PPU like the ruins
def warpstone(glow):
    w,h=60,84;im=Image.new('RGBA',(w,h));p=im.load();rnd=random.Random(4)
    O=(79,41,19,255);L=(158,156,146,255);M=(132,130,119,255);D=(106,100,91,255);DD=(82,72,64,255)
    cx=29.5
    LE={4:25,8:21,14:18,22:16,32:15,44:13,56:11,66:9,74:8};RE={4:31,7:38,11:41,20:42,30:44,40:44,52:46,62:48,74:50}
    def at(t,y):
        k=sorted(t);a=max((i for i in k if i<=y),default=k[0]);b=min((i for i in k if i>=y),default=k[-1])
        return t[a] if a==b else t[a]+(t[b]-t[a])*(y-a)/(b-a)
    def slab(x,y): return 4<=y<=74 and at(LE,y)<=x<=at(RE,y)
    STONES=((29,76,16,4),(8,73,7,7),(51,74,7,6),(17,77,6,5),(41,78,8,4))
    def base(x,y): return any(((x-a)/c)**2+((y-b)/d)**2<=1 for a,b,c,d in STONES)
    chips={(15,33),(15,34),(16,33),(14,34),(44,41),(44,42),(45,42),(43,41),(45,41),(45,43)}
    ins=lambda x,y:(slab(x,y) and (x,y) not in chips) or base(x,y)
    for y in range(h):
        for x in range(w):
            if not ins(x,y): continue
            if base(x,y):
                a,b,cw,d=[t for t in STONES if ((x-t[0])/t[2])**2+((y-t[1])/t[3])**2<=1][-1];e=((x-a)/cw)**2+((y-b)/d)**2
                c=DD if e>.8 and y>b else D if y>b+1 else L if y<b-d*.35 else M
            else:
                c=M
                if x>at(RE,y)-5-(y%7==3): c=D
                if not slab(x-2,y) or not slab(x,y-2): c=L
            p[x,y]=c
    for _ in range(16):                                              # worn patches, same light as the stone
        x,y=rnd.randint(13,43),rnd.randint(10,58)
        for i in range(rnd.randint(2,4)):
            if p[x+i,y][:3]==M[:3]: p[x+i,y]=(124,121,110,255)
    for x,y in((17,66),(18,65),(18,64),(19,63),(20,62),(20,61),(21,60),(37,8),(36,9),(36,10),(35,11)): p[x,y]=DD
    edge=[(x,y) for y in range(h) for x in range(w) if ins(x,y) and any(not ins(x+i,y+j) for i,j in((1,0),(-1,0),(0,1),(0,-1)))]
    for e in edge: p[e]=O
    cut=set()                                                        # the carving: a gate over rows of worn marks
    for y in range(15,39):
        for x in range(16,44):
            e=hypot(x-cx,y-26.5)
            if abs(e-9.5)<.55 or (abs(x-cx)+abs(y-26.5)<=5 and abs(x-cx)+abs(y-26.5)>=4): cut.add((x,y))
    cut-={(x,y) for x,y in cut if hypot(x-cx,y-26.5)>8 and (abs(x-cx)<1.2 or abs(y-26.5)<1.2)}
    cut|={(29,26),(30,26),(29,27),(30,27)}
    for r,y in enumerate((41,46,51)):
        x=19
        while x<40:
            k=rnd.choice((0,1,2))
            if k==0: cut|={(x,y),(x,y+1),(x,y+2)};x+=2
            elif k==1: cut|={(x,y+2),(x+1,y+1),(x+2,y)};x+=4
            else: cut|={(x,y),(x+1,y),(x+1,y+2)};x+=3
    for x,y in cut:
        p[x,y]=(172,240,248,255) if glow else (74,64,58,255)
        if not glow and (x,y+1) not in cut and p[x,y+1][:3] in(M[:3],D[:3]): p[x,y+1]=L
    if glow:
        q=im.copy().load()
        for y in range(h):
            for x in range(w):
                if (x,y) in cut or not p[x,y][3] or p[x,y]==O: continue
                d=min(hypot(x-a,y-b) for a,b in cut);t=.6 if d<=1.05 else .34 if d<=2.3 else .15 if d<=6 else 0
                p[x,y]=tuple(round(i+(j-i)*t) for i,j in zip(q[x,y][:3],(83,206,231)))+(255,)
    return im
def under(im,box,col=(20,20,30,90)):
    o=Image.new('RGBA',im.size);ImageDraw.Draw(o).ellipse(box,fill=col);o.alpha_composite(im);return o
# ---------------------------------------------------------------- sword in a rock, 48 PPU
def rock(sword):
    b=PROPS.crop((0,425,64,480));b=b.crop(b.getbbox());im=Image.new('RGBA',(72,72));ox,oy=(72-b.width)//2,68-b.height
    im.paste(b,(ox,oy));p=im.load();sx=35;top=next(y for y in range(72) if p[sx,y][3]);sy=top+9
    for i in range(-3,4): p[sx+i,sy]=(48,32,28,255)
    for i in range(-2,3): p[sx+i,sy+1]=(60,42,34,255)
    for i in range(-3,4): p[sx+i,sy+2]=(168,165,154,255)
    for q in((sx-4,sy+1),(sx-5,sy+2),(sx-5,sy+3),(sx+4,sy-1),(sx+5,sy-2)): p[q]=(79,60,48,255)
    if sword:
        k=dict(H.SWORDS['Sword1'],len=14);s=H.sword(0,0,90,k);bb=s.getbbox();s=s.crop(bb)
        s=s.crop((0,0,s.width,s.height-3));im.alpha_composite(s,(sx-s.width//2,sy+1-s.height))
    print('rock',b.size,'slit',sx,sy);return im
# ---------------------------------------------------------------- sliced words, 48 PPU
F={'A':'03,20 20,43 12,32','N':'03,00 00,43 43,40','S':'40,01 01,42 42,03','W':'00,13 13,21 21,33 33,40','E':'00,03 00,40 02,32 03,43','R':'00,03 00,41 41,02 02,43','I':'20,23','T':'00,40 20,23','H':'00,03 40,43 02,41','D':'00,03 00,42 42,03'}
def text(lines):
    Z=5;w,h=284,76;m=Image.new('L',(w*Z,h*Z));d=ImageDraw.Draw(m);rnd=random.Random(11)
    for r,l in enumerate(lines):
        adv=lambda c:10 if c==' ' else 13 if c in 'I.' else 22
        x=(w-sum(map(adv,l)))/2+2.5
        for c in l:
            if c=='.': d.rectangle((x*Z,(9+r*34+20)*Z,(x+3.2)*Z,(9+r*34+24)*Z),fill=255)
            elif c!=' ':
                for s in F[c].split():
                    a,b=[(x+int(t[0])*(3.5)-(4 if c=='I' else 0),9+r*34+int(t[1])*7.6) for t in s.split(',')]
                    if (a[1],a[0])>(b[1],b[0]): a,b=b,a
                    L=hypot(b[0]-a[0],b[1]-a[1]);ux,uy=(b[0]-a[0])/L,(b[1]-a[1])/L;j=lambda:rnd.uniform(-.5,.5)
                    a=(a[0]-ux*2+j(),a[1]-uy*2);b=(b[0]+ux*3+j(),b[1]+uy*3);wd=1.65
                    mx,my=a[0]+(b[0]-a[0])*.35,a[1]+(b[1]-a[1])*.35              # widest near the start, thin tail: a blade
                    d.polygon([(X*Z,Y*Z) for X,Y in(a,(mx-uy*wd,my+ux*wd),b,(mx+uy*wd,my-ux*wd))],fill=255)
            x+=adv(c)
    m=m.resize((w,h),Image.Resampling.BOX).load();im=Image.new('RGBA',(w,h));p=im.load();on=lambda x,y:0<=x<w and 0<=y<h and m[x,y]>=95
    for y in range(h):
        for x in range(w):
            if on(x,y): p[x,y]=(18,15,22,255) if on(x,y-1) or on(x-1,y) else (40,33,38,255)
            elif on(x-1,y-1) or on(x,y-1): p[x,y]=(176,168,150,255)                 # far lip of the cut catches the light
    return im
# ---------------------------------------------------------------- hero, 96x96 cells, 48 PPU, pivot (0.5, 0.427)
N=96;SX,SY=36,36                                                      # where the 24x38 body stands in the cell
CC=dict(C);LEG={'sit':(10,'''
.HHHHHHHHH.GG.
HBGGGGGGGGHOOG
HBGGGGGGGGHPOG
HBBBGGGGBBHPOG
.HHHHHHHHHHGAG'''),'crouch':(6,'''
..HSGGGGGH..
.HBGGGGGGGH.
.HBBGHHGGGH.
HBBGH.HGGGH.
HBBBGHHBGGH.
.HHBBGHHBBG.
.GPOOG.GPOOG
.GAAAG.GAAAG''')}
def art(name,flip=False):
    rows=LEG[name][1].strip('\n').split('\n');o=Image.new('RGBA',(max(map(len,rows)),len(rows)))
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c!='.': o.putpixel((x,y),C['B' if c=='S' else c])
    return o
def lean(im,back):
    """tilts him back with whole-pixel row shifts only: the head keeps its shape, the back slopes"""
    o=Image.new('RGBA',(im.width+back,im.height))
    for y in range(im.height):
        k=0 if y<=19 else round(back*(y-19)/(im.height-20))
        o.paste(im.crop((0,y,im.width,y+1)),(k,y))
    return o
def cell(shadow=None):
    o=Image.new('RGBA',(N,N))
    ImageDraw.Draw(o).ellipse(shadow or SHB,fill=SHC)
    return o
def hero():
    F=[];side=lambda b=False:R.blinked(R.v[1],1) if b else R.v[1]
    for blink in(True,False):                                         # asleep, eyes open
        o=cell((23,68,63,80));im=(R.blinked(R.v[0],0) if blink else R.v[0]).transpose(Image.Transpose.ROTATE_90)
        o.alpha_composite(im,(22,58));F.append(o)
    top=lambda b=False:R.torso(side(b))
    def up(b=False):
        t=top(b);a=R.arm(0);u=Image.new('RGBA',(30,40));u.alpha_composite(t,(4,0));u.alpha_composite(a);return u.crop((4,0,30,31))
    o=cell((29,71,63,80));o.alpha_composite(art('sit'),(46,71));u=up();q=Image.new('RGBA',(u.width,u.height-2));q.paste(u.crop((0,0,u.width,24)),(0,0));q.paste(u.crop((0,26,u.width,u.height)),(0,24));u=lean(q,7);o.alpha_composite(u,(SX-7,48));F.append(o)
    def sit(left=False,b=False):
        o=cell((35,71,63,80));u=up(b)
        o.alpha_composite(art('sit'),(46,71))
        if left:
            face=lambda x,y:y<=18 or (y<=20 and x>=11 and u.getpixel((x,y))[:3] in(C['F'][:3],C['K'][:3],C['I'][:3]))
            hd=R.cutp(u,face).crop((0,0,22,21)).transpose(Image.Transpose.FLIP_LEFT_RIGHT);u=R.cutp(u,lambda x,y:not face(x,y))
            for x in range(9,15): u.putpixel((x,19),C['G']);u.putpixel((x,20),C['D' if x<14 else 'G'])
            o.alpha_composite(u,(SX,46));o.alpha_composite(hd,(SX,46))
        else: o.alpha_composite(u,(SX,46))
        return o
    F+=[sit(),sit(b=True),sit(True)]
    o=cell();o.alpha_composite(art('crouch'),(SX+5,66));o.alpha_composite(up(),(SX,SY+4));F.append(o)
    body=Image.open(HERE+'/../Swordsman_Game/Body.png').convert('RGBA')
    F+=[body.crop((0,2*N,N,3*N)),body.crop((0,0,N,N))]
    W=Image.new('RGBA',(N*len(F),N))
    for i,f in enumerate(F): W.paste(f,(i*N,0))
    return W
def preview(P):
    W=Image.new('RGBA',(1920,1080));g=Image.open(ROOT+'/Assets/_Project/Art/Tiles/TopdownBasic/TX Tileset Grass.png').convert('RGBA').crop((0,0,128,128)).resize((384,384),0)
    for y in range(0,1080,384):
        for x in range(0,1920,384): W.paste(g,(x,y))
    def put(L,im,z,cx,by): L.alpha_composite(im.resize((im.width*z,im.height*z),0),(round(cx-im.width*z/2),round(by-im.height*z)))
    hc=lambda i:P['Hero_WakeUp'].crop((i*N,0,i*N+N,N))
    put(W,P['Ground_Text'],2,1040,250);put(W,P['Rock_Sword'],2,1400,560);put(W,P['Rock_Empty'],2,1590,560)
    put(W,P['WarpStone'],3,1390,860);put(W,hc(8),2,1500,560)
    G=Image.new('RGBA',W.size);put(G,P['MagicCircle'],2,520,540)
    def night(im):
        r,g_,b,a=im.split();return Image.merge('RGBA',(r.point(lambda v:int(v*.5)),g_.point(lambda v:int(v*.57)),b.point(lambda v:int(v*.78)),a))
    W=night(W);W.alpha_composite(G);h=Image.new('RGBA',W.size);put(h,hc(0),2,535,466)
    put(h,hc(8),2,1490,870)
    for i in range(9): put(h,hc(i),2,130+i*116,960)
    h2=h.point(lambda v:v);r,g_,b,a=h.split();h=Image.merge('RGBA',(r.point(lambda v:int(v*.7)),g_.point(lambda v:int(v*.74)),b.point(lambda v:int(v*.9)),a));W.alpha_composite(h)
    s=Image.new('RGBA',W.size);put(s,P['WarpStone_Glow'],3,1640,860);W.alpha_composite(s)
    W.convert('RGB').save(HERE+'/Preview.png')
if __name__=='__main__':
    P=dict(MagicCircle=circle(),WarpStone=under(warpstone(0),(1,72,58,83)),WarpStone_Glow=under(warpstone(1),(1,72,58,83)),Rock_Sword=rock(1),Rock_Empty=rock(0),Ground_Text=text(['ANSWERS WAIT','AT THE END.']),Hero_WakeUp=hero())
    for n,i in P.items(): save(i,n);print(n,i.size)
    preview(P)
