"""Trial "meet in the middle": the clearing keeps its design and gets the people's dark line; an Ashford street gets the clearing's light, grass, warm road and trees. 640x360, shown 3x, hard pixels. Usage: py -B meet.py (from the repo root)"""
import sys
sys.dont_write_bytecode=True; sys.path[:0]=['Tools/Redesign/Pixel_Setup','Tools/Redesign/Style_Critic/trial','Tools/Redesign/Style_Critic/trial_A','Tools/Redesign/Ashford_South','Tools/Redesign/Ashford_Town']
import random
from PIL import Image,ImageDraw,ImageFilter,ImageChops as C
import ashford_rule as A, south as S, quiet as Q, groundart as G
OUT='Tools/Redesign/Style_Critic/trial_M/'; W,H=640,360; RIM=(24,20,26); LIGHT=(1.04,.98,.86)
PLANT=A.load('Tiles/TopdownBasic/TX Plant.png'); DECOR=A.load('World/Map/Decor.png')
cut=lambda b:(lambda i:i.crop(i.getbbox()))(PLANT.crop(b))
SLIMES=[(144,126,'r'),(198,123,'b'),(109,151,'g'),(73,183,'g'),(166,181,'b'),(233,180,'b'),(141,247,'g'),(205,251,'r')]
def clearing(n):
    """today's screenshot; the brown line of trees, stones and plants becomes the people's dark line, slimes get a line and calmer colours"""
    t=A.today(n); o=t.copy(); p,q=t.load(),o.load(); skip=Image.new('L',(W,H)); d=ImageDraw.Draw(skip)
    for b in A.VIEWS[n]['show']+[(A.VIEWS[n]['hero'][0]-20,158,A.VIEWS[n]['hero'][0]+14,201)]: d.rectangle(b,fill=255)
    if n=='field': d.rectangle((165,24,490,49),fill=255)                     # the fence has its line already
    v=A.VIEWS[n]; road=A.roadmask(t,v['seeds'],v['hud'],v['fix']).filter(ImageFilter.MaxFilter(11))    # ground gets no line
    if n=='field': ImageDraw.Draw(road).polygon([(560,232),(584,232),(600,300),(600,314),(538,314),(538,300)],fill=0)
    skip=C.lighter(skip,road); s=skip.load()
    for x in range(W):
        for y in range(H):
            r,g,b=p[x,y]
            if not s[x,y] and r+g+b<205 and r>g*1.28 and r>b*1.2: q[x,y]=RIM
    for x0,y0,_ in SLIMES if n=='field' else ():
        m=Image.new('L',(44,40)); z=m.load()
        for x in range(44):
            for y in range(40):
                r,g,b=p[x0-22+x,y0-20+y]; z[x,y]=255*(g>r*1.45 and b>r*.5 or b>r*1.3 or r>g*1.9 and r>b*1.5)
        m=m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)); ImageDraw.floodfill(m,(22,20),128); m=m.point(lambda v:255*(v==128)); z=m.load()
        for x in range(1,43):
            for y in range(1,39):
                X,Y=x0-22+x,y0-20+y
                if z[x,y]: r,g,b=p[X,Y]; k=(r+g+b)/3; q[X,Y]=tuple(int(k+(v-k)*.78) for v in(r,g,b))
                elif z[x+1,y] or z[x-1,y] or z[x,y+1] or z[x,y-1]: q[X,Y]=RIM
    return t,o
def dark(im):
    """the same picture with the people's dark line"""
    im=im.copy(); p=im.load(); a=A.hard(im.getchannel('A'),128); z=a.load(); e=a.filter(ImageFilter.MinFilter(3)).load()
    for x in range(im.width):
        for y in range(im.height):
            if not z[x,y]: p[x,y]=(0,0,0,0)
            elif p[x,y][0]>p[x,y][1]*1.3 and sum(p[x,y][:3])<230 or x in(0,im.width-1) or y in(0,im.height-1) or any(not z[x+i,y+j] for i,j in((1,0),(-1,0),(0,1),(0,-1))): p[x,y]=RIM+(255,)
            else: p[x,y]=p[x,y][:3]+(255,)
    return im
NEW={'Tree_Large':dark(cut((290,20,380,160))),'Tree_Small':dark(cut((340,180,392,232))),'Bush':dark(cut((210,180,270,232)))}
RAMP=((84,(96,114,42)),(93,(108,126,45)),(105,(122,139,49)),(116,(133,149,53)),(999,(152,163,68)))
def warm(g):
    g=g.copy(); p=g.load(); memo={}
    def f(c):
        r,gg,b=c; l=.299*r+.587*gg+.114*b
        if gg>=r*.97 and gg>b*1.5: return tuple(round(v/k) for v,k in zip(next(t for m,t in RAMP if l<m),LIGHT))
        return c if r-b<30 else (int(r*.98),int(gg*.93),int(b*.95))
    for x in range(g.width):
        for y in range(g.height): p[x,y]=memo.setdefault(p[x,y],f(p[x,y]))
    return g
def street(new):
    G.pave=Q.OLD[0]; G.GR.update(Q.OLD[1]); g=S.ground().convert('RGB')
    if new:
        g=warm(g); P=g.load(); R=random.Random(8); rows=[DECOR.crop((x,y,x+32,y+32)) for x in range(0,256,32) for y in(0,32,32)]; green=lambda x,y:P[x,y][1]>P[x,y][0] 
        for _ in range(900):
            x,y=R.randrange(g.width-32),R.randrange(g.height-32)
            if R.random()<.5 and all(green(x+i,y+j) for i in(2,15,29) for j in(4,15,28)): i=R.choice(rows); g.paste(i,(x,y),A.hard(i.getchannel('A'),128))
    g=g.convert('RGBA'); who=lambda x,y,n:(x,y,S.who(n),'Person'); L=[t for t in S.things() if t[3]!='Person']+[who(15.6,24.6,S.HERO),who(17.0,24.5,S.ELDA),who(11.4,26.6,'Village_Guards/Sprites/Guard3_Old.png'),who(22.0,25.1,'Ashford_Town/People/Lady.png'),who(10.8,22.0,'Ashford_Town/People/Worker.png')]
    L=sorted(L,key=lambda t:t[1]); g.alpha_composite(S.shadow(L))
    for x,y,im,n in L:
        if n=='Person': im=im.crop((0,0,96,S.feet(im)+2)) if im.height==96 else im
        elif new and n in NEW: im=NEW[n]
        elif new and n=='Shrub': im=Image.merge('RGBA',[c.point(lambda v,k=k:min(255,int(v*k))) for c,k in zip(im.split()[:3],(1.75,1.12,.6))]+[im.getchannel('A')])
        l=Image.new('RGBA',g.size); l.paste(im,(round(x*32-im.width/2),round(S.Y(y)-im.height+(2 if n=='Person' else 0)))); g.alpha_composite(l)
    g=g.convert('RGB'); x,y=round(16.9*32-320),round(S.Y(23.6)-180)
    g=Image.merge('RGB',[c.point(lambda v,k=k:min(255,int(v*k))) for c,k in zip(g.split(),LIGHT)]) if new else S.look(g)
    return g.crop((x,y,x+W,y+H))
if __name__=='__main__':
    if len(sys.argv)<2:                                                   # all three views at the same time
        import subprocess
        sys.exit(max(p.wait() for p in [subprocess.Popen([sys.executable,'-B',__file__,c]) for c in('field','road','street')]))
    for n in sys.argv[1:]:
        t,c=(street(False),street(True)) if n=='street' else clearing(n); c.save(OUT+f'{n}_640x360.png'); a=Image.new('RGB',(1920,2280))
        for j,(k,i) in enumerate((('TODAY',t),('MEET IN THE MIDDLE',c))): a.paste(Q.label(i.resize((1920,1080),0),k),(0,1140*j))
        a.save(OUT+f'Today_And_Middle_{n}.png')
        m=lambda i:tuple(round(sum(v)/len(v)) for v in zip(*i.get_flattened_data())); print(n,'average colour today',m(t),'new',m(c))
