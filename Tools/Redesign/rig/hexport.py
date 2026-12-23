"""Exports the hero for the game: one body sheet and one sheet per sword, all on the same grid."""
from PIL import Image
import os,hswing as H
import sys
OUT=sys.argv[1] if len(sys.argv)>1 else 'C:/Users/Shua/Projects/OpenWorld/Tools/Redesign/Swordsman_Game';os.makedirs(OUT,exist_ok=True)
N=96;SH=Image.new('RGBA',(N,N))
for y in range(N):
    for x in range(N):
        if ((x+.5-48)/10)**2+((y+.5-74)/2.5)**2<1: SH.putpixel((x,y),(40,30,50,90))
FL=Image.Transpose.FLIP_LEFT_RIGHT;ROWS=((0,0),(1,1),(1,0),(2,0))      # down, left, right, up
def sheet(get):
    W=Image.new('RGBA',(N*17,N*4))
    for r,(i,fl) in enumerate(ROWS):
        F=H.HOLD[i];fr=F['idle']+F['walk']+F['swing']
        for c,f in enumerate(fr):
            a=get(f);W.paste(a.transpose(FL) if fl else a,(c*N,r*N))
    return W
bodies=[];prev={}
for n,k in H.SWORDS.items():
    H.SWORD=k;H.build()
    b=sheet(lambda f:f.a);s=sheet(lambda f:f.sw);bodies.append(b.tobytes());s.save(f'{OUT}/{n}.png');prev[n]=s
    for r in range(4):
        for c in range(17):
            q=s.crop((c*N,r*N,c*N+N,r*N+N)).getbbox();assert q and q[0]>0 and q[1]>0 and q[2]<N and q[3]<N,(n,r,c,q)
assert len(set(bodies))==1
sh=Image.new('RGBA',b.size)
for r in range(4):
    for c in range(17): sh.paste(SH,(c*N,r*N))
sh.alpha_composite(b);sh.save(f'{OUT}/Body.png')
W=Image.new('RGBA',(1400,4*330),(130,150,74,255))
for y,(n,s) in enumerate(prev.items()):
    im=sh.copy();im.alpha_composite(s)
    for x,(r,c) in enumerate(((0,0),(2,4),(2,12),(2,14),(3,12))):
        W.alpha_composite(im.crop((c*N+8,r*N+24,c*N+88,r*N+N-6)).resize((320,264),0),(x*275-20,y*330+30))
W.convert('RGB').save(f'{OUT}/Preview.png')
