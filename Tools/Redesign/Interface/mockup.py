"""Card 100 mockups: draws the new boxes over real pictures of the game. Everything new is drawn on the 640 x 360 canvas, 1 dot = 1 unit = 3 screen pixels. Run from the repo root: py -3.14 -B Tools/Redesign/Interface/mockup.py"""
from PIL import Image, ImageDraw, ImageFont
OUT = 'Tools/Redesign/Interface/'
ART = 'Assets/_Project/Art/'
F16 = ImageFont.truetype('Assets/_Project/Fonts/Pixel/monogram.ttf', 16)
F32 = ImageFont.truetype('Assets/_Project/Fonts/Pixel/monogram.ttf', 32)
INK, CREAM, GOLD = (24, 20, 26), (245, 236, 226), (228, 174, 81)
DARK = dict(fill=(38, 36, 46), line=(112, 96, 84), deep=(28, 26, 34), deepline=(74, 66, 66), text=CREAM, soft=(168, 154, 144), slot=(52, 47, 52), slotline=(112, 96, 84))
PAPER = dict(fill=(206, 190, 172), line=(150, 122, 102), deep=(188, 170, 150), deepline=(150, 122, 102), text=(62, 46, 38), soft=(112, 90, 78), slot=(134, 115, 91), slotline=(168, 139, 121))

class Scene:
    def __init__(s, path):
        s.bg = Image.open(path).convert('RGB'); s.im = Image.new('RGBA', (640, 360)); s.d = ImageDraw.Draw(s.im); s.d.fontmode = '1'
    def clear(s, x, y, w, h, up=False):                      # takes the old interface away: blends the rows above and below (or the sides)
        x0, y0, x1, y1 = [round(v * 3) for v in (x, y, x + w, y + h)]
        p = s.bg.load(); W, H = s.bg.size
        for i in range(max(x0, 0), min(x1, W)):
            a, b = p[i, y0 - 2] if y0 > 2 else None, p[i, y1 + 2] if y1 < H - 3 else None
            a = a or b; b = a if up else b or a
            for j in range(max(y0, 0), min(y1, H)):
                t = (j - y0) / (y1 - y0); p[i, j] = tuple(round(a[k] * (1 - t) + b[k] * t) for k in range(3))
    def box(s, x, y, w, h, t, deep=False, line=None, fill=None):
        """THE box: near-black outside line with the corner dots cut, one line inside it, flat middle."""
        d = s.d; x1, y1 = x + w - 1, y + h - 1
        d.rectangle((x + 1, y, x1 - 1, y1), INK); d.rectangle((x, y + 1, x1, y1 - 1), INK)
        d.rectangle((x + 1, y + 1, x1 - 1, y1 - 1), line or t['deepline' if deep else 'line'])
        d.rectangle((x + 2, y + 2, x1 - 2, y1 - 2), fill or t['deep' if deep else 'fill'])
        for i, j in ((x + 2, y + 2), (x1 - 2, y + 2), (x + 2, y1 - 2), (x1 - 2, y1 - 2)): d.point((i, j), line or t['deepline' if deep else 'line'])
    def slot(s, x, y, t, size=36, chosen=False):
        s.box(x, y, size, size, t, line=GOLD if chosen else t['slotline'], fill=t['slot'])
        s.d.line((x + 3, y + 2, x + size - 4, y + 2), tuple(int(c * .8) for c in t['slot']))
    def text(s, x, y, words, c, font=F16, anchor='la', rim=False):
        if rim:
            for i in (-1, 0, 1):
                for j in (-1, 0, 1): s.d.text((x + i, y + j), words, INK, font, anchor)
        s.d.text((x, y), words, c, font, anchor)
    def wide(s, words): return round(F16.getlength(words))
    def bar(s, x, y, w, h, part, colours):
        s.d.rectangle((x + 1, y, x + w - 2, y + h - 1), INK); s.d.rectangle((x, y + 1, x + w - 1, y + h - 2), INK)
        s.d.rectangle((x + 1, y + 1, x + w - 2, y + h - 2), (30, 22, 28))
        n = round((w - 2) * part)
        if n > 0:
            s.d.rectangle((x + 1, y + 1, x + n, y + h - 2), colours[0]); s.d.line((x + 1, y + 1, x + n, y + 1), colours[1])
    def icon(s, path, x, y, crop=None, size=None):
        i = Image.open(path).convert('RGBA'); i = i.crop(crop) if crop else i
        if size: i = i.resize(size, 0)
        s.im.alpha_composite(i, (x, y))
    def save(s, name=None):
        big = s.im.resize((1920, 1080), 0); r = s.bg.copy(); r.paste(big, (0, 0), big)
        if name: r.save(OUT + name)
        return r

LIFE, EXP = ((140, 52, 54), (166, 76, 70)), ((122, 120, 70), (146, 144, 88))

def life(s, t, kind, lvl='5', now=112, full=240, exp=.35):
    part = now / full; n = f'{now} / {full}'
    if kind == 1:      # everything in one calm box
        s.box(8, 8, 150, 32, t); s.box(12, 12, 24, 24, t, deep=True); s.text(24, 22, lvl, t['text'], anchor='mm')
        s.bar(40, 12, 114, 15, part, LIFE); s.text(97, 19, n, CREAM, anchor='mm', rim=True); s.bar(40, 30, 114, 5, exp, EXP)
    elif kind == 2:    # no box behind it, only level and bars
        s.box(8, 8, 22, 22, t); s.text(19, 17, lvl, t['text'], anchor='mm')
        s.bar(31, 8, 116, 15, part, LIFE); s.text(89, 15, n, CREAM, anchor='mm', rim=True); s.bar(31, 24, 116, 5, exp, EXP)
    else:              # thin bars, number beside them
        s.box(8, 8, 150, 24, t); s.text(13, 19, lvl, t['text'], anchor='lm')
        s.bar(30, 12, 76, 9, part, LIFE); s.bar(30, 23, 76, 5, exp, EXP); s.text(132, 19, n.replace(' ', ''), t['text'], anchor='mm')

def potions(s, t):
    for i in (0, 1): s.slot(8 + i * 26, 328, t, 24)
    s.icon(ART + 'Items/HealthPotion.png', 13, 332, (9, 8, 23, 26)); s.text(11, 326, '1', CREAM, rim=True); s.text(26, 340, '3', CREAM, rim=True); s.text(37, 326, '2', CREAM, rim=True)
def skills(s, t):
    for i, k in enumerate('QWERT'):
        x = 506 + i * 26 - 2; s.slot(x, 328, t, 24, chosen=k == 'W'); s.text(x + 3, 326, k, CREAM, rim=True)
    s.slot(472, 328, t, 24); s.icon(ART + 'UI/LiteUI/Portal_Icon.png', 476, 332); s.text(475, 326, 'V', CREAM, rim=True)

def hud(t, kind=1, name=None):
    s = Scene('Tools/Controls/pictures/hud_mouse.png')
    for r in ((5, 5, 162, 45), (5, 51, 122, 22), (243, 25, 153, 26), (536, 5, 100, 98), (199, 332, 6, 5), (7, 327, 52, 26), (472, 327, 163, 26)): s.clear(*r)
    life(s, t, kind)
    y = 44 if kind == 1 else 34
    w = s.wide('C: spend 4 points') + 12; s.box(8, y, w, 18, t); s.text(14, y + 8, 'C: spend 4 points', t['text'], anchor='lm')
    words = 'Open a town portal'; w = s.wide(words) + 36; x = 320 - w // 2
    s.box(x, 26, w, 22, t); s.box(x + 5, 29, 16, 16, t, fill=CREAM, line=CREAM); s.text(x + 13, 36, 'V', (38, 36, 46), anchor='mm'); s.text(x + 27, 36, words, t['text'], anchor='lm')
    s.box(540, 8, 92, 92, t, fill=(10, 10, 14)); s.d.rectangle((575, 48, 594, 62), (120, 134, 150)); s.d.rectangle((583, 51, 587, 55), CREAM); s.d.polygon(((582, 57), (588, 57), (585, 61)), (108, 207, 227))
    s.box(269, 315, 102, 18, t); s.text(320, 323, 'Old Gulper', t['text'], anchor='mm')
    s.box(199, 334, 242, 16, t); s.bar(203, 338, 234, 8, .46, LIFE); s.d.rectangle((319, 339, 320, 344), CREAM)
    potions(s, t); skills(s, t)
    sub = '(0.15 seconds. Still works.)'; w = s.wide('Tester' + sub) + 22; x = 320 - w // 2
    s.box(x, 290, w, 18, t); s.text(x + 7, 298, 'Tester', (150, 190, 226) if t is DARK else (52, 84, 122), anchor='lm'); s.text(x + 15 + s.wide('Tester'), 298, sub, t['text'], anchor='lm')
    return s.save(name)

def trade(t, hudt, icons=2, name=None):
    s = Scene('Tools/Redesign/Armour_Shop/game/New_Portrait_Trade.png')
    for r in ((5, 5, 162, 45), (5, 51, 122, 22), (7, 327, 52, 26), (472, 327, 163, 26), (20, 114, 106, 14, True), (498, 114, 104, 14, True), (600, 125, 34, 3, True)): s.clear(*r)
    life(s, hudt, 1, '8', 279, 279, .1); w = s.wide('C: spend 6 points') + 12; s.box(8, 44, w, 18, hudt); s.text(14, 52, 'C: spend 6 points', hudt['text'], anchor='lm')
    potions(s, hudt); skills(s, hudt)
    for x, head in ((8, 'BERTRAM'), (378, 'BAG')):
        s.box(x, 128, 254, 190, t); cx = x + 62 if x == 8 else x + 192
        s.box(cx - 48, 117, 96, 22, hudt if t is not hudt else t, deep=t is hudt); s.text(cx, 127, head, hudt['text'], anchor='mm')
        for i in range(24): s.slot(x + 13 + i % 6 * 38, 157 + i // 6 * 38 - 1, t)
    s.box(609, 133, 18, 18, t, deep=True)
    for i in range(8): s.d.point((614 + i, 138 + i), t['text']); s.d.point((621 - i, 138 + i), t['text'])
    s.text(394, 144, '2', t['text'], anchor='lm'); s.icon(ART + 'UI/LiteUI/Coins.png', 401, 140, (10, 0, 19, 9))
    goods = [(ART + 'Items/SwordSet.png', (32, 0, 64, 32))] + [(f'{OUT}icons/{n}_{icons}.png', None) for n in ('WornLeatherCap', 'WornLeatherTrousers', 'WornLeatherVest')] + [(ART + 'Items/SwordSet.png', (0, 0, 32, 32))]
    for i, ((f, crop), price) in enumerate(zip(goods, ('10', '60', '90', '20', '50'))):
        x = 21 + i * 38; im = Image.open(f); off = (36 - (crop[2] - crop[0] if crop else im.width)) // 2
        s.icon(f, x + off, 156 + off - (2 if icons == 2 else 0), crop); s.text(x + 24, 184, price, (255, 222, 120), anchor='rm', rim=True); s.icon(ART + 'UI/LiteUI/Coins.png', x + 25, 180, (0, 0, 9, 9))
        if i > 2: s.text(x + 24, 174, '1', (255, 222, 120), anchor='rm', rim=True); s.icon(ART + 'UI/LiteUI/Coins.png', x + 25, 170, (10, 0, 19, 9))
    return s.save(name)

def talk(t, hudt, name=None):
    src = 'Tools/Redesign/Armour_Shop/game/New_Portrait_Talk.png'; s = Scene(src); old = Image.open(src).convert('RGB')
    s.clear(432, 256, 77, 12, True)
    s.box(122, 268, 396, 76, t)
    for px, x in ((66, 16), (1566, 516)):
        s.box(x, 236, 108, 108, hudt)
        face = old.crop((px, 726, px + 288, 726 + 288)).resize((96, 96), Image.BOX).convert('RGBA'); s.im.paste(face, (x + 6, 242))
    for i, l in enumerate(("Name's Bertram. Armour and swords. Nothing", 'fancy.')): s.text(136, 283 + i * 17, l, t['text'])
    w = s.wide('Bertram') + 16; s.box(506 - w, 259, w, 18, hudt); s.text(506 - w / 2, 267, 'Bertram', hudt['text'], anchor='mm')
    s.d.polygon(((497, 329), (505, 329), (501, 333)), t['soft'])
    return s.save(name)

def board(name, title, pictures):
    W = Image.new('RGB', (1920, 70 + sum(p.height + 20 for p in pictures)), (20, 20, 26)); d = ImageDraw.Draw(W); d.text((20, 12), title, (255, 255, 255), ImageFont.truetype('arialbd.ttf', 38)); y = 70
    for p in pictures: W.paste(p, (0, y)); y += p.height + 20
    W.save(OUT + name)

if __name__ == '__main__':
    for n, title, a, b in (('A', 'A: dark everywhere', DARK, DARK), ('B', 'B: paper everywhere', PAPER, PAPER), ('C', 'C: one frame. Dark over the game, paper where you read', PAPER, DARK)):
        board(f'Box_{n}.png', title, [hud(b), trade(a, b), talk(a, b)])
    now = Image.open('Tools/Controls/pictures/hud_mouse.png').convert('RGB')
    rows = Image.new('RGB', (1920, 1000), (20, 20, 26)); d = ImageDraw.Draw(rows); big = ImageFont.truetype('arialbd.ttf', 34)
    for i, (label, p) in enumerate([('Now', now)] + [(f'{k}: {w}', hud(DARK, k)) for k, w in ((1, 'one box, calm red'), (2, 'no box, only the bars'), (3, 'thin bars, number beside'))]):
        x, y = 20 + i % 2 * 950, 10 + i // 2 * 490; d.text((x, y), label, (255, 255, 255), big)
        rows.paste(p.crop((0, 0, 620, 290)).resize((930, 435), Image.LANCZOS), (x, y + 46))
        c = p.crop((24, 24, 474, 120)).convert('L'); print(label, 'mean brightness', round(sum(c.get_flattened_data()) / c.width / c.height))
    rows.save(OUT + 'Life_Bar.png')
    # the armour icons: in a slot as now, then both new ones, beside the potion and the ring
    W = Image.new('RGB', (1500, 1010), (20, 20, 26)); d = ImageDraw.Draw(W); names = ('WornLeatherCap', 'WornLeatherVest', 'WornLeatherTrousers')
    for r, (label, where) in enumerate((('Now: 222 to 347 colours', 'Tools/Redesign/Loot_Icons/cut/{}.png'), ('1: same size, 4 to 6 colours', OUT + 'icons/{}_1.png'), ('2: smaller, 4 to 6 colours', OUT + 'icons/{}_2.png'))):
        y = 10 + r * 333; d.text((20, y), label, (255, 255, 255), big)
        s = Scene.__new__(Scene); s.im = Image.new('RGBA', (186, 36)); s.d = ImageDraw.Draw(s.im)
        for i, n in enumerate([where.format(n) for n in names] + [ART + 'Items/HealthPotion.png', ART + 'Items/Rings/AmethystRing.png']):
            s.slot(i * 37, 0, PAPER); im = Image.open(n).convert('RGBA')
            if i == 4 and r: im = im.crop((2, 2, 34, 34))
            if im.width == 36: im = im.resize((32, 32), 0)      # what the 32 wide icon place does to a 36 wide picture
            s.im.alpha_composite(im, (i * 37 + 2, 2))
        b = s.im.resize((186 * 7, 252), 0); W.paste(b, (20, y + 50), b); b = s.im.resize((186, 36), 0)
    W.save(OUT + 'Armour_Icons.png')
