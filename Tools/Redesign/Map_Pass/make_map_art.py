"""Makes the sheets in Assets/_Project/Art/World/Map from art that is already in the project (run from the repo root).
Water, dark and light grass: every shape an edge can take (47), in the order MapTiles.cs / EdgeTile.cs expects.
Shadows: the TopdownBasic pack's own shadow shapes, plus a darker contact shadow at the foot. Light comes from the upper left."""
import random, re
from collections import Counter
from PIL import Image, ImageDraw

T = 'Assets/_Project/Art/Tiles/'
OUT = 'Assets/_Project/Art/World/Map/'
CLEAR = 'Assets/_Project/Art/World/Clearing/'
CAST, CONTACT = 77, 122
def load(p): return Image.open(p).convert('RGBA')

# ------------------------------------------------------------ edges: N1 E2 S4 W8 NE16 SE32 SW64 NW128, a corner only counts between two sides
def valid(m):
    return all(not m & d or (m & a and m & b) for d, a, b in ((16, 1, 2), (32, 4, 2), (64, 4, 8), (128, 1, 8)))
MASKS = [m for m in range(256) if valid(m)]
assert len(MASKS) == 47

def compose(tpl):
    """tpl: 32x160 = alone, up-down, left-right, inner corners, full."""
    sheet = Image.new('RGBA', (47 * 32, 32))
    for i, m in enumerate(MASKS):
        for x, y, v, h, d in ((0, 0, 1, 8, 128), (16, 0, 1, 2, 16), (0, 16, 4, 8, 64), (16, 16, 4, 2, 32)):
            row = (4 if m & d else 3) if m & v and m & h else 1 if m & v else 2 if m & h else 0
            sheet.paste(tpl.crop((x, row * 32 + y, x + 16, row * 32 + y + 16)), (i * 32 + x, y))
    return sheet

# ------------------------------------------------------------ water: 8 pictures of the pack's animated shore
src = load(T + 'PiyoyaRPG/[A]Water1_pipo.png')
w = Image.new('RGBA', (47 * 32, 8 * 32))
for f in range(8): w.paste(compose(src.crop((f * 32, 0, f * 32 + 32, 160))), (0, f * 32))
w.save(OUT + 'Water.png')

# ------------------------------------------------------------ grass
g = load(T + 'LittleWilds/Ground tiles sample.png')
plain = g.crop((3 * 32, 5 * 32, 4 * 32, 6 * 32))
BASE = Counter(plain.get_flattened_data()).most_common(1)[0][0][:3]
greens = [c for c, n in Counter(p[:3] for p in g.crop((0, 0, 128, 128)).get_flattened_data()).most_common(12) if c[1] > c[0] + 8]
print('grass', BASE, 'greens', greens)
def mix(a, b, t): return tuple(round(x + (y - x) * t) for x, y in zip(a, b))
TUFT = min((c for c in greens if c != BASE), key=sum)
LIGHT = mix(BASE, (190, 184, 96), .30)

def edge(fill, dab, seed):
    r = random.Random(seed)
    def wave():
        v = [0] * 32                                          # wanders, but meets the next tile (and the other half) at 0
        for a in (0, 16):
            far = r.choice((-6, -5, -3, 3, 5, 6))
            for k in range(16): v[a + k] = round(far * min(k, 15 - k, 5) / 5 + (r.choice((-1, 0, 1)) if 2 < k < 13 else 0))
        return v
    top, bot, lef, rig = wave(), wave(), wave(), wave()
    tpl = Image.new('RGBA', (32, 160)); q = tpl.load()
    def dist(x, y, row):
        """how far inside the patch"""
        up, left = (y if y < 16 else 31 - y), (x if x < 16 else 31 - x)
        dv, dh = up - 7 - (top if y < 16 else bot)[x], left - 7 - (lef if x < 16 else rig)[y]
        if row == 4: return 99
        if row == 1: return dh
        if row == 2: return dv
        if row == 3: return ((up + 1) ** 2 + (left + 1) ** 2) ** .5 - 10 - (x // 2 * 7 + y // 2 * 5) % 4
        if up < 15 and left < 15 and up + left < 24: return min(dv, dh, up + left - 19 - (x // 2 * 3 + y // 2) % 4)
        return min(dv, dh)
    for row in range(5):
        for y in range(32):
            for x in range(32):
                d = dist(x, y, row)
                if d < 0: continue
                q[x, row * 32 + y] = (dab if d < 3 and (x // 3 * 5 + y // 2 * 3 + seed) % 4 == 0 else fill) + (255,)
        # quiet clusters inside
    for cx, cy in ((9, 12), (21, 22), (24, 8)):
        for dx, dy in ((0, 0), (1, 0), (2, 1), (3, 0), (1, 1), (4, 1)): q[cx + dx, 128 + cy + dy] = dab + (255,)
    return tpl
def patch(name, fill, dab):                                   # four versions, picked by place
    big = Image.new('RGBA', (47 * 32, 4 * 32))
    for k in range(4): big.paste(compose(edge(fill, dab, 5 + k * 7)), (0, k * 32))
    big.save(OUT + name + '.png')
patch('GrassDark', mix(BASE, TUFT, .38), mix(BASE, TUFT, .8))
patch('GrassLight', mix(BASE, LIGHT, .5), LIGHT)

# ------------------------------------------------------------ small things on the ground, 8 of each: tufts, flowers, pebbles, bare earth
dec = Image.new('RGBA', (8 * 32, 4 * 32)); r = random.Random(4)
def put(k, row, x, y, c):
    if 0 <= x < 32 and 0 <= y < 32: dec.putpixel((k * 32 + x, row * 32 + y), c + (255,))
BLADES = ['#...#..', '.#.##.#', '.####.#', '..####.'], ['..#..#.', '#.##.#.', '.####..', '..##...'], ['.#...', '.##.#', '..##.', '..##.']
for k in range(8):
    for _ in range(2 + k % 2):
        b = BLADES[r.randrange(3)]; x0, y0 = r.randrange(2, 23), r.randrange(3, 26)
        for y, line in enumerate(b):
            for x, ch in enumerate(line):
                if ch == '#': put(k, 0, x0 + x, y0 + y, mix(BASE, TUFT, 1.15 if y > 1 else .8))
        put(k, 0, x0 + 2, y0 + 1, LIGHT)
fl = load(T + 'TopdownBasic/TX Tileset Grass.png').crop((128, 0, 256, 128)); bg = Counter(fl.get_flattened_data()).most_common(1)[0][0]
tiles = []
for ty in range(4):
    for tx in range(4):
        t = fl.crop((tx * 32, ty * 32, tx * 32 + 32, ty * 32 + 32)); q = t.load(); petals = 0
        for y in range(32):
            for x in range(32):
                c = q[x, y][:3]
                if c == bg[:3]: q[x, y] = (0, 0, 0, 0); continue
                if min(c) > 100 or c[0] > c[1] + 15: petals += 1        # a flower keeps its colour
                else: q[x, y] = mix(BASE, TUFT, .9) + (255,)              # its leaves take our green
        tiles.append((petals, ty * 4 + tx, t))
for k, (_, _, t) in enumerate(sorted(tiles, key=lambda t: (-t[0], t[1]))[:8]): dec.paste(t, (k * 32, 32))
ST = {'d': (74, 67, 80), 'm': (102, 95, 88), 'b': (135, 133, 121), 'l': (161, 158, 143)}
STONES = ['.llb.', 'lbbbm', 'bbbmd', '.mdd.'], ['.lb.', 'lbbm', '.md.'], ['.lllb..', 'llbbbm.', 'bbbbmmd', '.mmddd.']
for k in range(8):
    x0, y0 = r.randrange(5, 15), r.randrange(6, 16)
    for n in range(1 + k % 3):
        for y, line in enumerate(STONES[(k + n) % 3]):
            for x, ch in enumerate(line):
                if ch != '.': put(k, 2, x0 + n * 7 + x, y0 + (n * 5 + k) % 9 + y, ST[ch])
dirt = Counter(p[:3] for p in g.crop((36, 36, 90, 90)).get_flattened_data()).most_common(2)
for k in range(8):
    cx, cy = r.randrange(12, 20), r.randrange(12, 20)
    bump = [[r.random() * .7 for _ in range(6)] for _ in range(6)]; speck = [[r.random() < .55 for _ in range(16)] for _ in range(16)]
    for y in range(32):
        for x in range(32):
            d = ((x - cx) / 10) ** 2 + ((y - cy) / 6) ** 2 + bump[(y // 6) % 6][(x // 6) % 6]
            if d < .8: put(k, 3, x, y, dirt[0][0])
            elif d < 1.25 and speck[y // 2][x // 2]: put(k, 3, x, y, dirt[1][0])
dec.save(OUT + 'Decor.png')

# ------------------------------------------------------------ shadows
def rects(png):
    out = {}
    for m in re.finditer(r'\n      name: (.+)\n      rect:\n        serializedVersion: 2\n        x: (\S+)\n        y: (\S+)\n        width: (\S+)\n        height: (\S+)', open(png + '.meta', encoding='utf8').read()):
        out[m[1].strip("'\"")] = tuple(round(float(v)) for v in m.groups()[1:])
    return out
def cut(png, name):
    im = load(png); x, y, wd, h = rects(png)[name]
    return im, (x, im.height - y - h, x + wd, im.height - y)

def pack_shadow(sheet, box, m):
    """the drawn shadow that belongs to this sprite: the connected shape that overlaps it most"""
    a = load(sheet).getchannel('A').crop((box[0] - m, box[1] - m, box[2] + m, box[3] + m)); q = a.load(); seen = set(); best = (0, [])
    for sy in range(a.height):
        for sx in range(a.width):
            if q[sx, sy] < 20 or (sx, sy) in seen: continue
            todo, shape = [(sx, sy)], []; seen.add((sx, sy))
            while todo:
                x, y = todo.pop(); shape.append((x, y))
                for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= n[0] < a.width and 0 <= n[1] < a.height and n not in seen and q[n] >= 20: seen.add(n); todo.append(n)
            inside = sum(m <= x < a.width - m and m <= y < a.height - m for x, y in shape)
            if inside > best[0]: best = (inside, shape)
    return best[1]

def shadow(sprite, m, cast, contact=1.0, foot=None):
    """a picture m pixels larger than the sprite on every side, same middle"""
    im = Image.new('L', (sprite.width + 2 * m, sprite.height + 2 * m)); q = im.load(); a = sprite.getchannel('A').point(lambda v: 255 * (v > 100)); box = a.getbbox()
    if cast == 'lean':                                       # no drawn one: lay the outline down to the lower right
        for y in range(box[1], box[3]):
            for x in range(box[0], box[2]):
                if a.getpixel((x, y)):
                    h = box[3] - 1 - y; p = (m + x + round(h * .38), m + box[3] - 2 + round(h * .07))
                    for dy in (0, 1):
                        if p[0] < im.width and p[1] + dy < im.height: q[p[0], p[1] + dy] = CAST
    else:
        for x, y in cast: q[x, y] = CAST
    low = a.crop((0, max(box[1], box[3] - (foot or max(3, (box[3] - box[1]) // 5))), a.width, box[3])).getbbox()
    if contact:
        wd = (low[2] - low[0]) * contact; cx = m + (low[0] + low[2]) / 2 + 1; cy = m + box[3] - 1; hh = max(2, wd / 8)
        ImageDraw.Draw(im).ellipse((cx - wd / 2 - 1, cy - hh, cx + wd / 2 + 1, cy + hh), fill=CONTACT)
    return finish(im)

def finish(im):
    out = Image.new('RGBA', im.size, (255, 255, 255, 0)); out.putalpha(im); return out

def low_shadow(sprite, m):
    """low stones: a dark line along the whole bottom edge, so all of it lies on the ground, and a cast of 2 pixels beyond it"""
    im = Image.new('L', (sprite.width + 2 * m, sprite.height + 2 * m)); a = sprite.getchannel('A').point(lambda v: 255 * (v > 100))
    for d, tone in ((3, CAST), (2, CAST), (1, CONTACT)):      # the stone itself covers the rest of each copy
        im.paste(tone, (m + d - 1 if d > 1 else m, m + d), a)
    return finish(im)

def sheet(file, items):
    W = 512; x = y = row = 0; places = []
    for n, im in items:
        if x + im.width > W: x, y, row = 0, y + row + 2, 0
        places.append((n, im, x, y)); x += im.width + 2; row = max(row, im.height)
    big = Image.new('RGBA', (W, y + row), (255, 255, 255, 0))
    for n, im, x, y in places: big.paste(im, (x, y))
    big.save(OUT + file + '.png')
    open('Tools/Redesign/Map_Pass/' + file + '.txt', 'w', newline='\n').write(''.join(f'{n}|{x}|{big.height - y - im.height}|{im.width}|{im.height}\n' for n, im, x, y in places))

B = T + 'TopdownBasic/'; items = []
for i in (0, 1, 2, 3, 4, 5, 6, 7, 8):
    n = f'TX Plant_{i}'
    if n not in rects(B + 'TX Plant.png'): continue
    im, box = cut(B + 'TX Plant.png', n); print(n, box)
    items.append((n, shadow(im.crop(box), 20, pack_shadow(B + 'TX Shadow Plant.png', box, 20), 1.7 if i < 3 else .9, 4 if i < 3 else None)))
for i in (1, 2, 6, 24, 25, 28, 33, 38, 43, 44, 45, 46, 47, 48, 49, 50, 51):
    im, box = cut(B + 'TX Props.png', f'TX Props_{i}')
    if i >= 43: items.append((f'TX Props_{i}', low_shadow(im.crop(box), 14))); continue
    s = pack_shadow(B + 'TX Shadow.png', box, 14)
    if not s: print('no drawn shadow', i)
    items.append((f'TX Props_{i}', shadow(im.crop(box), 14, s or 'lean', .95 if i < 43 else .8)))
P = T + 'PiyoyaRPG/Base/[Base]BaseChip_pipo.png'
for i in (184, 186, 187):
    im, box = cut(P, f'[Base]BaseChip_pipo_{i}'); items.append((f'[Base]BaseChip_pipo_{i}', shadow(im.crop(box), 6, [], 1)))
items.append(('WarpStone', shadow(load(CLEAR + 'WarpStone.png'), 34, 'lean', 0)))
sl = load('Assets/_Project/Art/Enemy/Slime/Slime_Medium_Blue.png').crop((0, 0, 32, 32)); items.append(('Slime', shadow(sl, 0, [], 1.05)))
sheet('Shadows', items)
sheet('Shadows48', [('Rock_Sword', shadow(load(CLEAR + 'Rock_Empty.png'), 14, 'lean', .9))])

# ------------------------------------------------------------ moonlit rim, shown at night only
def rim(name):
    im = load(CLEAR + name + '.png'); a = im.getchannel('A'); out = Image.new('RGBA', im.size); on = lambda x, y: 0 <= x < im.width and 0 <= y < im.height and a.getpixel((x, y)) > 200
    for y in range(int(im.height * .82)):
        for x in range(im.width):
            if on(x, y) and not (on(x - 1, y) and on(x, y - 1)): out.putpixel((x, y), (143, 163, 208, 150))
    out.save(OUT + name + '_Rim.png')
rim('WarpStone'); rim('Rock_Empty')
