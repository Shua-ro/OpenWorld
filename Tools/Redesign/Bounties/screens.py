"""Card 81: the pictures to pick from: the bounty board and its wanted posters. Run from the repo root: python Tools/Redesign/Bounties/screens.py

Drawn on the 640x360 canvas of the interface and enlarged 3 times, boxes and text as in card 100. Names, places and pay are examples, not canon."""
import random, sys
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, 'Tools/Redesign/Interface')
from mockup import Scene, DARK, PAPER, INK, CREAM, GOLD, F16, F32

HERE = 'Tools/Redesign/Bounties/'
MONSTERS = 'Assets/_Project/Art/Enemy/'
RANK = dict(F=((118, 104, 88), (70, 60, 54)), E=((206, 216, 212), (104, 118, 128)), D=((88, 176, 98), (34, 92, 58)), C=((92, 150, 216), (38, 74, 142)))
SHEET = [(214, 194, 160), (196, 174, 140), (168, 142, 110), (228, 212, 182)]    # paper: middle, shade, edge, light
BROWN = [(50, 34, 30), (96, 68, 54), (142, 110, 84), (186, 160, 126)]           # printing ink, dark to light
RED, NOTE = (136, 42, 38), (110, 84, 66)

# sheet, cell on it, times doubled, name, power, place, pay, stones, rank
POSTERS = [
    ('Slime/Slime_Splitter_Red', (0, 0, 32, 32), 2, 'MOTHER SPLIT', 'Splits in two', 'Forest Road', '60 bronze', '1 E Rank', 'E'),
    ('Slime/Slime_Dasher_Blue', (0, 0, 32, 32), 2, 'QUICKFIN', 'Very fast', 'Old Wood', '2 silver', '2 E Rank', 'D'),
    ('Skeleton/Skeleton_Giant', (0, 0, 144, 192), 0, 'LONG BONE JACK', 'Breaks shields', 'Hill Mine', '5 silver', '1 D Rank', 'C'),
]


def doubled(im):
    """Twice as large with clean steps (Scale2x), so that a small monster has the dots of the interface, not bigger ones."""
    w, h = im.size; p = im.load(); out = Image.new('RGBA', (w * 2, h * 2)); o = out.load()
    white = lambda c: c[3] > 99 and min(c[:3]) > 200         # eyes and glints keep their shape
    at = lambda x, y: p[min(max(x, 0), w - 1), min(max(y, 0), h - 1)]
    for y in range(h):
        for x in range(w):
            e, b, d, f, g = at(x, y), at(x, y - 1), at(x - 1, y), at(x + 1, y), at(x, y + 1)
            q = [e] * 4
            if b != g and d != f and not any(white(c) for c in (e, b, d, f, g)): q = [d if d == b else e, f if b == f else e, d if d == g else e, f if g == f else e]
            o[x * 2, y * 2], o[x * 2 + 1, y * 2], o[x * 2, y * 2 + 1], o[x * 2 + 1, y * 2 + 1] = q
    return out


def monster(path, cell, times, ink):
    im = Image.open(f'{MONSTERS}{path}.png').convert('RGBA').crop(cell); im = im.crop(im.getbbox())
    for _ in range(times): im = doubled(im)
    if ink:
        p = im.load(); lum = lambda c: (c[0] * 3 + c[1] * 5 + c[2] * 2) / 10
        seen = sorted(lum(p[x, y]) for y in range(im.height) for x in range(im.width) if p[x, y][3] > 99); cut = [seen[int(len(seen) * k)] for k in (.34, .6, .86)]
        for y in range(im.height):
            for x in range(im.width):
                if p[x, y][3] > 99: p[x, y] = BROWN[sum(lum(p[x, y]) > c for c in cut)] + (255,) if min(p[x, y][:3]) <= 200 or path.startswith('Skel') else SHEET[3] + (255,)
                else: p[x, y] = (0, 0, 0, 0)
    return im


def seal(s, x, y, rank, r=12):
    a, b = RANK[rank]; d = s.d
    d.ellipse((x - r - 1, y - r - 1, x + r + 1, y + r + 1), INK); d.ellipse((x - r, y - r, x + r, y + r), b)
    for i, j in ((-r, -3), (r, 4), (-4, r), (5, -r)): d.ellipse((x + i - 3, y + j - 3, x + i + 3, y + j + 3), b)
    d.ellipse((x - r + 2, y - r + 2, x + r - 2, y + r - 2), a); d.ellipse((x - r + 4, y - r + 4, x + r - 4, y + r - 4), b)
    s.text(x + 1, y, rank, CREAM, anchor='mm')


def sheet(s, x, y, w, h, seed, on=False, up=0):
    """A sheet of paper on a nail: uneven edge, a fold, a few spots. on = the chosen one, lifted, gold rim."""
    r = random.Random(seed); y -= up; d = s.d
    edge = [(x + i, y + r.choice((0, 0, 1))) for i in range(0, w, 5)] + [(x + w - r.choice((0, 0, 1)), y + i) for i in range(0, h, 5)] + [(x + i, y + h - r.choice((0, 0, 1, 2))) for i in range(w, 0, -5)] + [(x + r.choice((0, 0, 1)), y + i) for i in range(h, 0, -5)]
    k = 5 if on else 2
    shade = Image.new('RGBA', s.im.size); ImageDraw.Draw(shade).polygon([(a + k, b + k + 1) for a, b in edge], (16, 10, 12, 130)); s.im.alpha_composite(shade)
    m = Image.new('L', s.im.size); ImageDraw.Draw(m).polygon(edge, fill=255)
    if on: s.im.paste(INK, (0, 0), m.filter(ImageFilter.MaxFilter(5))); s.im.paste(GOLD, (0, 0), m.filter(ImageFilter.MaxFilter(3)))
    else: s.im.paste(INK, (0, 0), m.filter(ImageFilter.MaxFilter(3)))
    d.polygon(edge, SHEET[0])
    d.line((x + 3, y + 3, x + w - 4, y + 3), SHEET[3]); d.line((x + 3, y + h - 4, x + w - 4, y + h - 4), SHEET[1]); d.line((x + w - 4, y + 4, x + w - 4, y + h - 4), SHEET[1])
    for _ in range(w * h // 700):
        a, b = x + r.randint(6, w - 12), y + r.randint(6, h - 8); d.line((a, b, a + r.randint(1, 5), b), SHEET[1])
    d.polygon([(x + w - 11, y + h), (x + w, y + h - 11), (x + w, y + h)], SHEET[2]); d.line((x + w - 11, y + h - 1, x + w - 1, y + h - 11), INK)
    return y


def nail(s, x, y):
    s.d.ellipse((x - 3, y - 3, x + 3, y + 3), INK); s.d.ellipse((x - 2, y - 2, x + 2, y + 2), (122, 120, 128)); s.d.point((x - 1, y - 1), (212, 212, 216))


def lock(s, x, y):
    s.d.arc((x - 5, y - 11, x + 5, y + 3), 180, 360, INK, 4); s.d.arc((x - 4, y - 10, x + 4, y + 2), 180, 360, (170, 164, 168), 2)
    s.d.rectangle((x - 8, y - 3, x + 8, y + 9), INK); s.d.rectangle((x - 7, y - 2, x + 7, y + 8), GOLD); s.d.line((x - 7, y + 8, x + 7, y + 8), (158, 108, 46)); s.d.rectangle((x - 1, y + 1, x + 1, y + 5), INK)


def picture(s, x, y, w, h, m, ink):
    """The drawing in its thin frame."""
    s.d.rectangle((x, y, x + w - 1, y + h - 1), SHEET[1], BROWN[1])
    im = monster(*m[:3], ink)
    if im.width > w - 8: im = monster(m[0], m[1], m[2] - 1, ink)
    tall = im.height > h - 12; im = im.crop((0, 0, im.width, min(im.height, h - 6))); bottom = y + h - 1 if tall else y + h - 10   # a tall one is cut by the frame
    if not tall: s.d.ellipse((x + w // 2 - im.width // 2, bottom - 5, x + w // 2 + im.width // 2, bottom + 4), SHEET[2])
    s.im.alpha_composite(im, (x + w // 2 - im.width // 2, bottom - im.height))


def rows(s, x, y, w, m, gap=16, note=NOTE, text=BROWN[0]):
    for i, (a, b) in enumerate((('Known for', m[4]), ('Last seen', m[5]), ('Pays', m[6]), ('Mana stones', m[7]))):
        s.text(x, y + i * gap, a, note, anchor='lm'); s.text(x + w, y + i * gap, b, text, anchor='rm')


def wood(s, x, y, w, h, seed=3):
    """The board: planks in a frame."""
    r = random.Random(seed); d = s.d
    d.rectangle((x - 8, y - 8, x + w + 7, y + h + 7), INK); d.rectangle((x - 7, y - 7, x + w + 6, y + h + 6), (98, 64, 46)); d.line((x - 7, y - 7, x + w + 6, y - 7), (134, 92, 62)); d.line((x - 7, y + h + 6, x + w + 6, y + h + 6), (66, 42, 36))
    d.rectangle((x - 1, y - 1, x + w, y + h), INK)
    for i, yy in enumerate(range(y, y + h, 24)):
        c = ((112, 74, 52), (104, 68, 48), (118, 79, 55))[r.randrange(3)]; y1 = min(yy + 22, y + h - 1)
        d.rectangle((x, yy, x + w - 1, y1), c); d.line((x, yy, x + w - 1, yy), tuple(v + 14 for v in c)); d.line((x, y1, x + w - 1, y1), (70, 46, 38))
        for _ in range(w // 40):
            a, b = x + r.randrange(w - 40), yy + r.randint(4, 19); d.line((a, min(b, y1 - 1), a + r.randint(8, 36), min(b, y1 - 1)), tuple(v - 12 for v in c))
    for i in (x - 4, x + w + 3):
        for j in (y - 4, y + h + 3): d.point((i, j), (40, 28, 28)); d.point((i, j - 1), (176, 136, 90))


class Page(Scene):
    def __init__(s):
        s.bg = Image.new('RGB', (1920, 1080)); s.im = Image.new('RGBA', (640, 360), (26, 20, 26)); s.d = ImageDraw.Draw(s.im); s.d.fontmode = '1'
        r = random.Random(1)
        for x in range(0, 640, 20):                                # the dim wall of the hall behind it
            c = r.choice(((38, 27, 30), (35, 25, 29), (41, 29, 31))); s.d.rectangle((x, 0, x + 18, 359), c); s.d.line((x + 19, 0, x + 19, 359), (22, 16, 22))
        for y in (0, 346): s.d.rectangle((0, y, 639, y + 13), (48, 33, 33)); s.d.line((0, y + 13, 639, y + 13), (20, 14, 20))


def frame(s):
    s.box(250, 5, 140, 22, DARK); s.text(320, 15, 'GUILD BOUNTIES', CREAM, anchor='mm')
    s.box(614, 6, 18, 18, PAPER, fill=(188, 170, 150)); s.d.line((619, 11, 626, 18), (62, 46, 38)); s.d.line((626, 11, 619, 18), (62, 46, 38))


def button(s, x, y, w, t, main=False):
    s.box(x, y, w, 20, DARK if main else PAPER, fill=None if main else (188, 170, 150), line=GOLD if main else None); s.text(x + w // 2, y + 9, t, CREAM if main else PAPER['text'], anchor='mm')


def grey(s, x, y, w, h):
    """A locked poster: no colour, darker."""
    p = s.im.crop((x, y, x + w, y + h)); q = p.convert('L').convert('RGBA'); q = Image.blend(p, q, .75); dark = Image.new('RGBA', q.size, (30, 26, 36, 255)); q = Image.blend(q, dark, .38); q.putalpha(p.getchannel('A')); s.im.paste(q, (x, y))


def board_large(ink, chosen=1):
    """A: three whole posters, everything is read on the paper itself."""
    s = Page(); wood(s, 36, 42, 568, 274); frame(s)
    for i, m in enumerate(POSTERS):
        x, y, w, h = 54 + i * 182, 58, 168, 234; on = i == chosen; y = sheet(s, x, y, w, h, 11 + i, on, 4 if on else 0); locked = m[8] == 'C'
        s.text(x + w // 2, y + 20, 'WANTED', BROWN[0], F32, 'mm'); picture(s, x + 12, y + 38, w - 24, 84, m, ink); s.text(x + w // 2, y + 135, m[3], RED, anchor='mm'); s.d.line((x + 12, y + 146, x + w - 13, y + 146), BROWN[2])
        rows(s, x + 12, y + 159, w - 24, m)
        if locked: grey(s, x - 2, y - 2, w + 4, h + 4); lock(s, x + w // 2, y + 76); s.box(x + 30, y + 216, w - 60, 18, DARK); s.text(x + w // 2, y + 224, 'C Rank only', CREAM, anchor='mm')
        seal(s, x + w - 20, y + 40, m[8]); nail(s, x + w // 2, y + 5)
    button(s, 212, 330, 120, 'F  Take poster', True); button(s, 338, 330, 90, 'Not now')
    return s


def board_sheet(ink, chosen=1):
    """B: a guild sheet on the left as on the Guild map, small posters on the board."""
    s = Page(); wood(s, 226, 42, 398, 290); frame(s)
    for i, m in enumerate(POSTERS):
        x, y, w, h = (244, 372, 500)[i], (72, 100, 66)[i], 108, 156; on = i == chosen; y = sheet(s, x, y, w, h, 21 + i, on, 4 if on else 0); locked = m[8] == 'C'
        s.text(x + w // 2, y + 17, 'WANTED', BROWN[0], anchor='mm'); picture(s, x + 8, y + 28, w - 16, 92, m, ink); s.text(x + w // 2, y + 136, m[3], RED, anchor='mm')
        if locked: grey(s, x - 2, y - 2, w + 4, h + 4); lock(s, x + w // 2, y + 74)
        seal(s, x + w - 14, y + 30, m[8]); nail(s, x + w // 2, y + 5)
    m = POSTERS[chosen]; x, y, w, h = 8, 36, 202, 316; s.box(x, y, w, h, PAPER); picture(s, x + 8, y + 8, w - 16, 110, m, ink); seal(s, x + w - 22, y + 22, m[8])
    s.text(x + w // 2, y + 133, m[3], PAPER['text'], anchor='mm'); s.d.line((x + 10, y + 145, x + w - 11, y + 145), PAPER['line'])
    rows(s, x + 10, y + 160, w - 20, m, 22, (104, 82, 70), PAPER['text']); s.text(x + w // 2, y + 264, 'Your rank: D', (104, 82, 70), anchor='mm')
    button(s, x + 8, y + 286, 110, 'F  Take poster', True); button(s, x + 122, y + 286, 72, 'Not now')
    return s


if __name__ == '__main__':
    for n, s in (('1_Board_A_Large_Posters', board_large(False)), ('1_Board_B_Sheet_Beside', board_sheet(False)), ('2_Poster_A_Ink', board_large(True)), ('2_Poster_B_Colour', board_large(False))):
        s.save().save(f'{HERE}{n}.png'); print(n)
