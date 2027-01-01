"""Card 78: cuts the Google Flow books of Ember Cut and Bolt Step to game pixels (one drawn pixel = 11.46 in the captures), 32 x 32 each. Run: py -3.14 icons.py"""
import os
from PIL import Image
H = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(H, '..', '..', '..', 'Assets', '_Project', 'Art', 'Items', 'Tomes', '')
OUT = H
S, W, N = 11.46, 25, 26
def tones(cols, most):
    """Merges the two nearest shades until few are left: a small bright sign keeps its colour."""
    g = []                                                              # [red, green, blue, pixels, the colours in it]
    dist = lambda a, b: 2 * (a[0] - b[0]) ** 2 + 4 * (a[1] - b[1]) ** 2 + 3 * (a[2] - b[2]) ** 2
    def join(a, b): n = a[3] + b[3]; return [*((a[k] * a[3] + b[k] * b[3]) / n for k in range(3)), n, a[4] | b[4]]
    for c in cols:
        near = min(g, key=lambda q: dist(q, c), default=None)
        if near and dist(near, c) < 900: g.remove(near); g.append(join(near, [*c, 1, {c}]))
        else: g.append([*c, 1, {c}])
    while len(g) > most:
        a, b = min(((a, b) for i, a in enumerate(g) for b in g[:i]), key=lambda q: dist(*q)); g.remove(a); g.remove(b); g.append(join(a, b))
    return {c: tuple(round(v) for v in q[:3]) for q in g for c in q[4]}
def book(src, name, x0, y0=108):
    im = Image.open(os.path.join(H, src)).convert('RGB'); px = {}
    for j in range(N):
        for i in range(W):
            cx, cy = x0 + (i + .5) * S, y0 + (j + .5) * S
            c = sorted((im.getpixel((int(cx + a), int(cy + b))) for a in (-2, 0, 2) for b in (-2, 0, 2)), key=sum)[4]
            if not (c[1] > 150 and c[1] > c[0] * 1.5 and c[1] > c[2] * 1.5): px[i, j] = c
    tone = tones(px.values(), 14)
    o = Image.new('RGBA', (32, 32))
    for (i, j), c in px.items(): o.putpixel((i + 3, j + 3), tone[c] + (255,))
    o.save(os.path.join(OUT, name + '.png')); return o
made = [Image.open(A + n + '.png').convert('RGBA') for n in ('TomeChargedSlash', 'TomeCrescentWave', 'TomeWhirlwind')]
made += [book('Flow_Ember.png', 'TomeEmberCut', 107), book('Flow_Bolt.png', 'TomeBoltStep', 102.7)]
o = Image.new('RGBA', (5 * 276 + 20, 390), (134, 113, 90, 255))
for i, im in enumerate(made): o.alpha_composite(im.resize((256, 256), 0), (20 + 276 * i, 10)); o.alpha_composite(im.resize((96, 96), 0), (100 + 276 * i, 280))
o.save(os.path.join(OUT, 'Icons.png'))
