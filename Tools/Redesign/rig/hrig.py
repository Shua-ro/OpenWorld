"""The hero as a paper puppet. Views: 0 front, 1 side (right), 2 back. Only whole-pixel moves."""
from PIL import Image
v=[Image.open(f'hero2/v{i}.png').convert('RGBA') for i in range(3)]
C={k:tuple(int(h[i:i+2],16) for i in(0,2,4))+(255,) for k,h in {'A':'354053','B':'1e2532','D':'616065','E':'88888a','F':'fcdab1','G':'383b43','H':'1c1b20','I':'6f3635','K':'eba482','O':'cdd0cf','P':'a7a9ac','b':'2b2b31','p':'85878c'}.items()}
def new(): return Image.new('RGBA',(48,48))
def cutp(im,f):
    o=Image.new('RGBA',im.size)
    for y in range(im.height):
        for x in range(im.width):
            if f(x,y): o.putpixel((x,y),im.getpixel((x,y)))
    return o
def put(W,im,x,y): 
    t=new();t.paste(im,(x,y));W.alpha_composite(t)
OX,OY=12,6
def blinked(im,i):
    a=im.copy()
    if i==2: return a
    for x in ((6,7,8,9,14,15,16,17) if i==0 else (13,14,15)): a.putpixel((x,14),C['F']);a.putpixel((x,15),C['H'])
    return a
# ---------- front and back
def fb(i,liftL=0,liftR=0,bob=0,armL=(0,0),armR=(0,0),blink=False):
    im=blinked(v[i],i) if blink else v[i]
    isL=lambda x,y:(23<=y<=30 and x<=5 and not(y<25 and x>4)) or (28<=y<=30 and x<=5)
    isR=lambda x,y:(23<=y<=30 and x>=18 and not(y<25 and x<19)) or (28<=y<=30 and x>=18)
    body=cutp(im,lambda x,y:y<=29 and not isL(x,y) and not isR(x,y));W=new()
    for s,lift in((0,liftL),(1,liftR)):                               # legs: a lifted one loses rows above the foot
        ok=(lambda x:x<12) if s==0 else (lambda x:x>=12)
        put(W,cutp(im,lambda x,y:ok(x) and 30<=y<=34-lift and 6<=x<=17),OX,OY)
        put(W,cutp(im,lambda x,y:ok(x) and y>=35 and 6<=x<=17),OX,OY-lift)
    for f,(dx,dy) in((isL,armL),(isR,armR)): put(W,cutp(im,f),OX+dx,OY+bob+dy)
    put(W,body,OX,OY+bob);return W
# ---------- side: legs drawn by hand. lower case = the leg in front in this pose, upper case = the other one
LEGS={'stand':'''
.......HSSSSSSSH......
.......HSsssffsH......
........HsffffH.......
........HsffffH.......
........HssffH........
.........HsssG........
.........GpoooG.......
.........GqqqqG.......''','contact':'''
.......HSSSSsssH......
......HFFFFsfffH......
.....HFFFSHsfffH......
....HFFFH..HsfffH.....
...HFFFH...HsfffH.....
..GSFFH.....HsffG.....
..GPOFG.....GpoooG....
...GQQG.....GqqqqG....''','down':'''
.......HSSSSsssH......
.......HFFFsfffH......
......HFFFHsfffH......
.....HFFFH.HsffH......
....GSFFH..HsffH......
...GPOFH...HsssG......
...GPPG....GpoooG.....
....GG.....GqqqqG.....''','pass':'''
.......HSsssSSSH......
.......HsffffFFFH.....
........HsfffHFFH.....
........HsfffHFFH.....
........HssffHFSH.....
.........HsssGOPG.....
.........GpoooGQG.....
.........GqqqqG.......'''}
NEAR=dict(f='G',s='B',o='O',p='P',q='A');FAR=dict(f='b',s='H',o='P',p='p',q='G')
def legs(W,pose,near_first):
    a,b=(NEAR,FAR) if near_first else (FAR,NEAR)
    for y,row in enumerate(LEGS[pose].strip('\n').split('\n')):
        for x,ch in enumerate(row):
            if ch=='.': continue
            k=a[ch] if ch.islower() else ch if ch in 'HG' else b[ch.lower()]
            W.putpixel((OX+x,OY+30+y),C[k])
side=v[1];ARM={23:(7,10),24:(7,11),25:(6,10),26:(6,11),27:(6,11),28:(7,11),29:(7,11),30:(8,10)}
isarm=lambda x,y:y in ARM and ARM[y][0]<=x<=ARM[y][1]
def torso(im):
    a=cutp(im,lambda x,y:y<=29)
    for y in range(23,30):                                            # the back of the hoodie, where the arm was
        for x in range(6,12): a.putpixel((x,y),C['G'] if x==6 or (y==29 and x<8) else C['D'] if x<8 or y==29 else C['E'])
    a.putpixel((5,24),C['G']);a.putpixel((6,29),(0,0,0,0));return a
def arm(sw,dark=False):
    """sw: how far the hand swings, in pixels, + is forward"""
    o=Image.new('RGBA',(30,40));dy=-1 if abs(sw)>=3 else 0
    for y in range(23,31):
        k=round(sw*(y-23)/7)
        for x in range(ARM[y][0],ARM[y][1]+1):
            q=side.getpixel((x,y))
            if not q[3]: continue
            if dark: q=tuple(int(c*.72) for c in q[:3])+(255,)
            if y+dy>=22: o.putpixel((x+4+k,y+(dy if y>24 else 0)),q)
    return o
def sd(pose='stand',near=True,bob=0,swing=0,blink=False,far=False):
    im=blinked(side,1) if blink else side;W=new()
    if far: put(W,arm(-swing,True),OX-4+(6 if swing<0 else 3),OY+bob)
    legs(W,pose,near);put(W,torso(im),OX,OY+bob);put(W,arm(swing),OX-4,OY+bob);return W
IDLE={0:[fb(0),fb(0,bob=1),fb(0,blink=True)],1:[sd(),sd(bob=1),sd(blink=True)],2:[fb(2),fb(2,bob=1),fb(2)]}
def walkfb(i):
    F=[]
    for a in(0,1):
        for lift,bob,sw in((1,1,1),(2,0,1),(1,0,0)):
            up=(0,-sw);dn=(0,0);inn=1 if i==0 else 0
            L,R=((sw*inn,0),up) if a==0 else (up,(-sw*inn,0))
            F.append(fb(i,lift if a else 0,0 if a else lift,bob,L,R))
    return F
WALK={0:walkfb(0),2:walkfb(2),1:[sd('contact',True,1,-3,far=True),sd('down',True,0,-2,far=True),sd('pass',True,0,0),sd('contact',False,1,3,far=True),sd('down',False,0,2,far=True),sd('pass',False,0,0)]}
if __name__=='__main__':
    W=Image.new('RGBA',(9*150,3*160),(130,150,74,255))
    for r,i in enumerate((0,1,2)):
        for k,f in enumerate(IDLE[i]+WALK[i]): W.alpha_composite(f.crop((8,2,44,46)).resize((144,176),0).crop((0,8,144,168)),(k*150,r*160))
    W.convert('RGB').save('hero2/frames.png')
