"""Card 78: the four concepts for a tome that replaces the basic attack, drawn with the game's own hero, slimes and clearing. Run: py -3.14 mock.py"""
import os, math
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', ''); A = R + 'Assets/_Project/'
o = lambda p: Image.open(p).convert('RGBA')
ground = o(R + 'Tools/Redesign/Elda_Actions/game/Middle_1_Level_Clearing.png').crop((828, 690, 990, 1080)).resize((54, 130), 0)
BODY, SWORD, SLIME = o(A + 'Art/Character/Hero/Body.png'), o(A + 'Art/Character/Hero/Sword1.png'), o(A + 'Art/Enemy/Slime/Slime_Small_Blue.png').crop((0, 0, 32, 32))
SIGN = {n: o(A + f'Art/UI/LiteUI/Elements/Element_{n}.png') for n in ('Fire', 'Ice', 'Wind', 'Lightning')}
FONT = ImageFont.truetype(A + 'Fonts/Pixel/monogram.ttf', 16)
INK, SOFT, PAPER = (62, 46, 38), (112, 90, 78), (252, 243, 235)
W, HH, TEXT = 232, 130, 62

def hero(im, x, y, column, ghost=None):
    for s in (BODY, SWORD):
        c = s.crop((column * 96, 192, column * 96 + 96, 288))
        if ghost:
            a = c.getchannel('A').point(lambda v: 120 if v > 60 else 0); c = Image.new('RGBA', c.size, ghost + (255,)); c.putalpha(a)
        im.alpha_composite(c, (x - 48, y - 54))
def slime(im, x, y): im.alpha_composite(SLIME, (x - 16, y - 14))
def slash(im, x, y, r, thick, half, cols):
    """A crescent to the right, the same way SwordSlashVfx draws it: cols = edge, bright, body, tail."""
    for py in range(-r - 1, r + 2):
        for px in range(-r - 1, r + 2):
            d = math.hypot(px, py); a = math.degrees(math.atan2(py, px))
            if abs(a) > half: continue
            t = thick * (1 - (a / half) ** 2)
            k = r - d
            if 0 <= k < t: im.putpixel((x + px, y + py), (cols[0] if k < 1 else cols[1] if k < t * .35 else cols[2] if k < t * .75 else cols[3]) + (255,))
def dots(d, pts, c):
    for p in pts: d.rectangle((p[0], p[1], p[0] + 1, p[1] + 1), c)
def arc_guide(im, x, y):                                                        # how far the plain sword reaches
    d = ImageDraw.Draw(im)
    for a in range(-82, 83, 9): d.point((round(x + 27 * math.cos(math.radians(a))), round(y + 27 * math.sin(math.radians(a)))), (235, 235, 235, 255))

def fire(im, d):
    for p in ((112, 42), (118, 68), (108, 96)): slime(im, *p)
    slash(im, 70, 66, 40, 15, 95, ((255, 246, 190), (255, 196, 70), (238, 110, 32), (168, 40, 24)))
    hero(im, 70, 66, 13); arc_guide(im, 70, 66)
    dots(d, ((114, 30), (120, 52), (104, 24), (122, 84), (98, 108), (86, 20)), (255, 170, 60))
def ice(im, d):
    for p in ((128, 32), (172, 66), (134, 100)): slime(im, *p)
    for a, far in ((-20, 62), (0, 74), (20, 62)):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); q = lambda k, w: (70 + c * k - s * w, 66 + s * k + c * w)
        d.polygon([q(far - 26, 0), q(far - 10, -4), q(far, 0), q(far - 10, 4)], (126, 206, 244), (24, 58, 120)); d.line([q(far - 20, 0), q(far - 3, 0)], (240, 252, 255))
        for k in (26, 31, 36): dots(d, [tuple(map(round, q(k, 0)))], (150, 214, 246))
    hero(im, 70, 66, 13); arc_guide(im, 70, 66)
def wind(im, d):
    for p in ((118, 54), (122, 80)): slime(im, *p)
    for k, x in enumerate((32, 46)): hero(im, x, 66, 12, (150, 236, 190))
    slash(im, 74, 60, 31, 8, 72, ((240, 255, 246), (170, 244, 200), (80, 196, 140), (30, 110, 96)))
    slash(im, 82, 72, 29, 7, 68, ((240, 255, 246), (170, 244, 200), (80, 196, 140), (30, 110, 96)))
    hero(im, 70, 66, 13)
    for y, x0, x1 in ((50, 14, 40), (64, 6, 30), (80, 16, 42)): d.line((x0, y, x1, y), (170, 244, 200))
def lightning(im, d):
    slime(im, 190, 62); slime(im, 200, 104); slime(im, 132, 104)
    hero(im, 40, 66, 9, (255, 226, 110))
    for off, c, w in ((0, (196, 120, 20), 5), (0, (255, 222, 84), 3), (0, (255, 255, 226), 1)):
        d.line([(50, 66), (72, 58), (84, 72), (106, 58), (118, 72), (136, 62), (150, 66)], c, w)
    hero(im, 158, 66, 13)
    for a in range(0, 360, 45): d.line((190 + 9 * math.cos(math.radians(a)), 60 + 9 * math.sin(math.radians(a)), 190 + 17 * math.cos(math.radians(a)), 60 + 17 * math.sin(math.radians(a))), (255, 240, 130), 2)
    for x, y in ((200, 84), (132, 84)): d.line([(x + 2, y - 5), (x - 2, y), (x + 2, y), (x - 2, y + 5)], (255, 226, 90), 1)   # the mark: one hit kills this one

CARDS = (('Fire', 'Ember Cut', fire, ('A swing like the sword, but wider.', '1x damage, reach half as far again.', 'Always ready. For packs.')),
         ('Ice', 'Icicles', ice, ('Three icicles fly out, 4 tiles far.', '0.8x damage. One enemy, one icicle.', 'Always ready. To keep away.')),
         ('Wind', 'Twin Gale', wind, ('Two quick cuts while walking at', 'full speed. 2 x 0.5x damage.', 'Always ready. Hit and run.')),
         ('Lightning', 'Bolt Step', lightning, ('Flash to an enemy, 5 tiles. 1.5x.', 'Spark = one hit kills it. Kill: ready', 'again. Alive after 1 s: wait 3 s.')))
def board(name):
    g = 6; out = Image.new('RGBA', (2 * W + 3 * g, 2 * (HH + TEXT) + 3 * g), (36, 32, 44, 255))
    for i, (el, title, draw, rows) in enumerate(CARDS):
        im = Image.new('RGBA', (W, HH + TEXT), PAPER + (255,))
        for x in range(0, W, 54): im.alpha_composite(ground if x // 54 % 2 == 0 else ground.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (x, 0)) if x + 54 <= W else im.paste((ground if x // 54 % 2 == 0 else ground.transpose(Image.Transpose.FLIP_LEFT_RIGHT)).crop((0, 0, W - x, 130)), (x, 0))
        scene = im.crop((0, 0, W, HH)).point(lambda v: min(255, int(v * 1.25))); im.paste(scene, (0, 0))
        d = ImageDraw.Draw(im); d.fontmode = '1'; draw(im, d)
        d.rectangle((0, HH, W, HH + TEXT), PAPER); im.alpha_composite(SIGN[el], (4, HH + 1)); d.text((27, HH + 15), title, INK, FONT, 'ls')
        for k, r in enumerate(rows): d.text((6, HH + 29 + 13 * k), r, SOFT, FONT, 'ls')
        out.alpha_composite(im, (g + i % 2 * (W + g), g + i // 2 * (HH + TEXT + g)))
    out.resize((out.width * 4, out.height * 4), 0).convert('RGB').save(os.path.join(H, name))
board('Concepts.png')
