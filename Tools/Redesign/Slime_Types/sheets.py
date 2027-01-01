"""The game sheets of the four new slimes (card 79), cells of 32, rows Down, Right, Up (left = Right mirrored in the game).
final/Slime_<type>_<colour>.png: columns stand, step, and for the Spitter puff, spit; for the Dasher drawn together, dash.
final/Slime_<type>_<colour>_Life.png: the six columns SlimeLife wants (rest, sunk, raised, blink, hit, rebound).  py -3.14 sheets.py"""
import sys
from pathlib import Path
from PIL import Image
import slimes as S
sys.path.insert(0, str(S.ROOT / 'Tools/Redesign/Game_Feel/world'))
from slimes import draw, MAPS, COLOURS
import importlib.util
spec = importlib.util.spec_from_file_location('life', S.ROOT / 'Tools/Redesign/Game_Feel/world/slimes.py'); L = importlib.util.module_from_spec(spec); spec.loader.exec_module(L)
here = Path(__file__).parent; N, FEET = 32, 22                  # the row below the lowest pixel, as in the game's own sheets (feet on row 21)
MAPS.update({
 'down_rest': """
....oooooooo....
..oo########oo..
.o############o.
.o##we####ew##o.
o###we####ew###o
o##############o
o#####llll#####o
o####lqqqql####o
o####lqqqql####o
o#####llll#####o
o##############o
.o############o.
..oo########oo..
....oooooooo....""",
 'down_puff': """
....oooooooooo....
..oo##########oo..
.o##############o.
o###we######ew###o
o###we######ew###o
o################o
o######llll######o
o######qqqq######o
o######llll######o
o################o
o################o
.o##############o.
..oo##########oo..
....oooooooooo....""",
 'down_spit': """
.....oooooo.....
...oo######oo...
..owe######ewo..
.o#we######ew#o.
.o####llll####o.
o###llqqqqll###o
o###lqqqqqql###o
o###lqqqqqql###o
o###llqqqqll###o
o#####llll#####o
.o############o.
..oo########oo..
....oooooooo....""",
 'up_rest': """
....oooooooo....
..oo########oo..
.o############o.
.o############o.
o##############o
o##############o
o##############o
o##############o
o##############o
o##############o
o##############o
.o############o.
..oo########oo..
....oooooooo....""",
 'up_puff': """
....oooooooooo....
..oo##########oo..
.o##############o.
o################o
o################o
o################o
o################o
o################o
o################o
o################o
o################o
.o##############o.
..oo##########oo..
....oooooooooo....""",
 'up_spit': """
.....oooooo.....
...oo######oo...
..o##########o..
.o############o.
.o############o.
o##############o
o##############o
o##############o
o##############o
o##############o
.o############o.
..oo########oo..
....oooooooo....""",
 # ---- Dasher, from the front and behind: a drop with one point
 'dash_down_rest': """
.......oo.....
......o#o.....
....ooo##oo...
..oo#######o..
.o##########o.
.o##########o.
o###we##ew###o
o###we##ew###o
o############o
o############o
.o##########o.
..oo######oo..
....oooooo....""",
 'dash_down_aim': """
........oo......
......oo#oo.....
...ooo####ooo...
..o##########o..
.o############o.
o####we##ew####o
o####we##ew####o
o##############o
o##############o
.o############o.
..oo########oo..
....oooooooo....""",
 'dash_down_dash': """
.....oo.....
.....oo.....
....o##o....
....o##o....
...o####o...
...o####o...
..o######o..
..o######o..
.o########o.
.o########o.
o##########o
o##########o
o##we##ew##o
o##we##ew##o
o##########o
.o########o.
..oo####oo..
....oooo....""",
 'dash_up_rest': """
....oooooo....
..oo######oo..
.o##########o.
o############o
o############o
o############o
o############o
o############o
.o##########o.
..oo######oo..
....oo##oo....
......oo......""",
 'dash_up_aim': """
....oooooooo....
..oo########oo..
.o############o.
o##############o
o##############o
o##############o
o##############o
.o############o.
..oo########oo..
....ooo##ooo....
.......oo.......""",
 'dash_up_dash': """
....oooo....
..oo####oo..
.o########o.
o##########o
o##########o
o##########o
o##########o
.o########o.
.o########o.
..o######o..
..o######o..
...o####o...
...o####o...
....o##o....
....o##o....
.....oo.....
.....oo.....""",
 # ---- Splitter, front and behind
 'split_down_rest': """
.....ooooo.....ooooo.....
...oo#####oo.oo#####oo...
..o#########o#########o..
.o#####################o.
.o###we##ew###we##ew###o.
o####we##ew###we##ew####o
o#######################o
o#####kk#########kk#####o
o####kkkk#######kkkk####o
o#####kk#########kk#####o
.o#####################o.
..oo#################oo..
....ooooooooooooooooo....""",
 'split_up_rest': """
.....ooooo.....ooooo.....
...oo#####oo.oo#####oo...
..o#########o#########o..
.o#####################o.
.o#####################o.
o#######################o
o#####kk#########kk#####o
o####kkkk#######kkkk####o
o#####kk#########kk#####o
o#######################o
.o#####################o.
..oo#################oo..
....ooooooooooooooooo....""",
 # ---- Sticky, front and behind
 'stick_down_rest': """
.......oooooooo.......
.....oo########oo.....
...oo############oo...
..o####we####ew####o..
.o#####we####ew#####o.
o####################o
o##o####o######o#####o
.oo.oooo.oooooo.ooooo.""",
 'stick_up_rest': """
.......oooooooo.......
.....oo########oo.....
...oo############oo...
..o################o..
.o##################o.
o####################o
o##o####o######o#####o
.oo.oooo.oooooo.ooooo.""",
})
# per type: body width, rows of the map for Down, Right, Up, rows that can go (from the top), columns to double, how far the hit squashes
TYPES = {
 'Spitter': (16, (('down_rest', 'down_puff', 'down_spit'), ('Spitter_rest', 'Spitter_puff', 'Spitter_spit'), ('up_rest', 'up_puff', 'up_spit')),
             ((10, 5, 2), (10, 9, 2), (6, 7, 8)), ((3, 12, 2, 13), (4, 9, 3, 10), (4, 11, 3, 12)), 3),
 'Dasher': (14, (('dash_down_rest', 'dash_down_aim', 'dash_down_dash'), ('Dasher_rest', 'Dasher_aim', 'Dasher_dash'), ('dash_up_rest', 'dash_up_aim', 'dash_up_dash')),
            ((9, 8, 5), (6, 7, 2), (4, 5, 6)), ((3, 10, 2, 11), (8, 11, 7, 10), (6, 7, 5, 8)), 2),
 'Splitter': (25, (('split_down_rest',), ('Splitter_rest',), ('split_up_rest',)), ((6, 3, 9), (9, 6, 3), (5, 4, 9)), ((12, 13, 2, 22), (10, 12, 4, 20), (12, 13, 2, 22)), 3),
 'Sticky': (22, (('stick_down_rest',), ('Sticky_rest',), ('stick_up_rest',)), ((5, 2), (5, 2), (4, 3)), ((10, 11, 9, 12), (8, 11, 7, 12), (10, 11, 9, 12)), 1)}

def cell(pic, body, feet=FEET):
    o = Image.new('RGBA', (N, N)); o.alpha_composite(pic, (max(0, 16 - (body + 1) // 2), feet - pic.height)); return o
def blink(name, c):
    rows = MAPS[name].strip('\n').split('\n'); eye = [y for y, r in enumerate(rows) if 'e' in r]
    for y in eye: rows[y] = rows[y].replace('we', '##' if y != eye[-1] else 'ee').replace('ew', '##' if y != eye[-1] else 'ee')
    MAPS['_b'] = '\n'.join(rows); return draw('_b', c)
def sheets(t, c):
    body, rows, cut, cols, flat = TYPES[t]; n = 1 + len(rows[0])
    main, life = Image.new('RGBA', (n * N, 3 * N)), Image.new('RGBA', (6 * N, 3 * N))
    for r, poses in enumerate(rows):
        def squash(im, less=0, more=0, wide=0):
            x0, y0 = im.getbbox()[:2]; return L.reshape(im, less=less, more=more, wide=wide, rows=tuple(y0 + k for k in cut[r]), cols=tuple(x0 + k for k in cols[r]))
        a = cell(draw(poses[0], c), body); shut = cell(blink(poses[0], c), body) if r < 2 else a
        extra = [draw(p, c) for p in poses[1:]]
        for i, p in enumerate([a, squash(a, more=1)] + [cell(p, body if t == 'Spitter' and i == 1 else p.width if t == 'Dasher' else body + 2) for i, p in enumerate(extra)]): main.paste(p, (i * N, r * N))
        for i, p in enumerate((a, squash(a, less=1, wide=2), squash(a, more=1), shut, squash(shut, less=flat, wide=4), squash(a, more=min(2, len(cut[r])), wide=-2))): life.paste(p, (i * N, r * N))
    return main, life
MAPS['spit_a'] = """
..oooo..
.o####o.
o######o
o######o
o######o
o######o
.o####o.
..oooo.."""
MAPS['spit_b'] = """
...oooo...
.oo####oo.
o########o
o########o
.oo####oo.
...oooo..."""
def glob(c):
    """The flying spit: two pictures of 12x12, round and stretched."""
    o = Image.new('RGBA', (24, 12))
    for k, n in enumerate(('spit_a', 'spit_b')):
        p = draw(n, c); o.alpha_composite(p, (k * 12 + 6 - p.width // 2, 6 - p.height // 2))
    return o
TRAILS = ("""
....######....
.############.
##llll########
##############
.############.
...#######....""", """
...#####......
.##########...
#############.
####lll#######
.############.
.....######...""", """
......######..
..###########.
.#############
#####ll#######
.###########..
...######.....""")
def trail(c):
    """What the Sticky leaves on the floor: three flat spots of 16x8, no outline (it is ground)."""
    light, mid, dark, _ = COLOURS[c]; o = Image.new('RGBA', (48, 8))
    for k, m in enumerate(TRAILS):
        rows = m.strip('\n').split('\n')
        for y, r in enumerate(rows):
            for x, ch in enumerate(r):
                if ch != '.': o.putpixel((k * 16 + 1 + x, y + 1), (light if ch == 'l' else dark if y + 1 == len(rows) or rows[y + 1].ljust(14, '.')[x] == '.' else mid) + (255,))
    return o
if __name__ == '__main__':
    (here / 'final').mkdir(exist_ok=True)
    for t in TYPES:
        show = Image.new('RGBA', (10 * N, 9 * N), (122, 137, 53, 255))
        for i, c in enumerate(COLOURS):
            m, l = sheets(t, c); m.save(here / f'final/Slime_{t}_{c}.png'); l.save(here / f'final/Slime_{t}_{c}_Life.png')
            show.alpha_composite(m, (0, i * 96)); show.alpha_composite(l, (4 * N, i * 96))
        show.resize((show.width * 3, show.height * 3), 0).save(here / f'{t}_Sheets.png')
    for c in COLOURS: glob(c).save(here / f'final/Slime_Spit_{c}.png'); trail(c).save(here / f'final/Slime_Trail_{c}.png')
