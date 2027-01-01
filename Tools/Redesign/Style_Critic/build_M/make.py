"""Makes the game's pictures for "meet in the middle" (card 87) from the originals in git (before the change) into build_M/new, never straight into Assets. Usage: py -B make.py (repo root), then install.py copies them"""
import subprocess,io,os,random,sys
from PIL import Image,ImageDraw,ImageFilter,ImageChops as C
BASE='d34bcba'; ART='Assets/_Project/Art/'; OUT='Tools/Redesign/Style_Critic/build_M/new/'; RIM=(24,20,26)
def old(p): return Image.open(io.BytesIO(subprocess.run(['git','show',f'{BASE}:{ART}{p}'],capture_output=True,check=True).stdout)).convert('RGBA')
def save(p,i): os.makedirs(os.path.dirname(OUT+p),exist_ok=True); i.save(OUT+p); return p
def edge(im,strict=True):
    """the brown line around a thing becomes the people's dark line; branches, lines inside and glowing signs stay"""
    o=im.copy(); p,q=im.load(),o.load(); w,h=im.size; n=0
    solid=lambda x,y:0<=x<w and 0<=y<h and p[x,y][3]>127
    for x in range(w):
        for y in range(h):
            r,g,b,a=p[x,y]
            if a>127 and not all(solid(x+i,y+j) for i,j in((1,0),(-1,0),(0,1),(0,-1))) and r>g*1.1 and r>b*1.15 and r+g+b<300: q[x,y]=RIM+(a,); n+=1
    return o,n
def slime(im):
    """calmer colours and a dark line outside the shape; the white ones only get the line"""
    o=im.copy(); p,q=im.load(),o.load(); w,h=im.size
    for x in range(w):
        for y in range(h):
            r,g,b,a=p[x,y]
            if a>127: k=(r+g+b)/3; q[x,y]=tuple(round(k+(v-k)*.78) for v in(r,g,b))+(a,)
            elif any(0<=x+i<w and 0<=y+j<h and p[x+i,y+j][3]>127 for i,j in((1,0),(-1,0),(0,1),(0,-1))): q[x,y]=RIM+(255,)
    return o
# ---------- Ashford. The game's day light does about v*K+P to a picture (measured in Ashford_South/south.py); SUN is the new day light over the old one
K,P,SUN=(.97,.94,.85),(-7,-6,1),(1.07,1.04,1.01); LIGHT=(1.04,.98,.86)
raw=lambda c:tuple(max(0,min(255,round((v/s-p)/k))) for v,s,p,k in zip(c,SUN,P,K))
RAMP=((84,(101,119,60)),(93,(110,130,65)),(105,(122,143,71)),(116,(132,152,75)),(999,(145,161,80)))   # the clearing's own grass, from World/Map/Ground
def ground(c):
    r,g,b,a=c; l=.299*r+.587*g+.114*b
    if a==0: return c
    if g>=r*.97 and g>b*1.5: return tuple(round(v/s) for v,s in zip(next(t for m,t in RAMP if l<m),SUN))+(a,)
    if not(r>=g>=b and r-b>8): return c
    return raw((r*.95*LIGHT[0],g*.905*LIGHT[1],b*.93*LIGHT[2]))+(a,)
def recolour(im,f):
    memo={}; o=im.copy(); p=o.load()
    for x in range(im.width):
        for y in range(im.height): p[x,y]=memo.setdefault(p[x,y],f(p[x,y]))
    return o
def flowers(g,src):
    """the clearing's tufts and flowers on open grass"""
    d=old('World/Map/Decor.png'); rows=[d.crop((x,y,x+32,y+32)) for x in range(0,256,32) for y in(0,32,32)]; P=src.load(); R=random.Random(8); o=g.copy(); n=0
    green=lambda x,y:P[x,y][1]>=P[x,y][0]*.97 and P[x,y][1]>P[x,y][2]*1.5
    for _ in range(round(g.width*g.height/600)):
        x,y=R.randrange(g.width-32),R.randrange(g.height-32)
        if R.random()<.5 and all(green(x+i,y+j) for i in range(1,32,6) for j in range(1,32,6)): i=R.choice(rows); o.paste(i,(x,y),i.getchannel('A').point(lambda v:255*(v>127))); n+=1
    return o,n
cut=lambda im,b:(lambda i:i.crop(i.getbbox()))(im.crop(b))
if __name__=='__main__':
    done=[]
    for n in('TX Plant','TX Props'):
        i=old(f'Tiles/TopdownBasic/{n}.png'); o,k=edge(i)
        if n=='TX Plant': grass=i.crop((0,352,512,512)); o.paste(grass,(0,352)); plant=o     # grass blades are all line: they stay
        done.append(save(f'Tiles/TopdownBasic/{n}.png',o)); print(n,'edge pixels',k)
    for n in('WarpStone','Rock_Empty','Rock_Sword'): o,k=edge(old(f'World/Clearing/{n}.png')); done.append(save(f'World/Clearing/{n}.png',o)); print(n,'edge pixels',k)
    for s in('Small','Medium'):
        for c in('Blue','Green','Red','White'): done.append(save(f'Enemy/Slime/Slime_{s}_{c}.png',slime(old(f'Enemy/Slime/Slime_{s}_{c}.png'))))
    A='World/Ashford/'; src=old(A+'Ground_Town.png'); g,n=flowers(recolour(src,ground),src); done.append(save(A+'Ground_Town.png',g)); print('flower spots',n)
    greens=set()
    for n in('Tree_Large','Tree_Small','Bush'): greens|={c for _,c in old(A+n+'.png').getcolors(1<<16) if c[3]>127 and c[1]>c[0] and c[1]>c[2]}
    hedge={c for _,c in old(A+'Shrub.png').getcolors(1<<16) if c[3]>127 and c[1]>c[0]*1.1}
    olive=lambda c:tuple(min(255,round(v*k)) for v,k in zip(c[:3],(1.38,1.16,.55)))+(c[3],)            # Ashford's blue green to the clearing's leaf green
    clip=lambda c:tuple(min(255,round(v*k)) for v,k in zip(c[:3],(1.75,1.12,.6)))+(c[3],)
    for n in('Town_Back','Town_Front'): i=old(A+n+'.png'); hit=sum(k for k,c in i.getcolors(1<<16) if c in greens); done.append(save(A+n+'.png',recolour(i,lambda c:olive(c) if c in greens else c))); print(n,'leaf pixels',hit)
    done.append(save(A+'Shrub.png',recolour(old(A+'Shrub.png'),lambda c:clip(c) if c in hedge else c)))
    done.append(save(A+'Tree_Large.png',cut(plant,(290,20,380,160)))); done.append(save(A+'Tree_Small.png',cut(plant,(340,180,392,232)))); done.append(save(A+'Bush.png',cut(plant,(210,180,270,232))))
    open(OUT+'list.txt','w').write('\n'.join(done)); print(len(done),'pictures')
