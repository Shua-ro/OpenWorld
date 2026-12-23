"""The blue level-up screen. Only writes into this folder. Run: python screen.py"""
import os
from PIL import Image
HERE=os.path.dirname(os.path.abspath(__file__))
W0=(226,247,255,255);A=(104,190,255,255);B=(52,120,232,255);F1=(18,54,158,150);F2=(30,80,200,150);IN=(12,34,112,185)
SZ=64;BR=24                                                           # 64x64 picture, 24 border on every side, 16x16 middle that tiles
def inside(x,y,w,h,big=14,small=4,m=0):
    """panel shape: long cuts top left and bottom right, short cuts on the other two; m = how far inside the edge"""
    X,Y=w-1-x,h-1-y;d=round(m*.6)
    return x>=m and y>=m and X>=m and Y>=m and x+y>=big+m+d and X+Y>=big+m+d and X+y>=small+m+d and x+Y>=small+m+d
def panel(w=SZ,h=SZ):
    im=Image.new('RGBA',(w,h));p=im.load();o=5                         # 5 empty pixels around it for the loose edge pieces
    def s(x,y,m): return inside(x-o,y-o,w-2*o,h-2*o,m=m)
    for y in range(h):
        for x in range(w):
            if not s(x,y,0): continue
            if not s(x,y,1): p[x,y]=A
            elif not s(x,y,2): p[x,y]=B
            elif not s(x,y,4): p[x,y]=IN
            else: p[x,y]=F2 if y%4==0 else F1                          # flat scan lines, one row in four
    def seg(x0,y0,dx,dy,n,c):
        for i in range(n):
            if 0<=x0+dx*i<w and 0<=y0+dy*i<h: p[x0+dx*i,y0+dy*i]=c
    for f in(0,1):                                                     # the two long cuts, same art turned half round
        q=(lambda x,y:(w-1-x,h-1-y)) if f else (lambda x,y:(x,y));sg=-1 if f else 1
        def L(x,y,dx,dy,n,c): X,Y=q(x,y);seg(X,Y,dx*sg,dy*sg,n,c)
        for t in(0,1): L(o+t,o+14,1,-1,15-t,W0)                        # bright cut, two pixels thick
        L(o+14,o,1,0,5,W0);L(o,o+14,0,1,5,W0)
        L(o-4,o+13,1,-1,18,(0,0,0,0));L(o-4+3,o+13-3,1,-1,11,A)        # a loose piece of edge floating outside the cut
        L(o+1,o+4,1,0,2,A);L(o+1,o+5,1,0,2,A)
        L(o+5,o,1,0,1,W0)
    return im
def slice9(im,w,h,b=BR):
    """what Unity's Tiled image type does with the borders"""
    o=Image.new('RGBA',(w,h));t=im.width-2*b
    for y in range(h):
        for x in range(w):
            sx=x if x<b else im.width-(w-x) if x>=w-b else b+(x-b)%t
            sy=y if y<b else im.height-(h-y) if y>=h-b else b+(y-b)%t
            o.putpixel((x,y),im.getpixel((sx,sy)))
    return o
def slice9_x(im,w,b):
    o=Image.new('RGBA',(w,im.height))
    for x in range(w):
        sx=x if x<b else im.width-(w-x) if x>=w-b else b
        o.paste(im.crop((sx,0,sx+1,im.height)),(x,0))
    return o
def divider():
    """under the title. 24x3, border 8"""
    im=Image.new('RGBA',(24,3))
    for x in range(24):
        e=min(x,23-x)
        if e>=4: im.putpixel((x,1),A)
        if e in(0,1,2): 
            for y in range(3): im.putpixel((x,y),W0) if abs(e-1)+abs(y-1)<=1 else None
    return im
# ---------------------------------------------------------------- the small screen in the world, hero pixels (48 PPU), 96x96 cells
FL=Image.Transpose.FLIP_LEFT_RIGHT
G1=(20,60,176,165);G2=(34,90,212,165)
CHEV=((0,0),(1,1),(2,2),(3,3))
def face(w,h,k):
    """the screen seen flat. only marks, no words: an arrow up, a bright line, two short lines. k: 0/1 glimmer, 2 flash"""
    im=Image.new('RGBA',(w,h));p=im.load();c=w/2-.5
    def s(x,y,m):
        X,Y=w-1-x,h-1-y;return x>=m and y>=m and X>=m and Y>=m and x+y>=4+m and X+Y>=4+m
    for y in range(h):
        for x in range(w):
            if not s(x,y,0): continue
            cut=x+y<=5 or (w-1-x)+(h-1-y)<=5
            p[x,y]=(W0 if cut else A) if not s(x,y,1) else (W0[:3]+(215,) if k==2 else G2 if (y+k)%3==0 else G1)
    if k==2: return im
    n=min(5,(w-6)//2)
    for d in range(n):
        for t in(0,1):
            for x in(int(c)-d,int(c+.5)+d): p[x,5+d+t]=W0
    y=5+n+4
    for l,col in((w-6,W0),(w-6,A),(w-10,A)):
        for x in range(3,3+l): p[x,y]=col
        y+=4 if col==W0 else 3
    return im
def world(row,k):
    """row 2 right, 3 up. k: 0 spark, 1 line, 2 half open, 3 flash, 4 and 5 open"""
    o=Image.new('RGBA',(96,96));side=row==2
    w,h=(16,27) if side else (26,28);x0,y0=(64,33) if side else (35,16)
    f=face(w,h,{3:2,5:1}.get(k,0));sh=(lambda u:u//2) if side else (lambda u:0);m=w//2
    def dot(x,y,c): o.putpixel((x,y),c)
    if k<2:
        n=5 if k==0 else h//2
        for v in range(-n,n+1):
            y=y0+h//2+sh(m)+v
            for u in(-1,0): dot(x0+m+u,y,W0)
            if k and abs(v)<n-3: dot(x0+m-2,y,A);dot(x0+m+1,y,A)
    else:
        a,b=(m-w//4,m+w//4) if k==2 else (0,w)
        if side:                                                       # its thickness, on the side turned away from him
            for t,c in((2,(26,72,170,255)),(1,(52,120,232,255))):
                for u in range(a,b):
                    for v in range(h):
                        if f.getpixel((u,v))[3]:
                            if (u==b-1 or v<=1 or not f.getpixel((u+1,v))[3]): dot(x0+u+t,y0+sh(u)+v-t//2,c)
        for u in range(a,b):
            for v in range(h):
                c=f.getpixel((u,v))
                if k==2 and c[3] and u in(a,b-1): c=W0
                if c[3]: dot(x0+u,y0+sh(u)+v,c)
    if k>1:                                                            # flat blue light on the ground under it
        gx,gy=(x0+m,75) if side else (x0+m,56);r=7 if k==2 else 11
        for y in range(96):
            for x in range(96):
                if ((x+.5-gx)/r)**2+((y+.5-gy)/2.5)**2<1 and not o.getpixel((x,y))[3]: dot(x,y,(70,150,255,80))
    return o
def world_sheet():
    W=Image.new('RGBA',(96*6,96*4))
    for k in range(6):
        r=world(2,k);W.paste(r,(k*96,192));W.paste(r.transpose(FL),(k*96,96));W.paste(world(3,k),(k*96,288))
    return W
if __name__=='__main__':
    panel().save(HERE+'/Screen_Box.png');divider().save(HERE+'/Screen_Divider.png');world_sheet().save(HERE+'/Screen_World.png')
