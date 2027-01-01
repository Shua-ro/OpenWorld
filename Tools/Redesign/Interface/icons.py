"""Card 100: the three leather armour icons with few colours, like the potion. 1 = same size, 2 = smaller. Run from the repo root: py -3.14 -B Tools/Redesign/Interface/icons.py"""
import sys
from collections import Counter
from PIL import Image
sys.path.insert(0, 'Tools/Redesign/Style_Critic')
import measure
measure.A = ''
HERE, SRC = 'Tools/Redesign/Interface/icons/', 'Tools/Redesign/Loot_Icons/cut/'
LINE = (24, 20, 26)
LEATHER = [(36, 20, 26), (82, 48, 40), (140, 94, 62), (206, 156, 110)]   # shadow (cooler), middle, light, highlight
ROPE = [(150, 112, 62), (206, 172, 106)]
LIMITS = [.22, .31, .36]                                             # brightness between the leather tones
lum = lambda c: (.299 * c[0] + .587 * c[1] + .114 * c[2]) / 255
LACES = {'WornLeatherVest': [(8, 7), (13, 7), (9, 8), (12, 8), (10, 9), (11, 9), (9, 10), (12, 10), (8, 11), (13, 11)],
         'WornLeatherTrousers': [(10, 4), (11, 4), (9, 5), (12, 5), (9, 6), (12, 6), (12, 7)]}
NEXT = ((-1, 0), (1, 0), (0, -1), (0, 1))

def make(name, scale):
    im = Image.open(SRC + name + '.png').convert('RGBA'); im = im.crop(im.getbbox())
    if scale != 1:
        im = im.resize((round(im.width * scale), round(im.height * scale)), Image.BOX)
    w, h = im.size; p = im.load(); tone = {}
    for y in range(h):
        for x in range(w):
            c = p[x, y]
            if c[3] < 128: continue
            rope = name != 'WornLeatherCap' and y < h * .45 and (name != 'WornLeatherVest' or scale == 1 and .32 < x / w < .7) and c[0] - c[2] > 62 and lum(c) > .42 
            tone[x, y] = (ROPE[lum(c) > .56] if rope else LEATHER[sum(lum(c) > l for l in LIMITS)])
    edge = {q for q in tone if any((q[0] + i, q[1] + j) not in tone for i, j in NEXT)}
    for _ in range(3):                                                  # a pixel alone in its tone joins its neighbours
        new = dict(tone)
        for (x, y), c in tone.items():
            if (x, y) in edge or c in ROPE: continue
            near = [tone[x + i, y + j] for i, j in NEXT if (x + i, y + j) in tone and (x + i, y + j) not in edge]
            if near and near.count(c) < 1 + (len(near) == 4 and _ == 0):
                best = Counter(n for n in near if n not in ROPE).most_common(1)
                if best: new[x, y] = best[0][0]
        tone = new
    for q in edge: tone[q] = LINE
    if scale != 1:                                                      # too small for the old laces: drawn again
        for q in LACES.get(name, []): tone[q] = ROPE[1]
    out = Image.new('RGBA', (32, 32)) if h <= 32 else Image.new('RGBA', (36, 36))
    ox, oy = (out.width - w) // 2, (out.height - h) // 2
    for (x, y), c in tone.items(): out.putpixel((x + ox, y + oy), c + (255,))
    return out

if __name__ == '__main__':
    for n in ('WornLeatherCap', 'WornLeatherVest', 'WornLeatherTrousers'):
        for k, s in ((1, 1), (2, .8)):
            f = f'{HERE}{n}_{k}.png'; make(n, s).save(f)
            r = measure.one(f, None); print(f'{n} {k}: {r[0]}x{r[1]}, outline {r[2]:.0%}, single {r[3]:.0%}, contrast {r[4]:.2f}, strength {r[5]:.2f}, colours {r[6]}')
