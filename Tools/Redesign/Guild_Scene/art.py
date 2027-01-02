"""Draws the game art of card 107 into ../Guild_Hall/final: the crystal close up (E, breaking, D), the box stamp and the speech bubble. py -3.14 -B art.py, then Build Guild Hall.
The close-up is drawn on 320x180 and shown twice as large, like the talk faces. Flat steps, no soft light; only the hall behind it is blurred."""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops, ImageEnhance
H = os.path.dirname(os.path.abspath(__file__)); G = os.path.join(H, '..', 'Guild_Hall'); O = os.path.join(G, 'final')
sys.path.insert(0, G)
import hall
INK, NAVY = (24, 20, 26, 255), (20, 28, 58, 255)
save = lambda n, im: im.save(os.path.join(O, n + '.png'))
new = lambda w, h: Image.new('RGBA', (w, h))

# --- the hall behind: the desk and the clerk, out of focus. Wider than the picture, for wide screens
view = hall.room(); x, y = 324, 72
back = view.crop((x - 107, y - 45, x + 107, y + 45)).convert('RGB').resize((428, 180), Image.BICUBIC).filter(ImageFilter.GaussianBlur(3))
save('Close_Back', ImageEnhance.Brightness(back).enhance(.5).quantize(48, dither=Image.NONE).convert('RGBA'))

# --- the stone, 84 x 180, its middle at x 42; the letter's middle at y 86
W, MID = 84, 42
OUT = [(42, 11), (71, 46), (78, 88), (60, 131), (42, 143), (24, 131), (6, 88), (13, 46)]
IN = [(24, 50), (60, 50), (66, 88), (54, 124), (30, 124), (18, 88)]
TONES = {  # shadow, dark, middle, light, highlight, the large front facet
    'pale': ((98, 128, 148), (122, 156, 176), (156, 192, 208), (192, 222, 232), (236, 248, 252), (72, 96, 114)),
    'blue': ((34, 66, 158), (46, 92, 196), (62, 124, 234), (104, 170, 250), (196, 226, 255), (22, 40, 104))}
GOLD = ((122, 82, 38), (190, 138, 58), (236, 190, 96), (255, 228, 150))
def stone(kind):
    im = new(W, 180); d = ImageDraw.Draw(im); s, k, m, l, h, f = TONES[kind]
    d.polygon([(12, 125), (72, 125), (66, 141), (52, 148), (32, 148), (18, 141)], fill=INK)             # the cup
    d.polygon([(14, 127), (70, 127), (64, 140), (51, 146), (33, 146), (20, 140)], fill=GOLD[1])
    d.polygon([(14, 127), (30, 127), (36, 146), (33, 146), (20, 140)], fill=GOLD[2]); d.polygon([(60, 127), (70, 127), (64, 140), (55, 144)], fill=GOLD[0])
    d.line((15, 127, 26, 127), fill=GOLD[3])
    d.rectangle((34, 147, 50, 164), fill=INK); d.rectangle((36, 147, 48, 164), fill=GOLD[1]); d.rectangle((36, 147, 39, 164), fill=GOLD[2]); d.rectangle((46, 147, 48, 164), fill=GOLD[0])
    d.rectangle((31, 153, 53, 157), fill=INK); d.rectangle((32, 154, 52, 156), fill=GOLD[1]); d.rectangle((32, 154, 39, 156), fill=GOLD[2])
    d.polygon([(16, 172), (27, 162), (57, 162), (68, 172), (68, 179), (16, 179)], fill=INK)
    d.polygon([(18, 173), (28, 164), (56, 164), (66, 173), (66, 179), (18, 179)], fill=GOLD[1]); d.polygon([(18, 173), (28, 164), (38, 164), (34, 179), (18, 179)], fill=GOLD[2])
    d.line((28, 164, 37, 164), fill=GOLD[3])
    grow = [(px + (1 if px > MID else -1 if px < MID else 0), py + (1 if py > 86 else -1)) for px, py in OUT]
    d.polygon(grow, fill=NAVY, outline=NAVY)
    for pts, c in (([OUT[0], OUT[7], IN[0]], l), ([OUT[0], IN[0], IN[1]], h), ([OUT[0], IN[1], OUT[1]], m), ([OUT[7], OUT[6], IN[5], IN[0]], l),
                   ([OUT[1], OUT[2], IN[2], IN[1]], k), ([OUT[6], OUT[5], IN[4], IN[5]], m), ([OUT[2], OUT[3], IN[3], IN[2]], s), ([OUT[5], OUT[4], OUT[3], IN[3], IN[4]], k), (IN, f)):
        d.polygon(pts, fill=c)
    for a, b in zip(IN, IN[1:] + IN[:1]): d.line((a, b), fill=l if a[0] <= MID and b[0] <= 60 else m)
    d.line((17, 52, 12, 78), fill=(255, 255, 255)); d.line((18, 52, 13, 78), fill=h); d.line((11, 82, 11, 86), fill=(255, 255, 255))
    return im

def glyph(c):
    """A broad letter with small feet, 46 high."""
    u = 2.3; w = round((15 if c == 'E' else 16.5) * u); m = Image.new('L', (w, 46)); d = ImageDraw.Draw(m)
    R = lambda a, b, e, f, v=255: d.rectangle((round(a * u), round(b * u), round(e * u) - 1, round(f * u) - 1), fill=v)
    if c == 'E':
        R(0, 0, 15, 3); R(0, 17, 15, 20); R(2, 0, 7, 20); R(7, 8.5, 12, 11.5); R(12.5, 0, 15, 6); R(12.5, 14, 15, 20); R(10, 7, 12, 13)
    else:
        d.ellipse((round(-2 * u), 0, w - 1, 45), fill=255); d.ellipse((round(1 * u), round(3 * u), round(11.5 * u), round(17 * u) - 1), fill=0)
        R(0, 0, 7, 20, 0); R(0, 0, 8, 3); R(0, 17, 8, 20); R(2, 0, 7, 20)
    return m
def grown(m, n):
    """n pixels wider on every side, with round corners"""
    o = Image.new('L', m.size)
    for a in range(-n, n + 1):
        for b in range(-n, n + 1):
            if a * a + b * b <= n * n + 1: o = ImageChops.lighter(o, ImageChops.offset(m, a, b))
    return o
front = Image.new('L', (W, 180)); ImageDraw.Draw(front).polygon([(p[0] + (1 if p[0] < MID else -1), p[1] + (1 if p[1] < 86 else -1)) for p in IN], fill=255)
def lit(m, rims, core):
    """the letter as light: flat steps around it that stay inside the front facet"""
    im = new(W, 180)
    for n, c in rims: im.paste(Image.new('RGBA', im.size, c), (0, 0), ImageChops.multiply(grown(m, n), front))
    im.paste(Image.new('RGBA', im.size, core), (0, 0), m); return im
def centred(c):
    g = glyph(c); m = Image.new('L', (W, 180)); m.paste(g, (MID - g.width // 2 + (1 if c == 'D' else 0), 64)); return m
PALE = ((4, (92, 122, 140, 255)), (2, (136, 172, 188, 255)))
E, D = centred('E'), centred('D')
save('Stone_Pale', stone('pale')); save('Stone_Blue', stone('blue'))
save('Stone_E', lit(E, PALE, (232, 242, 248, 255)))
save('Stone_D', lit(D, ((7, (28, 62, 150, 255)), (4, (44, 104, 214, 255)), (2, (98, 172, 255, 255))), (226, 240, 255, 255)))

# --- it cracks and the E comes apart: four pictures of the whole stone
CRACKS = [[(42, 84), (36, 70), (39, 56), (31, 42), (34, 26)], [(42, 84), (54, 77), (58, 64), (70, 58)], [(42, 84), (43, 99), (38, 113), (42, 134)],
          [(42, 84), (29, 91), (24, 104), (14, 108)], [(42, 84), (55, 97), (52, 108), (63, 120)]]
def cut(line, much):
    """the first part of a line, much = 0 to 1"""
    size = [math.dist(a, b) for a, b in zip(line, line[1:])]; left = sum(size) * much; o = [line[0]]
    for (a, b), n in zip(zip(line, line[1:]), size):
        if left <= 0: break
        t = min(1, left / n); o.append((round(a[0] + (b[0] - a[0]) * t), round(a[1] + (b[1] - a[1]) * t))); left -= n
    return o
# each piece of the letter lies between two cracks
def sectors():
    big = [[(42, 84)] + [(x + (x - 42) * 3, y + (y - 84) * 3) for x, y in (c[-1],)] for c in CRACKS]
    order = sorted(big, key=lambda b: math.atan2(b[1][1] - 84, b[1][0] - 42)); o = []
    for a, b in zip(order, order[1:] + order[:1]):
        s, e = (math.atan2(q[1][1] - 84, q[1][0] - 42) for q in (a, b)); e += 2 * math.pi if e <= s else 0
        m = Image.new('L', (W, 180)); arc = [(42 + math.cos(s + (e - s) * i / 8) * 300, 84 + math.sin(s + (e - s) * i / 8) * 300) for i in range(9)]
        ImageDraw.Draw(m).polygon([(42, 84)] + arc, fill=255); o.append((m, (s + e) / 2))
    return o
for n, (much, off, kind, core) in enumerate(((.45, 0, 'pale', (232, 242, 248)), (1, 1, 'pale', (240, 248, 255)), (1, 4, 'blue', (214, 234, 255)), (1, 8, 'blue', (150, 200, 255)))):
    im = stone(kind); m = Image.new('L', (W, 180)); rnd = random.Random(5)
    for part, way in sectors():
        q = ImageChops.multiply(E, part); m = ImageChops.lighter(m, ImageChops.offset(q, round(math.cos(way) * off), round(math.sin(way) * off)))
    if n == 3: # it falls to dust
        px = m.load()
        for v in range(0, 180, 2):
            for u in range(0, W, 2):
                if rnd.random() < .45: m.paste(0, (u, v, u + 2, v + 2))
    m = ImageChops.multiply(m, front); im.alpha_composite(lit(m, PALE[1:] if kind == 'pale' else ((1, (62, 124, 234, 255)),), core + (255,)))
    d = ImageDraw.Draw(im)
    for c in CRACKS:
        c = cut(c, much)
        if n > 0:
            for o in (-1, 1): d.line([(a + o, b) for a, b in c], fill=(98, 172, 255))
        d.line(c, fill=(255, 255, 255))
    save('Stone_Break_%d' % n, im)

# --- light behind the stone, white: the game colours it. Rings, and the rays of D. 428 x 180, the letter's middle in the middle of both
def rings(radii):
    im = new(428, 180)
    for r, a in radii: ImageDraw.Draw(im).ellipse((214 - r, 86 - r, 213 + r, 85 + r), fill=(255, 255, 255, a))
    return im
save('Close_Rings', rings(((100, 16), (82, 30), (64, 48))))
ray = new(428, 180); d = ImageDraw.Draw(ray)
for a in range(15, 375, 30):
    wide = 5 if a % 60 == 15 else 2.5
    d.polygon([(214, 86)] + [(214 + math.cos(math.radians(a + o)) * 320, 86 + math.sin(math.radians(a + o)) * 320) for o in (-wide, wide)], fill=(255, 255, 255, 62))
save('Close_Rays', ray)

# --- the box stamp: 112 x 52, one pixel = one pixel of the card. Crooked, with worn spots
RED = (158, 34, 34)
bold = ImageFont.truetype(os.path.join(H, '..', '..', '..', 'Assets', '_Project', 'Fonts', 'MenuCard.ttf'), 16)
m = Image.new('L', (112, 112)); d = ImageDraw.Draw(m)
d.rectangle((5, 33, 106, 78), outline=255, width=3); d.rectangle((10, 38, 101, 73), outline=255)
x = 0; t = Image.new('L', (100, 20))
for c in 'D RANK': # letter by letter, with room between them
    if c == ' ': x += 5; continue
    q = Image.new('L', (30, 20)); d = ImageDraw.Draw(q); d.fontmode = '1'; d.text((2, 2), c, font=bold, fill=255); q = q.crop((q.getbbox()[0], 0, q.getbbox()[2], 20))
    t.paste(q, (x, 0)); x += q.width + 3
t = t.crop(t.getbbox()); t = t.resize((t.width, t.height * 2), 0); m.paste(t, (56 - t.width // 2, 56 - t.height // 2)); print('stamp letters', t.size)
m = m.resize((896, 896), 0).rotate(4, resample=Image.BICUBIC).resize((112, 112), Image.BOX).point(lambda v: 255 if v > 120 else 0)
rnd = random.Random(4); p = m.load(); blot = [[rnd.randrange(150, 256) for _ in range(20)] for _ in range(20)]; im = new(112, 112); o = im.load()
for v in range(112):
    for u in range(112):
        if p[u, v] and rnd.random() > .03: o[u, v] = RED + (255 if blot[v // 6][u // 6] > 175 else 228,) # two strengths of ink
save('Stamp_D', im.crop((0, 26, 112, 86)))

# --- the speech bubble: a sliced paper with an outline, and its tail. Shown at 1 pixel = 1 of 640x360
b = new(12, 12); d = ImageDraw.Draw(b); PAPER = (206, 190, 172, 255)
d.rectangle((1, 0, 10, 11), fill=INK); d.rectangle((0, 1, 11, 10), fill=INK); d.rectangle((2, 1, 9, 10), fill=PAPER); d.rectangle((1, 2, 10, 9), fill=PAPER); save('Speech', b)
b = new(12, 7); d = ImageDraw.Draw(b)
for i in range(6): d.line((i, i, 11 - i, i), fill=INK); d.line((i + 1, i, 10 - i, i), fill=PAPER) if i < 5 else None
save('Speech_Tail', b)

# --- a look at all of it: out/look.png is not kept in git
if len(sys.argv) > 1:
    L = lambda n: Image.open(os.path.join(O, n + '.png')).convert('RGBA'); S = new(3 * 640 + 20, 2 * 360 + 10)
    def scene(parts, tint, a):
        c = L('Close_Back'); 
        for n in (['Close_Rays'] if a > .6 else []) + ['Close_Rings']:
            g = L(n); g = Image.merge('RGBA', [g.getchannel('A').point(lambda v, k=k: k) for k in tint] + [g.getchannel('A').point(lambda v: int(v * a))]); c.alpha_composite(g)
        for n in parts: c.alpha_composite(L(n), (214 - MID, 0))
        return c.crop((54, 0, 374, 180)).resize((640, 360), 0)
    for i, (parts, tint, a) in enumerate(((['Stone_Pale', 'Stone_E'], (168, 205, 222), .6), *(([f'Stone_Break_{n}'], (128, 178, 232), .6) for n in range(4)), (['Stone_Blue', 'Stone_D'], (80, 140, 255), 1))):
        S.paste(scene(parts, tint, a), (i % 3 * 650, i // 3 * 370))
    S.save(sys.argv[1])
