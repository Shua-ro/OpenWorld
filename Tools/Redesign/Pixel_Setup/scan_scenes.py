"""Lists every sprite placed in a scene file: world scale, rotation, effective art pixels per tile."""
import re, glob, csv, math, os
from collections import Counter, defaultdict
from concurrent.futures import ProcessPoolExecutor
def guids():
    d={}
    for b in ('Assets/_Project/Art','Assets/_Project/Resources'):
        for r,_,fs in os.walk(b):
            for f in fs:
                if f.endswith('.png.meta'):
                    t=open(os.path.join(r,f),encoding='utf8').read()
                    d[re.search(r'guid: (\w+)',t)[1]]=(f[:-9],float((re.search(r'spritePixelsToUnits: (\S+)',t) or [0,'100'])[1]))
    return d
def scan(a):
    p,G=a; tr={}; rend=[]
    for b in open(p,encoding='utf8').read().split('\n--- ')[1:]:
        h=re.match(r'!u!(\d+) &(-?\d+)',b)
        if not h: continue
        if h[1]=='4':
            v=lambda k:[float(x) for x in re.findall(r': (-?[\d.e-]+)',(re.search(k+r': \{(.*?)\}',b) or [0,''])[1])]
            s,q=v('m_LocalScale'),v('m_LocalRotation'); go=re.search(r'm_GameObject: \{fileID: (-?\d+)',b); f=re.search(r'm_Father: \{fileID: (-?\d+)',b)
            if s and len(q)==4: tr[h[2]]=(go[1],f[1] if f else '0',s,2*math.degrees(math.atan2(q[2],q[3])))
        elif h[1]=='212':
            m=re.search(r'm_Sprite: \{fileID: \S+ guid: (\w+)',b)
            if m: rend.append((re.search(r'm_GameObject: \{fileID: (-?\d+)',b)[1],m[1]))
    by={t[0]:t for t in tr.values()}; out=[]
    for go,g in rend:
        if g not in G or go not in by: continue
        t=by[go]; sx=sy=1; r=0
        while t: sx*=t[2][0]; sy*=t[2][1]; r+=t[3]; t=tr.get(t[1])
        n,u=G[g]
        if sx and sy: out.append((os.path.basename(p),n,u,round(abs(sx),3),round(abs(sy),3),round(r%360,1),round(u/abs(sx),1),round(u/abs(sy),1)))
    return out
if __name__=='__main__':
    G=guids(); ps=glob.glob('Assets/_Project/**/*.unity',recursive=True)+glob.glob('Assets/_Project/**/*.prefab',recursive=True)
    with ProcessPoolExecutor(4) as e: rows=[x for o in e.map(scan,[(p,G) for p in ps]) for x in o]
    with open('Tools/Redesign/Pixel_Setup/placed.csv','w',newline='') as f: csv.writer(f).writerows([('scene','sprite','ppu','sx','sy','rot','eff_x','eff_y')]+rows)
    by=defaultdict(list)
    for r in rows: by[r[0]].append(r)
    for s,l in by.items():
        if s.endswith('.prefab') and len(l)<3: continue
        print(s,len(l),'eff px/tile',Counter(x[6] for x in l).most_common(12),'uneven',sum(abs(x[6]-x[7])>.2 for x in l),'rotated',sum(x[5]%90>.2 and x[5]%90<89.8 for x in l))
