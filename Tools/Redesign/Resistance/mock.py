"""Card 84: mockups of resistance on the Stats tab and on an item, on a real screenshot (1920x1080, 1 canvas unit = 3 pixels).
Run: py -3.14 mock.py   (needs Pillow)"""
import os
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', '')
FONT = ImageFont.truetype(R + 'Assets/_Project/Fonts/Pixel/monogram.ttf', 16)
INK, SOFT, GREEN, PAPER, FIRE, BLUE = (62, 46, 38), (112, 90, 78), (22, 72, 31), (252, 243, 235), (186, 60, 20), (40, 70, 150)
SIGN = {n: Image.open(R + f'Assets/_Project/Art/UI/LiteUI/Elements/Element_{n}.png').convert('RGBA') for n in ('Fire', 'Ice', 'Wind', 'Lightning')}

class Screen:
    def __init__(s):
        s.base = Image.open(R + 'Tools/Boss_Lesson/title_and_stats.png').convert('RGBA')
        s.im = Image.new('RGBA', (640, 360)); s.d = ImageDraw.Draw(s.im); s.d.fontmode = '1'
        s.box(114, 180, 172, 60, PAPER)                         # the old breakdown's text
    def box(s, x, y, w, h, c): s.d.rectangle((x, y, x + w - 1, y + h - 1), c)
    def text(s, x, base, t, c, right=False): s.d.text((x - FONT.getlength(t) if right else x, base), t, c, FONT, 'ls')
    def tip(s, rows):
        for i, (a, b) in enumerate(rows):
            s.text(119, 193 + 13 * i, a, INK if i == 0 else SOFT); s.text(276, 193 + 13 * i, b, INK if i == 0 else SOFT, True)
    def item(s, rows):                                          # the tooltip of an armour piece, on the dark at the right
        x, y, w = 420, 196, 212; h = 12 + 13 * len(rows); s.box(x, y, w, h, INK); s.box(x + 2, y + 2, w - 4, h - 4, PAPER)
        for i, (a, c, *r) in enumerate(rows):
            s.text(x + 8, y + 15 + 13 * i, a, c)
            if r: s.text(x + w - 8, y + 15 + 13 * i, r[0], r[1], True)
    def out(s, name):
        s.base.alpha_composite(s.im.resize((1920, 1080), 0)); s.base.convert('RGB').save(os.path.join(H, name))

def a():
    s = Screen()
    for i, (n, v) in enumerate((('Fire', '36%'), ('Ice', '0%'), ('Wind', '0%'), ('Lightning', '0%'))):
        s.im.alpha_composite(SIGN[n], (297 + 42 * i, 266)); s.text(318 + 42 * i, 280, v, INK if v != '0%' else SOFT)
    s.tip([('Fire resistance', '36%'), ('Gear', '36%'), ('A hit of 100', '64'), ('At most', '75%')]); s.out('A_Four_Signs.png')

def b():
    s = Screen(); s.text(298, 279, 'Fire resist', SOFT); s.text(403, 279, '36%', INK, True)
    s.tip([('Fire resistance', '36%'), ('Gear', '36%'), ('A hit of 100', '64'), ('At most', '75%')]); s.out('OLD_B_One_Row.png')

def tip():
    s = Screen(); s.tip([('Physical hits', '-9%'), ('Armour worn', '-9%'), ('', ''), ('', '')])
    s.item([('Fine Worn Leather Vest', INK), ('Magic chest armour - F Rank', SOFT), ('-4% physical damage taken', INK), ('+12% fire resistance', BLUE),
            ('If equipped:', SOFT), ('Physical damage taken', INK, '-4%', GREEN), ('Fire resistance', INK, '+12%', GREEN)]); s.out('Item_Tooltip.png')

a(); b(); tip()
