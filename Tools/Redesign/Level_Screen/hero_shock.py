"""Shocked jump-back for the hoodie hero. Only writes into this folder. Run: python hero_shock.py"""
import os,sys
sys.dont_write_bytecode=True
HERE=os.path.dirname(os.path.abspath(__file__));RIG=os.path.join(HERE,'..','rig')
sys.path.insert(0,RIG);os.chdir(RIG)
from PIL import Image
import hrig as R,hswing as H
from hrig import C,v,cutp,OX,OY
N=96;FL=Image.Transpose.FLIP_LEFT_RIGHT
H.SWORD=H.SWORDS['Sword1'];H.build()

R.LEGS['air']='''
.......HSSSSsssH......
.......HFFFFsfffH.....
.......HFFFHHsfffH....
........HFFFHHsfffH...
........HSFFFHHsffsH..
.........HSSSGHHsssG..
.........GPOOOGGpoooG.
..........GQQQGGqqqqG.'''
def shocked(i):
    """wide eyes with small pupils and an open mouth; the back view has no face"""
    im=v[i].copy();p=lambda x,y,c:im.putpixel((x,y),C[c])
    if i==0:
        for x0,pu,out in((6,8,6),(14,15,17)):
            for x in range(x0,x0+4):
                for y in(13,14,15): p(x,y,'F' if x==out and y!=14 else 'O')
                p(x,16,'F')
            p(pu,14,'H');p(pu,15,'H')
        for x in(11,12): p(x,17,'I');p(x,18,'I')
    if i==1:
        for x in(13,14,15,16):
            for y in(13,14,15): p(x,y,'F' if x==13 and y!=14 else 'O')
        p(13,16,'K');p(14,16,'K')
        p(15,14,'H');p(15,15,'H');p(15,17,'I');p(16,17,'I');p(15,18,'I');p(16,18,'I')
    return im
def hairup(im):
    """falling: the top of the hair stays behind by one pixel"""
    o=Image.new('RGBA',(im.width,im.height+1));o.paste(im,(0,1));t=im.crop((0,0,im.width,6));o.paste((0,0,0,0),(0,0,im.width,6));o.paste(t,(0,0));o.paste(im.crop((0,5,im.width,6)),(0,6));return o
# ay: height above the ground, dy: body down (knees bent), feet: spread or side pose, sword hand x,y,angle / other hand x,y
# front (the back view is the same, mirrored)
FB=[None,
 dict(dy=2,feet=0,s=(1,29,120),o=(22,29)),
 dict(ay=4,feet=0,s=(-1,24,140),o=(24,24)),
 dict(ay=8,feet=2,tuck=2,s=(-2,19,205),o=(25,19)),
 dict(ay=4,feet=1,s=(-1,17,235),o=(24,17),hair=1),
 dict(dy=3,feet=2,s=(-2,26,175),o=(25,26)),
 dict(dy=1,feet=1,s=(1,25,250),o=(22,23)),
 dict(dy=0,feet=1,s=(1,25,254),o=(22,23)),
 dict(dy=0,feet=0,s=(2,28,160),o=(21,28),calm=1)]
SD=[None,
 dict(dy=2,feet='down',s=(12,28,35),o=(15,28)),
 dict(ay=4,dx=-1,feet='down',s=(18,24,-5),o=(20,22)),
 dict(ay=8,dx=-2,head=-1,feet='air',s=(20,21,-40),o=(21,17)),
 dict(ay=4,dx=-2,head=-1,feet='air',s=(20,20,-60),o=(21,15),hair=1),
 dict(dy=3,dx=-1,feet='contact',s=(19,26,-15),o=(20,23)),
 dict(dy=1,dx=-1,head=-1,feet='down',s=(17,26,-58),o=(20,22)),
 dict(dy=0,dx=-1,head=-1,feet='down',s=(17,26,-62),o=(20,22)),
 dict(dy=0,feet='stand',s=(13,28,0),o=(15,28),calm=1)]
isL,isR=H.isL,H.isR
def pose(i,n):
    if n==0:
        hx,hy={0:(3,29),1:(9,29),2:(20,29)}[i];a={0:128,1:24,2:52}[i];old=v[i];v[i]=shocked(i);R.side=v[1]
        f=R.sd() if i==1 else R.fb(i);v[i]=old;R.side=v[1]
        return H.held(i,f,hx,hy,a),0
    k=(SD if i==1 else FB)[n];g=k.get;ay=-g('ay',0);dx=g('dx',0);dy=g('dy',0);hd=g('head',0);F=H.Fr()
    im=v[i] if g('calm') else shocked(i);sx,sy,sa=k['s'];ox,oy=k['o'];Y=ay+dy
    if i==2: sx,sa,ox=23-sx,180-sa,23-ox
    def blade(): F.over(H.sword(sx+dx,sy+Y,sa),True);F.over(H.arm({0:5,1:9,2:18}[i]+dx,24+Y,sx+dx,sy+Y))
    def off(): F.over(H.arm({0:18,1:13,2:5}[i]+dx,24+Y,ox+dx,oy+Y))
    if i==1:
        off();W=R.new();R.legs(W,k['feet'],True);F.put(W,0,ay);b=R.torso(im)
    else:
        for s in(0,1):
            ok=(lambda x:6<=x<12) if s==0 else (lambda x:12<=x<=17);o=-k['feet'] if s==0 else k['feet'];t=g('tuck',0) if s==0 else 0
            for a in range(30,38):
                if a>=35 or a<=34-t: F.put(cutp(im,lambda x,y:ok(x) and y==a),OX+(0 if a<32 else round(o*min(1,(a-31)/3))),OY+ay-(t if a>=35 else 0))
        if i==2: blade();off()                                         # his arms are in front of him, away from us
        b=cutp(im,lambda x,y:y<=29 and not isL(x,y) and not isR(x,y))
    u=0
    if g('hair'): b=hairup(b);u=1
    F.put(cutp(b,lambda x,y:y>19+u),OX+dx,OY+Y-u);F.put(cutp(b,lambda x,y:y<=19+u),OX+dx+hd,OY+Y-u)
    if i==0: off()
    if i!=2: blade()
    return F,-ay
def shadow(h):
    o=Image.new('RGBA',(N,N));r=10-h/4
    for y in range(N):
        for x in range(N):
            if ((x+.5-48)/r)**2+((y+.5-74)/2.5)**2<1: o.putpixel((x,y),(40,30,50,90))
    return o
def sheets():
    B=Image.new('RGBA',(N*9,N*4));S=B.copy()
    for r,(i,fl) in enumerate(((0,0),(1,1),(1,0),(2,0))):              # down, left, right, up
        for n in range(9):
            F,h=pose(i,n);b=shadow(h);b.alpha_composite(F.a);s=F.sw
            if fl: b,s=b.transpose(FL),s.transpose(FL)
            for q in(b.getbbox(),s.getbbox()): assert q[0]>0 and q[1]>0 and q[2]<N and q[3]<N,(r,n,q)
            B.paste(b,(n*N,r*N));S.paste(s,(n*N,r*N))
    return B,S
if __name__=='__main__':
    B,S=sheets();B.save(HERE+'/Shock_Body.png');S.save(HERE+'/Shock_Sword1.png')
    if len(sys.argv)>1:
        B.alpha_composite(S);W=Image.new('RGBA',(9*168,3*204),(60,75,40,255))
        for y,r in enumerate((0,2,3)):
            for n in range(9): W.alpha_composite(B.crop((n*N+20,r*N+14,n*N+76,r*N+82)).resize((168,204),0),(n*168,y*204))
        W.convert('RGB').save(sys.argv[1])
