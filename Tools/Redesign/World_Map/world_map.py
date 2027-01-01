"""Card 105: redraws the user's world map draft in the game's pixel style, 1280x960 art pixels (two screens wide). Run from the repo root: python Tools/Redesign/World_Map/world_map.py

Coast and forests are read from the draft, places stand where the draft has them (all lists below are in draft pixels, 2000x1500).
Looks: land (coloured), paper (like the altar's map), night (cold blue). Writes map_<look>.png without names, fog or gates; screens.py adds those."""
import random
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = 'Tools/Redesign/World_Map/'
W, H, K = 1280, 960, .64
INK = (24, 20, 26)


def hx(s): return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
def box_blur(m, r): return m.filter(ImageFilter.GaussianBlur(r))
def above(m, v): return m.point(lambda p: 255 if p > v else 0)


def noise(seed, cell, size=(W, H)):
    r = random.Random(seed); w, h = size[0] // cell + 3, size[1] // cell + 3
    n = Image.new('L', (w, h)); n.putdata([r.randrange(256) for _ in range(w * h)])
    return n.resize((w * cell, h * cell), Image.BICUBIC).crop((0, 0) + size)


# ------------------------------------------------------------ what is land

FROST = [(1495, 340), (1540, 322), (1590, 285), (1640, 240), (1690, 200), (1740, 168), (1785, 128), (1822, 100), (1828, 45), (1895, 25), (1950, 40), (1985, 55), (1982, 95),
         (1935, 130), (1930, 190), (1905, 240), (1885, 290), (1850, 305), (1850, 350), (1800, 385), (1770, 420), (1765, 470), (1560, 470), (1555, 440), (1530, 410), (1480, 388), (1470, 358)]
SOUTH = [(1430, 1200), (1452, 1300), (1470, 1360), (1540, 1372), (1590, 1330), (1640, 1292), (1700, 1310), (1760, 1330), (1800, 1345), (1830, 1335), (1865, 1350), (1858, 1385), (1838, 1410), (1890, 1470), (1905, 1500), (1400, 1500)]
# clouds, ships and names the draft has over the sea next to land (x0, y0, x1, y1)
SEA = [(893, 20, 1010, 110), (1140, 400, 1215, 470), (1365, 660, 1432, 730), (1205, 810, 1262, 870), (325, 1005, 408, 1070), (408, 1020, 488, 1076), (1300, 755, 1340, 785), (1340, 480, 1400, 550)]


def land_mask():
    im = Image.open(HERE + 'World_Map_Draft_2026-12-28.jpg').convert('RGB').resize((W, H), Image.BOX)
    r, g, b = im.split()
    m = Image.new('L', (W, H)); px, src = m.load(), im.load()
    for y in range(H):
        for x in range(W):
            R, G, B = src[x, y]
            px[x, y] = 0 if B - R > 18 and R < 150 else 255
    d = ImageDraw.Draw(m)
    for q in SEA: d.rectangle([v * K for v in q], fill=0)
    d.rectangle((1380 * K, 0, W, 345 * K), fill=0); d.rectangle((1775 * K, 345 * K, W, 440 * K), fill=0)
    d.rectangle((1440 * K, 1080 * K, W, H), fill=0)
    d.polygon([(x * K, y * K) for x, y in FROST], fill=255); d.polygon([(x * K, y * K) for x, y in SOUTH], fill=255)
    d.polygon([(x * K, y * K) for x, y in [(1735, 880), (1800, 850), (1872, 850), (1872, 870), (1800, 884), (1750, 912), (1690, 900)]], fill=255)
    d.rectangle((1745 * K, 905 * K, 1870 * K, 975 * K), fill=0)
    d.rectangle((0, 0, 540, 210), fill=255); d.rectangle((560, 700, 860, H - 1), fill=None)
    m = m.filter(ImageFilter.MedianFilter(7))
    # keep the three big lands only, fill holes inside them
    for seed in ((200, 200), (1050, 430), (120, 760)):
        ImageDraw.floodfill(m, seed, 128)
    m = m.point(lambda p: 255 if p == 128 else 0)
    for seed in ((1000, 60), (640, 480), (1230, 600), (1200, 300), (1000, 780)):
        if m.getpixel(seed) == 0: ImageDraw.floodfill(m, seed, 90)
    m = m.point(lambda p: 0 if p == 90 else 255)
    # a rough, hand drawn edge
    d = ImageDraw.Draw(m); ax, ay = ASHFORD[0] * K, ASHFORD[1] * K   # the river round Ashford joins both arms
    d.polygon([(ax + x, ay + y) for x, y in ((-58, -22), (-40, -44), (-12, -56), (22, -55), (50, -40), (62, -14), (48, 10), (18, 21), (-20, 20), (-48, 8))], fill=0)
    d.line([(ax - 50, ay - 10), (ax - 74, ay - 4), (ax - 96, ay - 12)], fill=0, width=12); d.line([(ax + 4, ay - 50), (ax + 1, ay - 66), (ax + 13, ay - 90)], fill=0, width=12)
    d.polygon([(ax + x, ay + y) for x, y in ((-44, -18), (-32, -36), (-8, -45), (18, -45), (40, -32), (48, -12), (38, 3), (14, 9), (-16, 9), (-38, 1))], fill=255)
    return rough(m, 2.5, noise(4, 7)), im


def rough(m, r, n):
    """The mask with a hand drawn edge, without specks inside or outside."""
    k = 2 * round(r * 1.6) + 1
    e = above(ImageChops.add(box_blur(m, r), n, 2), 128)
    return ImageChops.darker(ImageChops.lighter(e, m.filter(ImageFilter.MinFilter(k))), m.filter(ImageFilter.MaxFilter(k)))


# ------------------------------------------------------------ small drawings

class Stamp:
    """A little picture with an automatic dark outline. x, y given to put() is the middle of its foot."""
    def __init__(s, w, h): s.im = Image.new('RGBA', (w + 2, h + 2)); s.d = ImageDraw.Draw(s.im); s.w, s.h = w, h
    def r(s, x, y, w, h, c): s.d.rectangle((x + 1, y + 1, x + w, y + h), c)
    def p(s, pts, c): s.d.polygon([(x + 1, y + 1) for x, y in pts], c)
    def dot(s, x, y, c): s.d.point((x + 1, y + 1), c)
    def done(s, ink=INK):
        a = above(s.im.getchannel('A'), 1); o = Image.new('L', a.size)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): q = Image.new('L', a.size); q.paste(a, (dx, dy)); o = ImageChops.lighter(o, q)
        out = Image.new('RGBA', s.im.size); out.paste(ink + (255,), (0, 0), o); out.alpha_composite(s.im)
        return out


def mountain(w, h, c, seed, snow=.33):
    """A craggy peak with a lower shoulder on one side; the ridge line zigzags, light from the left."""
    r = random.Random(seed); s = Stamp(w, h); light, mid, dark, cap, capdark = c
    side = r.choice((-1, 1)); top = w * (.5 - side * .07); sx = top + side * w * .27; sy = h * r.uniform(.36, .5)
    def line(a, b):   # heights from a to b with steps
        out = {}; n = max(1, round(abs(b[0] - a[0]))); j = 0
        for i in range(n + 1):
            if i % 3 == 0: j = r.choice((-1.5, 0, 0, 1.5))
            out[round(a[0] + (b[0] - a[0]) * i / n)] = a[1] + (b[1] - a[1]) * i / n + (j if 1 < i < n - 1 else 0)
        return out
    roof = {}
    for a, b in (((top, 0), (top - w * .5, h - 1)), ((top, 0), (top + w * .5, h - 1)), ((sx, sy), (sx - w * .3, h - 1)), ((sx, sy), (sx + w * .3, h - 1))):
        for x, y in line(a, b).items():
            if 0 <= x < w: roof[x] = min(roof.get(x, h), y)
    ridges = []
    for x0, y0, drift in ((top, 0, side * .22), (sx, sy, side * .1)):
        q, x, turn = {}, x0, 1
        for y in range(int(y0), h):
            if y % 4 == 0: turn = r.choice((-1, -.6, .8, 1))
            x += turn * .75 + drift; q[y] = x
        ridges.append(q)
    for x, t in roof.items():
        for y in range(max(0, round(t)), h):
            second = y > sy and (x - (top + sx) / 2) * side > (y - sy) * -.15 and y in ridges[1]
            m = ridges[1][y] if second else ridges[0][y]; lit = x <= m
            depth = y - (sy if second else 0)
            white = depth < h * snow * (.8 if second else 1) + ((x * 5 + seed) % 7 - 3) * .9
            col = (cap if lit else capdark) if white else light if lit else dark
            if not white and abs(x - m) > 3 and (x * 3 + (y // 3) * 7 + seed) % 17 < 2: col = mid
            if not white and lit and x - m > -1.5: col = mid
            s.dot(x, y, col)
    im = s.done(); ImageDraw.Draw(im).rectangle((0, h + 1, w + 1, h + 1), fill=(0, 0, 0, 0))
    return im


def leaf(c, seed, big=False):
    k = 11 if big else 9; s = Stamp(k, k + 3); r = random.Random(seed)
    s.r(k // 2, k - 2, 1, 4, c[3])
    s.d.ellipse((1, 1, k, k), c[1]); s.d.ellipse((1, 1, k - 2, k - 3), c[0])
    s.d.arc((1, 1, k, k), 20, 150, c[2])
    for _ in range(5): s.dot(r.randrange(2, k - 3), r.randrange(2, k - 3), c[1])
    return s.done(c[4])


def pine(c, seed):
    s = Stamp(7, 12); s.r(3, 10, 1, 2, c[3])
    for top in (0, 3, 6): s.p([(3, top), (0 if top else 1, top + 4), (6 if top else 5, top + 4)], c[1]); s.r(2, top + 2, 1, 2, c[0]); s.dot(5 if top else 4, top + 4, c[2])
    return s.done(c[4])


def dead(c, seed):
    s = Stamp(7, 9); s.r(3, 2, 1, 7, c)
    for x, y in ((2, 3), (1, 2), (0, 1), (4, 4), (5, 3), (6, 2), (2, 6), (1, 5)): s.dot(x, y, c)
    return s.im


def house(s, x, y, w, h, c, kind='gable'):
    """Front at x, y (top left of the roof). c = roof, roof light, wall, wall dark, window."""
    roof, top, wall, low, win = c; k = h // 2
    s.r(x + 1, y + k, w - 2, h - k, wall); s.r(x + w - 3, y + k, 2, h - k, low)
    s.p([(x + 2, y), (x + w - 3, y), (x + w - 1, y + k), (x, y + k)], roof); s.r(x + 2, y, w - 4, 1, top)
    s.r(x, y + k, w, 1, INK)
    for i in range(x + 2, x + w - 3, 4): s.r(i, y + k + 2, 1, 2, win)


def tower(s, x, y, w, h, stone, roof=None):
    light, mid, dark = stone
    s.r(x, y, w, h, mid); s.r(x, y, max(1, w // 3), h, light); s.r(x + w - max(1, w // 3), y, max(1, w // 3), h, dark)
    if roof:
        k = w
        s.p([(x + w // 2, y - k), (x - 1, y), (x + w, y)], roof[0]); s.d.line((x + w // 2 + 1, y - k + 2, x + w // 2 + 1, y), roof[1]); s.r(x - 1, y, w + 2, 1, INK)
    else:
        for i in range(x, x + w, 2): s.r(i, y - 1, 1, 1, light)
        s.r(x, y + 1, w, 1, dark)
    s.r(x + w // 2, y + 3, 1, 2, INK)


def village(c, seed):
    s = Stamp(30, 22)
    house(s, 10, 2, 11, 10, c[1]); house(s, 1, 8, 12, 11, c[0]); house(s, 17, 10, 12, 11, c[0])
    return s.done()


def city(c, stone, seed):
    s = Stamp(46, 36)
    tower(s, 20, 11, 6, 14, stone, c[1][:2]); tower(s, 9, 14, 5, 12, stone, c[1][:2]); tower(s, 32, 14, 5, 12, stone, c[1][:2])
    house(s, 12, 14, 11, 10, c[0]); house(s, 24, 15, 11, 10, c[1]); house(s, 4, 18, 11, 10, c[1]); house(s, 31, 18, 11, 10, c[0])
    s.r(2, 27, 42, 7, stone[1]); s.r(2, 27, 42, 1, stone[0]); s.r(2, 32, 42, 2, stone[2])
    for i in range(2, 44, 3): s.r(i, 26, 2, 1, stone[0])
    s.r(20, 29, 6, 5, INK); s.r(21, 30, 4, 4, (70, 48, 36))
    for x in (0, 41): tower(s, x, 23, 5, 12, stone)
    return s.done()


def castle(stone, red, seed):
    s = Stamp(60, 54)
    tower(s, 24, 14, 12, 30, stone); tower(s, 12, 18, 9, 26, stone); tower(s, 39, 18, 9, 26, stone)
    tower(s, 27, 11, 5, 5, stone, red); tower(s, 18, 25, 5, 8, stone, red); tower(s, 37, 25, 5, 8, stone, red)
    s.r(6, 34, 48, 15, stone[1]); s.r(6, 34, 48, 1, stone[0]); s.r(6, 46, 48, 3, stone[2])
    for i in range(6, 54, 3): s.r(i, 33, 2, 1, stone[0])
    for x, y in ((9, 38), (17, 42), (40, 39), (48, 43), (22, 38)): s.r(x, y, 3, 1, stone[2])
    s.r(25, 38, 10, 11, INK); s.r(26, 40, 8, 9, (64, 44, 36)); s.r(29, 40, 1, 9, INK)
    tower(s, 0, 28, 9, 24, stone); tower(s, 51, 28, 9, 24, stone)
    return s.done()


def ashford(c, stone, seed):
    """The town from its art in the game: red and slate roofs, timber walls, the big Guild in the middle, the castle gate behind."""
    s = Stamp(76, 56)
    tower(s, 26, 4, 7, 18, stone); tower(s, 43, 4, 7, 18, stone); s.r(33, 9, 10, 12, stone[1]); s.r(33, 9, 10, 1, stone[0]); s.r(35, 12, 6, 9, INK)
    for x, y, k in ((12, 12, 0), (54, 12, 1), (4, 19, 1), (62, 19, 0), (17, 21, 0), (50, 20, 0)): house(s, x, y, 12, 11, c[k])
    # the Guild
    house(s, 22, 22, 33, 18, c[1]); s.p([(38, 16), (30, 28), (47, 28)], c[1][0]); s.p([(38, 19), (33, 28), (44, 28)], stone[1]); s.r(33, 28, 12, 12, stone[1]); s.r(37, 22, 3, 3, INK)
    s.r(36, 32, 6, 8, INK); s.r(37, 33, 4, 7, (100, 64, 40)); s.r(31, 30, 2, 6, (150, 44, 48)); s.r(45, 30, 2, 6, (150, 44, 48))
    for x, y, k in ((3, 29, 0), (61, 29, 1), (11, 36, 1), (54, 36, 0)): house(s, x, y, 12, 11, c[k])
    s.r(3, 46, 70, 6, stone[1]); s.r(3, 46, 70, 1, stone[0]); s.r(3, 50, 70, 2, stone[2]); s.r(34, 46, 9, 6, (150, 126, 96))
    for i in range(3, 73, 3):
        if not 32 < i < 43: s.r(i, 45, 2, 1, stone[0])
    for x in (0, 29, 43, 70): tower(s, x, 42, 5, 12, stone)
    return s.done()


def elven(c, seed):
    white, teal = c; s = Stamp(64, 66)
    for x, y, w, h in ((29, 20, 7, 34), (18, 28, 6, 28), (41, 28, 6, 28), (9, 36, 5, 22), (50, 36, 5, 22), (24, 36, 5, 22), (37, 36, 5, 22)):
        tower(s, x, y, w, h, white); s.p([(x + w // 2, y - w * 2), (x - 1, y), (x + w, y)], teal[0]); s.d.line((x + w // 2 + 1, y - w * 2 + 3, x + w // 2 + 1, y), teal[1]); s.r(x - 1, y, w + 2, 1, INK)
    s.r(4, 54, 56, 8, white[1]); s.r(4, 54, 56, 1, white[0]); s.r(4, 60, 56, 2, white[2])
    for x in (10, 20, 40, 50): s.d.pieslice((x, 55, x + 6, 67), 180, 360, INK)
    s.d.pieslice((28, 53, 38, 69), 180, 360, INK)
    return s.done()


def watch(stone):
    s = Stamp(11, 20); tower(s, 2, 6, 7, 14, stone); s.r(0, 2, 11, 5, stone[1]); s.r(0, 2, 11, 1, stone[0])
    for i in (0, 4, 8): s.r(i, 0, 3, 2, stone[0])
    return s.done()


def mine(c, seed):
    """The dwarves' mountain: a large peak with a lit gate in it."""
    im = mountain(58, 46, c, seed, .2); d = ImageDraw.Draw(im)
    d.rectangle((22, 29, 37, 47), INK); d.rectangle((23, 30, 36, 31), c[0]); d.rectangle((24, 33, 35, 46), (60, 36, 30)); d.rectangle((27, 36, 32, 46), (234, 149, 30)); d.rectangle((29, 39, 30, 46), (248, 199, 62))
    return im


def ship(c):
    s = Stamp(26, 24); sail, shade, wood = c
    s.p([(1, 17), (24, 15), (21, 22), (4, 22)], wood); s.r(3, 19, 19, 1, tuple(v * 2 // 3 for v in wood))
    for x, y, w, h in ((3, 7, 6, 9), (10, 2, 7, 13), (18, 6, 5, 8)): s.r(x + w // 2, y - 1, 1, h + 3, INK); s.p([(x, y), (x + w, y), (x + w + 1, y + h), (x + 1, y + h)], sail); s.r(x + w - 1, y + 1, 2, h - 1, shade)
    return s.done()


def serpent(c):
    """Two humps, a tail and a head above the waves."""
    s = Stamp(56, 26); body, back = c
    for x, w, h in ((11, 15, 9), (26, 17, 13)):
        s.d.pieslice((x, 26 - h, x + w, 26 + h), 180, 360, back); s.d.pieslice((x + 1, 26 - h + 2, x + w - 1, 26 + h), 180, 360, body); s.d.pieslice((x + 5, 26 - h + 6, x + w - 5, 26 + h), 180, 360, (0, 0, 0, 0))
        for i in range(x + 4, x + w - 3, 4): s.r(i, 26 - h - 2, 2, 2, back)
    s.p([(5, 25), (9, 25), (6, 17), (1, 13), (0, 17), (4, 19)], body)
    s.p([(43, 25), (49, 25), (48, 14), (55, 13), (55, 9), (49, 5), (44, 6), (42, 13)], body); s.p([(43, 25), (45, 25), (43, 13), (45, 7), (42, 4), (40, 12)], back)
    s.r(50, 9, 1, 1, INK); s.d.line((51, 13, 55, 13), INK)
    return s.done()


def wyrm(c):
    """A small dragon in flight, our own: long neck, two bat wings."""
    s = Stamp(52, 40); body, wing, dark = c
    s.p([(24, 20), (8, 2), (4, 14), (0, 16), (6, 20), (6, 26), (13, 23), (18, 27)], wing); s.p([(28, 20), (42, 0), (47, 11), (51, 14), (45, 18), (45, 24), (38, 21), (33, 26)], wing)
    for a, b in (((24, 20), (8, 2)), ((24, 20), (4, 14)), ((24, 21), (6, 24)), ((28, 20), (42, 0)), ((28, 20), (47, 11)), ((28, 21), (45, 22))): s.d.line([(a[0] + 1, a[1] + 1), (b[0] + 1, b[1] + 1)], dark)
    s.p([(23, 15), (29, 15), (31, 26), (26, 33), (21, 26)], body); s.p([(24, 16), (23, 8), (18, 5), (19, 3), (25, 4), (28, 9), (28, 16)], body)
    s.d.line([(27, 33), (30, 37), (36, 38), (41, 35)], body, 2); s.dot(21, 4, INK)
    return s.done()


# ------------------------------------------------------------ where things stand (draft pixels)

BROWN = [(30, 70, 1.5), (100, 75, 1.4), (175, 60, 1.3), (245, 65, 1.4), (20, 130, 1.3), (30, 185, 1.3), (35, 230, 1.2), (95, 225, 1.2), (150, 215, .9), (835, 60, 1.1), (800, 130, 1.3), (845, 150, 1.1), (740, 160, 1.2),
         (600, 165, 1.0), (690, 235, 1.1), (735, 230, 1), (650, 255, .8), (620, 290, 1.2), (305, 305, .9), (370, 295, .9), (435, 300, 1), (350, 335, .8), (495, 320, .8), (255, 365, 1.1), (385, 375, 1), (455, 345, .9), (320, 375, .8), (185, 485, 1), (225, 450, .9),
         (850, 370, 1), (885, 395, .9), (845, 435, 1), (880, 425, .7), (690, 510, .9), (720, 560, .9), (745, 560, .8), (690, 565, .7), (965, 575, .9), (1000, 570, .8),
         (1365, 420, 1), (1425, 425, .9), (1415, 475, 1.2), (1560, 690, .9), (1615, 685, 1.1), (1635, 710, .9), (1390, 875, .9), (1400, 925, 1), (1430, 945, .9), (1410, 1045, .9), (1475, 1045, 1), (1440, 1070, .9), (1375, 1095, 1), (1355, 1155, 1.1), (1385, 1205, 1.1),
         (40, 1055, 1.2), (125, 1045, 1.3), (75, 1065, .8), (15, 1315, 1), (50, 1345, 1), (115, 1320, .9)]
ICE = [(1895, 80, 1.5), (1940, 90, 1), (1870, 110, 1), (1870, 220, 1), (1835, 240, 1.1), (1810, 265, 1), (1690, 265, 1.1), (1755, 290, 1.2), (1840, 285, .9), (1650, 320, 1), (1710, 335, 1.2), (1785, 325, 1.1), (1620, 345, .8), (1745, 360, 1), (1700, 385, 1), (1660, 365, .8), (1730, 435, 1.2), (1695, 440, .9)]
DARK = [(940, 1260, 1.3), (990, 1245, 1.4), (900, 1310, 1.2), (975, 1310, 1.3), (1080, 1300, 1.5), (1040, 1290, 1), (890, 1375, 1.1), (1345, 1325, 1.4), (1400, 1355, 1.4), (1455, 1385, 1.3), (1410, 1405, 1.2), (1500, 1400, 1.2), (1545, 1410, 1.1), (1590, 1390, 1.2), (1640, 1350, 1.2), (950, 1445, 1.3), (925, 1480, 1.2), (985, 1478, 1), (1845, 1455, 1.5), (1870, 1495, 1.3), (1810, 1495, 1)]
SNOWPINES = [(570, 5, 805, 120, 120), (200, 70, 300, 140, 26), (0, 240, 75, 330, 26), (215, 300, 275, 375, 16)]
DEADTREES = [(1000, 1380, 1130, 1490, 20), (1080, 1275, 1185, 1345, 14), (1215, 1350, 1385, 1480, 38), (1600, 1420, 1790, 1490, 18)]
BIRCHES = [(1535, 500, 1605, 540, 15)]
CITIES = [(205, 265, 'v'), (700, 318, 'h'), (535, 430, 'h'), (727, 450, 'h'), (842, 612, 'h'), (1480, 740, 'c'), (1725, 762, 'c'), (1317, 860, 'c'), (1775, 875, 'c'), (1605, 975, 'c'), (1400, 1008, 'c'), (1290, 1045, 'c')]
VILLAGES = [(60, 312), (190, 352), (57, 515), (660, 388), (806, 402), (912, 460), (820, 520), (952, 515), (1610, 778), (1690, 828), (1437, 838), (1330, 935), (1532, 960)]
CASTLES = [(102, 430, 'v'), (1090, 437, 'h'), (1552, 885, 'c')]
WATCHES = [(590, 245), (448, 270), (622, 315), (509, 350), (1226, 1105), (1172, 1125), (1318, 1145)]
SHIPS = [(1182, 455), (885, 680), (1400, 720), (1235, 862), (372, 1070), (446, 1090)]
SERPENTS = [(1340, 250, 0), (125, 850, 1), (770, 935, 2), (800, 1310, 0), (670, 1410, 0)]
ROUTES = [[(1200, 490), (1235, 545), (1275, 595), (1325, 630)], [(255, 553), (370, 585), (480, 598), (585, 630), (690, 658), (770, 680), (840, 735), (950, 762), (1065, 767), (1180, 808)],
          [(175, 585), (265, 655), (315, 705), (343, 770), (340, 975)], [(500, 1133), (560, 1175), (650, 1187), (760, 1148), (830, 1075), (880, 1015), (940, 957), (1040, 922), (1140, 902), (1195, 878)]]
ASHFORD = (1632, 608)
FOOD = [(1752, 590)]  # the lone small church east of Ashford

# ------------------------------------------------------------ the looks

LOOKS = {
    'land': dict(sea=('21305b', '253763', '2f497b', '416b9f'), foam='83b0d0', wave='34507f', grass=('7f7c30', '8b8836', '767229'), snow=('b9c3cf', 'c8d1da', 'a7b2c1'), ash=('3c3a42', '45424a', '333139'), fields='9b9140',
                 sand='b59a71', cliff=('7f624c', '5b4438'), icecliff=('83889c', '64677e'), ashcliff=('2c2a33', '232129'),
                 brown=('b08a62', '8d6748', '66493a', 'd9cdb4', 'a8957c'), ice=('a7b6c8', '7f8ca6', '56627f', 'f0f4f6', 'b7c6d8'), dark=('64626e', '4c4a56', '35333e', '8c8a94', '605e6a'),
                 tree=('797d27', '5e6624', '465125', '654742', '1f2a18'), pine=('a7bcc4', '5f7c84', '41596a', '654742', '1e2a36'), elf=('3d6a44', '2b5236', '1f3c2c', '654742', '13241c'), bare='5c5258', birch=('b9a55a', '97853f', '75682f', 'd8d2c4', '3a3424'),
                 roofs=[('8a3b34', 'a8503f', 'd2bd98', 'a98f70', '33313c'), ('4b5468', '65708a', 'cdb994', 'a38a6c', '33313c')], stone=('a7a39c', '837f7c', '5c5a5f'), red=('8a2f33', '5f2029'),
                 ship=('e4dcc6', 'b8ab92', '6a4838'), route='c9c2b0', river='2f497b'),
}


def shade(look, f):
    """A whole look recoloured: f takes and gives an rgb colour."""
    def go(v):
        if isinstance(v, str): return '%02x%02x%02x' % tuple(max(0, min(255, round(c))) for c in f(hx(v)))
        return type(v)(go(x) for x in v)
    return {k: go(v) for k, v in look.items()}


def ramp(stops):
    def f(c):
        l = (.3 * c[0] + .59 * c[1] + .11 * c[2]) / 255 * (len(stops) - 1); i = min(int(l), len(stops) - 2); t = l - i
        return tuple(stops[i][k] * (1 - t) + stops[i + 1][k] * t for k in range(3))
    return f


def mixed(stops, keep):
    g = ramp(stops)
    return lambda c: tuple(a * (1 - keep) + b * keep for a, b in zip(g(c), c))


# paper: the browns of the altar's map, water in its blue grey, a little of the real colours kept
LOOKS['paper'] = shade(LOOKS['land'], mixed([(62, 44, 36), (120, 90, 66), (176, 148, 112), (206, 182, 146), (232, 216, 188)], .22))
LOOKS['paper'].update(sea=('8a9696', '919c9a', '9da69f', 'b0b3a4'), foam='d8c8a2', wave='7b8888', grass=('cdb58c', 'd4bd96', 'c5ab81'), fields='d8c49c', snow=('dfd3bb', 'e7dcc7', 'd4c7ad'), ash=('8d7662', '967f6a', '826b58'), sand='dccba6',
                      cliff=('9a7856', '785a42'), icecliff=('a89a84', '86796a'), ashcliff=('60493c', '4b382f'), route='5f4534', river='8a9696')
# night: cold blue and violet, the lit windows stay warm
LOOKS['night'] = shade(LOOKS['land'], mixed([(14, 14, 28), (36, 38, 66), (70, 78, 116), (122, 136, 172), (206, 218, 236)], .3))
LOOKS['night'].update(sea=('12142a', '151831', '1b2140', '28325a'), foam='5d78a8', wave='222a4c', grass=('3a4660', '414e69', '333e57'), fields='4a5670', sand='7a86a0', river='1b2140', route='9fb0d0')


def paint(name):
    C = {}
    def conv(v): return hx(v) if isinstance(v, str) else [conv(x) for x in v]
    C = {k: conv(v) for k, v in LOOKS[name].items()}
    rnd = random.Random(105)
    land, draft = land_mask()

    ax, ay = ASHFORD[0] * K, ASHFORD[1] * K

    # water
    im = Image.new('RGB', (W, H), C['sea'][0]); n = noise(1, 40)
    im.paste(C['sea'][1], (0, 0), above(n, 140))
    near = box_blur(land, 14); im.paste(C['sea'][2], (0, 0), above(ImageChops.add(near, noise(2, 12).point(lambda p: p // 10)), 44)); im.paste(C['sea'][3], (0, 0), above(box_blur(land, 5), 40))
    d = ImageDraw.Draw(im)
    for _ in range(620):
        x, y = rnd.randrange(W), rnd.randrange(H)
        if near.getpixel((x, y)) < 30: k = rnd.choice((3, 5, 7)); d.line((x, y, x + k, y), C['wave']); d.point((x - 1, y + 1), C['wave']); d.point((x + k + 1, y + 1), C['wave'])
    im.paste(C['foam'], (0, 0), land.filter(ImageFilter.MaxFilter(5)))
    im.paste(C['sea'][3], (0, 0), ImageChops.multiply(land.filter(ImageFilter.MaxFilter(5)), above(noise(9, 5), 150)))

    # ground: three kinds of land with rough borders
    ground = Image.new('RGB', (W, H), C['grass'][0]); big, mid, small = noise(11, 34), noise(12, 15), noise(13, 6)
    def three(c, mask=None):
        g = Image.new('RGB', (W, H), c[0]); g.paste(c[1], (0, 0), above(ImageChops.add(big, small, 2), 142)); g.paste(c[2], (0, 0), above(ImageChops.add(mid, small, 2), 158))
        return g
    ground = three(C['grass'])
    zone = {}
    for key, polys in {'snow': [[(-20, -20), (900, -20), (905, 120), (850, 205), (640, 215), (560, 240), (480, 265), (300, 300), (220, 345), (200, 440), (130, 520), (-20, 620)], [(1440, 300), (2020, -20), (2020, 455), (1780, 462), (1710, 448), (1650, 412), (1600, 420), (1550, 392), (1440, 410)]],
                       'ash': [[(820, 1170), (1130, 1160), (1290, 1200), (1480, 1240), (2020, 1240), (2020, 1520), (820, 1520)]]}.items():
        z = Image.new('L', (W, H)); zd = ImageDraw.Draw(z)
        for q in polys: zd.polygon([(x * K, y * K) for x, y in q], fill=255)
        zone[key] = rough(z, 9, mid); ground.paste(three(C[key]), (0, 0), zone[key])
    cliff = Image.new('RGB', (W, H), C['cliff'][0]); cliff.paste(C['icecliff'][0], (0, 0), zone['snow']); cliff.paste(C['ashcliff'][0], (0, 0), zone['ash'])
    low = Image.new('RGB', (W, H), C['cliff'][1]); low.paste(C['icecliff'][1], (0, 0), zone['snow']); low.paste(C['ashcliff'][1], (0, 0), zone['ash'])
    im.paste(INK, (0, 0), land.filter(ImageFilter.MaxFilter(3)))
    def up(k): q = ImageChops.offset(land, 0, -k); q.paste(land.crop((0, H - k, W, H)), (0, H - k)); return q
    top = ImageChops.darker(land, up(4)); im.paste(low, (0, 0), land); im.paste(cliff, (0, 0), ImageChops.darker(land, up(2)))
    im.paste(C['sand'], (0, 0), top); im.paste(ground, (0, 0), ImageChops.darker(top, top.filter(ImageFilter.MinFilter(3))))
    d = ImageDraw.Draw(im)
    inner = land.filter(ImageFilter.MinFilter(9))
    g = C['grass']
    for _ in range(2600):   # tufts
        x, y = rnd.randrange(W), rnd.randrange(H)
        if inner.getpixel((x, y)):
            c = C['snow'] if zone['snow'].getpixel((x, y)) else C['ash'] if zone['ash'].getpixel((x, y)) else g
            d.line((x, y, x + 1, y), c[2]); d.point((x + rnd.choice((0, 1)), y - 1), c[1] if rnd.random() < .5 else c[2])

    def dashes(pts, c, step=11, size=5, w=2):
        run = 0
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            x0, y0, x1, y1 = (v * K for v in (x0, y0, x1, y1)); n = max(1, ((x1 - x0) ** 2 + (y1 - y0) ** 2) ** .5); s = 0.
            while s < n:
                if run % step < size: px, py = x0 + (x1 - x0) * s / n, y0 + (y1 - y0) * s / n; d.rectangle((round(px), round(py), round(px) + w - 1, round(py) + w - 1), c)
                s += 1; run += 1
    for r in ROUTES: dashes(r, C['route'])
    road = C['sand']
    def path(pts):
        q = [(x * K, y * K) for x, y in pts]
        for o, c in ((1, C['cliff'][0]), (0, road)): d.line([(x, y + o) for x, y in q], c, 3, 'curve')
    path([(1632, 622), (1640, 650), (1668, 700), (1660, 740), (1610, 790), (1570, 850), (1552, 890)]); path([(1552, 890), (1480, 920), (1400, 905), (1330, 860)])
    d.rectangle((ax - 4, ay + 2, ax + 4, ay + 16), (110, 80, 58)); d.rectangle((ax - 3, ay + 2, ax + 3, ay + 15), C['sand'])  # the way in over the water

    # everything that stands, back to front
    things = []
    def put(x, y, s, half=True): things.append((y * K, x * K, s))
    for i, (x, y, k) in enumerate(BROWN): put(x, y, mountain(round(38 * k), round(31 * k), C['brown'], i + 3, .26))
    for i, (x, y, k) in enumerate(ICE): put(x, y, mountain(round(38 * k), round(34 * k), C['ice'], i + 40, .5))
    for i, (x, y, k) in enumerate(DARK): put(x, y, mountain(round(38 * k), round(36 * k), C['dark'], i + 70, .15))
    put(790, 248, mine(C['brown'], 5))
    busy = [(x, y, 46, 40) for x, y, _ in CITIES] + [(x, y, 34, 26) for x, y in VILLAGES] + [(x, y, 62, 60) for x, y, _ in CASTLES] + [(ASHFORD[0], ASHFORD[1], 84, 64), (225, 1185, 84, 84)] + [(x, y, 34, 26) for x, y in ((95, 1150), (360, 1185), (225, 1268))] + [(x, y, 16, 24) for x, y in WATCHES] + [(1585, 700, 26, 20), (1390, 905, 26, 20)]
    def free(x, y): return not any(abs(x - a * K) < w / 2 + 3 and -h - 1 < y - b * K < 7 for a, b, w, h in busy) and inner.getpixel((min(W - 1, max(0, int(x))), min(H - 1, max(0, int(y)))))
    trees = [leaf(C['tree'], i, i % 3 == 0) for i in range(6)]; elf = [leaf(C['elf'], i, i % 2 == 0) for i in range(5)]; pines = [pine(C['pine'], 0)]; births = [leaf(C['birch'], i) for i in range(3)]; bare = [dead(C['bare'], 0)]
    # forests where the draft has them
    green = Image.new('L', (W, H)); gp, dp = green.load(), draft.load()
    for y in range(H):
        for x in range(W):
            R, G, B = dp[x, y]
            if R + G + B < 235 and G > B + 14 and G >= R - 4: gp[x, y] = 255
    green = box_blur(green, 3)
    for y in range(6, H, 7):
        for x in range(4 + y % 3 * 3, W, 8):
            p, q = x + rnd.randint(-2, 2), y + rnd.randint(-2, 2)
            if not (0 <= p < W and 0 <= q < H) or green.getpixel((p, q)) < 62 or not free(p, q) or zone['ash'].getpixel((p, q)): continue
            things.append((q, p, rnd.choice(elf if p < 330 and q > 600 else trees)))
    for x in range(8, 300, 9):   # Sylvaren is woodland
        for y in range(655, 860, 9):
            p, q = x + rnd.randint(-3, 3), y + rnd.randint(-3, 3)
            if big.getpixel((p, q)) + (40 if p < 210 else 0) > 150 and free(p, q) and green.getpixel((p, q)) < 62 and rnd.random() < .75: things.append((q, p, rnd.choice(elf)))
    for spots, kind in ((SNOWPINES, pines), (DEADTREES, bare), (BIRCHES, births)):
        for x0, y0, x1, y1, n in spots:
            for _ in range(n):
                p, q = rnd.uniform(x0, x1) * K, rnd.uniform(y0, y1) * K
                if free(p, q): things.append((q, p, rnd.choice(kind)))
    R = C['roofs']; holy = [[hx('a08a5a') if name == 'land' else R[1][0], hx('c0a86e') if name == 'land' else R[1][1]] + R[0][2:], R[0]]
    for x, y, k in CITIES: put(x, y, city({'v': [R[1], R[1]], 'h': holy, 'c': R}[k], C['stone'], 0))
    for i, (x, y) in enumerate(VILLAGES): put(x, y, village(R if i % 2 else R[::-1], i))
    for x, y, k in CASTLES: put(x, y, castle(C['stone'], C['red'] if k != 'v' else R[1][:2], 0))
    for x, y in WATCHES: put(x, y, watch(C['stone']))
    white = [C['snow'][1], C['snow'][0], C['snow'][2]]; teal = [C['elf'][0], C['elf'][1]]
    put(225, 1185, elven((white, teal), 0))
    for x, y in ((95, 1150), (360, 1185), (225, 1268)): put(x, y, village([teal + [white[0], white[2], INK]] * 2, 1))
    for x, y in FOOD: put(x, y, village(R, 2))
    put(ASHFORD[0], ASHFORD[1] + 6, ashford(R, C['stone'], 0))
    for x, y in SHIPS: put(x, y, ship(C['ship']))
    tint = lambda c: mixed([(14, 14, 28), (36, 38, 66), (70, 78, 116), (122, 136, 172), (206, 218, 236)], .4)(c) if name == 'night' else mixed([(62, 44, 36), (120, 90, 66), (176, 148, 112), (206, 182, 146)], .2)(c) if name == 'paper' else c
    T = lambda *v: [tuple(round(k) for k in tint(hx(c))) for c in v]
    for x, y, k in SERPENTS: put(x, y, serpent(T(*(('398ba9', '56bfd3'), ('bb814c', 'd7a583'), ('494b62', '822a33'))[k])))
    put(1930, 325, wyrm(T('bb814c', '995e39', '754430')))
    for y, x, s in sorted(things, key=lambda t: t[0]): im.paste(s, (round(x - s.width / 2), round(y - s.height)), s)
    return im


if __name__ == '__main__':
    import sys
    for n in sys.argv[1:] or LOOKS: paint(n).save(f'{HERE}map_{n}.png'); print(n)
