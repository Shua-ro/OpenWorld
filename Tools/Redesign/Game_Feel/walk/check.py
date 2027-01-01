"""Only the walk changed, no new colours, nothing touches the edge of its cell, and how much of the head is new in each picture.  python check.py"""
from PIL import Image
from walk import *
for k in SETS:
    for name in ('Body', 'Body_Boots', 'Sword1', 'Sword2', 'Sword3', 'GulpersTooth'):
        a, b = (Image.open(p).convert('RGBA') for p in (HERO / f'{name}.png', here / f'{name}_{k}.png'))
        cols = lambda im: {q for _, q in im.getcolors(9999) if q[3]}
        same = all(cell(a, r, c).tobytes() == cell(b, r, c).tobytes() for r in range(4) for c in range(17) if not 3 <= c <= 8)
        edge = [(r, c) for r in range(4) for c in range(3, 9) for q in [cell(b, r, c).getbbox()] if q[0] < 1 or q[1] < 1 or q[2] > 95 or q[3] > 95]
        print(k, name, 'same size', a.size == b.size, '| rest untouched', same, '| new colours', cols(b) - cols(a), '| at the edge', edge)
    b = Image.open(here / f'Body_Boots_{k}.png').convert('RGBA')
    for r, n in ((RIGHT, 'side'), (DOWN, 'front')):
        t = 0; d = SETS[k]['head']
        for s in range(3):
            f, g = cell(b, r, 3 + s), cell(b, r, 3 + (s + 1) % 3); m = []
            for dx in (-1, 0, 1):
                for dy in range(-3, 4):
                    pts = [(f.getpixel((x, y + d[s])), g.getpixel((x + dx, y + d[s] + dy))) for y in range(35, 54) for x in range(31, 64)]
                    pts = [p for p in pts if p[0][3] == 255 or p[1][3] == 255]; m.append(sum(p != q for p, q in pts) / len(pts))
            t += min(m)
        print('  head redrawn,', n, f'{100 * t / 3:.0f}% (today 0%)')
