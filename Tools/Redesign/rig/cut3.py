from PIL import Image
from collections import deque,Counter
D='C:/Users/Shua/AppData/Local/Temp/claude/b2aac950d15d85e0/10dee74a-847d-4658-a9a5-32a74162ee54/images/'
def cells(fn):
    im=Image.open(D+fn).convert('RGB');s=im.width/128;g=Image.new('RGBA',(128,72))
    for y in range(72):
        for x in range(128):
            c=[im.getpixel((int((x+a)*s),int((y+b)*s))) for a in(.3,.4,.5,.6,.7) for b in(.3,.4,.5,.6,.7)]
            g.putpixel((x,y),tuple(sorted(v[i] for v in c)[12] for i in range(3))+(255,))
    return g
near=lambda p,t:max(abs(p[i]-128) for i in range(3))<t
def cut(g,holes):
    q=deque((x,y) for x in range(128) for y in range(72) if x in(0,127) or y in(0,71));seen=set(q)
    while q:
        x,y=q.popleft();g.putpixel((x,y),(0,0,0,0))
        for a,b in((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
            if 0<=a<128 and 0<=b<72 and (a,b) not in seen and near(g.getpixel((a,b)),12): seen.add((a,b));q.append((a,b))
    return g
def snap(c,t=26):
    n=Counter(c.getpixel((x,y))[:3] for y in range(c.height) for x in range(c.width) if c.getpixel((x,y))[3]);keep=[];m={}
    for p,_ in n.most_common():
        k=min(keep,key=lambda k:sum(abs(a-b) for a,b in zip(k,p)),default=None)
        if k and sum(abs(a-b) for a,b in zip(k,p))<t: m[p]=k
        else: keep.append(p);m[p]=p
    for y in range(c.height):
        for x in range(c.width):
            p=c.getpixel((x,y))
            if p[3]: c.putpixel((x,y),m[p[:3]]+(255,))
    return len(keep)
g=cut(cells('7.webp'),0);h=cut(cells('6.webp'),0)
src={'F':(g,0,32),'E':(g,32,64),'D':(g,64,96),'C':(g,96,128),'B':(h,0,43),'A':(h,43,84),'S':(h,84,128)}
if __name__=='__main__':
    S=Image.new('RGBA',(7*49*5,50*5),(130,150,74,255))
    for i,(k,(im,a,b)) in enumerate(src.items()):
        c=im.crop((a,0,b,72));c=c.crop(c.getbbox())
        if k in'BAS':
            for y in range(c.height):
                for x in range(c.width):
                    if c.getpixel((x,y))[3] and near(c.getpixel((x,y)),9): c.putpixel((x,y),(0,0,0,0))
        n=snap(c);o=Image.new('RGBA',(48,48));o.paste(c,((48-c.width)//2,(48-c.height)//2));o.save(f'art3/{k}.png');print(k,c.size,n,'colours')
        S.alpha_composite(o.resize((240,240),0),(i*245,5))
    S.convert('RGB').save('art3/_set.png')
