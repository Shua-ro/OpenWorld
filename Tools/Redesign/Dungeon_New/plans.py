"""Three more dungeon floor plans (card 102): Two Roads, The Warren, The Stair. Run it: checks them, draws <name>.png and writes <name>.txt (the areas.txt format). 1 tile = 32 px, y goes up."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'Dungeon'))
from layouts import cells, route, SPEED
from PIL import Image, ImageDraw, ImageFont

# Every room has a cell of a loose grid, so nothing can touch. Ways join neighbouring cells only.
PX, PY = 18, 16
MAIN_SIZES = [(9,6),(8,6),(9,7),(8,6),(10,7),(8,7),(9,6)]
SIDE_SIZES = [(6,5),(7,5),(6,5),(6,6),(6,4),(8,6),(7,6)]
UP = [0,3,0,2,3,0,3,1]   # rooms sit a little higher or lower, so the ways bend

# main / side: name -> grid cell. ways: pairs of names. boss: the left one of the two cells the boss room takes; Safe lies in the two below.
PLANS = {}

def plan(key, title, boss, main, side, ways):
    PLANS[key] = dict(title=title, boss=boss, main=main, side=side, ways=ways)

def chain(text): names = text.split(); return list(zip(names, names[1:]))

# 1. One fork at the start, two roads round the two halves, both end at the safe room. Either one is enough.
plan('two_roads', 'TWO ROADS', (2,4),
    {'Entrance': (2, 0), 'Fork': (3, 0), 'W1': (1, 0), 'W2': (0, 0), 'W3': (-1, 0), 'W4': (-1, 1), 'W5': (0, 1), 'W6': (1, 1), 'W7': (2, 1), 'W8': (2, 2), 'W9': (1, 2), 'W10': (0, 2), 'W11': (-1, 2), 'W12': (-1, 3), 'W13': (0, 3), 'W14': (1, 3), 'E1': (4, 0), 'E2': (5, 0), 'E3': (6, 0), 'E4': (6, 1), 'E5': (5, 1), 'E6': (4, 1), 'E7': (3, 1), 'E8': (3, 2), 'E9': (4, 2), 'E10': (5, 2), 'E11': (6, 2), 'E12': (6, 3), 'E13': (5, 3), 'E14': (4, 3)},
    {'SW0': (-2, 0), 'SE0': (7, 0), 'SW1': (-2, 1), 'SE1': (7, 1), 'SW2': (-2, 2), 'SE2': (7, 2), 'SW3': (-2, 3), 'SE3': (7, 3), 'SW4': (0, 4), 'SE4': (5, 4), 'SW5': (1, 4), 'SE5': (4, 4), 'SW6': (1, -1), 'SE6': (4, -1), 'SW7': (-1, -1), 'SE7': (6, -1)},
    chain('Entrance Fork') + [('Entrance','W1'), ('Fork','E1')] + chain('W1 W2 W3 W4 W5 W6 W7 W8 W9 W10 W11 W12 W13 W14 Safe') + chain('E1 E2 E3 E4 E5 E6 E7 E8 E9 E10 E11 E12 E13 E14 Safe') +
    [('W3', 'SW0'), ('E3', 'SE0'), ('W4', 'SW1'), ('E4', 'SE1'), ('W11', 'SW2'), ('E11', 'SE2'), ('W12', 'SW3'), ('E12', 'SE3'), ('W13', 'SW4'), ('E13', 'SE4'), ('W14', 'SW5'), ('E14', 'SE5'), ('W1', 'SW6'), ('E1', 'SE6'), ('W3', 'SW7'), ('E3', 'SE7')])

# 2. A maze: the way winds back and forth and most forks are dead ends, some of them long.
plan('warren', 'THE WARREN', (4,4),
    {'Entrance':(0,0),'M1':(0,1),'M2':(1,1),'M3':(1,0),'M4':(2,0),'M5':(3,0),'M6':(3,1),'M7':(2,1),'M8':(2,2),'M9':(1,2),
     'M10':(0,2),'M11':(0,3),'M12':(1,3),'M13':(2,3),'M14':(3,3),'M15':(3,2),'M16':(4,2),'M17':(5,2)},
    {'A1':(-1,1),'A2':(-1,0),'B1':(1,-1),'B2':(0,-1),'C1':(4,0),'C2':(5,0),'C3':(5,-1),'C4':(4,-1),'D1':(4,1),'D2':(5,1),'D3':(6,1),
     'E1':(-1,2),'F1':(-1,3),'F2':(-1,4),'F3':(0,4),'G1':(1,4),'G2':(1,5),'G3':(0,5),'H1':(2,4),'I1':(6,2),'I2':(6,3),'J1':(3,-1)},
    chain('Entrance M1 M2 M3 M4 M5 M6 M7 M8 M9 M10 M11 M12 M13 M14 M15 M16 M17 Safe') +
    [('M1','A1'),('A1','A2'),('M3','B1'),('B1','B2'),('M5','C1'),('C1','C2'),('C2','C3'),('C3','C4'),('M6','D1'),('D1','D2'),('D2','D3'),
     ('M10','E1'),('M11','F1'),('F1','F2'),('F2','F3'),('M12','G1'),('G1','G2'),('G2','G3'),('M13','H1'),('M17','I1'),('I1','I2'),('M5','J1')])

# 3. A long climb from the bottom left to the top right, side rooms hanging off both flanks.
STAIR = [(0,0),(1,0),(1,1),(2,1),(2,2),(3,2),(3,3),(4,3),(4,4),(5,4),(5,5),(6,5),(6,6),(7,6),(7,7),(8,7),(8,8),(9,8)]
plan('stair', 'THE STAIR', (9,10),
    {('Entrance' if i == 0 else 'M%d' % i): c for i, c in enumerate(STAIR)},
    {'L1':(0,1),'L2':(0,2),'L3':(1,2),'L4':(1,3),'L5':(2,3),'L6':(2,4),'L7':(3,4),'L8':(3,5),'L9':(4,5),'L10':(5,6),'L11':(6,7),
     'R1':(2,0),'R2':(3,1),'R3':(4,1),'R4':(4,2),'R5':(5,3),'R6':(6,3),'R7':(6,4),'R8':(7,5),'R9':(8,5),'R10':(8,6),'R11':(9,7)},
    chain(' '.join(['Entrance'] + ['M%d' % i for i in range(1, 18)])) + [('M17','Safe')] +
    [('M2','L1'),('L1','L2'),('M4','L3'),('L3','L4'),('M6','L5'),('L5','L6'),('M8','L7'),('L7','L8'),('M8','L9'),('M10','L10'),('M12','L11'),
     ('M1','R1'),('M3','R2'),('R2','R3'),('M5','R4'),('M7','R5'),('R5','R6'),('M9','R7'),('M11','R8'),('R8','R9'),('M13','R10'),('M15','R11')])

def box(r): x,y,w,h = r; return (x,y,x+w-1,y+h-1)

def rooms_of(p):
    A = {}
    bx, by = p['boss'][0]*PX, p['boss'][1]*PY
    for i, (n, (c, r)) in enumerate(list(p['main'].items())):
        w, h = MAIN_SIZES[i % len(MAIN_SIZES)]
        A[n] = (c*PX, r*PY + UP[i % len(UP)], w, h)
    for i, (n, (c, r)) in enumerate(p['side'].items()):
        w, h = SIDE_SIZES[i % len(SIDE_SIZES)]
        A[n] = (c*PX + 1, r*PY + UP[(i+3) % len(UP)], w, h)
    A['Safe'] = (bx+9, by-10, 9, 5)
    A['BOSS'] = (bx+5, by, 18, 10)
    return A

def way(a, b):
    """Floor rects of a way 3 tiles wide between two rooms."""
    gx = max(b[0]-a[2], a[0]-b[2]); gy = max(b[1]-a[3], a[1]-b[3])
    if gx > gy:   # leaves sideways
        if a[0] > b[0]: a, b = b, a
        p = (a[1]+a[3])//2 - 1; q = (b[1]+b[3])//2 - 1
        x0, x1 = a[2]+1, b[0]-1
        if abs(p-q) < 3 and b[1] <= p and p+2 <= b[3]: q = p
        if p == q: return [(x0,p,x1,p+2)]
        m = (x0+x1)//2 - 1
        mid = [(m,min(p,q)+3,m+2,max(p,q)-1)] if abs(p-q) > 3 else []
        return [(x0,p,m+2,p+2)] + mid + [(m,q,x1,q+2)]
    if a[1] > b[1]: a, b = b, a
    p = (a[0]+a[2])//2 - 1; q = (b[0]+b[2])//2 - 1
    y0, y1 = a[3]+1, b[1]-1
    if abs(p-q) < 3 and b[0] <= p and p+2 <= b[2]: q = p
    if p == q: return [(p,y0,p+2,y1)]
    m = (y0+y1)//2 - 1
    return [r for r in [(p,y0,p+2,m-1),(min(p,q),m,max(p,q)+2,m+2),(q,m+3,q+2,y1)] if r[1] <= r[3]]

def build(p):
    A = rooms_of(p)
    ROOMS = [(n, box(r)) for n, r in A.items()]
    WAYS = [(a+' > '+b, r) for a, b in p['ways'] for r in way(box(A[a]), box(A[b]))]
    bx, by = A['BOSS'][0], A['BOSS'][1]
    DOOR = (bx+7, by-2, bx+10, by-1); TO_DOOR = (bx+7, by-5, bx+10, by-3)
    WAYS.append(('Safe > door', TO_DOOR))
    F = set().union(*[cells(r) for _, r in ROOMS+WAYS+[('d', DOOR)]])
    e = box(A['Entrance'])
    return ROOMS, WAYS, DOOR, F, ((e[0]+e[2])//2, e[1]+2)

def check(p):
    """The same rules as Dungeon2/plan.py."""
    ROOMS, WAYS, DOOR, F, spawn = build(p); bad = []
    for x, y in F:
        if (x,y+1) not in F and ((x,y+2) in F or (x,y+3) in F): bad.append(('wall too low',x,y))
        if (x+1,y) not in F and (x+2,y) in F: bad.append(('wall too thin',x,y))
    grow = lambda r: (r[0]-1,r[1]-1,r[2]+1,r[3]+1)
    meet = lambda a, b: a[0]<=b[2] and b[0]<=a[2] and a[1]<=b[3] and b[1]<=a[3]
    for i, (n, r) in enumerate(ROOMS):
        for m, q in ROOMS[i+1:]:
            if meet(grow(r), q): bad.append(('rooms touch',n,m))
        for m, q in WAYS:
            if n not in m.replace('door','BOSS').split(' > ') and meet(grow(r), q): bad.append(('way touches',n,m))
    for i, (n, r) in enumerate(WAYS):
        for m, q in WAYS[i+1:]:
            if n != m and meet(grow(r), q): bad.append(('ways touch',n,m))
    for n, r in ROOMS:
        if not route(F, spawn, {((r[0]+r[2])//2, (r[1]+r[3])//2)}): bad.append(('unreachable',n))
    return bad

def door_ways(p):
    """The shortest way to the boss door; for Two Roads also the other one."""
    ROOMS, WAYS, DOOR, F, spawn = build(p)
    goal = {(DOOR[0]+1, DOOR[1]-1)}
    out = [route(F, spawn, goal)]
    if p['title'] == 'TWO ROADS':
        west = any(route(F, spawn, goal)[1].count(c) for c in cells(dict(ROOMS)['W7']))
        shut = cells(dict(ROOMS)['W7' if west else 'E7'])
        out.append(route(F, spawn, goal, frozenset(shut)))
    return out

def font(s):
    for f in ('arialbd.ttf', 'DejaVuSans-Bold.ttf'):
        try: return ImageFont.truetype(f, s)
        except OSError: pass
    return ImageFont.load_default(s)

def draw(p, path):
    ROOMS, WAYS, DOOR, F, spawn = build(p); ways = door_ways(p)
    side = len(p['side']); d = [w[0] for w in ways]
    s = 8; x0, x1 = min(q[0] for q in F)-2, max(q[0] for q in F)+3; y0, y1 = min(q[1] for q in F)-2, max(q[1] for q in F)+4
    title = '%s: %d side rooms (blue), %s tiles to the boss door, about %s s of walking' % (p['title'], side,
        ' or '.join('%.0f' % v for v in d), ' or '.join('%.0f' % (v/SPEED) for v in d))
    W = max((x1-x0)*s, int(font(22).getlength(title))+24)
    im = Image.new('RGB', (W, (y1-y0)*s+50), (8,11,16)); g = ImageDraw.Draw(im)
    P = lambda x, y: ((x-x0)*s, 50+(y1-y)*s)
    def fill(r, c):
        a, b = P(r[0], r[3]+1), P(r[2]+1, r[1]); g.rectangle((a[0],a[1],b[0]-1,b[1]-1), fill=c)
    for x, y in F:
        for k in (1, 2):
            if (x,y+k) in F: break
            fill((x,y+k,x,y+k), (46,58,74))
    for n, r in WAYS: fill(r, (104,118,134))
    for n, r in ROOMS: fill(r, (120,56,60) if n=='BOSS' else (52,122,114) if n=='Safe' else (150,166,184) if n in p['main'] else (92,112,168))
    fill(DOOR, (150,94,46))
    for i, (_, way_) in enumerate(ways):
        g.line([P(x+.5, y+.5) for x, y in way_], fill=(255,214,90) if i == 0 else (255,140,60), width=3)
    a = P(spawn[0]+.5, spawn[1]+.5); g.ellipse((a[0]-7,a[1]-7,a[0]+7,a[1]+7), fill='white')
    R = dict(ROOMS)
    for n, t in (('BOSS','BOSS ROOM'), ('Safe','SAFE'), ('Entrance','START')):
        r = R[n]; g.text(P((r[0]+r[2]+1)/2, (r[1]+r[3]+1)/2 if n != 'Entrance' else r[3]), t, font=font(14), fill='white', anchor='mm', stroke_width=2, stroke_fill=(8,11,16))
    g.text((12, 12), title, font=font(22), fill=(255,214,90))
    im.save(path)

if __name__ == '__main__':
    for key, p in PLANS.items():
        bad = check(p)
        ROOMS, WAYS, DOOR, F, spawn = build(p)
        print(key, 'problems', len(bad), bad[:8], '| main', len(p['main']), 'side', len(p['side']), '| to door', [round(w[0]) for w in door_ways(p)], '| floor', len(F))
        draw(p, os.path.join(HERE, key+'.png'))
        if not bad:
            with open(os.path.join(HERE, key+'.txt'), 'w', encoding='utf8') as f:
                f.write('# Made by plans.py (card 102). Kind, name, then the floor tiles: x and y of the lower left and the upper right one.\n')
                f.write(''.join('%s|%s|%d %d %d %d\n' % (k,n,*r) for k,n,r in [('side' if n in p['side'] else 'room',n,r) for n,r in ROOMS] + [('way',n,r) for n,r in WAYS] + [('door','Boss door',DOOR)]))
