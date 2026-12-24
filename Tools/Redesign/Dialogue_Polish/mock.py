"""Before/after mockups of the conversation box, made from the real game pictures. Run from the repo root."""
from PIL import Image, ImageDraw, ImageFont, ImageChops
OUT='Tools/Redesign/Dialogue_Polish/'; D='Tools/Redesign/Elda_Shop/game/round1/'
UI='Assets/_Project/Art/UI/LiteUI/'
cold,behind,guard,thought=[Image.open(D+n).convert('RGB') for n in('5_Cold.png','4_Behind_Him.png','6_Guard.png','2_Thought.png')]
INK=(62,46,38); CREAM=(245,236,226); NIGHT=(30,31,48)
F=ImageFont.truetype('Assets/_Project/Fonts/Pixel/monogram.ttf',16)

def undim(i): return i.point(lambda v:min(255,int(v/0.75+.5)))
def clean(shot):
    """The scene without box and without the flat 25% dim: what the box hid is taken from the other shots (same map)."""
    w=undim(shot); sq=Image.open(D+'1_Square.png').convert('RGB'); k=undim(shot)
    p=undim(thought.crop((0,509,288,700))).point(lambda v:int(v*.55)); w.paste(p,(115,700))   # portal ground, left
    w.paste(sq.crop((0,780,160,1080)),(250,700))
    m=w.crop((115,700,185,1034)).transpose(Image.FLIP_LEFT_RIGHT); w.paste(m,(45,700))        # 70 pixels no shot shows: mirrored
    w.paste(behind.crop((0,732,1517,1080)),(403,702))
    w.paste(k.crop((0,0,1920,702)),(0,0)); w.paste(k.crop((0,702,46,1080)),(0,702)); w.paste(k.crop((1873,702,1920,1080)),(1873,702))
    w.paste(k.crop((0,1034,1920,1080)),(0,1034))
    return w

def text(im,xy,s,col,k=4,italic=False,shadow=None,centre=False):
    w=int(F.getlength(s))+8; m=Image.new('1',(w,20)); ImageDraw.Draw(m).text((2,2),s,1,font=F)
    m=m.convert('L')
    if italic:
        n=Image.new('L',(w+6,20))
        for y in range(20): n.paste(m.crop((0,y,w,y+1)),((16-y)//4 if y<16 else 0,y))
        m=n
    m=m.resize((m.width*k,m.height*k),0); x,y=xy
    if centre: x-=m.width//2
    if shadow: im.paste(shadow,(x+k,y+k),m)
    im.paste(col,(x,y),m); return m.width
def wrap(s,n):
    o=[''];
    for w in s.split(' '):
        if len(o[-1])+len(w)+1>n: o.append('')
        o[-1]=(o[-1]+' '+w).strip()
    return o
def slice9(name,w,h,b,k=3,tone=None):
    a=Image.open(UI+name).convert('RGBA'); a=a.crop(a.getbbox())
    if tone:
        p=a.load()
        for y in range(a.height):
            for x in range(a.width):
                if p[x,y][3]: p[x,y]=tone.get(p[x,y][:3],near(tone,p[x,y][:3]))+(p[x,y][3],)
    W,H=w//k,h//k; o=Image.new('RGBA',(W,H)); X=[(0,b),(b,a.width-b),(a.width-b,a.width)];Y=[(0,b),(b,a.height-b),(a.height-b,a.height)]
    U=[(0,b),(b,W-b),(W-b,W)];V=[(0,b),(b,H-b),(H-b,H)]
    for i in range(3):
        for j in range(3): o.paste(a.crop((X[i][0],Y[j][0],X[i][1],Y[j][1])).resize((U[i][1]-U[i][0],V[j][1]-V[j][0]),0),(U[i][0],V[j][0]))
    return o.resize((W*k,H*k),0)
def near(t,c): return t[min(t,key=lambda q:sum((a-b)**2 for a,b in zip(q,c)))]
# the same frame in night colours (strong)
NIGHTTONE={(190,172,150):(34,35,54),(170,140,123):(74,72,104),(54,54,64):(20,20,34),(240,235,220):(150,140,150)}
LIGHTTONE={(190,172,150):(214,198,184),(170,140,123):(170,140,123),(54,54,64):(54,54,64),(240,235,220):(240,235,220),(120,120,128):(120,120,128)}

def face(who,name):
    if who=='hero':
        n=["serious","shocked","confused","awkward_laugh","frozen_smile","resolute","soft_smile","afraid"].index(name)
        i=Image.open('Assets/_Project/Art/Character/Portraits/Swordsman_Faces.png').crop((n%4*400,n//4*400,n%4*400+400,n//4*400+400))
    else:
        n=["shop_smile","scared","furious","suspicious","shocked","doubtful","worried","reluctant_smile"].index(name)
        x,y=n%4*500+40,n//4*500+20; i=Image.open('Assets/_Project/Art/Npc/Elda/Elda_Portraits.png').crop((x,y,x+420,y+420))
    i=i.convert('RGBA').resize((96,96),Image.LANCZOS).resize((288,288),0); return i
def portrait(im,x,y,f,dark=False,back=(126,136,160),quiet=False):
    fr=slice9('Panel.png',324,324,9,tone=NIGHTTONE if dark else LIGHTTONE); im.paste(fr,(x,y),fr)
    w=Image.new('RGB',(288,288),back)
    if back!=(126,136,160):                       # a little lighter behind the head, in flat steps
        d=ImageDraw.Draw(w)
        for s,r in enumerate((150,115,80)): d.ellipse((144-r,130-r,144+r,130+r),tuple(c+7*(s+1) for c in back))
    w.paste(f,(0,0),f)
    if quiet: w=Image.blend(w,Image.new('RGB',w.size,NIGHT),.55)
    im.paste((20,20,34),(x+15,y+15,x+309,y+309)); im.paste(w,(x+18,y+18))

def flat(w): return w.point(lambda v:int(v*.75))
def light(w,cx,cy,rx,ry,edge,bars=0):
    g=Image.radial_gradient('L').resize((rx*4,ry*4),Image.BICUBIC)
    m=Image.new('L',w.size,255); m.paste(g,(cx-rx*2,cy-ry*2)); m=m.point(lambda v:0 if v<70 else min(255,int((v-70)*255/110)))
    o=Image.composite(ImageChops.multiply(w,Image.new('RGB',w.size,edge)),w,m)
    if bars: o.paste((10,10,18),(0,0,1920,bars))
    return o

TOP=804
def box(im,name,line,f=None,dark=False,other=None,side='left',thought=False,namecol=None,shown=None,mark=True,up=0):
    fr=slice9('Panel.png',1824,1032-TOP,9,tone=NIGHTTONE if dark else LIGHTTONE); im.paste(fr,(48,TOP+up),fr)
    ink=CREAM if dark else INK
    back=(48,52,80)
    l=398 if f is not None and side=='left' else 96; r=1522 if other is not None or (f is not None and side=='right') else 1810
    if f is not None: portrait(im,48 if side=='left' else 1548,708+up,f,dark,back)
    if other is not None: portrait(im,1548 if side=='left' else 48,708+up,other,dark,back,quiet=True)
    if other is not None: l=398
    w=int(F.getlength(name))*4+56
    x=l if side=='left' else r-w
    d=ImageDraw.Draw(im); y=TOP-30+up
    d.rectangle((x-3,y-3,x+w+2,y+58),(150,140,150) if dark else (240,235,220)); d.rectangle((x,y,x+w-1,y+55),(38,38,54))
    text(im,(x+20,y-5),name,namecol or CREAM)
    s=wrap(line,(r-l-20)//24); n=0
    for i,t in enumerate(s):
        k=t if shown is None else t[:max(0,shown-n)]; n+=len(t)+1
        text(im,(l+12,TOP+44+i*54+up),k,ink,italic=thought)
    if mark:
        a=Image.open(UI+'Arrow_Icon.png').convert('RGBA').rotate(90).resize((32,32),0); im.paste(a if not dark else Image.new('RGB',a.size,(210,190,150)),(r-20,1032-54+up),a)
    return im
def nobox(im,line,f,shown=None,fade=1.0):
    g=Image.new('L',(1,1080)); [g.putpixel((0,y),int(fade*min(235,max(0,(y-640)*235//230)))) for y in range(1080)]
    im.paste((14,15,28),(0,0),g.resize(im.size))
    p=f.copy(); p.putalpha(p.getchannel('A').point(lambda v:int(v*fade))); im.paste(p,(150,1080-288),p)
    s=wrap(line,52)
    for i,t in enumerate(s): text(im,(500,880+i*54),t if shown is None else t[:shown],(222,226,240),italic=True,shadow=(10,10,20))
    return im
def bubble(im,x,y):
    d=ImageDraw.Draw(im); r=lambda a,b,c,e,q:d.rectangle((x+a*3,y+b*3,x+c*3+2,y+e*3+2),q)
    r(1,0,15,9,(38,38,54)); r(0,1,16,8,(38,38,54)); r(6,10,9,11,(38,38,54)); r(7,12,8,12,(38,38,54)); r(1,1,15,8,CREAM); r(7,9,8,10,CREAM)
    for k in (3,7,11): r(k,4,k+1,5,(38,38,54))
def pairs(name,items):
    """Under each other, labelled, so it reads on a phone."""
    W=Image.new('RGB',(1920,len(items)*1150),(16,16,24))
    for i,(t,im) in enumerate(items):
        text(W,(30,i*1150-2),t,(255,225,150)); W.paste(im,(0,i*1150+70))
    W.save(OUT+name)
C=clean(cold); G=clean(guard)
ROSE=(240,160,176); BLUE=(150,180,230); GOLD=(230,200,140)
Q='...Where did you hear that name?'; T="(She's not supposed to react like that.)"
LONG='It is an E gate. We sent soldiers, and adventurers besides. And you expect me to believe they fell to SLIMES?'
E_=face('elda','suspicious'); H=face('hero','serious'); H2=face('hero','confused')
def oldbox(who,line,f=None):
    """The box of today, from the real pixels, with other words in it."""
    i=cold.copy()
    if who=='hero': i.paste(thought.crop((60,703,384,1026)),(60,703)); i.paste(thought.crop((516,733,600,768)),(516,733))
    i.paste((212,195,184),(430,795,1100,840)); text(i,(434,788),line,INK,3,line.startswith('(')); return i
def oldthought(): return oldbox('hero',T)
if __name__=='__main__':
    soft=box(flat(C),'Elda',Q,E_); strong=box(flat(C),'Elda',Q,E_,True,namecol=ROSE)
    pairs('1_Box.png',[('NOW',cold),('SOFT: same colours, tidied, bigger words',soft),('STRONG: night colours, name in her colour',strong)])
    pairs('2_Thoughts.png',[('NOW: looks like he says it aloud',oldthought()),('SOFT: thoughts get a dark box',box(flat(C),'Shua',T,H,True,thought=True)),('STRONG: thoughts have no box at all',nobox(flat(C),T,H))])
    pairs('3_Faces.png',[('NOW: every face in the same place',cold),('SOFT: he is left, others are right',box(flat(C),'Elda',Q,E_,side='right')),('STRONG: both stay, the listener is dark',box(flat(C),'Elda',Q,E_,side='right',other=H))])
    L1=light(C,890,540,560,400,(120,120,150)); L2=light(C,890,540,430,310,(62,62,96),66)
    pairs('4_Light.png',[('LIKE NOW: everything equally grey',box(flat(C),'Elda',Q,E_)),('SOFT: the edges get darker',box(L1,'Elda',Q,E_)),('STRONG: only the two of them, thin bar on top',box(L2,'Elda',Q,E_))])
    g=box(flat(G),'Guard','Everything all right, miss?'); bubble(g,1052,232)
    pairs('5_Who_Speaks.png',[('NOW: no face, so who said it?',guard),('AFTER: a small bubble over the speaker',g)])
    best=box(light(C,890,540,560,400,(120,120,150)),'Elda',Q,E_,side='right',other=H)
    pairs('0_All_Together.png',[('NOW',cold),('MY PICK: everything together',best)])
