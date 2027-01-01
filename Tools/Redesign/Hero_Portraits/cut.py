# Flow pictures in source/ become exact pixel faces in the colours of his own small figure (card 87: today's colours stay): one colour per drawn pixel, no repainting. py -3.14 -B cut.py
import os,sys
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(H,"..","Palette"))
from palette import lab
# face name in the talks: sheet, place in its 2x2 grid, screen pixels per drawn pixel (the later sheets were read at half size)
WIN=32  # the window, in drawn pixels
A,B4,P,Q,S7,S8="Flow_3_Sprite_a","Flow_4_Sprite_b","Flow_9_Puzzled_Wonder_Uneasy_Sorrow_a","Flow_9_Puzzled_Wonder_Uneasy_Sorrow_b","Flow_7_Confused_Scared_Proud_Frozen","Flow_8_Shocked_Awkward_Tired_Stunned"
FACES={"serious":(A,0,14),"deadpan":(B4,1,14),"half_smile":(A,2,14),"resolute":(A,3,14),"puzzled":(Q,0,7),"wonder":(P,1,7),"uneasy":(P,2,7),"sorrow":(Q,3,7),
 "shocked":(S8,0,7),"awkward":(S8,1,7),"tired":(S8,2,7),"stunned":(S8,3,7),"confused":(S7,0,7),"scared":("Flow_7b",1,7),"proud":(S7,2,7),"frozen_smile":(S7,3,7)}
rgb=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4))
# only colours of his small figure (Body_Boots.png): skin; hair, hoodie, eyes. the third of REST is the main hair tone; the upper half of the picture gets no hoodie gray
SKIN=[rgb(h) for h in "fcdab1 eba482 ab6858 6f3635 2a1c1b".split()]
REST=[rgb(h) for h in "1e2532 272d40 354053 55667b 383b43 616065 88888a fdfaf2".split()]
B=Image.open(os.path.join(H,"../../../Assets/_Project/Art/Character/Hero/Body_Boots.png")).convert("RGBA"); ALL={c[:3] for c in B.get_flattened_data() if c[3]==255}; assert all(c in ALL for c in SKIN+REST)
def cell(p,W,Hh,x,y,k):
    v=[p[min(W-1,int((x+a)*k)),min(Hh-1,int((y+b)*k))] for a in(.3,.5,.7) for b in(.3,.5,.7)]; return tuple(sorted(t)[4] for t in zip(*v))
warm=lambda c:c[0]>c[2]+22 and c[0]>=c[1]
ICE=[rgb(h) for h in "c9dae4 7d9cc4 5b6f96".split()]; PALE=rgb("f0dfd2")  # not in the small figure: only for scared and frozen_smile
HAIR=REST[:4]+REST[7:]
def near(c,row,l=0):
    q=lab(c); return min(row,key=lambda t:sum((a-b)**2 for a,b in zip(lab(t),(q[0]+l,q[1],q[2]))))
def face(sheet,i,k,win,extra=()):
    im=Image.open(os.path.join(H,"source",sheet+".png")).convert("RGB"); p=im.load(); w,h=im.width//k//2,im.height//k//2; g={}
    for y in range(h):
        for x in range(w):
            c=cell(p,*im.size,x+i%2*w,y+i//2*h,k)
            if not c[1]>max(c[0],c[2])+40: g[x,y]=c
    # his lit skin becomes the pale skin of the small sprite, mouth and shadows stay dark
    s=[c for c in g.values() if warm(c) and c[0]>190] or [SKIN[0]]; base=max(set((a//12,b//12,d//12) for a,b,d in s),key=lambda q:sum((a//12,b//12,d//12)==q for a,b,d in s)); bl=lab(tuple(v*12+6 for v in base))[0]; up=lab(SKIN[0])[0]-bl
    # the main hair tone lands on one palette colour, otherwise the hair gets speckled
    hs=[c for c in g.values() if not warm(c) and .28<lab(c)[0]<.42]; hb=max(set((a//6,b//6,d//6) for a,b,d in hs),key=lambda q:sum((a//6,b//6,d//6)==q for a,b,d in hs)); hl=lab(REST[2])[0]-lab(tuple(v*6+3 for v in hb))[0]
    ys=[y for x,y in g]; dy=win-1-max(ys); o=Image.new("RGBA",(win,win)); d=o.load()
    for (x,y),c in g.items():
        X,Y=x-(w-win)//2,y+dy; L=lab(c)[0]
        if not(0<=X<win and 0<=Y<win): continue
        if warm(c): t=near(c,SKIN,up*max(0,min(1,1-(bl-L)/.14)))
        else: t=near(c,HAIR if (y-min(ys))<.5*(max(ys)-min(ys)) else REST,hl if L<.42 else 0)
        if extra:
            n=near(c,list(extra)+SKIN+REST)
            if n in extra and L>.5: t=n
            if t in REST[4:7] and (y-min(ys))<.72*(max(ys)-min(ys)): t=near(c,extra)  # no hoodie gray in the face
        d[X,Y]=t+(255,)
    return o
if __name__=="__main__":
    os.makedirs(os.path.join(H,"final"),exist_ok=True)
    W=Image.new("RGBA",(384,384))
    for i,(n,(s,c,k)) in enumerate(FACES.items()):
        o=face(s,c,k,WIN,{"scared":ICE,"frozen_smile":[PALE]}.get(n,())); q=o.resize((96,96),0); q.save(os.path.join(H,"final",f"Swordsman_{n}.png")); W.paste(q,(i%4*96,i//4*96))
        print(n,o.getbbox(),"colours",len({c[:3] for c in o.get_flattened_data() if c[3]}))
    W.save(os.path.join(H,"final","Swordsman_Pixel_Faces.png"))  # the sheet for the game, in the order of FACES
