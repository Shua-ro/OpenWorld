"""Card 83: other shapes for the Heavy support tome, 32 x 32 each, and a sheet beside a skill tome. Run: py -3.14 shapes.py"""
import os
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', '')
OUT, V0, V1, V2, V3 = (32, 20, 44), (60, 40, 92), (90, 60, 138), (132, 92, 190), (196, 160, 244)
P0, P1, P2, P3 = (150, 118, 88), (198, 168, 128), (232, 210, 170), (250, 238, 208)
G0, G1, G2 = (184, 128, 52), (228, 174, 81), (255, 226, 150)
ANVIL = ["..########", "#########.", ".#######..", "...####...", "...####...", "..######..", ".########."]
def new(): im = Image.new('RGBA', (32, 32)); return im, ImageDraw.Draw(im)
def anvil(im, x, y, c=(G2, G1, G0)):
    for j, row in enumerate(ANVIL):
        for i, k in enumerate(row):
            if k == '#': im.putpixel((x + i, y + j), (c[0] if j == 0 else c[1] if j < 4 else c[2]) + (255,))
def seal(d, x, y):
    d.ellipse((x, y, x + 8, y + 8), V1, OUT); d.point([(x + 2, y + 2), (x + 3, y + 2), (x + 2, y + 3)], V3); d.rectangle((x + 4, y + 4, x + 5, y + 5), V0)

def page():
    im, d = new()
    d.polygon([(6, 2), (21, 2), (27, 8), (27, 29), (6, 29)], P2, OUT)                     # the sheet, one corner folded
    d.line((7, 3, 20, 3), P3); d.line((7, 3, 7, 28), P3); d.line((26, 10, 26, 28), P1); d.line((8, 28, 26, 28), P1)
    d.polygon([(21, 2), (21, 8), (27, 8)], P1, OUT)
    anvil(im, 11, 10, ((120, 84, 170), V1, V0))
    for y, w in ((20, 12), (23, 8)): d.line((10, y, 10 + w, y), P0)
    seal(d, 18, 21); return im

def booklet():
    im, d = new()
    d.polygon([(8, 3), (24, 3), (24, 28), (8, 28)], V1, OUT); d.line((25, 5, 25, 29), P2); d.line((10, 29, 25, 29), P2); d.line((26, 5, 26, 30), OUT); d.line((9, 30, 26, 30), OUT)
    d.line((9, 4, 23, 4), V2); d.line((11, 4, 11, 27), V0)
    for y in (6, 11, 16, 21, 26): d.line((8, y, 11, y), P3)                               # sewn with thread
    anvil(im, 13, 12); return im

def scroll():
    im, d = new()
    d.rectangle((7, 6, 24, 26), P2, OUT); d.line((8, 8, 8, 24), P3); d.line((23, 8, 23, 24), P1)
    for y in (2, 24):
        d.rectangle((4, y, 27, y + 5), P2, OUT); d.line((5, y + 1, 26, y + 1), P3); d.line((5, y + 4, 26, y + 4), P1)
        d.rectangle((2, y + 1, 4, y + 4), V2, OUT); d.rectangle((27, y + 1, 29, y + 4), V2, OUT)
    anvil(im, 11, 12, ((120, 84, 170), V1, V0)); return im

made = [('1 Page with a seal', page()), ('2 Sewn booklet', booklet()), ('3 Scroll', scroll())]
for n, im in made: im.save(os.path.join(H, 'Shape_%s.png' % n.split(' ', 1)[0]))
skill = Image.open(R + 'Assets/_Project/Art/Items/Tomes/TomeChargedSlash.png').convert('RGBA')
slot = Image.open(R + 'Assets/_Project/Art/UI/LiteUI/Slot.png').convert('RGBA')
F = ImageFont.truetype(R + 'Assets/_Project/Fonts/Pixel/monogram.ttf', 48)
o = Image.new('RGBA', (1640, 560), (189, 171, 148, 255)); d = ImageDraw.Draw(o)
for i, (n, im) in enumerate([('Skill tome', skill)] + made):
    x = 30 + 405 * i; d.rectangle((x, 20, x + 340, 360), (134, 113, 90)); o.alpha_composite(im.resize((320, 320), 0), (x + 10, 30))
    d.text((x, 370), n, (62, 46, 38), F)
    d.rectangle((x, 440, x + 107, 547), (134, 113, 90), (245, 236, 226), 4); o.alpha_composite(im.resize((96, 96), 0), (x + 6, 446))  # as big as in the bag
o.convert('RGB').save(os.path.join(H, 'Shapes.png'))
