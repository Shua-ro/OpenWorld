from PIL import Image,ImageDraw,ImageFont
from math import *
import hswing as H
P='C:/Users/Shua/Projects/OpenWorld/Assets/_Project/'
f=ImageFont.truetype(P+'Fonts/Pixel/monogram.ttf',48);N=96;FL=Image.Transpose.FLIP_LEFT_RIGHT
mix=lambda a,b,t:tuple(round(i+(j-i)*t) for i,j in zip(a,b))
def slash(ang,p,rev,col=(200,225,245)):               # same drawing as SwordSlashVfx.Draw
    Z=64;o=Image.new('RGBA',(Z,Z));h=1-min(1,p/.55);head=1-h*h;tail=min(1,max(0,(p-.3)/.7));span=max(head-tail,1e-4)
    al=round(255*(1 if p<.75 else 1-(p-.75)/.25));W=(255,255,255);rim,inn,hi=mix(col,W,.55),mix(col,(0,0,0),.3),mix(col,W,.85)
    for y in range(Z):
        for x in range(Z):
            dx,dy=x+.5-32,y+.5-32;r=hypot(dx,dy)
            if r>27 or r<16: continue
            a=(degrees(atan2(dy,dx))-ang+180)%360-180;s=a/165+.5
            if rev: s=1-s
            if s<tail or s>head: continue
            al_=(s-tail)/span;t=max(1,11*al_**.8*min(1,(1-al_)*7+.15));d=27-r
            if d>t: continue
            c=hi if d<2 and al_>.45 else rim if d<1.5 else inn if al_<.3 or d>t-1.5 else col
            o.putpixel((x,y),c+(al,))
    return o
SH=Image.new('RGBA',(N,N))
for y in range(N):
    for x in range(N):
        if ((x+.5-48)/10)**2+((y+.5-74)/2.5)**2<1: SH.putpixel((x,y),(40,30,50,90))
def fr(i,kind,k,flip=0):
    a=SH.copy();b=H.HOLD[i][kind][k].all();a.alpha_composite(b.transpose(FL) if flip else b);return a
D=((0,0,'Down',90),(1,0,'Right',0),(1,1,'Left',180),(2,0,'Up',-90))
bg0=Image.open('play3/S1/world1.png').convert('RGBA').crop((560,460,1190,1080)).crop((0,20,630,330));bg0.paste(bg0.crop((275,170,460,285)),(275,30))
def stamp(B,d,kind,k,sl,box,scale,px):
    """box: where the feet middle goes, scale: screen pixels per art pixel"""
    i,fl,_,ang=d;im=fr(i,kind,k,fl).resize((N*scale,)*2,0);x,y=box
    T=Image.new('RGBA',B.size);T.paste(im,(x-48*scale,y-74*scale));B.alpha_composite(T)
    if sl is not None:
        s=slash(ang,sl,px);z=round(64*1.5*scale);T=Image.new('RGBA',B.size);T.paste(s.resize((z,z),0),(x-z//2,y-round(16*scale)-z//2));B.alpha_composite(T)
def board(slow,real,extra):
    B=Image.new('RGBA',(1300,900),(44,46,58,255));d=ImageDraw.Draw(B);d.fontmode='1';B.paste((130,150,74),(0,50,1300,480))
    for n,q in enumerate(D):
        d.text((165+n*325,2),q[2],font=f,fill=(255,214,84),anchor='ma');stamp(B,q,*slow,(165+n*325,370),6,False) if 0 else stamp(B,q,slow[0],slow[1],None,(165+n*325,390),6,False)
    d.text((20,485),'Slow motion above. Below: real speed, in the game',font=f,fill=(255,214,84))
    bg=bg0.copy();q=D[extra[1]];stamp(bg,q,real[0],real[1],real[2],(extra[0],215),2,extra[2]);B.paste(bg,(20,550))
    a=min(max(0,extra[0]-100),427);B.paste(bg.crop((a,125,a+203,228)).resize((609,309),0),(670,550));return B.convert('RGB')
def main():
    F=[];sl=[('idle',0)]*2+[('swing',k) for k in range(8) for _ in (0,1)]+[('idle',0)]*2   # 20 ticks of 66 ms
    dirs=[1,0,2,3]
    for t in range(80):
        s=sl[t%20];u=t%20;di=dirs[t//20];x=300
        # real speed: 0.133 s = 2 ticks of the gif, so shown at 33 ms with 4 ticks per swing
        F.append((s,di,u))
    out=[];du=[]
    for t,(s,di,u) in enumerate(F):
        for h in (0,1):                                             # 33 ms each
            w=u*2+h;k=w%14
            if k<4: r=('swing',k*2+1,(k+.5)/4)
            else: r=('idle',0 if w%28<20 else 1,None)
            out.append(board(s,r,(300,di,(w//14)%2==1)));du.append(30)
    out[5].save('hero2/board2a.png');out[1].save('hero2/board2.png')
    g=out[2].quantize(256,dither=0);q=[x.quantize(palette=g,dither=0) for x in out]
    q[0].save('hero2/swing.gif',save_all=True,append_images=q[1:],duration=du,loop=0)
if __name__=='__main__': main()
