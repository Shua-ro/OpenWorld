"""Draws the loot list mockups of card 101 on a real dungeon screenshot, with the game's font and item pictures. Run from the repo root."""
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import os
OUT = 'Tools/Redesign/Loot_Names/'
ART = 'Assets/_Project/Art/Items/'
S = 3                                   # one game pixel = 3 screen pixels at 1920 x 1080
font = ImageFont.truetype('Assets/_Project/Fonts/Pixel/monogram.ttf', 16)
PLATE, KEY, INK = (28, 30, 38, 235), (245, 236, 226, 255), (38, 40, 52, 255)
COMMON, UNIQUE = (226, 222, 214, 255), (255, 112, 72, 255)

def ground():
    im = Image.open('Tools/Controls/pictures/hud_wasd.png').convert('RGBA')
    mask = Image.new('L', (288, 240), 0); ImageDraw.Draw(mask).rectangle((6, 8, 281, 231), fill=255)
    im.paste(im.crop((490, 606, 778, 846)), (778, 606), mask.filter(ImageFilter.GaussianBlur(3)))  # floor over the altar
    d = ImageDraw.Draw(im)
    d.rectangle((590, 950, 1330, 1055), fill=(4, 6, 16, 255))  # no boss bar
    d.rectangle((730, 72, 1190, 156), fill=(44, 40, 36, 255))  # no tip
    return im

def pic(name):
    if name == 'Tooth': return Image.open(ART + 'SwordSet.png').convert('RGBA').crop((32, 96, 64, 128)), 3
    return Image.open(ART + name + '.png').convert('RGBA'), 2

F, E_, GEL, CORE, CAP, POTION, TOOTH = 'ManaStones/ManaStone_F', 'ManaStones/ManaStone_E', 'Materials/SlimeGel', 'Materials/SlimeCore', 'Armour/WornLeatherCap', 'HealthPotion', 'Tooth'
NAMES = {F: 'F Rank Mana Stone', E_: 'E Rank Mana Stone', GEL: 'Slime Gel', CORE: 'Slime Core', CAP: 'Worn Leather Cap', POTION: 'Health Potion', TOOTH: "Gulper's Tooth"}
LYING = [(TOOTH, 700, 400), (F, 590, 430), (E_, 800, 425), (GEL, 645, 485), (F, 745, 480), (CAP, 865, 500), (F, 600, 530), (CORE, 800, 535), (GEL, 700, 545), (POTION, 1180, 640)]
ROWS = [(1, TOOTH), (1, E_), (3, F), (1, CORE), (2, GEL), (1, CAP)]
COLOR = {TOOTH: UNIQUE}

def items(im, lit=None):
    for what, x, y in LYING:
        p, k = pic(what)
        p = p.resize((p.width * k, p.height * k), 0)
        at = (x - p.width // 2, y - p.height // 2)
        dark = Image.new('RGBA', (65, 19)); ImageDraw.Draw(dark).ellipse((0, 0, 64, 18), fill=(16, 10, 24, 95)); im.alpha_composite(dark, (x - 32, y + 20))
        if what == lit:                                       # light edge round each item of the line under the pointer
            edge = Image.new('RGBA', p.size, KEY); edge.putalpha(p.getchannel('A').point(lambda a: 255 if a > 127 else 0))
            for dx, dy in ((-3, 0), (3, 0), (0, -3), (0, 3)): im.alpha_composite(edge, (at[0] + dx, at[1] + dy))
        im.alpha_composite(p, at)

def wide(t): return int(font.getlength(t))

class Layer:
    """Drawn in game pixels, then made 3 times as big."""
    def __init__(s): s.im = Image.new('RGBA', (640, 360)); s.d = ImageDraw.Draw(s.im); s.d.fontmode = '1'
    def box(s, x, y, w, h, fill, edge=None): s.d.rectangle((x, y, x + w - 1, y + h - 1), fill=fill, outline=edge)
    def text(s, x, y, t, c): s.d.text((x, y), t, font=font, fill=c)   # y: top of a 13 high row
    def onto(s, im): im.alpha_composite(s.im.resize((1920, 1080), 0))

def plate(l, cx, y, t, color, edge=None, back=PLATE, key=False):
    w = wide(t) + 10 + (13 if key else 0); w += w % 2
    x = cx - w // 2
    l.box(x, y, w, 13, back, edge)
    if key: l.box(x + 2, y + 2, 9, 9, KEY); l.text(x + 4, y - 1, 'F', INK)
    l.text(x + 5 + (13 if key else 0), y - 1, t, color)
    return x, w

def pointer(im, x, y):
    d = ImageDraw.Draw(im); pts = [(0, 0), (0, 36), (9, 28), (15, 42), (22, 39), (16, 26), (28, 26)]
    d.polygon([(x + a, y + b) for a, b in pts], fill=(255, 255, 255, 255), outline=(20, 20, 26, 255), width=3)

def line(n, what): return (f'{n}x ' if n > 1 else '') + NAMES[what]

def now():
    im = ground(); items(im); l = Layer(); placed = []
    for what, x, y in sorted(LYING, key=lambda i: (i[0] != CAP, i[0] != TOOTH, (i[1] - 960) ** 2 + (i[2] - 540) ** 2)):
        t = NAMES[what]; key = what == CAP; w = wide(t) + 10 + (13 if key else 0)
        cx, cy = x // S, y // S + (-32 if key else 17 if what not in (TOOTH, CAP) else 24) - 6
        r = (cx - w // 2, cy, cx + w // 2, cy + 13)
        if any(r[0] < p[2] and p[0] < r[2] and r[1] < p[3] and p[1] < r[3] for p in placed): continue
        placed.append(r); plate(l, cx, cy, t, COLOR.get(what, COMMON), COLOR.get(what), key=key)
    l.onto(im); return im

def lone(l): plate(l, 1180 // S, 640 // S + 17, NAMES[POTION], COMMON)
CX, TOP = 720 // S, 590 // S
HOT = (74, 78, 96, 250)

def a():                                                      # one plate per line, under each other, each as wide as its name
    im = ground(); items(im, F); l = Layer(); lone(l)
    for i, (n, what) in enumerate(ROWS):
        hot = what == F
        plate(l, CX, TOP + i * 14, line(n, what), COLOR.get(what, COMMON), KEY if hot else COLOR.get(what), HOT if hot else PLATE, what == CAP)
    l.onto(im); pointer(im, 800, TOP * S + 2 * 42 + 18); return im

def b():                                                      # one board: picture, name, count at the right
    im = ground(); items(im, F); l = Layer(); lone(l); H = 17; W = 152; x = CX - W // 2
    l.box(x - 1, TOP - 1, W + 2, H * len(ROWS) + 2, PLATE, (120, 112, 104, 255))
    for i, (n, what) in enumerate(ROWS):
        y = TOP + i * H
        if what == F: l.box(x, y, W, H, HOT)
        elif i: l.box(x + 2, y, W - 4, 1, (58, 60, 72, 255))
        l.text(x + 22, y + 1, NAMES[what], COLOR.get(what, COMMON))
        if n > 1: l.text(x + W - 5 - wide(f'{n}x'), y + 1, f'{n}x', (255, 214, 84, 255))
        if what == CAP: l.box(x + W - 14, y + 4, 9, 9, KEY); l.text(x + W - 12, y + 1, 'F', INK)
    l.onto(im)
    for i, (n, what) in enumerate(ROWS):
        p, k = pic(what); p = p.crop(p.getbbox()); k = 1 if what == TOOTH else 2
        p = p.resize((p.width * k, p.height * k), 0)
        im.alpha_composite(p, ((x + 11) * S - p.width // 2, (TOP + i * H) * S + 26 - p.height // 2))
    pointer(im, 800, TOP * S + 2 * 51 + 22); return im

def c():                                                      # like a loot filter: the worth of a thing is the colour of its plate
    im = ground(); items(im, F); l = Layer(); lone(l)
    look = {TOOTH: ((196, 72, 36, 245), (255, 240, 226, 255), (255, 214, 190, 255)), E_: ((52, 92, 84, 245), (214, 246, 234, 255), (128, 206, 184, 255)),
            F: ((44, 58, 66, 240), (206, 224, 230, 255), (104, 132, 144, 255)), CORE: ((66, 50, 84, 240), (232, 216, 246, 255), (150, 118, 184, 255))}
    for i, (n, what) in enumerate(ROWS):
        back, ink, edge = look.get(what, (PLATE, COMMON, None))
        if what == F: back, edge = tuple(min(255, v + 34) for v in back[:3]) + (250,), KEY
        plate(l, CX, TOP + i * 14, line(n, what), ink, edge, back, what == CAP)
    l.onto(im); pointer(im, 800, TOP * S + 2 * 42 + 18); return im

pictures = {'Now': now(), 'A': a(), 'B': b(), 'C': c()}
for k, im in pictures.items(): im.convert('RGB').save(OUT + k + '.png')
title = {'Now': 'Now: names that would overlap are hidden', 'A': 'A: a plate per line', 'B': 'B: one board with pictures', 'C': 'C: loot filter colours'}
board = Image.new('RGB', (1840, 1290), (18, 19, 25)); d = ImageDraw.Draw(board); big = ImageFont.truetype('Assets/_Project/Fonts/Pixel/monogram.ttf', 48)
for i, (k, im) in enumerate(pictures.items()):
    x, y = 20 + (i % 2) * 910, 10 + (i // 2) * 640
    d.text((x, y), title[k], font=big, fill=(245, 236, 226)); board.paste(im.convert('RGB').crop((480, 340, 1370, 910)), (x, y + 56))
board.save(OUT + 'Board.png')

# Every plate colour there is: back, words, edge. The brief has the same table.
LOOK = [
    ("Gulper's Tooth", 'Unique', (196, 72, 36), (255, 240, 226), (255, 214, 190)),
    ('S Rank Mana Stone', 'Stone S', (236, 226, 196), (52, 40, 30), (255, 255, 255)),
    ('A Rank Mana Stone', 'Stone A', (150, 40, 62), (255, 228, 228), (244, 128, 140)),
    ('B Rank Mana Stone', 'Stone B', (104, 56, 150), (240, 226, 255), (190, 138, 240)),
    ('C Rank Mana Stone', 'Stone C', (38, 78, 156), (222, 234, 255), (120, 170, 255)),
    ('Rare gear', 'Rare', (126, 92, 20), (255, 236, 168), (255, 214, 84)),
    ('D Rank Mana Stone', 'Stone D', (36, 104, 62), (218, 250, 220), (122, 214, 134)),
    ('Magic gear', 'Magic', (36, 50, 92), (176, 206, 255), (120, 170, 255)),
    ('Whirlwind', 'Skill tome', (92, 66, 42), (250, 232, 206), (206, 164, 112)),
    ('E Rank Mana Stone', 'Stone E', (52, 92, 84), (214, 246, 234), (128, 206, 184)),
    ('3x F Rank Mana Stone', 'Stone F', (44, 58, 66), (206, 224, 230), (104, 132, 144)),
    ('Slime Core', 'Core, Iron', (66, 50, 84), (232, 216, 246), (150, 118, 184)),
    ('Health Potion', 'Everything else', (28, 30, 38), (226, 222, 214), None),
]
im = Image.new('RGBA', (1920, 1080), (18, 19, 25, 255)); l = Layer()
for i, (name, kind, back, ink, edge) in enumerate(LOOK):
    l.text(8, 6 + i * 16, kind, KEY); plate(l, 180, 6 + i * 16, name, ink, edge, back)
l.onto(im); im.crop((0, 0, 780, 645)).convert('RGB').save(OUT + 'Colours.png')
