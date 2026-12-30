# Rough guide for the ride's ground: the road of the gate place laid sideways, straightened and mirrored once so it repeats, on grass in the same colours. 640x360 drawn pixels, 3 screen pixels each. py -3.14 road_guide.py
import os,math
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); W,HH=640,360
g=Image.open(os.path.join(H,"..","Rank_Unconfirmed","final","Gate_Place_Ground.png")).convert("RGB")
s=g.crop((230,300,400,620)).transpose(Image.ROTATE_90); q=s.load()
n={}
for c in g.getdata(): n[c]=n.get(c,0)+1
print(sorted(((v,k) for k,v in n.items()),reverse=True)[:16])
brown=lambda c:c[0]-c[1]>12
out=Image.new("RGB",(W,HH)); P=out.load(); T=[(78,86,36),(92,98,38),(108,112,42),(118,120,50)]
for x in range(W):
    for y in range(HH):
        a=2*math.pi*x/W; v=math.sin(2*a+y/31)+math.sin(3*a-y/23+1)+.7*math.sin(5*a+y/17+2)+(y-150)/160
        P[x,y]=T[0 if v<-.9 else 1 if v<.1 else 2 if v<1.7 else 3]
for x in range(W):
    X=x if x<320 else 639-x; ys=[y for y in range(s.height) if brown(q[X,y])]
    lo,hi=min(ys),max(ys); L,Hh=128+round(3*math.sin(6*math.pi*x/W)),246+round(3*math.sin(4*math.pi*x/W+1))
    for y in range(L,Hh):
        c=q[X,lo+int((y-L)*(hi-lo)/(Hh-L))]; P[x,y]=c if brown(c) else (102,84,60)
out.resize((1920,1080),0).save(os.path.join(H,"source","Guide_Road.png"))
