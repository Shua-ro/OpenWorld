"""The Spitter's game sheets (card 79), cells of 32, rows Down, Right, Up (left = Right mirrored in the game).
final/Slime_Spitter_<colour>.png: columns stand, step, puff, spit.
final/Slime_Spitter_<colour>_Life.png: the six columns SlimeLife wants (rest, sunk, raised, blink, hit, rebound).  py -3.14 sheets.py"""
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
})
ROWS = (('down_rest', 'down_puff', 'down_spit'), ('Spitter_rest', 'Spitter_puff', 'Spitter_spit'), ('up_rest', 'up_puff', 'up_spit'))
CUT = dict(rows=((10, 5, 2), (10, 9, 2), (6, 7, 8)), cols=((3, 12, 2, 13), (4, 9, 3, 10), (4, 11, 3, 12)))   # rows from the top of the body; columns from its left: no eye, no mouth

def cell(pic, body=16):
    o = Image.new('RGBA', (N, N)); o.alpha_composite(pic, (16 - (body + 1) // 2, FEET - pic.height)); return o
def blink(name, c):
    rows = MAPS[name].strip('\n').split('\n'); eye = [y for y, r in enumerate(rows) if 'e' in r]
    for y in eye: rows[y] = rows[y].replace('we', '##' if y != eye[-1] else 'ee').replace('ew', '##' if y != eye[-1] else 'ee').replace('e#', 'e#')
    MAPS['_b'] = '\n'.join(rows); return draw('_b', c)
def squash(im, less=0, more=0, wide=0, row=0):
    top = im.getbbox()[1]; left = im.getbbox()[0]
    return L.reshape(im, less=less, more=more, wide=wide, rows=tuple(top + r for r in CUT['rows'][row]), cols=tuple(left + c for c in CUT['cols'][row]))
def sheets(c):
    main, life = Image.new('RGBA', (4 * N, 3 * N)), Image.new('RGBA', (6 * N, 3 * N))
    for r, (rest, puff, spit) in enumerate(ROWS):
        a = cell(draw(rest, c)); shut = cell(blink(rest, c)) if r < 2 else a
        for i, p in enumerate((a, squash(a, more=1, row=r), cell(draw(puff, c), 18), cell(draw(spit, c)))): main.paste(p, (i * N, r * N))
        for i, p in enumerate((a, squash(a, less=1, wide=2, row=r), squash(a, more=1, row=r), shut, squash(shut, less=3, wide=4, row=r), squash(a, more=2, wide=-2, row=r))): life.paste(p, (i * N, r * N))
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
if __name__ == '__main__':
    (here / 'final').mkdir(exist_ok=True); show = Image.new('RGBA', (11 * N, 9 * N), (122, 137, 53, 255))
    for i, c in enumerate(COLOURS):
        m, l = sheets(c); m.save(here / f'final/Slime_Spitter_{c}.png'); l.save(here / f'final/Slime_Spitter_{c}_Life.png'); g = glob(c); g.save(here / f'final/Slime_Spit_{c}.png')
        show.alpha_composite(m, (0, i * 96)); show.alpha_composite(l, (4 * N, i * 96)); show.alpha_composite(g, (10 * N + 4, i * 96 + 10))
    show.resize((show.width * 4, show.height * 4), 0).save(here / 'Spitter_Sheets.png')
