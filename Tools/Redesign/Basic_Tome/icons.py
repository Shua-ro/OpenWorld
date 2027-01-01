"""Card 78: the books of Ember Cut and Bolt Step, 32 x 32, made from the Charged Slash book. Run: py -3.14 icons.py"""
import os, colorsys
from PIL import Image
H = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(H, '..', '..', '..', 'Assets', '_Project', 'Art', 'Items', 'Tomes', '')
SRC = Image.open(A + 'TomeChargedSlash.png').convert('RGBA')
FLAME = ["....#.....", "....##....", "...###....", "..####.#..", ".##o##.##.", ".#ooo####.", "##oWoo###.", "##oWWoo##.", ".#oWWWo#..", "..#oWo#..."]
BOLT = ["....####..", "...####...", "..####....", ".#######..", "...####...", "..####....", "..###.....", ".###......", ".#........"]
def book(name, hue, sat, val, sign, cols):
    im = SRC.copy(); reds = [im.getpixel((x, y)) for y in range(8, 24) for x in range(8, 24)]
    cover = max(set(c for c in reds if c[0] > c[1] * 2.2), key=reds.count)
    for y in range(7, 23):                                              # the old sword goes
        for x in range(7, 22 if y > 11 else 23):
            r, g, b, a = im.getpixel((x, y))
            if a and g > r * .45 and x < (21 if y > 11 else 22) and not (x > 18 and y > 20): im.putpixel((x, y), cover)
    for y in range(32):
        for x in range(32):
            r, g, b, a = im.getpixel((x, y))
            if a and r > g * 1.9 and r > b * 1.6:
                h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); im.putpixel((x, y), tuple(round(k * 255) for k in colorsys.hsv_to_rgb(hue, min(1, s * sat), min(1, v * val))) + (a,))
    for j, row in enumerate(sign):
        for i, k in enumerate(row):
            if k != '.': im.putpixel((10 + i, 9 + j), cols[k] + (255,))
    im.save(os.path.join(H, name + '.png')); return im
made = [SRC, book('TomeEmberCut', .03, .85, .62, FLAME, {'#': (255, 120, 36), 'o': (255, 190, 70), 'W': (255, 246, 200)}),
        book('TomeBoltStep', .63, .55, .62, BOLT, {'#': (255, 226, 84)})]
o = Image.new('RGBA', (3 * 280 + 40, 400), (134, 113, 90, 255))
for i, im in enumerate(made): o.alpha_composite(im.resize((256, 256), 0), (20 + 280 * i, 10)); o.alpha_composite(im.resize((96, 96), 0), (100 + 280 * i, 285))
o.save(os.path.join(H, 'Icons.png'))
