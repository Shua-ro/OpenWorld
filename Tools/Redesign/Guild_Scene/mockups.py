"""Draws the mockups of card 107 (Guild scene: who talks, D Rank, capes) from screenshots in src/. Run: python mockups.py"""
import math, os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops, ImageEnhance
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', 'Assets', '_Project', 'Fonts')
src = lambda n: Image.open(os.path.join(H, 'src', n)).convert('RGB')
mono = lambda s: ImageFont.truetype(os.path.join(R, 'Pixel', 'monogram.ttf'), s)
bold = lambda s: ImageFont.truetype(os.path.join(R, 'MenuCard.ttf'), s)
INK, PAPER, TAB = (24, 20, 26), (206, 190, 172), (38, 36, 46)
BLUE, PALE = (122, 178, 255), (232, 238, 246)
talk, rank, card = src('talk.png'), src('rank.png'), src('card.png')

def crisp(im, xy, t, font, fill, anchor='la'):
    d = ImageDraw.Draw(im); d.fontmode = '1'; d.text(xy, t, font=font, fill=fill, anchor=anchor)

# --- the hall without the letter, with finished capes
def hall(capes=True):
    b = rank.copy()
    b.paste(rank.crop((1056, 108, 1122, 195)), (936, 108))       # one shutter further on
    if capes:
        d = ImageDraw.Draw(b)
        for x0, x1, y in ((1491, 1566, 621), (1659, 1734, 885)):
            row = b.crop((x0, y - 6, x1, y - 3))
            n = (x1 - x0) // 3
            for c in range(n):
                t = (c + .5) / n * 2 - 1
                drop = round(4.2 * math.sqrt(max(0, 1 - t * t)) + (.9 if c % 7 in (2, 3, 4) else 0))
                px = row.getpixel((c * 3 + 1, 1))
                for r in range(drop):
                    k = .92 - .07 * r
                    d.rectangle((x0 + c * 3, y + r * 3, x0 + c * 3 + 2, y + r * 3 + 2), fill=tuple(int(v * k) for v in px))
                d.rectangle((x0 + c * 3, y + drop * 3, x0 + c * 3 + 2, y + drop * 3 + 2), fill=INK)
        for x0, x1, y in ((1656, 1734, 621), (1494, 1572, 885)):
            d.rectangle((x0 + 15, y - 6, x1 - 16, y - 1), fill=(66, 66, 74))
            d.rectangle((x0 + 3, y, x1 - 4, y + 2), fill=INK)
    return b

def glyph(c, h):
    """A broad letter with small feet, h pixels high, white on black, cut to its own size."""
    u = h / 20; w = round((15 if c == 'E' else 17) * u); m = Image.new('L', (w, h)); d = ImageDraw.Draw(m)
    R_ = lambda a, b, e, f, v=255: d.rectangle((round(a * u), round(b * u), round(e * u) - 1, round(f * u) - 1), fill=v)
    if c == 'E':
        R_(0, 0, 15, 3); R_(0, 17, 15, 20); R_(2, 0, 7, 20); R_(7, 8.5, 12, 11.5); R_(12.5, 0, 15, 6); R_(12.5, 14, 15, 20); R_(10, 7, 12, 13)
    else:
        d.ellipse((round(-1 * u), 0, w - 1, h - 1), fill=255); d.ellipse((round(2 * u), round(3 * u), round(12 * u), round(17 * u) - 1), fill=0)
        R_(0, 0, 7, 20, 0); R_(0, 0, 8, 3); R_(0, 17, 8, 20); R_(2, 0, 7, 20)
    return m

def light(im, spots, dark=.42):
    m = Image.new('L', im.size, int(255 * dark)); d = ImageDraw.Draw(m)
    for x, y, r in spots: d.ellipse((x - r, y - r * .8, x + r, y + r * .8), fill=255)
    m = m.filter(ImageFilter.GaussianBlur(60))
    return ImageChops.multiply(im, Image.merge('RGB', (m, m, m)))

# --- the talk box of the game
F1 = talk.crop((1548, 707, 1872, 1029))
_a = src('adventurer2.png').resize((108, 108), Image.BOX).resize((324, 324), 0).crop((0, 0, 324, 322))
F2 = F1.copy(); F2.paste(_a.crop((18, 18, 306, 306)), (18, 19))
def box(im, left, right, who, words, side):
    d = ImageDraw.Draw(im)
    x0 = 48 + (324 if left else 0); x1 = 1872 - (324 if right else 0)
    d.rectangle((48, 806, 1871, 1028), fill=INK); d.rectangle((51, 809, 1868, 1025), fill=(150, 122, 102)); d.rectangle((54, 812, 1865, 1022), fill=PAPER)
    for f, x, on in ((left, 48, side == 'l'), (right, 1548, side == 'r')):
        if f: im.paste(f if on else ImageEnhance.Brightness(f).enhance(.45), (x, 707))
    crisp(im, (x0 + 54, 838), words, mono(64), (70, 50, 40))
    w = len(who) * 24 + 42
    tx = x0 + 18 if side == 'l' else x1 - 18 - w
    d.rectangle((tx, 776, tx + w, 824), fill=INK); d.rectangle((tx + 3, 779, tx + w - 3, 821), fill=(112, 96, 84)); d.rectangle((tx + 6, 782, tx + w - 6, 818), fill=TAB)
    crisp(im, (tx + 21, 770), who, mono(64), (255, 255, 255))

def marker(im, x, y):
    d = ImageDraw.Draw(im)
    for i, w in enumerate((8, 8, 6, 4, 2)):
        d.rectangle((x - w * 3 - 3, y + i * 6 - 3, x + w * 3 + 2, y + i * 6 + 8), fill=INK)
    for i, w in enumerate((7, 6, 4, 2)):
        d.rectangle((x - w * 3, y + i * 6, x + w * 3 - 1, y + i * 6 + 5), fill=(255, 206, 110))

def bubble(im, x, y, t, tail):
    d = ImageDraw.Draw(im); w = len(t) * 24 + 48; h = 66
    d.rectangle((x + 3, y, x + w - 4, y + h), fill=INK); d.rectangle((x, y + 3, x + w - 1, y + h - 3), fill=INK)
    d.rectangle((x + 6, y + 3, x + w - 7, y + h - 3), fill=PAPER); d.rectangle((x + 3, y + 6, x + w - 4, y + h - 6), fill=PAPER)
    for i in range(5):
        d.rectangle((tail - (5 - i) * 3 - 3, y + h - 3 + i * 3, tail + (5 - i) * 3 + 2, y + h - 1 + i * 3), fill=INK)
        d.rectangle((tail - (5 - i) * 3, y + h - 3 + i * 3, tail + (5 - i) * 3 - 1, y + h - 1 + i * 3), fill=PAPER)
    crisp(im, (x + 24, y - 2), t, mono(64), (70, 50, 40))

ONE, TWO = (1536, 375), (1704, 375)     # the tops of their heads
def who_a(n):
    im = light(hall(), [(1620, 490, 260)])
    if n == 1: box(im, F1, F2, 'Adventurer 1', 'You ask him.', 'l'); marker(im, ONE[0], ONE[1] - 48)
    else: box(im, F1, F2, 'Adventurer 2', 'Ask him to join.', 'r'); marker(im, TWO[0], TWO[1] - 48)
    return im
def who_b(n):
    im = light(hall(), [((ONE if n == 1 else TWO)[0], 440, 130)])
    if n == 1: box(im, None, F1, 'Adventurer 1', 'You ask him.', 'r'); marker(im, ONE[0], ONE[1] - 48)
    else: box(im, None, F2, 'Adventurer 2', 'Ask him to join.', 'r'); marker(im, TWO[0], TWO[1] - 48)
    return im
def who_c(n):
    im = light(hall(), [(1620, 470, 300)], .6)
    if n == 1: bubble(im, 1290, 285, 'You ask him.', ONE[0])
    else: bubble(im, 1440, 285, 'Ask him to join.', TWO[0])
    return im

# --- the crystal close up, drawn on 640 x 360 and shown three times as large
OUT = [(320, 22), (378, 92), (392, 176), (356, 262), (320, 286), (284, 262), (248, 176), (262, 92)]
def crystal(state):
    tint = {'E': (168, 205, 222), 'crack': (128, 178, 232), 'D': (66, 128, 240)}[state]
    bg = hall().crop((796, 90, 1116, 270)).resize((640, 360), Image.BICUBIC).filter(ImageFilter.GaussianBlur(5))
    bg = ImageEnhance.Brightness(bg).enhance(.3 if state != 'D' else .38)
    glow = Image.new('RGB', (640, 360)); g = ImageDraw.Draw(glow)
    steps = {'E': 3, 'crack': 4, 'D': 6}[state]
    for i in range(steps, 0, -1):
        r = 95 + i * 26; k = .34 * (1 - i / (steps + 1))
        g.ellipse((320 - r, 155 - r, 320 + r, 155 + r), fill=tuple(int(v * k) for v in tint))
    if state == 'D':
        for a in range(0, 360, 30):
            p = [(320 + math.cos(math.radians(a + o)) * 420, 155 + math.sin(math.radians(a + o)) * 420) for o in (-4, 4)]
            g.polygon([(320, 155)] + p, fill=tuple(int(v * .22) for v in tint))
    im = ImageChops.add(bg, glow); d = ImageDraw.Draw(im)
    # gold stand
    G = [(236, 190, 96), (190, 138, 58), (122, 82, 38)]
    d.polygon([(262, 250), (378, 250), (366, 282), (340, 296), (300, 296), (274, 282)], fill=INK)
    d.polygon([(266, 254), (374, 254), (362, 280), (338, 293), (302, 293), (278, 280)], fill=G[1])
    d.polygon([(266, 254), (310, 254), (308, 293), (302, 293), (278, 280)], fill=G[0])
    d.rectangle((305, 294, 335, 326), fill=INK); d.rectangle((308, 294, 332, 326), fill=G[1]); d.rectangle((308, 294, 316, 326), fill=G[0]); d.rectangle((327, 294, 332, 326), fill=G[2])
    d.polygon([(268, 344), (290, 324), (350, 324), (372, 344), (372, 360), (268, 360)], fill=INK)
    d.polygon([(272, 345), (292, 327), (348, 327), (368, 345), (368, 360), (272, 360)], fill=G[1]); d.polygon([(272, 345), (292, 327), (312, 327), (304, 360), (272, 360)], fill=G[0])
    # the stone: flat facets round a large front one
    L = [(284, 100), (356, 100), (368, 176), (344, 248), (296, 248), (272, 176)]
    sh = lambda k: tuple(min(255, int(v * k)) for v in tint)
    grow = [(x + (4 if x > 320 else -4 if x < 320 else 0), y + (4 if y > 155 else -4)) for x, y in OUT]
    d.polygon(grow, fill=(20, 30, 62))
    for pts, k in (([OUT[0], OUT[7], L[0]], 1.3), ([OUT[0], L[0], L[1]], 1.5), ([OUT[0], L[1], OUT[1]], 1.0),
                   ([OUT[7], OUT[6], L[5], L[0]], 1.12), ([OUT[1], OUT[2], L[2], L[1]], .78),
                   ([OUT[6], OUT[5], L[4], L[5]], .88), ([OUT[2], OUT[3], L[3], L[2]], .6), ([OUT[5], OUT[4], OUT[3], L[3], L[4]], .7),
                   (L, .52 if state != 'D' else .42)):
        d.polygon(pts, fill=sh(k))
    for a, b in zip(L, L[1:] + L[:1]): d.line((a, b), fill=sh(1.55), width=1)
    d.line(((272, 100), (262, 150)), fill=(255, 255, 255), width=2); d.line(((260, 158), (259, 166)), fill=(255, 255, 255), width=2)
    # the letter, as light inside the front facet
    def letter(c, size):
        m = Image.new('L', (640, 360)); q = glyph(c, size); m.paste(q, (320 - q.width // 2, 172 - q.height // 2)); return m
    def shine(m, col, soft):
        nonlocal im
        for rad, k in soft:
            q = m.filter(ImageFilter.GaussianBlur(rad)).point(lambda v: min(255, int(v * k)))
            im = ImageChops.add(im, Image.composite(Image.new('RGB', im.size, col), Image.new('RGB', im.size), q))
        im.paste(Image.new('RGB', im.size, tuple(min(255, int(v * .35 + 255 * .65)) for v in col)), (0, 0), m)
    if state == 'E': shine(letter('E', 92), (190, 214, 226), ((6, .8),))
    elif state == 'D': shine(letter('D', 92), (110, 170, 255), ((14, 1.6), (5, 1.2)))
    else:
        m = letter('E', 92); out = Image.new('L', m.size)
        for (x0, y0, x1, y1), (dx, dy) in (((270, 100, 320, 158), (-7, -6)), ((320, 100, 370, 158), (8, -3)), ((270, 158, 322, 240), (-4, 7)), ((322, 158, 370, 240), (9, 8))):
            out.paste(m.crop((x0, y0, x1, y1)), (x0 + dx, y0 + dy))
        shine(out, (200, 220, 236), ((5, .7),)); d = ImageDraw.Draw(im)
        for pts in ([(320, 158), (306, 130), (312, 108), (298, 84), (304, 56)], [(320, 158), (346, 140), (352, 116), (372, 104)], [(320, 158), (344, 182), (340, 206), (362, 232)], [(320, 158), (292, 176), (284, 204), (268, 216)], [(320, 158), (322, 196), (312, 226), (318, 262)]):
            d.line(pts, fill=(70, 140, 255), width=4); d.line(pts, fill=(226, 240, 255), width=2)
    return im.resize((1920, 1080), 0)

# --- the light on the floor
def floor(c):
    d_ = c == 'D'; col = BLUE if d_ else (206, 216, 226); k = .34 if d_ else .42
    base = hall(); im = ImageEnhance.Brightness(base).enhance(k); im = ImageChops.multiply(im, Image.new('RGB', im.size, (205, 220, 255)))
    small = Image.new('L', (640, 360)); d = ImageDraw.Draw(small); d.fontmode = '1'
    g = glyph(c, 104 if d_ else 72); g = g.resize((g.width, round(g.height * .8)), 0); cx, cy = 300, 232
    small.paste(g, (cx - g.width // 2, cy - g.height // 2))
    rings = ((104, 74, 2), (96, 67, 1)) if d_ else ((74, 53, 1),)
    for rx, ry, w in rings: d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), outline=255, width=w)
    if d_:
        for a in range(0, 360, 30):
            x, y = cx + math.cos(math.radians(a)) * 100, cy + math.sin(math.radians(a)) * 70; d.rectangle((x - 1, y - 1, x + 1, y + 1), fill=255)
    m = small.resize((1920, 1080), 0)
    add = lambda q, z: Image.composite(Image.new('RGB', im.size, tuple(int(v * z) for v in col)), Image.new('RGB', im.size), q)
    im = ImageChops.add(im, add(m.filter(ImageFilter.GaussianBlur(40)).point(lambda v: min(255, v * 2)), .5 if d_ else .25))
    im = ImageChops.add(im, add(m, .78 if d_ else .5))
    # the beam from the stone, and the stone itself
    beam = Image.new('L', im.size); bd = ImageDraw.Draw(beam); w = 312 if d_ else 222
    bd.polygon([(962, 235), (978, 235), (cx * 3 + w, 700), (cx * 3 - w, 700)], fill=70 if d_ else 36)
    im = ImageChops.add(im, add(beam.filter(ImageFilter.GaussianBlur(6)), .5))
    halo = Image.new('L', im.size); hd = ImageDraw.Draw(halo)
    for r, v in ((150, 60), (105, 110), (60, 170)) if d_ else ((90, 50), (55, 90)): hd.ellipse((970 - r, 228 - r, 970 + r, 228 + r), fill=v)
    im = ImageChops.add(im, add(halo, .8)); hero = base.crop((852, 345, 954, 468)); hero = ImageEnhance.Brightness(hero).enhance(.62)
    key = base.crop((852, 345, 954, 468)).convert('RGB'); hm = Image.new('L', key.size)
    hm.putdata([255 if p[2] > p[0] - 4 else 0 for p in key.get_flattened_data()]); im.paste(hero, (852, 345), hm)
    return im

# --- the card
def plain():
    c = card.crop((603, 320, 1320, 762)); d = ImageDraw.Draw(c)
    d.rectangle((345, 110, 688, 408), fill=c.getpixel((360, 120))); return c
def rough(m, seed=4):
    rnd = random.Random(seed); w, h = m.width // 3, m.height // 3
    noise = Image.new('L', (w, h), 255); noise.putdata([0 if rnd.random() < .07 else 255 for _ in range(w * h)])
    blot = Image.new('L', (w // 6 + 1, h // 6 + 1)); blot.putdata([rnd.randrange(150, 256) for _ in range(blot.width * blot.height)])
    return ImageChops.multiply(ImageChops.multiply(m, noise.resize(m.size, 0)), blot.resize(m.size, Image.BICUBIC))
def stamp(kind):
    c = plain(); m = Image.new('L', (110, 110)); d = ImageDraw.Draw(m); d.fontmode = '1'
    if kind == 'ring':
        d.ellipse((24, 24, 85, 85), outline=255, width=4); d.ellipse((30, 30, 79, 79), outline=255, width=1)
        g = glyph('D', 27); m.paste(g, (55 - g.width // 2, 37)); d.text((56, 72), 'RANK', font=mono(16), fill=255, anchor='mm'); ang = 11
    else:
        d.rectangle((6, 34, 103, 75), outline=255, width=3); d.rectangle((11, 39, 98, 70), outline=255, width=1)
        t = Image.new('L', (90, 16)); q = ImageDraw.Draw(t); q.fontmode = '1'; q.text((0, 0), 'D RANK', font=bold(16), fill=255)
        t = t.crop(t.getbbox()); t = t.resize((t.width, t.height * 2), 0); m.paste(t, (55 - t.width // 2, 55 - t.height // 2)); ang = 5
    m = m.rotate(ang, resample=0).resize((330, 330), 0)
    c.paste(Image.new('RGB', m.size, (158, 34, 34)), (518 - 165, 314 - 165), rough(m))
    crisp(c, (518, 92), 'Tester', mono(96), (38, 30, 34), 'ma'); crisp(c, (518, 174), 'Gates cleared: 0', mono(48), (92, 74, 62), 'ma')
    return c
def card_scene(kind):
    bg = card.copy(); bg.paste(stamp(kind), (603, 320)); return bg

# --- boards
def board(name, title, cells, cols, note, scale=.5):
    for cap, im in cells:
        if im.width == 1920 and cap != 'Now' and 'Now:' not in cap: im.paste(rank.crop((1694, 32, 1890, 88)), (1694, 32))
    w, h = int(cells[0][1].width * scale), int(cells[0][1].height * scale); rows = -(-len(cells) // cols); gap = 24
    W = Image.new('RGB', (cols * (w + gap) + gap, 130 + rows * (h + 64) + 20), (30, 27, 34))
    crisp(W, (gap, 10), title, bold(48), (255, 206, 110)); crisp(W, (gap, 74), note, mono(32), (206, 198, 190))
    for i, (cap, im) in enumerate(cells):
        x, y = gap + i % cols * (w + gap), 130 + i // cols * (h + 64)
        W.paste(im.resize((w, h), Image.LANCZOS if scale < 1 else 0), (x, y + 38)); crisp(W, (x, y), cap, mono(32), (255, 255, 255))
    W.save(os.path.join(H, name)); print(name, W.size)

if __name__ == '__main__':
    now = src('now_talk.png')
    board('1_Who_Talks_A_Face_To_Face.png', 'A. Face to face', [('Now: the hero stays on the left', now), ('Adventurer 2 speaks', who_a(2)), ('Adventurer 1 answers', who_a(1))], 3, 'The two adventurers share the box. The hero is out of it. An arrow marks the one who talks.')
    board('1_Who_Talks_B_Speaker_Only.png', 'B. Only the speaker', [('Now: the hero stays on the left', now), ('Adventurer 2 speaks', who_b(2)), ('Adventurer 1 answers', who_b(1))], 3, 'One face at a time, and only the one who talks is lit at the table.')
    board('1_Who_Talks_C_Bubbles.png', 'C. Bubbles over their heads', [('Now: the hero stays on the left', now), ('Adventurer 2 speaks', who_c(2)), ('Adventurer 1 answers', who_c(1))], 3, 'No box: something he overhears. The box comes back when the clerk talks to him.')
    board('2_Rank_A_Inside_The_Stone.png', 'A. Inside the stone', [('Now', rank), ('1. E, pale. It holds.', crystal('E')), ('2. The E breaks', crystal('crack')), ('3. D', crystal('D'))], 2, 'The view cuts to the crystal. The letter is light inside the stone.')
    board('2_Rank_B_Light_On_The_Floor.png', 'B. Light on the floor', [('Now', rank), ('1. E, small and pale', floor('E')), ('2. D, large and blue: the whole room sees it', floor('D'))], 3, 'The hall goes dark and the stone throws the letter on the floor behind him.')
    board('3_Card_Stamp.png', 'The card', [('Now', card), ('A. Round stamp', card_scene('ring')), ('B. Box stamp', card_scene('box'))], 3, 'Ink, slightly crooked, with worn spots. It lands with a thud.')
    z = lambda im: im.crop((1440, 330, 1800, 920))
    board('4_Capes.png', 'Capes', [('Now', z(hall(False))), ('Finished hems', z(hall()))], 2, 'Sketch of the fix.', 1.5)
