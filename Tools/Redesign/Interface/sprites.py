"""Card 100: the finished interface sprites, 1 dot = 1 canvas unit, and a picture of the bag window made with them. Run from the repo root: py -3.14 -B Tools/Redesign/Interface/sprites.py"""
import os
from PIL import Image
import mockup as m
OUT = 'Tools/Redesign/Interface/sprites/'; os.makedirs(OUT, exist_ok=True)
INK, GOLD = m.INK, m.GOLD
SHEET = dict(m.PAPER, fill=(220, 206, 190))            # lighter paper, for what is read inside a window
def save(name, im): im.save(OUT + name + '.png'); return im
def box(fill, line, shade=False, size=7):
    im = Image.new('RGBA', (size, size)); e = size - 1
    for y in range(size):
        for x in range(size):
            d = min(x, y, e - x, e - y); corner = (x in (0, e)) and (y in (0, e)); inner = x in (2, e - 2) and y in (2, e - 2)
            if corner: continue
            c = INK if d == 0 else line if d == 1 or inner else tuple(int(v * .8) for v in fill) if shade and y == 2 else fill
            im.putpixel((x, y), c + (255,))
    return im
S = {
    'Box_Dark': box(m.DARK['fill'], m.DARK['line']), 'Box_Dark_Deep': box(m.DARK['deep'], m.DARK['deepline']),
    'Box_Paper': box(m.PAPER['fill'], m.PAPER['line']), 'Box_Sheet': box(SHEET['fill'], SHEET['line']), 'Box_Button': box(m.PAPER['deep'], m.PAPER['line']),
    'Slot_Dark': box(m.DARK['slot'], m.DARK['slotline'], True), 'Slot_Paper': box(m.PAPER['slot'], m.PAPER['slotline'], True), 'Slot_Gold': box(m.DARK['slot'], GOLD, True),
}
def bar(h, two):                                       # row 0 light, the rest the colour; drawn at its own height
    im = Image.new('RGBA', (4, h), two[0] + (255,)); im.paste(two[1] + (255,), (0, 0, 4, 1)); return im
S['Life_Fill'], S['Exp_Fill'], S['Boss_Fill'] = bar(13, m.LIFE), bar(3, m.EXP), bar(6, m.LIFE)
back = Image.new('RGBA', (5, 5), INK + (255,)); back.paste((30, 22, 28, 255), (1, 1, 4, 4))
for c in ((0, 0), (4, 0), (0, 4), (4, 4)): back.putpixel(c, (0, 0, 0, 0))
S['Bar_Back'] = back
x = Image.new('RGBA', (8, 8))
for i in range(8): x.putpixel((i, i), (62, 46, 38, 255)); x.putpixel((7 - i, i), (62, 46, 38, 255))
S['Cross'] = x
for n, im in S.items(): save(n, im)

def nine(im, w, h, b=3):                               # what Unity's Sliced does
    s = im.width; out = Image.new('RGBA', (w, h)); xs = ((0, b, 0, b), (b, s - b, b, w - b), (s - b, s, w - b, w)); ys = ((0, b, 0, b), (b, s - b, b, h - b), (s - b, s, h - b, h))
    for x0, x1, X0, X1 in xs:
        for y0, y1, Y0, Y1 in ys: out.paste(im.crop((x0, y0, x1, y1)).resize((X1 - X0, Y1 - Y0), 0), (X0, Y0))
    return out

def bag():
    s = m.Scene('Tools/Controls/pictures/hud_mouse.png'); s.bg = m.hud(m.DARK); s.bg = Image.blend(s.bg, Image.new('RGB', s.bg.size), .45)
    put = lambda n, x, y, w, h: s.im.alpha_composite(nine(S[n], w, h), (x, y))
    X, Y = 96, 22; put('Box_Paper', X, Y, 448, 280); put('Box_Dark', X + 154, Y - 11, 140, 22); s.text(X + 224, Y - 1, 'INVENTORY', m.CREAM, anchor='mm')
    put('Box_Button', X + 422, Y + 8, 18, 18); s.im.alpha_composite(S['Cross'], (X + 427, Y + 13))
    for i, t in enumerate(('Bag', 'Stats', 'Craft', 'Bonds', 'Quests')):
        put('Box_Dark' if i == 0 else 'Box_Button', X + 14 + i * 62, Y + 27, 58, 24); s.text(X + 43 + i * 62, Y + 38, t, m.CREAM if i == 0 else (76, 56, 44), anchor='mm')
    put('Box_Sheet', X + 14, Y + 58, 176, 206); s.text(X + 102, Y + 71, 'EQUIPMENT', (62, 46, 38), anchor='mm'); s.text(X + 102, Y + 251, 'LEVEL 5', (62, 46, 38), anchor='mm')
    hero = Image.open('Assets/_Project/Art/Character/Hero/Body_Boots.png').convert('RGBA').crop((0, 0, 96, 96)); s.im.alpha_composite(hero, (X + 54, Y + 98))
    for h, x, y in (('head', 70, 18), ('chest', 14, 104), ('legs', 126, 104), ('weapon', 14, 62), ('shield', 126, 62), ('ring', 32, 146), ('amulet', 108, 146)):
        put('Slot_Paper', X + 14 + x, Y + 58 + y, 36, 36); i = {'head': 'Cap', 'chest': 'Vest', 'legs': 'Trousers'}.get(h)
        if i: s.icon(f'{m.OUT}icons/WornLeather{i}_2.png', X + 16 + x, Y + 60 + y)
        else: s.icon(f'{m.ART}UI/LiteUI/Hints/hint_{h}.png', X + 20 + x, Y + 64 + y, size=(24, 24))
    s.text(X + 204, Y + 66, 'BAG', (62, 46, 38), anchor='lm')
    for i in range(24): put('Slot_Paper', X + 202 + i % 6 * 38, Y + 74 + i // 6 * 38, 36, 36)
    put('Box_Sheet', X + 250, Y + 130, 150, 62)
    for k, (t, c) in enumerate((('Worn Leather Cap', (62, 46, 38)), ('Head, F Rank', (104, 82, 70)), ('Better', (48, 104, 42)), ('Worse', (150, 44, 44)))): s.text(X + 260, Y + 140 + k * 13, t, c, anchor='lm')
    return s.save('Bag_Window.png')

lin = lambda v: v / 255 / 12.92 if v / 255 <= .04045 else ((v / 255 + .055) / 1.055) ** 2.4
L = lambda c: .2126 * lin(c[0]) + .7152 * lin(c[1]) + .0722 * lin(c[2])
def ratio(a, b): a, b = sorted((L(a), L(b)), reverse=True); return (a + .05) / (b + .05)
if __name__ == '__main__':
    bag()
    for n, a, b in (('ink on paper', (62, 46, 38), m.PAPER['fill']), ('ink on sheet', (62, 46, 38), SHEET['fill']), ('soft 104,82,70 on sheet', (104, 82, 70), SHEET['fill']), ('faint 150,128,110 on sheet', (150, 128, 110), SHEET['fill']), ('tab off 76,56,44 on button', (76, 56, 44), m.PAPER['deep']), ('green 70,140,60 on sheet', (70, 140, 60), SHEET['fill']), ('green 48,104,42 on sheet', (48, 104, 42), SHEET['fill']), ('red 170,60,60 on sheet', (170, 60, 60), SHEET['fill']), ('red 150,44,44', (150, 44, 44), SHEET['fill']), ('cream on dark', m.CREAM, m.DARK['fill']), ('soft on dark', m.DARK['soft'], m.DARK['fill']), ('cream on life', m.CREAM, m.LIFE[0])): print(n, round(ratio(a, b), 1))
