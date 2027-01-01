"""Trial of direction B, "quiet world, drawn people": the south gate of Ashford today, soft and strong. Same sprites, same places, same people; only scenery and ground are calmed by rules. Pixel setup B (480x270, shown 4x). Usage: py -B quiet.py (from the repo root)"""
import os,sys
sys.dont_write_bytecode=True; sys.path[:0]=['Tools/Redesign/Ashford_South','Tools/Redesign/Ashford_Town']
from PIL import Image,ImageFilter,ImageDraw,ImageFont
import south as S, town as T, groundart as G
OUT='Tools/Redesign/Style_Critic/trial/'; CAMS={'gate':(9.6,27.3),'houses':(16.9,23.6)}; BIG=60      # smaller things keep their drawing and only lose the black rim
lum=lambda c:.299*c[0]+.587*c[1]+.114*c[2]
mix=lambda a,b,k:tuple(round(x+(y-x)*k) for x,y in zip(a,b))
# strength: pull = how much fine texture goes, reach = what still counts as texture, keep = noise level above which the old drawing stays, flat = how much all contrast sinks
SET={'soft':dict(pull=.55,reach=62,keep=150,flat=.04,joint=.45,patch=128),'strong':dict(pull=.82,reach=80,keep=172,flat=.10,joint=.12,patch=158)}
def quiet(im,s,seed):
    """one piece of scenery: texture gives way to its surroundings, some patches keep it; the black rim becomes a dark tone of the thing itself"""
    w,h=im.size; a=im.getchannel('A'); rgb=im.convert('RGB'); p=rgb.load(); A=a.load()
    if w<BIG: base=rgb
    else: base=rgb.filter(ImageFilter.MedianFilter(5))
    b=base.load(); n=G.noise((w,h),22,seed).load(); o=Image.new('RGBA',(w,h)); q=o.load()
    solid=[p[x,y] for x in range(w) for y in range(h) if A[x,y]>200 and lum(p[x,y])>50] or [(90,90,90)]
    mean=tuple(sum(c[i] for c in solid)/len(solid) for i in range(3))
    for y in range(h):
        for x in range(w):
            if not A[x,y]: continue
            c=p[x,y]
            if A[x,y]<200: q[x,y]=c+(A[x,y],); continue
            rim=any(not(0<=x+i<w and 0<=y+j<h) or A[x+i,y+j]<200 for i,j in((1,0),(-1,0),(0,1),(0,-1)))
            if rim and lum(c)<62:
                near=[p[u,v] for u in range(max(0,x-4),min(w,x+5)) for v in range(max(0,y-4),min(h,y+5)) if A[u,v]>200 and lum(p[u,v])>62]
                if near: m=tuple(sum(k[i] for k in near)/len(near) for i in range(3)); c=mix(mix(m,(38,30,52),.5),c,.15)
            elif w>=BIG and lum(b[x,y])>66 and max(c)-min(c)<62 and abs(lum(c)-lum(b[x,y]))<s['reach'] and n[x,y]<s['keep']: c=mix(c,b[x,y],s['pull'])
            q[x,y]=mix(c,mean,s['flat'])+(A[x,y],)
    return o
OLD=(G.pave,dict(G.GR))
def calm_ground(s):
    """paving: joints only in patches; grass: one tone with few darker places"""
    def pave(g,tile,field,bright,seed,dim=1,edge=True):
        m=OLD[0](g,tile,field,bright,seed,dim,edge); St,J=G.stones(tile); px=[c for _,_,t in St for _,_,c in t]; mean=tuple(sum(c[i] for c in px)/len(px)*dim*.985 for i in range(3))
        inner=m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(3)).load(); M=m.load(); rimmed=m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(23)).load(); n=G.noise(g.size,64,seed+90).load(); q=g.load()
        for y in range(g.height):
            for x in range(g.width):
                if not(M[x,y] or inner[x,y]): continue
                here=n[x,y]>s['patch'] or not rimmed[x,y]            # patches and the border of the road keep their stones
                q[x,y]=mix(mean,q[x,y],min(1,s['joint']+.5) if here else s['joint'])
        return m
    G.pave=pave; b=OLD[1]['base']; k=.5 if s['joint']>.2 else .25
    G.GR.update({n:mix(b,OLD[1][n],k) for n in('dark','deep','light')})
def scene(s=None,cam='gate'):
    G.pave=OLD[0]; G.GR.update(OLD[1])
    if s: calm_ground(s)
    S.ground.cache_clear(); T.ground.cache_clear(); g=S.ground().convert('RGBA'); L=S.things()
    who=lambda x,y,n:(x,y,S.who(n),'Person')
    if cam=='gate': L+=[who(8.1,27.0,S.ELDA),who(11.3,27.1,'Village_Guards/Sprites/Guard3_Old.png')]
    else: L=[t for t in L if t[3]!='Person']+[who(15.6,24.6,S.HERO),who(17.0,24.5,S.ELDA),who(11.4,26.6,'Village_Guards/Sprites/Guard3_Old.png'),who(20.6,25.2,'Ashford_Town/People/Lady.png'),who(10.8,22.0,'Ashford_Town/People/Worker.png')]
    L=sorted(L,key=lambda t:t[1]); g.alpha_composite(S.shadow(L))
    for k,(x,y,im,n) in enumerate(L):
        if n=='Person': im=im.crop((0,0,96,S.feet(im)+2)) if im.height==96 else im
        elif s: im=quiet(im,dict(s,pull=SET['soft']['pull'],reach=SET['soft']['reach']) if n=='House' else s,300+k)      # code smears a house when it takes more; that needs a redraw
        px,py=round(x*32-im.width/2),round(S.Y(y)-im.height+(2 if n=='Person' else 0)); c=(max(0,-px),max(0,-py)); im=im.crop((c[0],c[1],min(im.width,g.width-px),min(im.height,g.height-py)))
        if im.width>0 and im.height>0: g.alpha_composite(im,(max(0,px),max(0,py)))
    x,y=round(CAMS[cam][0]*32-240),round(S.Y(CAMS[cam][1])-135); return S.look(g.convert('RGB')).crop((x,y,x+480,y+270))
def label(im,t):
    f=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',34); o=Image.new('RGB',(im.width,im.height+60),(24,24,30)); o.paste(im,(0,60)); ImageDraw.Draw(o).text((20,6),t,font=f,fill='white'); return o
if __name__=='__main__':
    names={'today':'TODAY','soft':'QUIET, SOFT','strong':'QUIET, STRONG'}
    for cam in CAMS:
        a=Image.new('RGB',(1920,1140*3))
        for j,k in enumerate(names):
            i=scene(SET.get(k),cam); i.save(OUT+f'{cam}_{k}_480x270.png'); f=label(i.resize((1920,1080),0),names[k]); f.save(OUT+f'{cam}_{k}.png'); a.paste(f,(0,1140*j))
        a.save(OUT+f'All_{cam}.png')
