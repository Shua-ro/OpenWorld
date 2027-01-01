"""Card 83: mockups of attaching a support tome to a skill tome, on a real screenshot of the bag (1920x1080, 1 canvas unit = 3 pixels). A was chosen, B and C are OLD.
Run: py -3.14 mock.py"""
import os, types
from PIL import Image, ImageOps, ImageDraw
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', '')
src = open(R + 'Tools/Redesign/Elda_Trade/mock.py', encoding='utf-8').read().replace('version_a(); version_b()', '')
M = types.ModuleType('M'); M.__file__ = R + 'Tools/Redesign/Elda_Trade/mock.py'; exec(compile(src, 'mock', 'exec'), M.__dict__)
INK, CREAM, SOFT, GOLD, GREEN, RED = M.INK, M.CREAM, (112, 90, 78), (228, 174, 81), (62, 124, 56), (170, 60, 60)
VIOLET = (150, 104, 214)
T = lambda n: M.rgba(R + 'Assets/_Project/Art/Items/Tomes/Tome%s.png' % n)

HEAVY = M.rgba(os.path.join(H, 'Shape_1.png'))   # chosen; drawn by shapes.py
IC = {'slash': T('ChargedSlash'), 'wave': T('CrescentWave'), 'whirl': T('Whirlwind'), 'heavy': HEAVY}

def base():
    """The screenshot without its tooltip."""
    im = M.rgba(R + 'Tools/Controls/pictures/bag.png'); flip = ImageOps.mirror(im)
    im.paste(im.crop((1026, 630 - 114, 1580, 744 - 114)), (1026, 630))
    im.paste(flip.crop((1034, 905, 1820, 980)), (1034, 905)); im.paste(im.crop((1576, 500, 1634, 660)), (1576, 660)); im.paste(im.crop((1576, 500, 1634, 545)), (1576, 815)); im.paste(flip.crop((1574, 858, 1634, 905)), (1574, 858))
    im.paste(flip.crop((1634, 660, 1820, 905)), (1634, 660)); im.paste(im.getpixel((1000, 800)), (1026, 744, 1576, 860)); im.paste(flip.crop((1034, 858, 1576, 905)), (1034, 858))
    return im

class S(M.Screen):
    def slot(s, x, y, k=None, gold=False, mark=False, size=36):
        q = M.nine('LiteUI/Slot.png', 4, 2, size, size)
        if gold: s.box(x - 2, y - 2, size + 4, size + 4, GOLD)
        s.pic(q, x, y)
        if k: i = IC[k] if size >= 36 else IC[k].resize((size - 4, size - 4), 0); s.pic(i, x + (size - i.width) // 2, y + (size - i.height) // 2)
        if mark: s.ribbon(x + size - 11, y + 1)
    def ribbon(s, x, y):                       # the sign on a skill tome that holds a support tome
        s.box(x, y, 7, 11, (44, 30, 60)); s.box(x + 1, y, 5, 10, VIOLET); s.box(x + 1, y, 2, 10, (196, 160, 244)); s.box(x + 3, y + 8, 1, 3, (44, 30, 60))
    def place(s, x, y, k=None, size=24):       # where a support tome goes
        s.box(x, y, size, size, (44, 30, 60)); s.box(x + 1, y + 1, size - 2, size - 2, VIOLET); s.box(x + 2, y + 2, size - 4, size - 4, (84, 70, 78))
        if k: i = IC[k].resize((size - 2, size - 2), 0) if size < 32 else IC[k]; s.pic(i, x + (size - i.width) // 2, y + (size - i.height) // 2)
        else: s.text(x + size // 2, y + size // 2 + 4, '+', (190, 160, 226), True)
    def tip(s, x, y, w, rows):
        h = 12 + 13 * len(rows); s.box(x, y, w, h, INK); s.box(x + 2, y + 2, w - 4, h - 4, (252, 243, 235))
        for i, (a, c, *right) in enumerate(rows):
            s.text(x + 8, y + 15 + 13 * i, a, c)
            if right: s.text(x + w - 8 - M.FONT.getlength(right[0]), y + 15 + 13 * i, right[0], right[1])
    def hand(s, x, y):
        s.d.polygon([(x + a, y + b) for a, b in [(0, 0), (0, 13), (3, 10), (6, 15), (8, 14), (6, 9), (10, 9)]], CREAM, INK)
    def out(s, name, under=None):
        b = under or base(); b.alpha_composite(s.im.resize((1920, 1080), 0)); b.convert('RGB').save(os.path.join(H, name)); print(name)

X = lambda i: 298 + 38 * i
ON = [('Charged Slash', INK), ('Skill Tome', SOFT), ('Fully charged: 5.6x a normal swing', GREEN), ('Ready again after', SOFT, '7.8 s', RED),
      ('Holds: Heavy', (110, 70, 170), '+40% damage', GREEN), ('Right click: take Heavy out', SOFT)]
BEFORE = [('Put Heavy into Charged Slash', INK), ('Damage, full charge', SOFT, '4x > 5.6x', GREEN), ('Ready again after', SOFT, '6 s > 7.8 s', RED), ('Click to put it in', SOFT)]

def a():
    s = S(); s.slot(X(1), 96, 'wave', True); s.slot(X(2), 96, 'slash', True); s.slot(X(3), 96)
    s.pic(HEAVY, X(2) + 14, 110); s.hand(X(2) + 26, 122); s.tip(X(2) + 42, 120, 196, BEFORE)
    s.slot(X(0), 210, 'slash', mark=True); s.text(X(0), 262, 'After:', INK); s.tip(X(1) + 2, 196, 222, ON); s.out('A_On_The_Tome.png')

def b():
    s = S(); s.slot(X(1), 96, 'wave'); s.slot(X(2), 96, 'slash', True, True); s.slot(X(3), 96, None); s.slot(X(4), 96, 'heavy')
    x, y, w = 298, 138, 226; s.box(x, y, w, 142, INK); s.box(x + 2, y + 2, w - 4, 138, (222, 204, 188))
    s.text(x + w // 2, y + 16, 'Charged Slash', INK, True); s.slot(x + 30, y + 26, 'slash'); s.box(x + 66, y + 42, 30, 3, VIOLET); s.place(x + 96, y + 26, 'heavy', 36)
    s.box(x + 132, y + 42, 22, 3, (176, 160, 146)); s.box(x + 154, y + 26, 36, 36, (176, 160, 146)); s.box(x + 156, y + 28, 32, 32, (200, 184, 168)); s.text(x + 172, y + 48, 'later', SOFT, True)
    for i, (l, v, c) in enumerate((('Damage, full charge', '4x > 5.6x', GREEN), ('Ready again after', '6 s > 7.8 s', RED))):
        s.text(x + 12, y + 84 + 13 * i, l, SOFT); s.text(x + w - 12 - M.FONT.getlength(v), y + 84 + 13 * i, v, c)
    s.box(x + 62, y + 106, 102, 24, INK); s.box(x + 64, y + 108, 98, 20, GOLD); s.text(x + 113, y + 122, 'Take out', INK, True)
    s.hand(X(2) + 24, 118); s.out('OLD_B_Tome_Opens.png')

def c():
    b = base(); s = S(); s.slot(X(1), 96); s.slot(X(2), 96); s.slot(X(3), 96, 'wave')
    bar = [1521 + 76 * i for i in range(5)]
    for i, k in ((0, 'slash'), (1, 'wave')): b.alpha_composite(IC[k].resize((60, 60), 0), (bar[i] + 5, 990)); s.text(round(bar[i] / 3) + 2, 338, 'QW'[i], CREAM)
    s.slot(X(3), 96, None); s.slot(X(1), 96, 'heavy')
    s.box(498, 291, 138, 36, INK); s.box(500, 293, 134, 36, (44, 36, 46))
    for i, k in ((0, 'heavy'), (1, None), (4, None)): s.place(round(bar[i] / 3), 298, k, 24)
    s.tip(414, 196, 222, [('Heavy', INK), ('Support Tome, in Charged Slash', SOFT), ('Damage, full charge', SOFT, '4x > 5.6x', GREEN), ('Ready again after', SOFT, '6 s > 7.8 s', RED), ('Drag it out to take it back', SOFT)])
    s.hand(round(bar[0] / 3) + 14, 310); s.out('OLD_C_Above_The_Bar.png', b)

a(); b(); c()
