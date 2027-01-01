"""Slimes that breathe and squash (card 88), made from their own sheets by taking out rows and doubling columns, never by stretching:
every pixel stays a pixel and the eyes stay whole. Works for every colour and both sizes.
Writes Slime_<size>_<colour>_Life.png: rows Down, Right, Up, Left as in the game; columns
0 rest, 1 sunk, 2 raised, 3 blink, 4 hit (flat), 5 rebound (tall).  python slimes.py"""
from pathlib import Path
from PIL import Image
here = Path(__file__).parent
ART = here.parents[3] / 'Assets/_Project/Art/Enemy/Slime'
N = 32
CUTS = {                       # rows that can go or be doubled, and columns to double: none of them crosses an eye
    'Medium': dict(rows=(17, 12, 16, 18), cols={0: (11, 20, 12, 19), 1: (12, 16, 11, 15), 2: (12, 18, 13, 17), 3: (16, 19, 15, 20)}, eyes=(14, 15)),
    'Small': dict(rows=(16, 12, 15), cols={0: (16, 15, 12, 19), 1: (14, 16, 13, 15), 2: (14, 17, 13, 18), 3: (17, 19, 16, 18)}, eyes=(13, 14))}


def reshape(im, less=0, more=0, wide=0, rows=(), cols=()):
    """less / more: rows taken out / doubled. wide: columns doubled (+) or taken out (-). Feet and middle stay where they are."""
    px = [[im.getpixel((x, y)) for x in range(N)] for y in range(N)]
    feet = max(y for y in range(N) if any(p[3] for p in px[y]))
    body = px[:feet + 1]
    for y in sorted(rows[:less], reverse=True): del body[y]
    for y in sorted(rows[:more], reverse=True): body.insert(y, body[y])
    o = Image.new('RGBA', (N, N))
    for k, line in enumerate(reversed(body)):
        line = list(line)
        for x in sorted(cols[:abs(wide)], reverse=True):
            if wide > 0: line.insert(x, line[x])
            else: del line[x]
        shift = wide // 2 if wide > 0 else -((-wide) // 2)
        for x, p in enumerate(line):
            if p[3] and 0 <= x - shift < N and feet - k >= 0: o.putpixel((x - shift, feet - k), p)
    return o


def shut(im, eyes):
    """Closed eyes: the white goes, a dark line stays."""
    o = im.copy(); px = o.load(); top, low = eyes
    dark = min((p for _, p in im.getcolors(999) if p[3]), key=sum)
    white = lambda p: p[3] and min(p[:3]) > 180
    for x in range(N):
        seen = [y for y in range(top - 1, low + 2) if white(px[x, y])]
        if not any(top <= y <= low + 1 for y in seen): continue
        for y in seen:
            if y >= top: px[x, y] = px[x - 1 if not white(px[x - 1, y - 1]) else x + 1, y - 1]
    for x in range(N):                              # above the line no dark pixel of an eye is left
        for y in range(top, low + 1):
            if px[x, y] == dark and y < low: px[x, y] = px[x, y - 1]
    return o


def life(sheet, size, row):
    c, im = CUTS[size], sheet.crop((0, row * N, N, row * N + N)); rows, cols = c['rows'], c['cols'][row]
    big = size == 'Medium'
    return [im, reshape(im, less=1, wide=2, rows=rows, cols=cols), reshape(im, more=1, rows=rows, cols=cols), shut(im, c['eyes']),
            reshape(shut(im, c['eyes']), less=4 if big else 3, wide=4, rows=rows, cols=cols),
            reshape(im, more=2, wide=-2, rows=rows, cols=cols)]


if __name__ == '__main__':
    show = Image.new('RGBA', (6 * 160, 8 * 130), (122, 137, 53, 255))
    for p in sorted(ART.glob('Slime_*_*.png')):
        _, size, colour = p.stem.split('_'); sheet = Image.open(p).convert('RGBA'); out = Image.new('RGBA', (6 * N, 4 * N))
        for r in range(4):
            for c, f in enumerate(life(sheet, size, r)):
                out.paste(f, (c * N, r * N))
                if colour == ('Blue' if size == 'Medium' else 'Green'):
                    show.alpha_composite(f.crop((4, 5, 30, 25)).resize((156, 120), 0), (c * 160, (r + 4 * (size == 'Small')) * 130))
        out.save(here / f'{p.stem}_Life.png')
    show.save(here / 'slimes_check.png')
