# Flow pictures in source/ become exact pixel faces in the colours of his own small figure (card 87: today's colours stay): one colour per drawn pixel, no repainting. py -3.14 -B cut.py
import os,sys
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(H,"..","Palette"))
from palette import lab
MOODS=("calm","unimpressed","half_smile","determined")
# direction: sheet per mood, screen pixels per drawn pixel, window in drawn pixels
SETS={"A_Bust":(["Flow_1_Bust_Chunky"]*4,7,48),"B_Close":(["Flow_6_Close_Chunky"]*4,7,48),"C_Sprite":(["Flow_3_Sprite_a","Flow_4_Sprite_b","Flow_3_Sprite_a","Flow_3_Sprite_a"],14,32)}
rgb=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4))
# only colours of his small figure (Body_Boots.png): skin; hair, hoodie, eyes. the third of REST is the main hair tone; the upper half of the picture gets no hoodie gray
SKIN=[rgb(h) for h in "fcdab1 eba482 ab6858 6f3635 2a1c1b".split()]
REST=[rgb(h) for h in "1e2532 272d40 354053 55667b 383b43 616065 88888a fdfaf2".split()]
B=Image.open(os.path.join(H,"../../../Assets/_Project/Art/Character/Hero/Body_Boots.png")).convert("RGBA"); ALL={c[:3] for c in B.get_flattened_data() if c[3]==255}; assert all(c in ALL for c in SKIN+REST)
def cell(p,W,Hh,x,y,k):
    v=[p[min(W-1,int((x+a)*k)),min(Hh-1,int((y+b)*k))] for a in(.3,.5,.7) for b in(.3,.5,.7)]; return tuple(sorted(t)[4] for t in zip(*v))
warm=lambda c:c[0]>c[2]+22 and c[0]>=c[1]
HAIR=REST[:4]+REST[7:]
def near(c,row,l=0):
    q=lab(c); return min(row,key=lambda t:sum((a-b)**2 for a,b in zip(lab(t),(q[0]+l,q[1],q[2]))))
def face(sheet,i,k,win):
    im=Image.open(os.path.join(H,"source",sheet+".png")).convert("RGB"); p=im.load(); w,h=im.width//k//2,im.height//k//2; g={}
    for y in range(h):
        for x in range(w):
            c=cell(p,*im.size,x+i%2*w,y+i//2*h,k)
            if not c[1]>max(c[0],c[2])+40: g[x,y]=c
    # his lit skin becomes the pale skin of the small sprite, mouth and shadows stay dark
    s=[c for c in g.values() if warm(c) and c[0]>190]; base=max(set((a//12,b//12,d//12) for a,b,d in s),key=lambda q:sum((a//12,b//12,d//12)==q for a,b,d in s)); bl=lab(tuple(v*12+6 for v in base))[0]; up=lab(SKIN[0])[0]-bl
    # the main hair tone lands on one palette colour, otherwise the hair gets speckled
    hs=[c for c in g.values() if not warm(c) and .28<lab(c)[0]<.42]; hb=max(set((a//6,b//6,d//6) for a,b,d in hs),key=lambda q:sum((a//6,b//6,d//6)==q for a,b,d in hs)); hl=lab(REST[2])[0]-lab(tuple(v*6+3 for v in hb))[0]
    xs=[x for x,y in g]; ys=[y for x,y in g]; dx=(win-(max(xs)-min(xs)+1))//2-min(xs); dy=win-1-max(ys); o=Image.new("RGBA",(win,win)); d=o.load()
    for (x,y),c in g.items():
        X,Y=x+dx,y+dy
        if 0<=X<win and 0<=Y<win: d[X,Y]=(near(c,SKIN,up*max(0,min(1,1-(bl-lab(c)[0])/.14))) if warm(c) else near(c,HAIR if (y-min(ys))<.5*(max(ys)-min(ys)) else REST,hl if lab(c)[0]<.42 else 0))+(255,)
    return o,len(xs),max(ys)-min(ys)+1
if __name__=="__main__":
    os.makedirs(os.path.join(H,"faces"),exist_ok=True)
    W=Image.new("RGB",(4*300+20,3*300+20),(47,73,123))
    for r,(n,(sh,k,win)) in enumerate(SETS.items()):
        for i,m in enumerate(MOODS):
            o,_,t=face(sh[i],i,k,win); o.save(os.path.join(H,"faces",f"{n}_{m}.png")); z=288//win; q=o.resize((win*z,win*z),0); W.paste(q,(15+i*300,15+r*300),q)
            print(n,m,"height",t,"colours",len({c[:3] for c in o.get_flattened_data() if c[3]}))
    W.save(os.path.join(H,"faces_all.png"))
