"""The clip of card 88, second part: the same four seconds on the meadow, today above and new below. He walks in, hits a slime twice
with the freeze, push, red flash and slash of today, and leaves. New: slimes breathe and squash, plants sway and give way to his feet,
steps throw up dust, hits throw sparks and drops. Ground: a real screenshot.  python scene.py soft|strong [test]"""
import math, subprocess, sys, tempfile
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
here = Path(__file__).parent; G = here.parent; ROOT = here.parents[3]; ART = ROOT / 'Assets/_Project/Art'
sys.path.insert(0, str(G / 'walk'))
W, H, Z, T, N = 244, 118, 4, 200, 96
F = ImageFont.truetype('arialbd.ttf', 26)
LEFT, RIGHT = 1, 2

# ---- the meadow: the screenshot without its figures, and its plants as separate pieces
shot = Image.open(ROOT / 'Tools/Playtest_27_31/pack_large.png').convert('RGB').resize((640, 360), 0).crop((40, 112, 40 + W, 112 + H))
def patch(box, by):                                             # cover a figure with the grass beside it
    shot.paste(shot.crop((box[0] + by[0], box[1] + by[1], box[2] + by[0], box[3] + by[1])), box[:2])
patch((93, 5, 116, 23), (-25, 0)); patch((58, 30, 81, 48), (26, 2)); patch((147, 2, 170, 19), (-24, 6))
patch((24, 62, 46, 79), (24, 4)); patch((112, 56, 143, 82), (-44, -4)); patch((184, 60, 206, 76), (-32, -3))
def plants():
    """Leaves, flowers and dry grass: what stands out from the ground around it. Returns the ground without them and the pieces."""
    calm = shot.filter(ImageFilter.MedianFilter(17)); a, b = shot.load(), calm.load()
    def plant(x, y):
        p, q = a[x, y], b[x, y]
        return (q[0] - p[0] > 20 and p[1] > p[0] * 1.2) or min(p) > 105 or (p[0] > 150 and p[2] < 95 and p[0] > p[1] + 20) or (p[0] < 105 and p[2] < 40 and q[0] - p[0] > 12)
    on = {(x, y) for x in range(W) for y in range(H) if plant(x, y)}; todo, bits = set(on), []
    while todo:
        heap, bit = [todo.pop()], set()
        while heap:
            x, y = heap.pop(); bit.add((x, y))
            for i in range(-2, 3):
                for j in range(-2, 3):
                    if (x + i, y + j) in todo: todo.discard((x + i, y + j)); heap.append((x + i, y + j))
        ys = [y for _, y in bit]; xs = [x for x, _ in bit]
        if 4 <= len(bit) <= 130 and max(xs) - min(xs) < 24 and max(ys) - min(ys) < 18: bits.append(({p: a[p] for p in bit}, min(xs), max(xs), min(ys), max(ys)))
    bare = shot.copy(); c = bare.load()
    for bit, *_ in bits:
        for p in bit: c[p] = b[p]
    return bare, bits
BARE, PLANTS = plants()

# ---- figures
def sheets(body, sword):
    b = Image.open(body).convert('RGBA'); b.alpha_composite(Image.open(sword).convert('RGBA')); return b
OLD = sheets(ART / 'Character/Hero/Body_Boots.png', ART / 'Character/Hero/Sword2.png')
NEW = sheets(G / 'walk/Body_Boots_soft.png', G / 'walk/Sword2_soft.png')
def cell(im, r, c, n=N): return im.crop((c * n, r * n, c * n + n, r * n + n))
def slime(size, colour):
    return [cell(Image.open(here / f'Slime_{size}_{colour}_Life.png').convert('RGBA'), 0, c, 32) for c in range(6)]
STILL = [(104, 20, 'Medium', 'Red'), (69, 45, 'Medium', 'Green'), (35, 76, 'Medium', 'Green'), (232, 30, 'Small', 'Green'), (205, 18, 'Small', 'Blue')]  # middle, feet
AT = (166, 80)                                                  # the one that gets hit

# ---- the play, in ticks of 20 ms
PACE, IN, SWINGS, OUT = 243 / 100, 66, (68, 92), 126
STOP = AT[0] - 26
def hero(t):
    """x, row, column; what the sword does: ticks since the swing began."""
    for s in SWINGS:
        u = t - s
        if 0 <= u < 21:
            u = u if u < 5 else 5 if u < 8 else u - 3              # the freeze: 3 ticks when the cut lands
            return STOP + min(4, max(0, u - 3)), RIGHT, 9 + (0 if u < 4 else 1 + min(2, (u - 4) // 2) if u < 9 else min(7, 4 + (u - 9) // 2)), u
    if t < IN: return STOP - (IN - t) * PACE, RIGHT, 3 + t // 4 % 6, -1
    if t < OUT: return STOP + (4 if t > SWINGS[0] + 9 else 0), RIGHT, 0, -1
    return STOP + 4 - (t - OUT) * PACE, LEFT, 3 + (t - OUT) // 4 % 6, -1
HITS = [s + 5 for s in SWINGS]
def target(t):
    """How far pushed, how high, ticks since the last hit."""
    far = high = 0; last = 99
    for h in HITS:
        u = t - h
        if u < 0: continue
        last = u; p = min(1, max(0, u - 3) / 8)
        far += 8 * (1 - (1 - p) ** 2); high = 5 * math.sin(p * math.pi)
    if t > 140: far = max(0, far - (t - 140) * .4)                # it comes back: 20 pixels a second
    return far, high, last


def put(im, f, x, y, n): im.paste(f, (round(x) - n // 2, round(y)), f)
def oval(im, x, y, w, h):
    px = im.load()
    for j in range(-h, h + 1):
        for i in range(-w, w + 1):
            if (i / (w + .5)) ** 2 + (j / (h + .5)) ** 2 <= 1 and 0 <= x + i < W and 0 <= y + j < H:
                px[x + i, y + j] = tuple(int(c * .68) for c in px[x + i, y + j])
def dot(im, x, y, c, s=1):
    for i in range(s):
        for j in range(s):
            if 0 <= round(x) + i < W and 0 <= round(y) + j < H: im.putpixel((round(x) + i, round(y) + j), c)
def slash(im, cx, cy, p):
    """SwordSlashVfx.Draw, for a cut to the right."""
    h = 1 - min(1, p / .55); head = 1 - h * h; tail = max(0, (p - .3) / .7); span = max(head - tail, 1e-4); alpha = 1 if p < .75 else 1 - (p - .75) / .25
    for y in range(-32, 32):
        for x in range(-32, 32):
            r = math.hypot(x + .5, y + .5)
            if not 16 <= r <= 27: continue
            s = math.degrees(math.atan2(y + .5, x + .5)) / 165 + .5
            if not tail <= s <= head: continue
            a = (s - tail) / span; thick = max(1, 11 * a ** .8 * min(1, (1 - a) * 7 + .15)); d = 27 - r
            if d > thick: continue
            c = 251 if d < 2 and a > .45 else 241 if d < 1.5 else 157 if a < .3 or d > thick - 1.5 else 224
            q = (cx + x, cy + y)
            if 0 <= q[0] < W and 0 <= q[1] < H: im.putpixel(q, tuple(int(c * alpha + o * (1 - alpha)) for o in im.getpixel(q)))
def pale(f):
    """The whole shape in one pale colour, as crits do in gold today (Silhouette.shader)."""
    o = Image.new('RGBA', f.size); o.paste((255, 244, 214, 255), mask=f.getchannel('A')); return o
def red(f):
    o = f.copy(); px = o.load()
    for x in range(f.width):
        for y in range(f.height):
            if px[x, y][3]: px[x, y] = (px[x, y][0], px[x, y][1] // 4, px[x, y][2] // 4, 255)
    return o

SOFT = dict(breath=(0, 0, 1, 1), sway=(0, 0, 1, 1, 0, 0, 0, 0), dust=1, drops=5, spark=3, nudge=0)
STRONG = dict(breath=(0, 1, 0, 2), sway=(0, 1, 2, 1, 0, -1, 0, 0), dust=2, drops=10, spark=5, nudge=1)
STEPS = [t for t in range(0, IN, 12)] + [t for t in range(OUT, T, 12)]  # a foot lands in every third picture


def draw(t, s):
    """s: None = today."""
    im = BARE.copy(); px = im.load(); hx_, row, col, sw = hero(t); hx_ = round(hx_); feet = AT[1]
    for bit, x0, x1, y0, y1 in PLANTS:
        lean = 0; mid = (x0 + x1) / 2
        if s:
            lean = s['sway'][int(t / T * 16 - mid / 40) % 8]
            if abs(y1 - feet) < 9 and abs(mid - hx_) < 11: lean = (1 if mid >= hx_ else -1) * (1 if s is SOFT else 2)
        tall = max(1, y1 - y0)
        for (x, y), c in bit.items():
            up = (y1 - y) / tall; k = 0 if up < .34 else lean if abs(lean) < 2 or up > .67 else lean // 2
            if 0 <= x + k < W: px[x + k, y] = c
    far, high, last = target(t)
    figures = []
    for i, (x, y, size, colour) in enumerate(STILL):
        f = slime(size, colour); k = 0
        if s: k = 3 if (t + i * 47) % 200 < 6 else s['breath'][(t * 4 // 50 + i * 3 // 2 + i) % 4]
        figures.append((y, 'slime', f[k], x, y, 7 + (k == 1) if size == 'Medium' else 5, size))
    f = slime('Medium', 'Blue'); k = 0
    if s: k = s['breath'][(t * 4 // 50 + 2) % 4]
    if s and last < 5: k = 4
    elif s and last < 9: k = 5
    elif s and last < 13: k = 1
    b = f[k]
    if last < (5 if s else 9): b = pale(b) if s else red(b)        # today the red is multiplied: a blue slime turns black
    figures.append((AT[1], 'hit', b, AT[0] + far, AT[1] - high, 7 + (2 if k == 4 else 0), 'Medium'))
    figures.append((feet + .5, 'hero', cell(NEW if s and 3 <= col <= 8 else OLD, row, col), hx_, feet, 0, ''))
    for _, what, f, x, y, w, size in sorted(figures, key=lambda q: q[0]):
        if what == 'hero': put(im, f, x, y - 74, N)
        else:
            oval(im, round(x) + 2, AT[1] - 1 if what == 'hit' else y - 1, w, 1)
            put(im, f, x, y - (21 if size == 'Medium' else 18), 32)
    if 4 <= sw < 12: slash(im, hx_, feet - 14, min(.99, (sw - 4) / 8))
    if s:
        for d in STEPS:                                          # a puff behind the foot that lands: grass-coloured, 4 pictures
            u = t - d; x, r, *_ = hero(d); x = round(x) - (6 if r == RIGHT else -6); side = -1 if r == RIGHT else 1
            if not 0 <= u < 16: continue
            k = u // 4; c = ((196, 203, 128), (184, 193, 112), (164, 176, 90), (150, 164, 76))[k]
            for i, j, big in (((0, 0, 1), (-2, 0, 0), (1, -1, 0)) if s is SOFT else ((0, 0, 1), (-3, 0, 1), (2, -1, 0), (-1, -2, 0), (-5, -1, 0))):
                if k == 3 and (i + j) % 2: continue
                dot(im, x + side * (k + abs(i)), feet - 1 + j - k // (2 if s is SOFT else 1), c, 2 if big and k < 3 else 1)
        for n, h in enumerate(HITS):
            u = t - h
            if u < 0: continue
            x0, y0 = AT[0] - 9 + 8 * n, AT[1] - 6
            if u < 6:                                            # the spark: a small star, then only its points
                reach = s['spark'] + u // 2
                for i in range(reach + 1):
                    if u >= 3 and i < reach - 1: continue
                    for dx, dy in ((i, 0), (-i, 0), (0, i), (0, -i)): dot(im, x0 + dx, y0 + dy, (255, 250, 225) if i < 2 and u < 3 else (250, 196, 84))
                    if s is STRONG and i <= reach // 2: [dot(im, x0 + a * i, y0 + b_ * i, (255, 250, 225)) for a in (1, -1) for b_ in (1, -1)]
            u -= 3
            if 0 <= u < 22:                                      # drops of slime: fly, fall, lie a moment
                for i in range(s['drops']):
                    a = (i * 7919 + n * 31) % 97 / 97; v = .5 + ((i * 104729 + n * 7) % 89) / 89 * .9; p = min(u, 15)
                    x = x0 + 3 + v * p * (.55 + a * .6); y = AT[1] - 5 + (a * 9 - 3) * p / 15 - 1.6 * p * (1 - p / 15) * (.6 + a)
                    dot(im, x, y, ((0, 149, 233), (44, 232, 245), (18, 78, 137))[i % 3], 2 if s is STRONG and i % 3 == 0 and p < 12 else 1)
            if s['nudge'] and 0 <= t - h < 4: im = ImageChops.offset(im, -1 if t - h < 2 else 1, 0)
    return im


def tag(d, x, y, text): d.rectangle((x, y, x + d.textlength(text, font=F) + 20, y + 36), fill=(20, 20, 24)); d.text((x + 10, y + 3), text, font=F, fill='white')
def both(t, s, name):
    pic = Image.new('RGB', (W * Z, H * Z * 2 + 6), (20, 20, 24)); d = ImageDraw.Draw(pic)
    for i, (k, text) in enumerate(((None, 'TODAY'), (s, name))):
        pic.paste(draw(t, k).resize((W * Z, H * Z), 0), (0, i * (H * Z + 6))); tag(d, 10, i * (H * Z + 6) + 10, text)
    return pic


if __name__ == '__main__':
    kind = sys.argv[1]; s = SOFT if kind == 'soft' else STRONG; name = 'NEW, ' + kind.upper()
    if 'test' in sys.argv:
        o = Image.new('RGB', (W * 2 * 3, H * 2 * 6))
        for i, t in enumerate((20, 24, 36, 50, 73, 75, 79, 84, 97, 100, 108, 116, 130, 136, 150, 165, 180, 195)): o.paste(draw(t, s).resize((W * 2, H * 2), 0), (i % 3 * W * 2, i // 3 * H * 2))
        o.save(here / f'test_{kind}.png'); sys.exit()
    import imageio_ffmpeg
    with tempfile.TemporaryDirectory() as tmp:
        for t in range(T): both(t, s, name).save(f'{tmp}/{t:03}.png', compress_level=1)
        out = here / f'World_{kind.capitalize()}.gif'
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-loglevel', 'error', '-framerate', '50', '-i', f'{tmp}/%03d.png', '-vf',
                        'split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle', str(out)], check=True)
    print(out.name, out.stat().st_size // 1024, 'KB')
