"""Preview.png and Preview.gif: the moment at 1920x1080 game zoom (UI pixel = 3, hero pixel = 2)."""
import os,sys
sys.dont_write_bytecode=True
from PIL import Image,ImageDraw,ImageFont
import screen as S,hero_shock as K
HERE=S.HERE;ROOT=HERE+'/../../..';N=96
UI=ROOT+'/Assets/_Project/Art/UI/LiteUI/';FT=ROOT+'/Assets/_Project/Fonts/Pixel/monogram.ttf'
PW,PH=208,96                                                           # the blue text box, UI units
def words(im,x,y,t,size,c,mid=False,sh=None):
    f=ImageFont.truetype(FT,size);m=Image.new('1',im.size);d=ImageDraw.Draw(m);d.fontmode='1'
    if mid: x=round(x-d.textlength(t,font=f)/2)
    d.text((x,y),t,font=f,fill=1)
    if sh:
        for a,b in((1,0),(-1,0),(0,1),(0,-1)): im.paste(sh,(a,b),m)
    im.paste(c,(0,0),m)
def full(lines=3):
    p=S.slice9(S.panel(),PW,PH);m=PW//2;o=(14,40,124,255)
    if lines>0: words(p,m,PY[0],'LEVEL UP',32,S.W0,True,o);d=S.slice9_x(S.divider(),136,8);p.alpha_composite(d,(m-68,PY[1]))
    if lines>1: words(p,m,PY[2],'You are now level 2.',16,(190,226,255,255),True,o)
    if lines>2: words(p,m,PY[3],'Spend your skill point.',16,(190,226,255,255),True,o)
    return p
PY=(5,35,42,60)
def nine(n,w,h):
    im=Image.open(UI+n+'.png').convert('RGBA');b=6;o=Image.new('RGBA',(w,h));W,H=im.size
    xs=((0,b,0,b),(b,W-b,b,w-b),(W-b,W,w-b,w));ys=((0,b,0,b),(b,H-b,b,h-b),(H-b,H,h-b,h))
    for a,c,X,Z in xs:
        for e,f,Y,V in ys: o.paste(im.crop((a,e,c,f)).resize((Z-X,V-Y),0),(X,Y))
    return o
def ground():
    import importlib.util
    g=Image.open(ROOT+'/Assets/_Project/Art/Tiles/TopdownBasic/TX Tileset Grass.png').convert('RGBA').crop((0,0,128,128)).resize((384,384),0)
    W=Image.new('RGBA',(1920,1080));C=HERE+'/../Clearing/'
    for y in range(0,1080,384):
        for x in range(0,1920,384): W.paste(g,(x,y))
    def put(n,cx,by): i=Image.open(C+n).convert('RGBA');W.alpha_composite(i.resize((i.width*2,i.height*2),0),(cx-i.width,by-i.height*2))
    def night(im): r,g,b,a=im.split();return Image.merge('RGBA',(r.point(lambda v:int(v*.5)),g.point(lambda v:int(v*.57)),b.point(lambda v:int(v*.78)),a))
    put('Rock_Empty.png',1560,570);W=night(W);put('MagicCircle.png',330,560);return W
B,SW=K.sheets();B.alpha_composite(SW)
def hero(W,row,n,x,y):
    """x,y: where his pivot (0.5, 0.427 from below) stands on screen"""
    c=B.crop((n*N,row*N,n*N+N,row*N+N));r,g,b,a=c.split();c=Image.merge('RGBA',(r.point(lambda v:int(v*.72)),g.point(lambda v:int(v*.78)),b.point(lambda v:min(255,int(v*1.0))),a))
    W.alpha_composite(c.resize((192,192),0),(round(x-96),round(y-192*(1-.427))))
def ui(W,im,x,y): W.alpha_composite(im.resize((im.width*3,im.height*3),0),(x*3,y*3))
def dialogue(W,text):
    ui(W,nine('Panel',608,96),16,248);ui(W,nine('Panel_2',478,76),134,258)
    L=Image.new('RGBA',(640,360));words(L,146,264,text,16,(60,42,36,255));ui(W,L,0,0)
    n=nine('Title_Panel_1',104,24);words(n,52,4,'???',16,(240,226,200,255),True);ui(W,n,134,236)
    ui(W,nine('Panel',108,108),20,234);w=Image.new('RGBA',(98,98),(30,30,42,255));w.paste((126,136,160,255),(1,1,97,97));ui(W,w,25,239)
    f=Image.open(HERE+'/../Swordsman_Game/Portraits_Original.png').convert('RGBA').crop((400,0,800,400)).resize((288,288),Image.Resampling.LANCZOS);W.alpha_composite(f,(78,720))
WS=S.world_sheet()
BACK=36                                                                # how far he lands behind, screen pixels (0.375 world units)
def screen(W,row,k,x,y): W.alpha_composite(WS.crop((k*N,row*N,k*N+N,row*N+N)).resize((192,192),0),(x-96,round(y-192*(1-.427))))
DIR={1:(1,0),2:(-1,0),3:(0,1)}
def both(W,row,n,k,x,y,b=1):
    """x,y: where he stood when it opened. the screen stays there, he lands behind"""
    dx,dy=DIR[row];o=round(BACK*b/2)*2
    if k is not None: screen(W,row,k,x,y)
    hero(W,row,n,x+dx*o,y+dy*o)
JUMP=[(0,.12,0),(1,.06,0),(2,.05,.3),(3,.09,.7),(4,.06,1),(5,.12,1)]    # cell, seconds, share of the way back
OPEN=[(0,.05),(1,.05),(2,.05),(3,.06)];CLOSE=[(2,.05),(1,.05),(0,.05)]
def timeline():
    """(ms, hero cell, share back, screen cell, real idle?)"""
    def at(L,t,rest):
        for e in L:
            d=e[1]
            if t<d-1e-6: return e
            t-=d
        return rest(t)
    out=[(700,0,0,None,1)]
    for c in range(320):
        t=c/100;n,_,b=at(JUMP,t,lambda q:(6+int(q/.45)%2,0,1));k=at(OPEN,t,lambda q:(4+int(q/.3)%2,0))[0];out.append((10,n,b,k,0))
    out+=[(50,6,1,k,0) for k,_ in CLOSE]+[(160,6,1,None,0),(140,8,1,None,0),(900,0,1,None,1)]
    J=[]
    for o in out:
        if J and J[-1][1:]==o[1:]: J[-1]=(J[-1][0]+o[0],)+J[-1][1:]
        else: J.append(o)
    return J
if __name__=='__main__':
    G=ground();W=G.copy()
    for r,x,y in((1,720,500),(2,1200,500),(3,960,300)): both(W,r,6,4,x,y)
    z=W.copy();ui(W,full(),216,248)
    O=Image.new('RGBA',(1920,1080+560));O.paste(W,(0,0))
    for i,(x,y) in enumerate(((715,500),(960,298),(1205,500))): O.paste(z.crop((x-80,y-80,x+80,y+60)).resize((640,560),0),(i*640,1080))
    for x in(638,1278): O.paste((24,26,34,255),(x,1080,x+4,1640))
    O.paste((24,26,34,255),(0,1078,1920,1082));O.convert('RGB').save(HERE+'/Preview.png')
    idle=Image.open(HERE+'/../Swordsman_Game/Body.png').convert('RGBA');idle.alpha_composite(Image.open(HERE+'/../Swordsman_Game/Sword1.png').convert('RGBA'))
    B0=B.copy();F=[];D=[];box=(700,390,1220,560)
    for ms,n,b,k,idl in timeline():
        f=G.crop((0,0,1920,700))
        if idl: B.paste(idle.crop((0,0,N,4*N)),(0,0))
        both(f,1,n,k,850,500,b);both(f,2,n,k,1070,500,b);B.paste(B0,(0,0))
        f=f.crop(box);F.append(f.resize((f.width*2,f.height*2),0).convert('RGB').quantize(128,dither=0));D.append(ms)
    F[0].save(HERE+'/Preview.gif',save_all=True,append_images=F[1:],duration=D,loop=0);print(len(F),sum(D))
