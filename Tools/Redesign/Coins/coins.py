"""Cuts the three coins (bronze, silver, gold) out of the Flow screenshot and halves them to 9 x 9: python coins.py"""
import os
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
im = Image.open("Coins_Flow.jpg").convert("RGB")
P = 9.8                                   # one drawn pixel in the screenshot
LEFT, TOP = {"Bronze": 137, "Silver": 539, "Gold": 940.5}, 264.5
green = lambda c: c[1] > 200 and c[0] < 140 and c[2] < 140
def native(x0):                           # the 18 x 18 pixels as drawn
    g = [[im.getpixel((round(x0 + (x + .5) * P), round(TOP + (y + .5) * P))) for x in range(18)] for y in range(18)]
    return g
def snap(g):                              # jpeg noise away: the few flat tones it was drawn with
    tones = []
    for c in sorted((c for r in g for c in r if not green(c)), key=lambda c: sum(c)):
        t = next((t for t in tones if sum(abs(a - b) for a, b in zip(t[0], c)) < 48), None)
        t.append(c) if t else tones.append([c])
    mid = [(t[0], tuple(sorted(v)[len(v) // 2] for v in zip(*t))) for t in tones]
    return [[None if green(c) else min(mid, key=lambda m: sum(abs(a - b) for a, b in zip(m[1], c)))[1] for c in r] for r in g]
for i, (name, x0) in enumerate(LEFT.items()):
    g = snap(native(x0))
    big = Image.new("RGBA", (18, 18)); small = Image.new("RGBA", (9, 9))
    for y in range(18):
        for x in range(18):
            if g[y][x]: big.putpixel((x, y), g[y][x] + (255,))
    dark = min((c for r in g for c in r if c), key=lambda c: sum(c) + (60 if c[2] > c[0] + 40 else 0))
    pair = lambda x, y: [g[2 * y + b][2 * x + a] for b in (0, 1) for a in (0, 1)]
    full = lambda x, y: 0 <= x < 9 and 0 <= y < 9 and sum(c is not None for c in pair(x, y)) >= 2
    tone = lambda c: sum(c)
    for y in range(9):
        for x in range(9):                # full round shape, one closed outline, inside it the drawn pixels
            if not full(x, y): continue
            edge = not all(full(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            c = g[2 * y + (y > 4)][2 * x + (x > 4)]
            if (x, y) == (4, 4) and c is None: continue
            if edge: c = dark
            elif c is None or (c == dark and not (3 <= x <= 5 and 3 <= y <= 5)): c = g[12][4]
            small.putpixel((x, y), c + (255,))
    big.save(f"{name}_18.png"); small.save(f"Coin_{name}.png")
view = Image.new("RGBA", (620, 420), (236, 220, 200, 255))
for i, n in enumerate(LEFT):
    b = Image.open(f"{n}_18.png").resize((180, 180), 0); s = Image.open(f"Coin_{n}.png")
    view.alpha_composite(b, (10 + i * 200, 10)); s3 = s.resize((135, 135), 0); view.alpha_composite(s3, (30 + i * 200, 210))
    view.alpha_composite(s.resize((27, 27), 0), (80 + i * 200, 370))
view.save("Preview.png")
sheet = Image.new("RGBA", (29, 9))        # what the game uses
for i, n in enumerate(LEFT): sheet.paste(Image.open(f"Coin_{n}.png"), (i * 10, 0))
sheet.save("../../../Assets/_Project/Art/UI/LiteUI/Coins.png")
