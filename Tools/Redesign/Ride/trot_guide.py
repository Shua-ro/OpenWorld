# Rough guide for Flow: an approved horse (right-facing) with stick legs in the six steps of a trot, 3 x 2 cells of 160x135 drawn pixels, 4 screen pixels each. Only the leg order counts, Flow draws the real legs. py -3.14 trot_guide.py Brown
import os,sys,math
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); name=sys.argv[1]
src=Image.open(os.path.join(H,"..","Horses","final",f"Horse_{name}.png")).convert("RGBA")
if name in("Brown","Grey"): src=src.transpose(0)
C={"Brown":((134,80,50),(88,54,42),(200,170,150),(80,62,58)),"Grey":((160,154,152),(118,112,112),(200,190,188),(90,76,74)),"Tan":((210,156,100),(150,102,72),(240,220,184),(100,70,60)),"Black":((58,46,46),(32,28,30),(58,46,46),(74,64,66))}[name]
dy=-9 if name=="Grey" else (-1 if name=="Tan" else 0)
def ik(h,f,a,b,s):
    dx,dyy=f[0]-h[0],f[1]-h[1]; d=max(.1,min(math.hypot(dx,dyy),a+b-.05)); t=math.atan2(dyy,dx)
    c=max(-1,min(1,(a*a+d*d-b*b)/(2*a*d))); A=math.acos(c)*s
    return (h[0]+a*math.cos(t+A),h[1]+a*math.sin(t+A))
def leg(im,hip,p,fore,near):
    p%=1; r=9; g=53+dy
    if p<.5: x=r-2*r*(p/.5); y=g
    else:
        q=(p-.5)/.5; x=-r+2*r*q; y=g-8*math.sin(math.pi*q)
    f=(hip[0]+x+(1 if fore else -1),y); k=ik(hip,f,10.5,10.5,-1 if fore else 1); d=ImageDraw.Draw(im)
    c=C[0] if near else C[1]; s=C[2] if near else tuple(int(v*.8) for v in C[2]); O=(12,8,10)
    m=(k[0]+(f[0]-k[0])*.6,k[1]+(f[1]-k[1])*.6)
    d.line((hip,k),fill=O,width=9 if near else 7); d.line((k,f),fill=O,width=6); d.rectangle((f[0]-2,f[1]-2,f[0]+4,f[1]+2),fill=O)
    d.line((hip,k),fill=c,width=7 if near else 5); d.line((k,f),fill=c,width=4); d.line((m,f),fill=s,width=4); d.rectangle((f[0]-1,f[1]-1,f[0]+3,f[1]+1),fill=C[3])
def horse(k):
    p=k/6+1/12; o=Image.new("RGBA",(90,75)); X=10; W=src.width
    b=src.copy(); q=b.load(); belly=38+dy
    for y in range(b.height):
        for x in range(W):
            if q[x,y][3]<255 or (y>belly-1 and x>9): q[x,y]=(0,0,0,0)
    leg(o,(X+19,33+dy),p,False,False); leg(o,(X+41,34+dy),p+.5,True,False)
    o.alpha_composite(b,(X,0))
    leg(o,(X+14,34+dy),p+.5,False,True); leg(o,(X+45,34+dy),p,True,True)
    return o
if __name__=="__main__":
    g=Image.new("RGBA",(480,270),(0,255,0,255))
    for k in range(6): g.alpha_composite(horse(k),(35+k%3*160,40-dy+k//3*135))
    g.convert("RGB").resize((1920,1080),0).save(os.path.join(H,"source",f"Guide_Trot_{name}.png"))
