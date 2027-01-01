"""New slime types (card 79): draws each type from a small letter map, in the colours of the game's own slimes, so every type exists in every colour.
o outline, # body (shaded by itself), w white of the eye, e pupil, q mouth, k core seen inside, l lip.  Used by mock.py."""
from pathlib import Path
from PIL import Image
ROOT = Path(__file__).resolve().parents[3]
INK, EYE, MOUTH = (24, 20, 26), (25, 22, 35), (41, 44, 64)
#          light            middle          dark            deepest
COLOURS = {'Blue': ((73, 219, 229), (28, 144, 210), (31, 78, 124), (41, 44, 64)),
           'Green': ((105, 183, 88), (68, 127, 76), (44, 86, 66), (30, 58, 59)),
           'Red': ((227, 127, 131), (204, 72, 79), (142, 50, 60), (60, 42, 50))}
# All look right; mirrored they look left.
MAPS = {
 # Spitter: tall, with thick round lips in front.
 'Spitter_rest': """
....oooooooo......
..oo########oo....
.o############o...
.o#########we#ooo.
o##########we##llo
o#############lqqo
o#############lqqo
o##############llo
o#############ooo.
o#############o...
o#############o...
.o###########o....
..oo#######oo.....
....ooooooo.......""",
 # cheeks full, lips shut
 'Spitter_puff': """
.....oooooooo.....
...oo########oo...
..o############o..
.o#########we###o.
o##########we###o.
o##############llo
o##############qqo
o##############llo
o###############o.
o###############o.
o###############o.
.o#############o..
..oo#########oo...
....ooooooooo.....""",
 'Spitter_spit': """
....ooooooo.........
..oo#######oo...oo..
.o###########ooollo.
.o########we####lqqo
o#########we####lqqo
o###############lqqo
o###############lqqo
o#############ooollo
o#############o..oo.
.o###########o......
..oo#######oo.......
....ooooooo.........""",
 # Dasher: a drop lying down: round in front, swept back into two points.
 'Dasher_rest': """
o......ooooooo....
ooo..oo#######oo..
.o#oo###########o.
..o##########we##o
.oo##########we##o
o################o
oo###############o
..o##############o
...oo##########oo.
.....oooooooooo...""",
 # drawn together before the dash
 'Dasher_aim': """
oo...oooooo....
o#o.o######oo..
o##o#########o.
.o###########o.
.o########we##o
oo########we##o
o#############o
o#############o
o#############o
oo###########o.
..oo#######oo..
....ooooooo....""",
 'Dasher_dash': """
oooo......oooooooo.....
.o##ooooooo#######ooo..
..o##################o.
oooo##############we##o
.o################we##o
..o###################o
ooo##################o.
...ooo############ooo..
......oooooooooooo.....""",
 # Splitter: two slimes in one skin, a dent between them and two cores inside.
 'Splitter_rest': """
.....ooooo.....ooooo.....
...oo#####oo.oo#####oo...
..o#########o#########o..
.o#####################o.
.o##############we##we#o.
o###############we##we##o
o####kk########kk#######o
o###kkkk######kkkk######o
o####kk########kk#######o
o#######################o
.o#####################o.
..oo#################oo..
....ooooooooooooooooo....""",
 # Sticky: flat, sits in its own puddle
 'Sticky_rest': """
.......oooooooo.......
.....oo########oo.....
...oo############oo...
..o############we##o..
.o#############we###o.
o####################o
o##o####o######o#####o
.oo.oooo.oooooo.ooooo.""",
}


def draw(name, colour='Blue'):
    light, middle, dark, deep = COLOURS[colour]
    rows = MAPS[name].strip('\n').split('\n')
    w, h = max(map(len, rows)), len(rows)
    grid = [r.ljust(w, '.') for r in rows]
    im = Image.new('RGBA', (w, h))
    inside = [(x, y) for y in range(h) for x in range(w) if grid[y][x] not in '.o']
    top = min(y for _, y in inside); low = max(y for _, y in inside)
    left = min(x for x, _ in inside); right = max(x for x, _ in inside)
    for y in range(h):
        for x in range(w):
            c = grid[y][x]
            if c == '.': continue
            if c == 'o': p = INK
            elif c == 'w': p = (255, 255, 255)
            elif c == 'e': p = EYE
            elif c == 'q': p = MOUTH
            elif c in 'kl': p = light
            else:
                col = [b for a, b in inside if a == x]
                t = (y - min(col)) / max(1, max(col) - min(col) + 1); s = (x - left) / max(1, right - left)
                edge = grid[y][x + 1] == 'o' if x + 1 < w else True
                p = light if t < .32 - .22 * s and s < .8 else middle if t < .52 - .1 * s else dark
                if p == dark and (s > .8 and t > .55 or y >= low and s > .35): p = deep
                if p == dark and x - 1 >= 0 and grid[y][x - 1] == 'o' and t < .8: p = middle
            im.putpixel((x, y), p + (255,))
    # shine, upper left
    for x, y in inside:
        if y == top + 1 and im.getpixel((x, y))[:3] == light:
            im.putpixel((x, y), (255, 255, 255, 255)); im.putpixel((x + 1, y), (255, 255, 255, 255)); break
    return im


if __name__ == '__main__':
    s = Image.new('RGBA', (3 * 30, len(MAPS) * 16), (122, 137, 53, 255))
    for i, n in enumerate(MAPS):
        for j, c in enumerate(COLOURS): s.alpha_composite(draw(n, c), (j * 30 + 1, i * 16 + 1))
    s.resize((s.width * 8, s.height * 8), 0).save(Path(__file__).with_name('check.png'))
