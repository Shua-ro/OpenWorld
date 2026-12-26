"""Draws the town portal: a narrow doorway of pale light with a warm evening town in it. NOT an oval: those are the dungeon gates.
14 pictures in a row, 36x48 each: 0-5 it opens, 6-13 the loop. The foot of the door is in the middle, 7 pixels up.
    python portal.py            writes Assets/_Project/Resources/TownPortal/TownPortal.png and Preview.png beside this file"""
import math, os
from PIL import Image
W, H, FOOT, CX = 36, 48, 7, 18
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "_Project", "Resources", "TownPortal", "TownPortal.png")
EDGE, MINT, PALE, WHITE = (46, 104, 98), (142, 224, 200), (206, 248, 230), (250, 255, 248)
SKY = [(255, 240, 196), (255, 222, 150), (250, 194, 112), (226, 152, 88), (176, 106, 80)]  # low to high
ROOF, ROOF2, WINDOW = (112, 66, 66), (146, 88, 74), (255, 244, 190)

def inside(x, y, half, tall):
    """Pixel x from the middle (half pixels), y up from the foot, in a door with a round top."""
    if y < 0 or abs(x) > half: return False
    straight = tall - half
    return y <= straight or x * x + (y - straight) ** 2 <= half * half + 0.3

def town(x, y, half):
    """The evening behind the door."""
    # two gabled houses and a chimney
    if -7.6 <= x < 0.6 and y < 15 - 1.6 * abs(x + 3.5) and not (y < 8 and abs(x + 3.5) > 3.1): return WINDOW if x in (-4.5, -3.5) and y in (3, 4) else ROOF
    if x >= 0 and y < 10 - 1.4 * abs(x - 4) and not (y < 5 and abs(x - 4) > 2.6): return WINDOW if x == 3.5 and y in (2, 3) else ROOF2
    t = y / 34 * 4.2 + (.35 if (int(x + 20) + int(y)) % 2 else -.05)
    return SKY[max(0, min(4, int(t)))]

def frame(half, tall, t=0., motes=False, glow=1.):
    im = Image.new("RGBA", (W, H)); p = im.load()
    def put(x, y, c, a=255):
        if 0 <= x < W and 0 <= y < H: p[x, H - 1 - y] = (*c, a)
    # light on the ground: flat rings
    ring = half + 6
    for x in range(W):
        for y in range(FOOT * 2 + 1):
            d = math.hypot((x + .5 - CX) / ring, (y - FOOT) / (ring * .36))
            if d < 1: put(x, y, MINT, int(70 * glow) if d < .78 else int(150 * glow))
    # a halo close around the door, in two flat steps
    for x in range(W):
        for y in range(FOOT, H):
            u, v = x + .5 - CX, y - FOOT
            if inside(u, v, half + 1, tall + 1): continue
            if inside(u, v, half + 2, tall + 2): put(x, y, MINT, int(95 * glow))
            elif inside(u, v, half + 4, tall + 4) and (x + y) % 2 == 0: put(x, y, MINT, int(45 * glow))
    for x in range(W):
        for y in range(FOOT, H):
            u, v = x + .5 - CX, y - FOOT
            if not inside(u, v, half + 1, tall + 1): continue
            if not inside(u, v, half, tall): put(x, y, EDGE)
            elif half < 2 or not inside(u, v, half - 1, tall - 1):
                run = (v / tall + (.5 if u > 0 else 0) - t) % 1          # a gleam that climbs the frame
                put(x, y, WHITE if run < .16 or half < 2 else PALE)
            elif not inside(u, v, half - 2, tall - 2): put(x, y, MINT)
            else: put(x, y, town(u, v, half))
    if motes:
        for x0, start in ((3, .0), (32, .3), (6, .55), (29, .8), (2, .7)):
            s = (t + start) % 1
            put(x0 + (1 if s > .5 else 0), int(FOOT + 2 + s * 26), PALE, 255 if s < .7 else 130)
    return im

frames = [frame(h, y, glow=g) for h, y, g in ((.6, 8, .3), (.6, 20, .45), (1.6, 32, .6), (3.6, 36, .75), (6.6, 37, .9), (9.6, 38, 1.1))]
frames += [frame(9, 37, i / 8, True) for i in range(8)]
sheet = Image.new("RGBA", (W * len(frames), H))
for i, f in enumerate(frames): sheet.paste(f, (i * W, 0))
sheet.save(OUT)
back = Image.new("RGBA", sheet.size, (58, 62, 58, 255)); back.alpha_composite(sheet)
back.resize((sheet.width * 4, H * 4), Image.NEAREST).save(os.path.join(HERE, "Preview.png"))
