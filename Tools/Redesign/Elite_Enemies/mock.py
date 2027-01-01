"""Card 80: the looks for elite enemies, from the game's own sprites on the dungeon floor (1 art pixel = 4 screen pixels, as in the game at 1080p).
Run: python mock.py   (needs Pillow). Writes A, B, C and D .png"""
import os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops, ImageEnhance
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', ''); ART = R + 'Assets/_Project/Art/'
FONT = ImageFont.truetype(R + 'Assets/_Project/Fonts/Pixel/monogram.ttf', 16)
W, HH, Z = 400, 190, 4
GOLD, LIME, FIRE, FROST = (255, 205, 80), (190, 255, 90), (255, 110, 40), (150, 215, 255)
TILES = Image.open(ART + 'World/Dungeon/dungeon_tiles.png').convert('RGBA')
def sheet(p, x, y, w, h): s = Image.open(p).convert('RGBA').crop((x, y, x + w, y + h)); return s.crop(s.getbbox())
SLIME = sheet(ART + 'Enemy/Slime/Slime_Medium_Blue.png', 0, 0, 32, 32)
SMALL = sheet(ART + 'Enemy/Slime/Slime_Small_Blue.png', 0, 0, 32, 32)
RED = sheet(ART + 'Enemy/Slime/Slime_Medium_Red.png', 0, 0, 32, 32)
BONES = sheet(ART + 'Enemy/Skeleton/Skeleton_Warrior.png', 0, 0, 96, 96)
HERO = sheet(R + 'Tools/Redesign/Swordsman_Game/Body.png', 0, 0, 96, 96)

def floor():
    random.seed(4); o = Image.new('RGBA', (W, HH))
    for y in range(0, HH, 32):
        for x in range(0, W, 32): k = random.randrange(8); o.paste(TILES.crop((k * 32, 64, k * 32 + 32, 96)), (x, y))
    return Image.alpha_composite(o, Image.new('RGBA', o.size, (6, 10, 26, 130)))

def add(o, light):                                              # light is added, as SpriteGlow does
    rgb = ImageChops.add(o.convert('RGB'), light); o.paste(rgb.convert('RGBA'))
def pool(o, x, y, c, r, much):                                  # a pool of light on the floor, in whole pixels and steps
    l = Image.new('RGB', o.size); d = ImageDraw.Draw(l)
    for i in range(6, 0, -1):
        f = much * (7 - i) / 6; d.ellipse((x - r * i / 6, y - r * .55 * i / 6, x + r * i / 6, y + r * .55 * i / 6), tuple(int(v * f) for v in c))
    add(o, l)
def shape(s, pad=3):
    m = Image.new('L', (s.width + 2 * pad, s.height + 2 * pad)); m.paste(s.split()[3].point(lambda a: 255 if a > 200 else 0), (pad, pad)); return m
def rim(s, c, soft=True):                                       # one clear pixel around the body, one faint one outside it
    m = shape(s); one = m.copy(); two = m.copy()
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): one = ImageChops.lighter(one, ImageChops.offset(m, dx, dy))
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): two = ImageChops.lighter(two, ImageChops.offset(one, dx, dy))
    o = Image.new('RGBA', m.size)
    if soft: o.paste(c + (90,), (0, 0), ImageChops.subtract(two, one))
    o.paste(c + (255,), (0, 0), ImageChops.subtract(one, m)); return o
def put(o, s, x, y, shadow=True):
    if shadow:
        sh = Image.new('RGBA', o.size); ImageDraw.Draw(sh).ellipse((x - s.width * .42, y - 3, x + s.width * .42, y + 2), (0, 0, 0, 95)); o.alpha_composite(sh)
    o.alpha_composite(s, (int(x - s.width / 2), int(y - s.height)))
def ghost(s, c, a): g = Image.new('RGBA', s.size, c + (a,)); g.putalpha(s.split()[3].point(lambda v: a if v > 200 else 0)); return g
def warm(s, c, much):                                           # the body itself glows
    r = Image.blend(s.convert('RGB'), Image.new('RGB', s.size, c), much); r = ImageEnhance.Brightness(r).enhance(1.25).convert('RGBA'); r.putalpha(s.split()[3]); return r

def elite(o, s, x, y, twist, c, look):
    w, h = s.width, s.height
    pool(o, x, y - 1, c, w * (1.25 if look != 'C' else 0.9), .30 if look != 'C' else .16)
    if twist == 'fast':
        for i, a in ((3, 45), (2, 80), (1, 130)): put(o, ghost(s, c, a), x - i * 7, y, False)
    body = warm(s, c, .42) if look == 'C' else s
    put(o, body, x, y)
    if look == 'D': put(o, ghost(s, c, 64), x, y, False)            # a thin coat of the colour: 25%
    if look != 'C': r = rim(s, c); o.alpha_composite(r, (int(x - w / 2) - 3, int(y - h) - 3))
    d = ImageDraw.Draw(o)
    if twist == 'burst':                                        # embers rise from it
        for dx, dy, k in ((-9, -4, 1), (-4, 5, 2), (2, 9, 1), (7, 3, 2), (11, 10, 1), (-12, 7, 1), (5, 15, 1)):
            d.rectangle((x + dx, y - h - dy, x + dx + k - 1, y - h - dy + k - 1), (255, 190, 90) if k == 2 else FIRE)
    if twist == 'shield':                                       # a bubble in front of the body
        b = Image.new('RGBA', o.size); e = ImageDraw.Draw(b); rx, ry = w / 2 + 7, h / 2 + 7; cy = y - h / 2
        box = tuple(int(v) for v in (x - rx, cy - ry, x + rx, cy + ry)); col = c if look != 'A' else GOLD
        e.ellipse(box, col + (38,), col + (235,)); e.arc((box[0] + 3, box[1] + 3, box[2] - 3, box[3] - 3), 195, 255, (255, 255, 255, 220)); o.alpha_composite(b)

def scene(look, name):
    o = floor(); col = (GOLD,) * 3 if look == 'A' else (LIME, FIRE, FROST)
    for i, (t, k) in enumerate((('fast', 'FAST'), ('burst', 'EXPLODES'), ('shield', 'SHIELDED'))):
        x = 145 + i * 95
        elite(o, SLIME, x, 74, t, col[i], look); elite(o, BONES, x, 152, t, col[i], look)
    if look == 'D': elite(o, RED, 374, 74, 'burst', FIRE, look); elite(o, RED, 374, 110, 'fast', LIME, look)
    put(o, SLIME, 62, 74); put(o, BONES, 62, 152); put(o, SMALL, 28, 78); put(o, HERO, 22, 152)
    big = o.resize((W * Z, HH * Z), 0); f = Image.new('RGBA', (W, 24), (16, 18, 28, 255)); d = ImageDraw.Draw(f); d.fontmode = '1'
    d.text((8, 16), name, (255, 255, 255), FONT, 'ls')
    g = Image.new('RGBA', (W, 18), (16, 18, 28, 255)); d = ImageDraw.Draw(g); d.fontmode = '1'
    for x, t in ((45, 'ordinary'), (145, 'fast'), (240, 'explodes'), (335, 'shielded')): d.text((x, 13), t, (200, 205, 220), FONT, 'ms')
    out = Image.new('RGB', (W * Z, (HH + 42) * Z)); out.paste(f.resize((W * Z, 24 * Z), 0).convert('RGB'), (0, 0)); out.paste(g.resize((W * Z, 18 * Z), 0).convert('RGB'), (0, 24 * Z)); out.paste(big.convert('RGB'), (0, 42 * Z))
    return out

for l, f, n in (('A', 'A_One_Gold.png', 'A: every elite glows gold'), ('B', 'B_Colour_Per_Twist.png', 'B: the colour says the twist'), ('C', 'C_Glowing_Body.png', 'C: the body itself glows'), ('D', 'D_Edge_And_Body.png', 'D: coloured edge and a light tint on the body')):
    scene(l, n).save(os.path.join(H, f))
