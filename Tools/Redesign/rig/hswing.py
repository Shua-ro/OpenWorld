"""Sword layer and the 8-frame swing. Angles in degrees on screen: 0 right, 90 down, 180 left, 270 up."""
from PIL import Image
from math import cos,sin,radians,hypot
import hrig as R
from hrig import C,v,cutp,OX,OY
N=96;SX,SY=24,30                      # bigger canvas; the 48x48 body sits at (24,30)
S=dict(o=(58,58,58,255),l=(208,236,236,255),m=(160,180,192,255),d=(117,121,148,255),h=(82,82,95,255))
SWORDS=dict(Sword1=dict(len=10,w=.55,guard=2),Sword2=dict(len=15,w=1.0,guard=2.9),
 Sword3=dict(len=15,w=.5,guard=1.6,bow=1),GulpersTooth=dict(len=15,w=.6,guard=3.4,fork=2.3))
SWORD=SWORDS['Sword2']
class Fr:
    def __init__(s): s.a=Image.new('RGBA',(N,N));s.sw=Image.new('RGBA',(N,N))
    def put(s,im,x,y):
        t=Image.new('RGBA',(N,N));t.paste(im,(SX+x,SY+y));s.over(t)
    def over(s,t,sword=False):
        if sword: s.sw.alpha_composite(t)
        else:
            s.a.alpha_composite(t);s.sw.paste((0,0,0,0),(0,0),t.getchannel('A'))   # hides the sword behind it
    def all(s): b=s.a.copy();b.alpha_composite(s.sw);return b
def field(f):
    o=Image.new('RGBA',(N,N))
    for y in range(N):
        for x in range(N):
            c=f(x-SX-OX,y-SY-OY)
            if c: o.putpixel((x,y),c)
    return o
def sword(hx,hy,ang,k=None):
    k=k or SWORD
    a=radians(ang);ux,uy=cos(a),sin(a);px,py=-uy,ux
    if py>0 or (py==0 and px>0): px,py=-px,-py          # px,py points to the lit (upper) side
    L=k['len'];w=k['w']
    def f(x,y):
        dx,dy=x-hx,y-hy;t=dx*ux+dy*uy;s=dx*px+dy*py
        def solid(t,s):
            if 'fork' in k:                                  # two blades side by side, one a little shorter
                return any(5.0<=t<=L+2.5-c and abs(s-o)<=min(w,max(0.3,(L+2.6-c-t)*.45)) for o,c in((k['fork'],0),(-k['fork'],2.5)))
            if 3.6<=t<=L+2.5: return abs(s)<=min(w,max(0.3,(L+2.6-t)*.45))   # blade with a point
            return False
        def guard(t,s):
            if 'fork' in k: return 2.4<=t<5.0 and abs(s)<=k['guard']
            if 'bow' in k and -2.6<=t<2.4 and -3.4<=s<=-2.5: return True
            return 2.4<=t<3.6 and abs(s)<=k['guard']
        def grip(t,s): return -3.2<=t<2.4 and abs(s)<=.6
        if guard(t,s): return S['h']
        if solid(t,s) and 'fork' in k: return S['l'] if (abs(s)-k['fork'])*(1 if s>0 else -1)>-.2 else S['m']
        if solid(t,s): return S['l'] if s>w*.25 else S['m'] if s>-w*.45 else S['d']
        if grip(t,s): return S['h']
        for ex,ey in((1,0),(-1,0),(0,1),(0,-1)):
            T=t+ex*ux+ey*uy;Q=s+ex*px+ey*py
            if solid(T,Q) or guard(T,Q) or grip(T,Q): return S['o']
    return field(f)
def seg(x,y,ax,ay,bx,by):
    dx,dy=bx-ax,by-ay;L=dx*dx+dy*dy or 1;t=max(0,min(1,((x-ax)*dx+(y-ay)*dy)/L));return hypot(x-ax-t*dx,y-ay-t*dy),t
def arm(sx,sy,hx,hy):
    """a sleeve from the shoulder to the hand, and the hand"""
    ex,ey=sx+(hx-sx)*.72,sy+(hy-sy)*.72
    def sleeve(x,y): return seg(x,y,sx,sy,ex,ey)[0]<=1.6
    def hand(x,y): return abs(x-hx)<=1 and abs(y-hy)<=1
    def f(x,y):
        nb=((1,0),(-1,0),(0,1),(0,-1))
        if hand(x,y): return C['K'] if (x-hx>=.5 and y-hy>=.5) else C['F']
        if sleeve(x,y): return C['D'] if not sleeve(x,y+1) else C['E']
        if any(hand(x+a,y+b) for a,b in nb): return C['I']
        if any(sleeve(x+a,y+b) for a,b in nb): return C['G']
    return field(f)
# ---- holding the sword while standing and walking
isL=lambda x,y:(23<=y<=30 and x<=5 and not(y<25 and x>4));isR=lambda x,y:(23<=y<=30 and x>=18 and not(y<25 and x<19))
def held(i,frame,hx,hy,ang):
    """frame: finished 48x48 body frame. The hand squares go back on top of the grip."""
    F=Fr();F.put(frame,0,0);F.over(sword(hx,hy,ang),True)
    hand=frame.copy();q=hand.load()
    for y in range(48):
        for x in range(48):
            if not(abs(x-OX-hx)<=1 and abs(y-OY-hy)<=1): q[x,y]=(0,0,0,0)
    F.put(hand,0,0);return F
def armpix(i,im,side): return cutp(v[i],isL if side=='L' else isR)
# ---- the swing. each frame: hand x,y / sword angle / body dx,dy / feet spread / sword in front of the body?
SWING={0:[(3,29,128,0,0,0,1),(0,26,180,0,0,0,1),(0,21,222,-1,0,1,1),(7,30,95,1,2,2,1),(15,28,30,2,1,2,1),(17,25,-25,2,1,2,1),(14,28,25,1,1,1,1),(7,29,100,0,0,0,1)],
 # side: sword back over the shoulder, then ONE downward cut from high in front to low in front, and back to held
 1:[(1,22,-145,-1,0,'down',1),(20,20,-64,1,0,'contact',1),(22,23,-26,2,1,'contact',1),(22,27,10,3,1,'contact',1),(19,29,34,3,2,'contact',1),(18,29,36,3,2,'contact',1),(15,29,32,2,1,'down',1),(11,29,28,0,0,'stand',1)],
 2:[(20,29,52,0,0,0,1),(23,27,10,0,0,0,1),(23,28,38,1,1,1,1),(20,19,-55,1,0,2,0),(4,20,-140,-1,0,2,0),(1,24,-175,-2,0,2,0),(1,27,165,-1,0,1,0),(19,20,-45,0,0,0,0)]}
SHO={0:(5,24),1:(9,24),2:(18,24)}
def swing(i,n):
    hx,hy,ang,dx,dy,feet,front=SWING[i][n];F=Fr();sx,sy=SHO[i]
    if n==0 and i!=1: return HOLD[i]['idle'][0]
    def blade(): F.over(sword(hx,hy,ang),True);F.over(arm(sx+dx,sy+dy,hx,hy))
    if not front: blade()
    if i==1:
        W=R.new();R.legs(W,feet,True);F.put(W,(dx+1)//2 if dx>0 else 0,0)
        F.put(R.torso(v[1]),OX+dx,OY+dy)
    else:
        im=v[i]
        for s in(0,1):
            ok=(lambda x:6<=x<12) if s==0 else (lambda x:12<=x<=17);o=-feet if s==0 else feet
            for a in range(30,38): F.put(cutp(im,lambda x,y:ok(x) and y==a),OX+(0 if a<32 else round(o*min(1,(a-31)/3))),OY)
        off,isoff=('R',isR) if i==0 else ('L',isL);ox=1 if i==0 else -1
        F.put(cutp(im,isoff),OX+dx,OY+dy-(1 if feet else 0))
        F.put(cutp(im,lambda x,y:y<=29 and not isL(x,y) and not isR(x,y)),OX+dx,OY+dy)
    if front: blade()
    return F
HOLD={}
def bobs(i): return [1,0,0,1,0,0]
def build():
    A={0:128,1:24,2:52};H={0:(3,29),1:(9,29),2:(20,29)}
    for i in range(3):
        hx,hy=H[i];HOLD[i]={'idle':[held(i,f,hx,hy+(k==1),A[i]) for k,f in enumerate(R.IDLE[i])]}
        w=[]
        for k,f in enumerate(R.WALK[i]):
            b=[1,0,0][k%3]
            if i==1: s=[-3,-2,0,3,2,0][k];x,y=hx+s,hy+b-(1 if abs(s)>=3 else 0)
            else:
                sw=[1,1,0][k%3];a=k//3;d=(sw if i==0 else 0,0) if a==0 else (0,-sw)
                if i==2: d=(0,-sw) if a==0 else (0,0)
                x,y=hx+d[0],hy+b+d[1]
            w.append(held(i,f,x,y,A[i]+[0,3,0,0,-3,0][k]))
        HOLD[i]['walk']=w
        HOLD[i]['swing']=[swing(i,n) for n in range(8)]
build()
if __name__=='__main__':
    W=Image.new('RGBA',(8*200,3*200),(130,150,74,255))
    for i in range(3):
        for n,f in enumerate(HOLD[i]['swing']): W.alpha_composite(f.all().crop((16,28,80,84)).resize((192,168),0),(n*200,i*200))
    W.convert('RGB').save('hero2/swing.png')
    W=Image.new('RGBA',(8*200,3*200),(130,150,74,255))
    for i in range(3):
        for n,f in enumerate(HOLD[i]['idle'][:2]+HOLD[i]['walk']): W.alpha_composite(f.all().crop((16,28,80,84)).resize((192,168),0),(n*200,i*200))
    W.convert('RGB').save('hero2/hold.png')
