# The meeting with the four horses at the real size (1920x1080), and before above after. py -3.14 yard.py
import os,sys,runpy
sys.dont_write_bytecode=True
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(H,"..","Rank_Unconfirmed"); sys.path[:0]=[R,os.path.join(H,"..","Ashford_South")]
import south as S
from PIL import Image
real=Image.Image.save; Image.Image.save=lambda i,p,*a,**k: None          # yard.py saves its own picture: not again
import yard
Image.Image.save=real
before=S.view(yard.m,10.4,28.1)
# foot x,y; mirrored
AT=[("Brown",14.75,26.05,0),("Grey",16.95,26.3,0),("Tan",14.9,27.6,1),("Black",16.9,27.7,1)]
old=S.things
def things():
    L=list(old())
    for n,x,y,m in AT: i=Image.open(os.path.join(H,"final",f"Horse_{n}.png")).convert("RGBA"); L.append((x,y+3/32,i.transpose(0) if m else i,"Person"))
    return sorted(L,key=lambda t:t[1])
S.things=things; after=S.view(S.render(),10.4,28.1); after.convert("RGB").save(os.path.join(H,"1_Yard_Horses.png"))
from PIL import ImageDraw
o=Image.new("RGB",(1920,1100),(24,24,34)); d=ImageDraw.Draw(o)
for k,(p,t) in enumerate(((before,"Before"),(after,"After"))):
    o.paste(p.convert("RGB").crop((0,60,1920,600)),(0,k*560)); S.tag(d,20,k*560+16,t)
o.save(os.path.join(H,"2_Before_After.png"))
