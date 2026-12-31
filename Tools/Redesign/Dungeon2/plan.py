"""Floor plan of the second dungeon, behind the E Rank gate (card 69). Run it: checks the plan, draws Plan.png and writes areas.txt for the builder. 1 tile = 32 px, y goes up."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Dungeon'))
from layouts import cells, route, SPEED, font
from PIL import Image, ImageDraw

# Rooms: x, y of the lower left tile, width, height. The way leads once round the boss room, which lies in the middle.
R = {
 'Entrance':(33,0,9,6), 'Fork':(17,1,8,6), 'Bend SW':(16,15,8,6), 'Well W':(0,13,9,7), 'Long W':(1,29,6,9), 'Pillars NW':(2,46,10,7),
 'Turn NW':(18,43,7,6), 'North 1':(17,59,9,6), 'North 2':(35,61,8,6), 'North 3':(52,58,9,7), 'Turn NE':(68,61,8,6), 'Inner NE':(66,45,9,7),
 'Hall E':(83,42,10,8), 'East':(86,27,7,6), 'Bend SE':(83,11,9,7), 'Inner SE':(67,14,8,6), 'South E':(66,0,9,6), 'Last turn':(51,0,8,5), 'Safe':(41,14,9,5), 'BOSS':(34,26,20,11),
}
MAIN = [n for n in R if n not in ('Safe','BOSS')] + ['Safe']
S = { # side rooms: dead ends, some behind another one
 'Side SW':(1,1,7,5), 'Cell SW':(-10,14,5,4), 'Inner W':(15,29,7,6), 'Inner W2':(17,38,4,2), 'Corner NW':(2,60,7,6), 'Inner N':(33,49,8,6), 'Inner N2':(50,46,7,6),
 'Cell N':(37,73,5,4), 'Cell N2':(19,71,5,4), 'Corner NE':(83,62,8,6), 'Cell NE':(97,59,5,4), 'Cell E':(98,41,6,4), 'Inner E':(67,30,8,6), 'Inner E2':(66,23,4,3),
 'Far E':(98,26,6,6), 'Corner SE':(84,0,8,5), 'Cell SE':(98,13,5,5), 'Cell S':(26,12,4,4), 'Inner S':(33,12,5,5), 'Inner W3':(27,30,5,5), 'Cell NW':(-9,47,5,5), 'Inner E3':(57,33,5,4), 'Cell N3':(57,70,5,4),
}
A = {**R, **S}
# Ways 3 tiles wide: from, to, h = leaves sideways / v = leaves up or down, where it leaves, where it arrives, where it bends
W = [('Entrance', 'Fork', 'h', 0, 4, 27), ('Fork', 'Bend SW', 'v', 17, 17, 7), ('Bend SW', 'Well W', 'h', 18, 13, 11),
 ('Well W', 'Long W', 'v', 6, 1, 23), ('Long W', 'Pillars NW', 'v', 2, 2, 38), ('Pillars NW', 'Turn NW', 'h', 46, 46, 15),
 ('Turn NW', 'North 1', 'v', 22, 17, 52), ('North 1', 'North 2', 'h', 59, 64, 29), ('North 2', 'North 3', 'h', 64, 58, 46),
 ('North 3', 'Turn NE', 'h', 58, 64, 63), ('Turn NE', 'Inner NE', 'v', 73, 67, 55), ('Inner NE', 'Hall E', 'h', 49, 42, 77),
 ('Hall E', 'East', 'v', 84, 90, 36), ('East', 'Bend SE', 'v', 90, 83, 21), ('Bend SE', 'Inner SE', 'h', 11, 17, 77),
 ('Inner SE', 'South E', 'v', 67, 67, 6), ('South E', 'Last turn', 'h', 3, 0, 61), ('Last turn', 'Safe', 'v', 51, 42, 8),
 ('Fork', 'Side SW', 'h', 1, 3, 11), ('Bend SW', 'Inner W', 'v', 17, 17, 26), ('Inner W', 'Inner W2', 'v', 17, 17, 36),
 ('Pillars NW', 'Corner NW', 'v', 2, 2, 53), ('North 1', 'Cell N2', 'v', 19, 19, 65), ('North 2', 'Inner N', 'v', 35, 35, 55),
 ('Inner N', 'Inner N2', 'h', 52, 46, 44), ('Turn NE', 'Corner NE', 'h', 62, 65, 78), ('Hall E', 'Cell NE', 'v', 83, 97, 53),
 ('Hall E', 'Cell E', 'h', 42, 42, 93), ('Inner NE', 'Inner E', 'v', 66, 72, 39), ('Inner E', 'Inner E2', 'v', 67, 67, 27),
 ('East', 'Far E', 'h', 28, 28, 95), ('Bend SE', 'Corner SE', 'v', 84, 84, 5), ('Bend SE', 'Cell SE', 'h', 13, 13, 92),
 ('Entrance', 'Inner S', 'v', 33, 33, 6), ('Inner S', 'Cell S', 'h', 13, 13, 30), ('Inner W', 'Inner W3', 'h', 30, 30, 23),
 ('Pillars NW', 'Cell NW', 'h', 47, 47, -4), ('Inner E', 'Inner E3', 'h', 33, 33, 62), ('North 3', 'Cell N3', 'v', 57, 57, 65),
 ('Well W', 'Cell SW', 'h', 14, 14, -5), ('North 2', 'Cell N', 'v', 37, 37, 67)]
DOOR = (42,24,45,25); TO_DOOR = (42,19,45,23)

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
SPAWN = (39,2)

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
def door_way(): return route(F,SPAWN,{(43,23)})

if __name__=='__main__':
    bad=check(); print('problems',len(bad),*bad[:25],sep='\n  ')
    d,path=door_way(); side=len(S)
    print('side rooms',side,'to the boss door %.0f tiles, %.0f s'%(d,d/SPEED),'floor',len(F))
    if not bad: open('areas.txt','w',encoding='utf8').write('# Made by plan.py, read by RankDungeonBuilder.cs. Kind, name, then the floor tiles: x and y of the lower left and the upper right one.\n'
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
        r=box(A[n]); g.text(P((r[0]+r[2]+1)/2,r[3]+.2 if n!='BOSS' else (r[1]+r[3])/2),{'BOSS':'BOSS ROOM (empty)','Safe':'SAFE','Entrance':'START'}[n],font=font(16),fill='white',anchor='mm')
    g.text((12,10),'E RANK GATE: %d side rooms (blue), %d tiles to the boss door, about %d s of walking'%(side,d,d/SPEED),font=font(22),fill=(255,214,90))
    im.save('Plan.png')
