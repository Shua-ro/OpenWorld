"""Trial of direction A, "everything follows Ashford": the forest road and the first field of today, drawn again with Ashford's trees, grass, road, colours and dark outline. Today's screenshots at one pixel per art pixel (640x360, shown 3x). Usage: py -B ashford_rule.py (from the repo root)"""
import sys
sys.dont_write_bytecode=True; sys.path[:0]=['Tools/Redesign/Pixel_Setup','Tools/Redesign/Style_Critic/trial','Tools/Redesign/Ashford_South','Tools/Redesign/Ashford_Town']
import random
from PIL import Image,ImageDraw,ImageFilter,ImageChops as C
from mockup import small
import groundart as G, south as S, quiet as Q
OUT='Tools/Redesign/Style_Critic/trial_A/'; ART='Assets/_Project/Art/'; W,H=640,360; RIM=(24,20,26)
load=lambda p:Image.open(ART+p).convert('RGBA')
hard=lambda m,t:m.point(lambda v:255*(v>t))
DAY=lambda c:tuple(int(max(0,min(255,v*k+p))) for v,k,p in zip(c,(.97,.94,.85),(-7,-6,1)))
TREES=[load(f'World/Ashford/{n}.png') for n in('Tree_Large','Tree_Small')]; TREES+=[t.transpose(Image.FLIP_LEFT_RIGHT) for t in TREES]
TREES+=[Image.merge('RGBA',[c.point(lambda v,k=k:int(v*k)) for c,k in zip(t.split()[:3],(.84,.9,.94))]+[t.getchannel('A')]) for t in TREES]   # the same trees a little darker, for depth
BUSH,SHRUB=load('World/Ashford/Bush.png'),load('World/Ashford/Shrub.png')
def today(n):
    p={'road':'Tools/Redesign/Map_Look/8_built_road_day.png','field':'Tools/Playtest_27_31/pack_large.png'}[n]; i=Image.open(p).convert('RGB'); return small(i.crop((0,i.height-1080,1920,i.height)))
def roadmask(t,seeds,hud,fix):
    """where today's brown road is, holes closed; the boxes of the interface are filled by hand"""
    m=Image.new('L',(W,H)); p,q=t.load(),m.load()
    for x in range(W):
        for y in range(H):
            r,g,b=p[x,y]; q[x,y]=255*(r>g*1.17 and r-b>22 and r>70)
    d=ImageDraw.Draw(m)
    for b in hud: d.rectangle(b,fill=0)
    for f in fix: d.polygon(f,fill=255)
    m=m.filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))
    for s in seeds: ImageDraw.floodfill(m,s,128)
    return m.point(lambda v:255*(v==128))
def ground(road,shadows,seed):
    Z=(W,H); g=Image.new('RGB',Z,(107,109,41)); n=G.noise(Z,120,seed,3)
    g.paste((93,97,38),(0,0),hard(n,142)); g.paste((77,84,36),(0,0),hard(n,172)); g.paste((119,118,49),(0,0),n.point(lambda v:255*(v<88)))
    edge=C.lighter(road.filter(ImageFilter.MaxFilter(3)),C.multiply(road.filter(ImageFilter.MaxFilter(9)),hard(G.noise(Z,9,seed+1),128)))
    g.paste((101,85,60),(0,0),edge); inner=C.multiply(road.filter(ImageFilter.MinFilter(5)),C.lighter(road.filter(ImageFilter.MinFilter(13)),hard(G.noise(Z,8,seed+2),118)))
    g.paste((122,103,74),(0,0),inner); deep=road.filter(ImageFilter.MinFilter(15)); g.paste((130,111,80),(0,0),C.multiply(deep,hard(G.noise(Z,40,seed+3),165)))
    R=random.Random(seed); d=ImageDraw.Draw(g); D,E,N=deep.load(),edge.load(),n.load()
    for _ in range(170):
        x,y=R.randrange(W-5),R.randrange(H)
        if D[x,y]: d.line((x,y,x+R.randrange(1,4),y),fill=(101,85,60))
    for _ in range(520):
        x,y=R.randrange(W-6),R.randrange(5,H)
        if not E[x,y] and not E[x+4,y] and(N[x,y]>120 or R.random()<.3):
            c=(77,84,36) if N[x,y]<142 else (131,130,58)
            for k in(0,2,4): d.line((x+k,y,x+k,y-R.randrange(1,4)),fill=c)
    for _ in range(16):
        x,y=R.randrange(8,W-8),R.randrange(8,H-8)
        if not E[x,y]:
            for k in range(4): d.point((x+R.randrange(-5,6),y+R.randrange(-4,5)),fill=R.choice([(214,206,178),(196,160,80),(186,112,98)]))
    sh=Image.new('L',Z); e=ImageDraw.Draw(sh)
    for x,y,w in shadows: e.ellipse((x-w*.55,y-w*.16,x+w*.75,y+w*.2),fill=255)
    return Image.composite(g.point([int(v*.7) for v in range(256)]*3),g,sh)
def outline(im,col=RIM):
    o=Image.new('RGBA',(im.width+2,im.height+2)); a=Image.new('L',o.size); a.paste(hard(im.getchannel('A'),128),(1,1)); b=a
    for d in((1,0),(-1,0),(0,1),(0,-1)): b=C.lighter(b,C.offset(a,*d))
    o.paste(col+(255,),(0,0),b); o.paste(im,(1,1),hard(im.getchannel('A'),128)); return o
def slime(n,size='Small'):
    """today's shape, Ashford's dark line, colours about as strong as Ashford's banners"""
    i=load(f'Enemy/Slime/Slime_{size}_{n}.png'); c=i.width//(2 if i.width<=64 else i.width//32); i=i.crop((0,0,c,c)); i=i.crop(i.getbbox()); p=i.load()
    for x in range(i.width):
        for y in range(i.height):
            r,g,b,a=p[x,y]; m=(r+g+b)/3
            if max(r,g,b)-min(r,g,b)>40: p[x,y]=tuple(int((m+(v-m)*.62)*k) for v,k in zip((r,g,b),(.95,.88,.80)))+(a,)
    return outline(i)
def warpstone():
    i=load('World/Clearing/WarpStone.png'); p=i.load(); o=i.copy(); q=o.load()
    for x in range(i.width):
        for y in range(i.height):
            r,g,b,a=p[x,y]
            if a<200: q[x,y]=(0,0,0,0)
            elif r>g*1.5: q[x,y]=RIM+(255,)
            elif 14<y<54 and 17<x<42 and r+g+b<330 and any(sum(p[x+k,y][:3])>r+g+b+60 for k in(1,2,3)) and any(sum(p[x-k,y][:3])>r+g+b+60 for k in(1,2,3)): q[x,y]=(118,214,206,255)
    return o
def fence(w):
    i=Image.new('RGBA',(w,26)); d=ImageDraw.Draw(i); d.rectangle((0,9,w,14),fill=RIM); d.rectangle((0,10,w,11),fill=(140,90,58)); d.rectangle((0,12,w,13),fill=(104,64,44))
    for x in range(4,w-8,32): d.rectangle((x,1,x+9,25),fill=RIM); d.rectangle((x+1,2,x+8,24),fill=(122,76,50)); d.rectangle((x+6,2,x+8,24),fill=(92,56,42)); d.rectangle((x+1,2,x+8,4),fill=(168,118,76))
    return i
def pillar():
    i=Image.new('RGBA',(34,64)); d=ImageDraw.Draw(i); d.rectangle((5,0,28,48),fill=RIM); d.rectangle((6,0,27,47),fill=(132,126,118)); d.rectangle((21,0,27,47),fill=(108,102,99)); d.rectangle((0,46,33,63),fill=RIM); d.rectangle((1,47,32,62),fill=(150,145,138)); d.rectangle((1,57,32,62),fill=(114,107,107))
    for k,y in enumerate(range(8,46,9)): d.line((6,y,27,y),fill=(88,82,80)); d.line((12+k%2*6,y,12+k%2*6,y+8),fill=(88,82,80))
    return i
def inside(poly):
    m=Image.new('L',(W,H)); d=ImageDraw.Draw(m)
    for p in poly: d.polygon(p,fill=255)
    m=m.load(); return lambda x,y:bool(m[max(0,min(W-1,int(x))),max(0,min(H-1,int(y)))])
def wood(poly,seed):
    """a thick wood: trees in rows, each crown inside today's outline of the wood"""
    R=random.Random(seed); ok=inside(poly); L=[]
    for r,y in enumerate(range(-10,H+90,21)):
        for x in range(-20+(r%2)*21,W+40,42):
            a,b=x+R.randrange(-7,8),y+R.randrange(-5,6); t=TREES[R.choice((0,0,2,2,1,3))+4*(R.random()<.45)]; c=b-t.height*.62
            if all(ok(a+k,c+j) for k,j in((0,0),(-20,0),(20,0),(0,-16),(0,16))): L.append((a,b,t))
    return L
VIEWS={
 'road':dict(hud=[(0,0,165,72),(538,0,639,101),(224,315,415,359),(0,334,58,359)],fix=[],seeds=[(400,170),(280,40)],seed=12,hero=(319,198),
   wood=[[(0,0),(203,0),(222,35),(180,80),(212,118),(225,165),(258,138),(304,182),(300,215),(347,300),(450,359),(0,359)],[(405,0),(639,0),(639,190),(600,180),(560,150),(500,150),(480,95),(410,85)]],
   single=[(442,126,0),(568,234,2),(634,214,0)],show=[(5,5,164,46),(5,51,124,71),(538,5,632,100),(225,317,412,352)],things=[(590,292,BUSH),(190,128,BUSH),(498,196,BUSH)]),
 'field':dict(hud=[(0,0,166,48),(244,25,396,51),(538,0,639,101),(224,317,415,359)],fix=[[(528,0),(588,0),(588,110),(528,110)],[(334,300),(460,300),(460,359),(334,359)],[(530,220),(610,220),(610,359),(530,359)]],seeds=[(450,220)],seed=31,hero=(319,199),
   wood=[[(0,0),(490,0),(490,22),(0,22)],[(590,0),(639,0),(639,22),(590,22)]],single=[(6,84,0),(-4,150,2),(2,214,0),(-2,372,2)],show=[(7,7,165,47),(245,26,394,49),(538,6,632,100),(226,318,413,353)],things=[(418,146,BUSH),(262,296,BUSH)]),
}
def scene(n,t):
    v=VIEWS[n]; L=wood(v['wood'],v['seed'])+[(x,y,TREES[k]) for x,y,k in v['single']]+v['things']
    if n=='field':
        L=[(a,min(b,38) if a>20 and b<70 else b,i) for a,b,i in L]
        L+=[(84+244,48,fence(324)),(505,51,pillar()),(606,51,pillar()),(569,314,warpstone())]
        for c,s,x,y in(('Red','Small',144,132),('Blue','Small',198,129),('Green','Small',109,157),('Green','Small',73,189),('Blue','Medium',166,191),('Blue','Small',233,186),('Green','Small',141,253),('Red','Small',205,257)): L.append((x,y,slime(c,s)))
    hero=S.who(S.HERO); hero=hero.crop((0,0,hero.width,S.feet(hero)+1)); L.append((*v['hero'],hero)); L.sort(key=lambda e:e[1])
    g=ground(roadmask(t,v['seeds'],v['hud'],v['fix']),[(x,y-1,(i.getbbox()[2]-i.getbbox()[0])*(.9 if i.height>50 else .8)) for x,y,i in L if i.width<100],v['seed']).convert('RGBA')
    for x,y,i in L: l=Image.new('RGBA',g.size); l.paste(i,(round(x-i.width/2),round(y-i.height))); g.alpha_composite(l)
    g=g.convert('RGB'); p=g.load(); memo={}
    for x in range(W):
        for y in range(H): p[x,y]=memo.setdefault(p[x,y],DAY(p[x,y]))
    return g
if __name__=='__main__':
    if len(sys.argv)<2:                                                   # both views at the same time
        import subprocess
        sys.exit(max(p.wait() for p in [subprocess.Popen([sys.executable,'-B',__file__,c]) for c in VIEWS]))
    for n in sys.argv[1:]:
        t=today(n); c=scene(n,t); c0=len(c.getcolors(10**6))
        for b in VIEWS[n]['show']: b=(b[0],b[1],b[2]+1,b[3]+1); c.paste(t.crop(b),b[:2])   # same interface on both
        c.save(OUT+f'{n}_ashford_640x360.png'); a=Image.new('RGB',(1920,2280))
        for j,(k,i,f) in enumerate((('TODAY',t,'today'),("A: EVERYTHING FOLLOWS ASHFORD",c,'ashford'))): k=Q.label(i.resize((1920,1080),0),k); k.save(OUT+f'{n}_{f}.png'); a.paste(k,(0,1140*j))
        a.save(OUT+f'Today_And_A_{n}.png'); big=Image.open(OUT+f'{n}_ashford.png').crop((0,60,1920,1140))
        print(n,'colours',len(t.getcolors(10**6)),c0,'uneven blocks',sum(len(big.crop((x,y,x+3,y+3)).getcolors())>1 for x in range(0,1920,3) for y in range(0,1080,3)))
