"""Card 87: one before/after of the whole new look, from real screenshots. Pixel setup B, own palette, stepped light, calm ground.
Day and evening pictures of the same spot give the light; it is cut into steps and put back. Usage, from the repo root: python look.py [town_day] [town_evening] [magic_gate]"""
import sys,os
H='Tools/Redesign/Palette/';sys.path[:0]=[H,'Tools/Redesign/Pixel_Setup']
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops,ImageOps
from mockup import small
from palette import load,lab
A='Tools/Redesign/Ashford_South/game/';G='Tools/Redesign/Rank_Unconfirmed/game/'
W,T=640,360
LIN=[(v/255)**2.2 for v in range(256)]
op=lambda p:Image.open(p).convert('RGB')
F=ImageFont.truetype('arialbd.ttf',34)
def px(im):return list(im.get_flattened_data())
def img(l,m='RGB'):o=Image.new(m,(W,T));o.putdata(l);return o
c8=lambda x:max(0,min(255,round(x)))
PAL=[(lab(c),c) for c in load('openworld-64')];MEM={}
def near(c):
    k=tuple(x>>2 for x in c)
    if k not in MEM:
        q=lab(tuple(x*4+2 for x in k));MEM[k]=min(PAL,key=lambda t:(t[0][0]-q[0])**2+1.6*(t[0][1]-q[1])**2+1.6*(t[0][2]-q[2])**2)[1]
    return MEM[k]
import make_palette as mp
import math
RAMP={k.split(' (')[0]:[mp.rgb(*c) for c in v] for k,v in mp.R.items()}
COOL,STONE,PAVE,GRASS,LEAF=(RAMP[k] for k in('Dark and cool grey','Warm stone and bone','Paving and dirt','Grass','Leaves'))
RL={id(r):[lab(c)[0] for c in r] for r in(COOL,STONE,PAVE,GRASS,LEAF)}
def onramp(r,L):l=RL[id(r)];return r[min(range(len(r)),key=lambda i:abs(l[i]-L))]
def kinds(im,pave,free):
    """Material of each pixel: p paving or road, g grass, l leaves, w wall stone, o all else"""
    o=[]
    for i,c in enumerate(px(im)):
        L,a,b=lab(c);C=math.hypot(a,b);h=math.degrees(math.atan2(b,a))%360
        if free[i]:k='o'
        elif C>.03 and 95<h<175 and L<.72:k='l' if h>124 or L<.33 else'g'
        elif pave[i] and L>.33 and a<.035:k='p'
        elif C<.034 and L>.3 and not pave[i]:k='w'
        else:k='o'
        o.append(k)
    return o
def around(vals,K,kd,r):
    """Mean of a value over the same material nearby"""
    m=px(img([255 if k==kd else 0 for k in K],'L').filter(ImageFilter.BoxBlur(r)));v=px(img([c8(x*255) if k==kd else 0 for x,k in zip(vals,K)],'L').filter(ImageFilter.BoxBlur(r)))
    return [v[i]/m[i] if m[i]>8 else vals[i] for i in range(len(K))]
def steps_of(day,eve,n,hide):
    """Evening light = evening / day, smoothed, cut into n hard steps (0 darkest)"""
    d=px(day.convert('L'));e=px(eve.convert('L'));r=[c8(110*((LIN[y]+.004)/(LIN[x]+.004))**.5) for x,y in zip(d,e)]
    m=img(r,'L').filter(ImageFilter.MedianFilter(15))
    for(x0,y0,x1,y1)in hide:   # text lies over this place: take the light from just below it
        m.paste(m.crop((x0,y1,x1,y1+6)).resize((x1-x0,y1-y0)),(x0,y0))
    Y=px(m.filter(ImageFilter.GaussianBlur(7)));o=sorted(Y);lo,hi=o[len(o)//5],o[-len(o)//60]
    return [min(n-1,max(0,int(max(0,(y-lo)/(hi-lo))**1.35*n))) for y in Y]
def figure(im,boxes,K):
    """Figures without the ground around them: ground that touches the edge of the box is not figure"""
    keep=[0]*(W*T);p=px(im)
    def ground(c):L,a,b=lab(c);return L>.42 and b>.03 and a<.03
    for x0,y0,x1,y1 in boxes:
        bg=set();q=[(x,y) for x in range(x0,x1+1) for y in range(y0,y1+1) if x in(x0,x1) or y in(y0,y1)]
        while q:
            x,y=q.pop()
            if (x,y) in bg or not(x0<=x<=x1 and y0<=y<=y1):continue
            if not ground(p[y*W+x]) and not(x in(x0,x1) or y in(y0,y1)):continue
            bg.add((x,y));q+=[(x+1,y),(x-1,y),(x,y+1),(x,y-1)]
        for x in range(x0,x1+1):
            for y in range(y0,y1+1):
                if (x,y) not in bg:keep[y*W+x]=1
    return keep
def render(day,src,K,keep,st,n,strong,lift,figlight,glow):
    """Draw every material with its own row of colours. st: light step per pixel, or None by day"""
    p=px(src);d=px(day);L=[lab(c)[0] for c in p];D=[lab(c)[0] for c in d]
    A={k:around(D,K,k,r) for k,r in(('p',9),('g',5),('w',4))};AL={k:around(L,K,k,4) for k in'lwo'};out=[]
    lit=[(COOL,3),(COOL,4),(STONE,2),(PAVE,4),(PAVE,5)] if n==5 else [(COOL,3),(PAVE,3),(PAVE,5)]
    for i,k in enumerate(K):
        s=st[i] if st else None;t=s/(n-1) if st else 1
        if glow[i]:out.append(near(p[i]));continue
        if keep[i]:
            c=p[i] if not st else tuple(c8(x*f) for x,f in zip(d[i],figlight))
            out.append(near(tuple(c8(x*lift) for x in c)));continue
        if k=='p':
            dl=D[i]-A['p'][i]
            if st:r,j=lit[s]
            else:r,j=PAVE,4 if A['p'][i]>.585 else 3
            if dl<(-.058 if strong else -.045):j-=1
            elif dl>.06 and not strong:j=min(len(r)-1,j+1)
            out.append(r[j])
        elif k=='g':
            j=3 if A['g'][i]>.455 else 2
            if st:j=j-1 if t<.4 else j+1 if t>.7 else j
            dl=D[i]-A['g'][i]
            if dl>.06:j+=1
            elif dl<-.06:j-=1
            out.append(GRASS[max(0,j)])
        elif k=='l':
            x=D[i]-(.09*(1-t) if st else 0);q=.3 if strong else .1;out.append(onramp(LEAF,x*(1-q)+(AL['l'][i]-(D[i]-x))*q if not st else x))
        elif k=='w':
            q=.45 if strong else .15;x=D[i]*(1-q)+A['w'][i]*q
            if st:x-=.1*(1-t)
            out.append(onramp(COOL if st and t<.7 else STONE,x))
        else:
            c=p[i]
            if st:
                f=.68+.32*t;c=tuple(c8(v*g) for v,g in zip(d[i],(f,f*.98+.01,f*.9+.1)))
            out.append(near(c))
    return img(out)
def tidy(im,keep):
    """Single stray pixels join their neighbours, except on figures"""
    C=[c for _,c in PAL];I={c:i for i,c in enumerate(C)};p=px(im);o=list(p)
    for y in range(1,T-1):
        for x in range(1,W-1):
            i=y*W+x
            if keep[i]:continue
            n=[p[i-1],p[i+1],p[i-W],p[i+W]]
            if p[i] not in n:
                m=max(n,key=n.count)
                if n.count(m)>=3 and abs(lab(m)[0]-lab(p[i])[0])<.2:o[i]=m
    return img(o)
HUD=[(20,18,498,144),(1618,15,1905,308),(22,982,174,1058),(1416,982,1898,1058)]
def hud(v,im,boxes,text):
    for b in boxes:v.paste(im.crop(b),b[:2])
    if text:
        t=im.crop(text);m=ImageChops.lighter(*t.split()[:2]).point(lambda x:255 if x>205 else 0);s=m.filter(ImageFilter.MaxFilter(7));v.paste((34,30,46),text[:2],s);v.paste(t,text[:2],m)
    return v
def label(im,t):
    im=im.copy();d=ImageDraw.Draw(im);w=d.textlength(t,font=F);x=(1920-w)//2-16;d.rectangle((x,1020,x+w+32,1074),fill=(20,20,24));d.text((x+16,1026),t,font=F,fill='white');return im
def inside(boxes):
    m=Image.new('L',(W,T))
    for b in boxes:ImageDraw.Draw(m).rectangle(b,fill=255)
    return px(m)
def poly(ps):
    m=Image.new('L',(W,T));ImageDraw.Draw(m).polygon(ps,fill=255);return px(m)
ROADS=[(240,0),(365,0),(365,72),(640,72),(640,148),(474,148),(474,222),(444,206),(444,216),(364,216),(364,250),(241,250),(241,206),(150,206),(136,200),(136,148),(0,148),(0,70),(240,70)]
def main():
    a=small(op(A+'gate_day.png'));b=small(op(G+'6_Back_In_Town.png'));al=ImageChops.lighter(a,b)   # two clouds, one town: the lighter pixel has no cloud
    for r in((0,0,170,75),(285,155,330,240),(460,120,640,170),(470,320,640,360)):al.paste(a.crop(r),r[:2])
    none=[0]*(W*T)
    for n in(sys.argv[1:] or['town_day','town_evening','magic_gate']):
        boxes,text=[HUD[0],HUD[1],HUD[2],(1516,982,1898,1058)],None;st={5:None,3:None};glow=none;fl=(1,1,1)
        if n!='magic_gate':
            im=op(A+('gate_day.png' if n=='town_day' else'gate_evening.png'));day=src=al;cut=(59,49)
            K=kinds(day,poly(ROADS),none);keep=figure(day,[(290,157,324,202)],K)
            if n=='town_evening':
                src=small(im);text=(1394,385,1905,505);fl=(.90,.90,1.08)
                st={q:steps_of(day,src,q,[(425,118,640,172)]) for q in(5,3)}
                e=px(src);win=inside([(400,18,520,62),(170,20,200,60)]);glow=[w and c[0]>190 and c[0]>c[2]+40 for w,c in zip(win,e)]
        else:
            im=op(G+'5_Gate_Evening.png');day=small(op(G+'4_Gate_Day.png'));src=small(im);cut=(80,20)
            boxes=[HUD[0],(18,157,378,216),HUD[2],(1416,982,1898,1058)];text=(1500,385,1905,470)
        for_gate=n=='magic_gate';V=[('NOW: 20 x 11 tiles',im)]
        for t,q,strong,lift in(('SOFT: 15 x 8 tiles',5,False,1.06),('STRONG: 15 x 8 tiles',3,True,1.15)):
            v=gate(day.copy(),src.copy(),strong,1.1 if strong else 1.04) if for_gate else tidy(render(day,src,K,keep,st[q],q,strong,lift,fl,glow),keep)
            print(n,t,'colours',len(v.getcolors(1<<20)))
            x,y=cut;V.append((t,hud(v.crop((x,y,x+480,y+270)).resize((1920,1080),0),im,boxes,text)))
        o=Image.new('RGB',(1920,3260),(20,20,24))
        for i,(t,v) in enumerate(V):o.paste(label(v,t),(0,i*1090))
        o.save(f'{H}look_{n}.png')
def gate(day,eve,strong,lift):
    """The magic gate keeps its own evening picture (its light is drawn, not a lamp)"""
    for im in(day,eve):   # the interface is taken off: trees from the other side, grass from below
        im.paste(ImageOps.mirror(im.crop((466,0,640,76))),(0,0));im.paste(im.crop((482,172,640,206)),(482,124))
    ring=Image.new('L',(W,T));ImageDraw.Draw(ring).ellipse((180,25,452,212),fill=255);ring=px(ring);road=poly([(276,195),(355,195),(392,300),(392,360),(282,360),(276,240)])
    K=kinds(day,road,ring);K=['o' if k=='w' else k for k in K]
    fig=inside([(222,135,246,178),(274,160,304,202),(330,150,358,198),(388,132,416,178)])
    p=px(eve);L=[lab(c)[0] for c in p];S={k:around(L,K,k,3) for k in'pg'};B={k:around(L,K,k,9) for k in'pg'};out=[]
    for i,k in enumerate(K):
        if fig[i]:out.append(near(tuple(c8(x*lift) for x in p[i])))
        elif k=='p':out.append(onramp(STONE if B['p'][i]>.5 else COOL,(.4*L[i]+.6*B['p'][i]) if strong else .8*L[i]+.2*B['p'][i]))
        elif k=='g':out.append(onramp(GRASS,B['g'][i]+(L[i]-B['g'][i])*(.5 if strong else .9)))
        elif k=='l':out.append(onramp(LEAF,L[i]+.02))
        else:out.append(near(p[i]))
    v=tidy(img(out),fig);return tidy(v,fig) if strong else v
if __name__=='__main__':main()
