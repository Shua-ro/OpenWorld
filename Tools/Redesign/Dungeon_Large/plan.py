"""Floor plan of the first dungeon, Old Gulper's (card 71). Run it: checks the plan, draws Plan.png and writes areas.txt for the builder. 1 tile = 32 px, y goes up."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Dungeon'))
from layouts import cells, route, SPEED, font
from PIL import Image, ImageDraw

# Rooms: x, y of the lower left tile, width, height. The way winds in three rows up to the boss room.
R = {
 'Entrance':(0,0,9,6), 'South 1':(17,3,8,6), 'South 2':(34,0,9,7), 'South 3':(51,3,8,6), 'Turn SE':(68,0,9,7),
 'Turn E':(69,18,8,6), 'Middle 3':(52,15,9,7), 'Middle 2':(35,19,8,6), 'Middle 1':(18,15,9,7), 'Turn W':(1,19,8,7),
 'Turn NW':(0,37,9,6), 'North 1':(17,34,8,6), 'North 2':(34,37,10,7), 'North 3':(52,34,8,6), 'Turn NE':(68,36,9,6), 'Safe':(69,51,9,5), 'BOSS':(65,61,18,10),
}
MAIN = [n for n in R if n not in ('Safe','BOSS')] + ['Safe']
S = { # side rooms: dead ends, some behind another one
 'Side W':(-14,1,6,5), 'Cell S1':(18,-9,6,5), 'Cell S2':(35,-12,7,6), 'Cell S3':(52,-9,5,5), 'Cell SE':(69,-12,7,5), 'Side SE':(85,2,6,5), 'Side E':(85,18,7,6),
 'Side E2':(86,32,5,4), 'Hole W':(-14,20,6,6), 'Hole W2':(-14,10,5,4), 'Side NW':(-14,37,6,5), 'Cell NW':(1,51,7,5), 'Cell N1':(17,48,6,5), 'Cell N1b':(17,61,5,4),
 'Cell N2':(35,53,8,6), 'Cell N2b':(36,66,5,4), 'Cell N3':(51,48,6,5), 'Cell N3b':(51,61,5,4), 'Side NE':(85,42,6,5),
}
A = {**R, **S}
# Ways 3 tiles wide: from, to, h = leaves sideways / v = leaves up or down, where it leaves, where it arrives, where it bends
W = [('Entrance', 'South 1', 'h', 0, 6, 11), ('South 1', 'South 2', 'h', 6, 0, 28), ('South 2', 'South 3', 'h', 0, 6, 45),
 ('South 3', 'Turn SE', 'h', 6, 0, 62), ('Turn SE', 'Turn E', 'v', 68, 74, 11), ('Turn E', 'Middle 3', 'h', 21, 15, 63),
 ('Middle 3', 'Middle 2', 'h', 15, 22, 46), ('Middle 2', 'Middle 1', 'h', 22, 15, 29), ('Middle 1', 'Turn W', 'h', 15, 22, 12),
 ('Turn W', 'Turn NW', 'v', 6, 0, 30), ('Turn NW', 'North 1', 'h', 40, 34, 11), ('North 1', 'North 2', 'h', 34, 41, 28),
 ('North 2', 'North 3', 'h', 41, 34, 46), ('North 3', 'Turn NE', 'h', 34, 39, 62), ('Turn NE', 'Safe', 'v', 69, 75, 45),
 ('Entrance', 'Side W', 'h', 0, 3, -6), ('South 1', 'Cell S1', 'v', 18, 18, 0), ('South 2', 'Cell S2', 'v', 35, 35, 0),
 ('South 3', 'Cell S3', 'v', 52, 52, 0), ('Turn SE', 'Cell SE', 'v', 69, 69, 0), ('Turn SE', 'Side SE', 'h', 0, 4, 79),
 ('Turn E', 'Side E', 'h', 21, 18, 79), ('Side E', 'Side E2', 'v', 86, 86, 0), ('Turn W', 'Hole W', 'h', 19, 23, -5),
 ('Hole W', 'Hole W2', 'v', -14, -14, 0), ('Turn NW', 'Side NW', 'h', 40, 37, -6), ('Turn NW', 'Cell NW', 'v', 1, 1, 0),
 ('North 1', 'Cell N1', 'v', 17, 17, 0), ('Cell N1', 'Cell N1b', 'v', 17, 17, 0), ('North 2', 'Cell N2', 'v', 35, 40, 47),
 ('Cell N2', 'Cell N2b', 'v', 36, 36, 0), ('North 3', 'Cell N3', 'v', 52, 52, 0), ('Cell N3', 'Cell N3b', 'v', 51, 51, 0),
 ('Turn NE', 'Side NE', 'h', 36, 43, 80)]
DOOR = (72,59,75,60); TO_DOOR = (72,56,75,58)

def box(r): x,y,w,h = r; return (x,y,x+w-1,y+h-1)
def way(a,b,k,p,q,m):
    a,b = box(A[a]),box(A[b]); out=[]
    if k=='h':
        if a[0]>b[0]: a,b,p,q = b,a,q,p
        x0,x1 = a[2]+1,b[0]-1
        if p==q: return [(x0,p,x1,p+2)]
        return [(x0,p,m+2,p+2),(m,min(p,q)+3 if p<q else q+3,m+2,max(p,q)-1),(m,q,x1,q+2)] if abs(p-q)>3 else [(x0,p,m+2,p+2),(m,q,x1,q+2)]
    if a[1]>b[1]: a,b,p,q = b,a,q,p
    y0,y1 = a[3]+1,b[1]-1
    if p==q: return [(p,y0,p+2,y1)]
    return [r for r in [(p,y0,p+2,m-1),(min(p,q),m,max(p,q)+2,m+2),(q,m+3,q+2,y1)] if r[1]<=r[3]]
ROOMS = [(n,box(r)) for n,r in A.items()]
WAYS = [(w[0]+' > '+w[1],r) for w in W for r in way(*w)] + [('Safe > door',TO_DOOR)]
F = set().union(*[cells(r) for _,r in ROOMS+WAYS+[('d',DOOR)]])
SPAWN = (4,2)

def check():
    bad=[]
    for x,y in F:
        if (x,y+1) not in F and ((x,y+2) in F or (x,y+3) in F): bad.append(('wall too low',x,y))
        if (x+1,y) not in F and (x+2,y) in F: bad.append(('wall too thin',x,y))
    # nothing may touch that is not meant to
    def grow(r): return (r[0]-1,r[1]-1,r[2]+1,r[3]+1)
    meet=lambda a,b: a[0]<=b[2] and b[0]<=a[2] and a[1]<=b[3] and b[1]<=a[3]
    for i,(n,r) in enumerate(ROOMS):
        for m,q in ROOMS[i+1:]:
            if meet(grow(r),q): bad.append(('rooms touch',n,m))
        for m,q in WAYS:
            if n not in m.replace('door','BOSS').split(' > ') and meet(grow(r),q): bad.append(('way touches',n,m))
    for i,(n,r) in enumerate(WAYS):
        for m,q in WAYS[i+1:]:
            if n!=m and meet(grow(r),q): bad.append(('ways touch',n,m))
    for n,r in ROOMS:
        if not route(F,SPAWN,{((r[0]+r[2])//2,(r[1]+r[3])//2)}): bad.append(('unreachable',n))
    return bad
def door_way(): return route(F,SPAWN,{(73,58)})

if __name__=='__main__':
    bad=check(); print('problems',len(bad),*bad[:25],sep='\n  ')
    d,path=door_way(); side=len(S)
    print('side rooms',side,'to the boss door %.0f tiles, %.0f s'%(d,d/SPEED),'floor',len(F))
    if not bad: open('areas.txt','w',encoding='utf8').write('# Made by plan.py, read by DungeonBuilder.cs. Kind, name, then the floor tiles: x and y of the lower left and the upper right one.\n'
        + ''.join('%s|%s|%d %d %d %d\n'%(k,n,*r) for k,n,r in [('room' if n in R else 'side',n,r) for n,r in ROOMS]+[('way',n,r) for n,r in WAYS]+[('door','Boss door',DOOR)]))
    s=12; x0,x1=min(p[0] for p in F)-2,max(p[0] for p in F)+3; y0,y1=min(p[1] for p in F)-2,max(p[1] for p in F)+4
    im=Image.new('RGB',((x1-x0)*s,(y1-y0)*s+50),(8,11,16)); g=ImageDraw.Draw(im)
    P=lambda x,y:((x-x0)*s,50+(y1-y)*s)
    def fill(r,c):
        a,b=P(r[0],r[3]+1),P(r[2]+1,r[1]); g.rectangle((a[0],a[1],b[0]-1,b[1]-1),fill=c)
    for x,y in F:
        for k in (1,2):
            if (x,y+k) in F: break
            fill((x,y+k,x,y+k),(46,58,74))
    for n,r in WAYS: fill(r,(104,118,134))
    for n,r in ROOMS: fill(r,(120,56,60) if n=='BOSS' else (52,122,114) if n=='Safe' else (150,166,184) if n in R else (92,112,168))
    fill(DOOR,(150,94,46))
    g.line([P(x+.5,y+.5) for x,y in path],fill=(255,214,90),width=4)
    a=P(SPAWN[0]+.5,SPAWN[1]+.5); g.ellipse((a[0]-9,a[1]-9,a[0]+9,a[1]+9),fill='white')
    for n in ('BOSS','Safe','Entrance'):
        r=box(A[n]); g.text(P((r[0]+r[2]+1)/2,r[3]+.2 if n!='BOSS' else (r[1]+r[3])/2),{'BOSS':'BOSS ROOM ','Safe':'SAFE','Entrance':'START'}[n],font=font(16),fill='white',anchor='mm')
    g.text((12,10),'OLD GULPER: %d side rooms (blue), %d tiles to the boss door, about %d s of walking'%(side,d,d/SPEED),font=font(22),fill=(255,214,90))
    im.save('Plan.png')
