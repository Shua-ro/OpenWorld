"""Dungeon layouts on the tile grid (1 tile = 32 px, y goes up). Run it to check them and draw Plans.png."""
import heapq, math
from PIL import Image, ImageDraw, ImageFont

def area(x0, y0, x1, y1): return (x0, y0, x1, y1)
SPEED = 3.6
L = {}
L['today'] = dict(title='TODAY', rooms={'Entrance': area(15,0,24,6), 'Hall': area(13,9,26,17), 'Store': area(5,10,11,15),
        'Treasure': area(28,10,35,15), 'Safe': area(16,20,23,24), 'BOSS': area(11,27,28,36)},
    paths=[area(19,7,20,8), area(12,12,12,13), area(27,12,27,13), area(22,18,23,19)], door=area(19,25,20,26),
    spawn=(20,4), slimes=[(17,13),(23,14),(20,14),(8,13),(32,12),(33,12)], chest=(32,14), potions=[(6,11),(17,23)], elda=[(18,3)],
    torches=[(17.5,7.8),(22.5,7.8),(15.5,18.8),(20.5,18.8),(25.5,18.8),(8.5,16.8),(30.5,16.8),(33.5,16.8),(17.5,25.8),(22.5,25.8)])
# "corners": (zone, gate that shuts the way on until that zone's slimes are dead)
L['A'] = dict(title='A  THE BENDS', rooms={'Entrance': area(0,0,8,5), 'Store': area(-7,9,-2,13), 'Corner 1': area(1,9,8,14), 'Hall': area(13,8,23,15),
        'Treasure': area(27,9,32,14), 'Corner 3': area(18,20,25,25), 'Safe': area(30,20,37,24), 'BOSS': area(25,32,42,41)},
    paths=[area(3,6,5,8), area(-1,10,0,11), area(9,10,12,12), area(24,11,26,12), area(20,16,22,19), area(26,21,29,23), area(32,25,35,29)],
    door=area(32,30,35,31), spawn=(4,2), slimes=[(6,11),(4,13),(16,13),(18,10),(21,13),(20,23),(23,22),(29,11)], chest=(31,13), potions=[(-6,10),(36,22)],
    elda=[(2,2),(32,28)], marks=[(2.2,10.2),(14.6,14.8),(24.8,24.8)], corners=[(area(1,9,8,14),area(9,10,9,12)), (area(13,8,23,15),area(20,16,22,16)), (area(18,20,25,25),area(26,21,26,23))],
    torches=[(1.5,6.8),(6.5,6.8),(2.5,15.8),(6.5,15.8),(14.5,16.8),(18.3,16.8),(29.5,15.8),(20,26.8),(24,26.8),(31,25.8),(37,25.8),(31.86,31.2),(36.14,31.2)])
L['B'] = dict(title='B  AROUND THE BOSS', rooms={'Entrance': area(-2,23,5,28), 'Corner 1': area(18,22,25,28), 'Corner 2': area(19,10,28,15), 'Store': area(32,11,36,15),
        'Corner 3': area(23,-1,30,5), 'Treasure': area(34,0,38,4), 'Safe': area(6,-1,13,3), 'BOSS': area(0,10,17,19)},
    paths=[area(6,24,17,26), area(19,16,21,21), area(29,12,31,13), area(26,6,28,9), area(31,1,33,2), area(14,0,22,2), area(8,4,11,7)], door=area(8,8,11,9),
    spawn=(1,25), slimes=[(20,26),(23,24),(22,12),(26,13),(25,3),(28,1),(36,1)], chest=(37,3), potions=[(35,14),(7,2)], elda=[(0,27),(8,6)], marks=[(25,27.6),(27.8,11.2),(29.8,4.6)],
    corners=[(area(18,22,25,28),area(19,21,21,21)), (area(19,10,28,15),area(26,9,28,9)), (area(23,-1,30,5),area(22,0,22,2))], torches=[])
L['C'] = dict(title='C  THE CELLS', rooms={'Entrance': area(4,0,12,5), 'cell 1': area(10,14,13,16), 'cell 2': area(16,14,19,16), 'cell 3': area(16,3,19,5), 'cell 4': area(22,3,25,5),
        'Guard room': area(21,17,29,23), 'Safe': area(33,19,40,23), 'BOSS': area(28,31,45,40)},
    paths=[area(9,6,11,7), area(9,8,24,11), area(11,12,12,13), area(17,12,18,13), area(17,6,18,7), area(23,6,24,7), area(22,12,24,16),
        area(30,20,32,22), area(35,24,38,28)], door=area(35,29,38,30),
    spawn=(8,2), slimes=[(12,10),(11,14),(18,15),(17,4),(22,9),(23,21),(26,19),(27,22)], chest=(24,4), potions=[(13,16),(39,21)], elda=[(6,2),(35,27)], marks=[(10,11),(24,10),(22,23)],
    corners=[(area(9,8,13,16),area(14,8,14,11)), (area(15,3,25,16),area(22,13,24,13)), (area(21,17,29,23),area(30,20,30,22))], torches=[])

# A improved for fog of war: two forks, three side rooms, bars on EVERY way ahead so they do not show the right one
A2 = dict(title='A  THE BENDS, with forks', rooms={'Entrance': area(0,0,8,5), 'Corner 1': area(1,9,8,14), 'Hall': area(14,8,24,15), 'Side W': area(-7,18,-2,21),
        'Side N': area(12,21,17,24), 'Side E': area(32,8,36,11), 'Corner 3': area(20,20,27,25), 'Safe': area(32,20,39,24), 'BOSS': area(27,32,44,41)},
    paths=[area(3,6,5,8), area(-4,10,0,12), area(-4,13,-2,17), area(9,10,13,12), area(15,16,17,20), area(21,16,23,19), area(25,9,31,11), area(28,21,31,23), area(34,25,37,29)],
    door=area(34,30,37,31), spawn=(4,2), slimes=[(6,11),(4,13),(17,13),(21,12),(22,23),(25,22),(-4,20),(15,22)], chest=(13,23), potions=[(-6,20),(38,22)],
    elda=[(2,2),(34,28)], marks=[(2.2,10.2),(19.5,9.4),(26.6,24.6)],
    corners=[(area(1,9,8,14),area(9,10,9,12)), (area(14,8,24,15),area(21,16,23,16)), (area(20,20,27,25),area(28,21,28,23))],
    also=[area(0,10,0,12), area(15,16,17,16), area(25,9,25,11)], notes=[((-4,18.6),'1 slime, potion'),((15,21.6),'1 slime, chest'),((34.5,10),'empty')],
    torches=[(1.5,6.8),(6.5,6.8),(2.5,15.8),(6.5,15.8),(19.5,16.8),(-4.5,22.8),(14.5,25.8),(34.5,12.8),(22,26.8),(26,26.8),(33,25.8),(39,25.8),(33.86,31.2),(38.14,31.2)])

def cells(a): return {(x, y) for x in range(a[0], a[2]+1) for y in range(a[1], a[3]+1)}
def floor(l, door=True):
    s = set()
    for a in list(l['rooms'].values()) + l['paths'] + ([l['door']] if door else []): s |= cells(a)
    return s
def route(f, start, goals, ban=frozenset()):
    dist, prev, q = {start: 0}, {}, [(0, start)]
    while q:
        d, p = heapq.heappop(q)
        if p in goals:
            out = [p]
            while p in prev: p = prev[p]; out.append(p)
            return d, out[::-1]
        if d > dist[p]: continue
        for dx in (-1,0,1):
            for dy in (-1,0,1):
                n = (p[0]+dx, p[1]+dy)
                if (dx or dy) and n in f and n not in ban and (p[0]+dx,p[1]) in f and (p[0],p[1]+dy) in f:
                    e = d + math.hypot(dx, dy)
                    if e < dist.get(n, 1e9) - 1e-9: dist[n] = e; prev[n] = p; heapq.heappush(q, (e, n))
def to_door(l, ban=frozenset()):
    x0, y0, x1, _ = l['door']
    return route(floor(l), l['spawn'], {((x0+x1)//2, y0-1)}, ban)
def check(k, l):
    f = floor(l); bad = []
    for (x, y) in f:
        if (x, y+1) not in f and (x, y+2) in f: bad.append((x, y))   # wall faces need 2 rows
    for w in l['slimes'] + l['potions'] + l['elda'] + [l['chest'], l['spawn']]:
        if w not in f: bad.append(w)
        elif not route(f, l['spawn'], {w}): bad.append(('unreachable', w))
    d, way = to_door(l)
    slimes = set(l['slimes'])
    for n, (zone, gate) in enumerate(l.get('corners', []), 1):
        z, g = cells(zone), cells(gate)
        if not z & set(way): bad.append(('way misses corner', n))
        if to_door(l, g): bad.append(('gate can be walked round', n))
        mine = [w for w in slimes if w in z]
        if not mine or any(not route(f, l['spawn'], {w}, g) for w in mine): bad.append(('slimes behind own gate', n))
    walk = len(f - cells(l['rooms']['BOSS']))
    print(k, 'floor without boss', walk, 'to door %.1f tiles %.1f s' % (d, d/SPEED), 'problems', bad)
    return d

def font(s, b=True): return ImageFont.truetype('arialbd.ttf' if b else 'arial.ttf', s)
def draw(l, S, W, H, note):
    im = Image.new('RGB', (W, H), (10, 13, 18)); d = ImageDraw.Draw(im)
    f = floor(l); xs = [p[0] for p in f]; ys = [p[1] for p in f]
    ox = (W - (max(xs)+1-min(xs))*S)//2 - min(xs)*S; oy = H - 26 + min(ys)*S
    P = lambda x, y: (ox + x*S, oy - y*S)
    def box(x, y, c, o=None): a = P(x, y+1); d.rectangle((a[0], a[1], a[0]+S-1, a[1]+S-1), fill=c, outline=o)
    for (x, y) in f:
        for k in (1, 2):
            if (x, y+k) in f: break
            box(x, y+k, (52, 64, 78))
    boss = cells(l['rooms']['BOSS']); safe = cells(l['rooms']['Safe']); door = cells(l['door'])
    for p in f: box(*p, (92,50,52) if p in boss else (58,120,112) if p in safe else (146,92,46) if p in door else (128,142,156),
                    (74,40,42) if p in boss else (48,102,96) if p in safe else (110,68,34) if p in door else (112,126,140))
    ways = [to_door(l)[1]]
    for i, w in enumerate(ways):
        pts = [P(x+.5, y+.5) for x, y in w]
        d.line(pts, fill=(255,214,90) if i == 0 else (255,160,60), width=4, joint='curve')
    for gate in [g for _, g in l.get('corners', [])] + l.get('also', []):
        a, b = P(gate[0], gate[3]+1), P(gate[2]+1, gate[1]); d.rectangle((a[0], a[1], b[0]-1, b[1]-1), fill=(225,60,60), outline=(10,13,18))
    def dot(p, c, r, t=None):
        a = P(p[0]+.5, p[1]+.5); d.ellipse((a[0]-r, a[1]-r, a[0]+r, a[1]+r), fill=c, outline=(10,13,18), width=2)
        if t: d.text(a, t, font=font(int(r*1.35)), fill=(10,13,18), anchor='mm')
    for p in l['slimes']: dot(p, (70,150,255), 8)
    for p in l['potions']: dot(p, (255,90,90), 8, 'P')
    dot(l['chest'], (255,200,60), 9, 'C')
    for p in l['elda']: dot(p, (255,150,190), 10, 'E')
    dot(l['spawn'], (255,255,255), 10, 'S')
    for n, spot in enumerate(l.get('marks', []), 1):
        a = P(*spot); d.text(a, str(n), font=font(26), fill='white', stroke_width=3, stroke_fill=(10,13,18), anchor='mm')
    for p, t in l.get('notes', []): d.text(P(*p), t, font=font(16), fill='white', stroke_width=2, stroke_fill=(10,13,18), anchor='mm')
    a = l['rooms']['BOSS']; d.text(P((a[0]+a[2]+1)/2, (a[1]+a[3]+1)/2), 'BOSS', font=font(24), fill=(255,225,215), anchor='mm')
    a = l['rooms']['Safe']; d.text(P((a[0]+a[2]+1)/2 + (1.9 if l['title']=='TODAY' else 1.6), a[1]+.9), 'SAFE', font=font(13), fill=(225,255,248), anchor='mm')
    d.text((16, 10), l['title'], font=font(30), fill='white')
    d.text((16, 46), note, font=font(20), fill=(255,214,90))
    return im
if __name__ == '__main__':
    da = check('A2', A2)
    for spot, rooms in (((5,12),['Side W','Hall']), ((19.5,12),['Side N','Corner 3','Side E'])):   # can the 20 x 11.25 screen see into it from the fork?
        for n in rooms:
            a = A2['rooms'][n]; print(n, 'seen from the fork:', sum(abs(x+.5-spot[0]) < 10 and abs(y+.5-spot[1]) < 5.6 for x, y in cells(a)), 'of', len(cells(a)), 'tiles')
    im = Image.new('RGB', (1000, 850), (10,13,18)); im.paste(draw(A2, 18, 1000, 850, '%d tiles to the boss door if you never take a wrong way, %d s' % (round(da), round(da/SPEED))), (0, 0))
    d = ImageDraw.Draw(im); x = 16
    for i, (c, t) in enumerate([((255,255,255),'S start'),((255,150,190),'E Elda'),((70,150,255),'slime'),((255,200,60),'C chest'),((255,90,90),'P potion'),((225,60,60),'bars')]):
        q, y = x + (i%2)*140, 95 + (i//2)*34; d.ellipse((q, y, q+18, y+18), fill=c); d.text((q+26, y+9), t, font=font(20), fill='white', anchor='lm')
    im.save('Plan_A_Fog.png')
    ds = {k: check(k, l) for k, l in L.items()}
    n = {k: '%d tiles to the boss door, %d s' % (round(v), round(v/SPEED)) for k, v in ds.items()}
    S, W, H = 12, 660, 640
    out = Image.new('RGB', (W*2+6, H*2+6+44), (70, 80, 92))
    for i, k in enumerate(L): out.paste(draw(L[k], S, W, H, n[k]), ((i%2)*(W+6), (i//2)*(H+6)))
    d = ImageDraw.Draw(out); y = H*2+6; d.rectangle((0, y, out.width, y+44), fill=(10,13,18))
    x = 16
    for c, t in [((255,255,255),'S start'),((255,150,190),'E Elda'),((70,150,255),'slime'),((255,200,60),'C chest'),((255,90,90),'P potion'),((146,92,46),'boss door'),((225,60,60),'bars')]:
        d.ellipse((x, y+13, x+18, y+31), fill=c); d.text((x+26, y+22), t, font=font(20), fill='white', anchor='lm'); x += 60 + int(d.textlength(t, font=font(20)))
    out.save('Plans.png')
