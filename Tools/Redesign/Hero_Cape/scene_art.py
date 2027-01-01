"""The rest of the pictures of card 102: the armour on Elda's counter, the picture of the empty cape slot, the dream flash (16 frames, the man in the grey hood walks away) and the two sheets of wide portraits.
Writes into armour/ and Scene_Art.png. Run small.py first. py Tools/Redesign/Hero_Cape/scene_art.py"""
import random
from pathlib import Path
from PIL import Image, ImageDraw

here = Path(__file__).parent
root = here.parents[2]
out = here / 'armour'
hexa = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
LINE, FOLD, CLOTH, LIGHT = map(hexa, ('181a24', '222a44', '2f3b60', '415281'))
DARK, LEATHER, STEEL, SHINE, GLINT = map(hexa, ('1f2029', '2a2b33', '4a4e58', '747984', 'a9adb3'))


def letters(rows, colours):
    im = Image.new('RGBA', (max(map(len, rows)), len(rows)))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in colours: im.putpixel((x, y), colours[c])
    return im


# ---- on the counter: the folded cloak, the trousers over its edge, the steel chest on top, seen from the front and a little from above
KEY = {'#': LINE, 'n': FOLD, 'N': CLOTH, 'L': LIGHT, 'k': LEATHER, 'd': DARK, 'm': STEEL, 'M': SHINE, 'W': GLINT}
COUNTER = letters([
    '....###....###.........................................',
    '...#kkk####kkk#........................................',
    '..#kmmmkkkkmmmk#.....##########............####........',
    '..#mMWMmmmmMMMm#....#tttttttttt#.......####NNNN###.....',
    '..#mMMMMmMMMMMm#....#dddddddddd#.....##NNLLLNNNNNN##...',
    '..#mmMMMmMMMMmm#....#TttttdTttt#....#NNLLLNNNNnNNNNN#..',
    '..##mmmmmmmmmm##....#TtMMtdTttt#....#nNNNNNNnnnNNNNNN#.',
    '...#kMMMmMMMMk#.....#TtMmtdTMMt#...#NNnnnnnnNNNNNNnnn#.',
    '...#mmMMmMMMmm#.....#TtMmtdTMmt#...#NNNNNNNNNNNnnnNNN#.',
    '...##mmmmmmmm##.....#TttttdTMmt#...#nnNNNLLNnnnNNNNNn#.',
    '...#kMMmmmmMMk#.....#TttttdTttt#...#NNnnnnnnNNNNNNnnN#.',
    '...#mm#kkkk#mm#.....############....##NNNNN##nnnNNNNN##',
    '....##.####.##........................#####..###nNNNNN#',
    '................................................#nNNn#.',
    '.................................................####..',
], KEY | {'t': hexa('363943'), 'T': hexa('4b4f5c')})

# ---- the empty slot, 12x12 like the other hints
HINT = letters([
    '....xxxx....',
    '...x....x...',
    '..xxxxxxxx..',
    '..xxxxxxxx..',
    '.xxxxx.xxxx.',
    '.xx.xx.xx.x.',
    '.xx.xx.xx.x.',
    'xxx.x..xx.xx',
    'xxx.x..xx.xx',
    'xxx.x...x.xx',
    'xxxxx...xxxx',
    '.x.xx...x.x.',
], {'x': (150, 128, 110, 255)})


# ---- the dream
W, H, FRAMES = 320, 180, 24
VOID, DEEP, G1, G2, G3, G4, COLD = [hexa(h)[:3] for h in ('08080d', '0f1018', '191a24', '22242f', '2b2e3b', '383c4b', '4d5468')]


HOLES, SPLIT = {15, 29, 41, 43, 54}, {27, 42, 55}      # plates that are gone, plates that broke


def ground():
    """Dark broken ground: plates with gaps of nothing between them, further apart towards the edges. Cold light from above left."""
    rnd = random.Random(102)
    seeds = []
    for gy in range(-1, 9):
        for gx in range(-1, 12):
            seeds.append((gx * 46 + rnd.randint(-14, 14) + (gy % 2) * 20, gy * 34 + rnd.randint(-10, 10), rnd.random()))
    im = Image.new('RGB', (W, H), VOID)
    px = im.load()
    who = [[0] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            near = sorted(((x - sx) ** 2 + ((y - sy) * 1.35) ** 2, i) for i, (sx, sy, _) in enumerate(seeds) if abs(x - sx) < 90 and abs(y - sy) < 70)[:2]
            gap = near[1][0] ** .5 - near[0][0] ** .5
            far = max(abs(x - W / 2) / (W / 2), abs(y - H / 2) / (H / 2))
            i = near[0][1]
            lost = seeds[i][2] < (far - 0.55) * 0.9 or i in HOLES
            ahead = 5 if y < 70 and abs(x - W / 2) < 90 else 0        # the gaps grow where he is going
            who[y][x] = -1 if gap < 1.6 + far * 9 + ahead or lost else i
    for i in SPLIT:      # a wide jagged crack through the whole plate
        x, y = seeds[i][0] - 26, seeds[i][1] + rnd.randint(-8, 8)
        while x < seeds[i][0] + 26:
            for w in range(-1, 2 + (x // 3) % 2):
                if 0 <= int(x) < W and 0 <= int(y) + w < H and who[int(y) + w][int(x)] == i: who[int(y) + w][int(x)] = -1
            x += 1; y += rnd.choice((-1, 0, 0, 1, 1.6, -.8))
    for y in range(H):
        for x in range(W):
            i = who[y][x]
            at = lambda a, b: who[b][a] if 0 <= a < W and 0 <= b < H else i
            if i < 0:
                up = next((n for n in range(1, 7) if at(x, y - n) >= 0), 0)      # the broken side of the plate above
                if up: px[x, y] = G1 if up < 3 else DEEP if up < 6 else VOID
                continue
            tone = G3 if seeds[i][2] > .62 else G2
            if at(x, y - 1) != i or at(x - 1, y) != i: tone = COLD if at(x, y - 1) != i else G4
            elif at(x + 1, y) != i or at(x, y + 1) != i: tone = G1
            px[x, y] = tone
    draw = ImageDraw.Draw(im)
    for _ in range(46):      # cracks and rubble
        x, y = rnd.randrange(20, W - 20), rnd.randrange(12, H - 12)
        if who[y][x] < 0: continue
        if rnd.random() < .55:
            for _ in range(rnd.randint(4, 10)):
                n = (x + rnd.choice((-2, -1, 1, 2)), y + rnd.choice((0, 1, 2)))
                if 0 <= n[0] < W and n[1] < H and who[n[1]][n[0]] >= 0: draw.line((x, y) + n, fill=G1)
                x, y = n
        else:
            r = rnd.randint(1, 3)
            draw.rectangle((x - r, y - r, x + r, y + r - 1), fill=G3)
            draw.line((x - r, y - r, x + r, y - r), fill=COLD)
            draw.line((x - r, y + r, x + r, y + r), fill=DEEP)
    return im


def hooded(cell):
    """Him from behind, the hood up: his hair becomes the hood, no ears and no tufts."""
    px, new = cell.load(), Image.new('RGBA', cell.size)
    HAIR = {hexa(h) for h in ('354053', '1e2532', '272d40', '55667b')}
    M, S, D, L = map(hexa, ('77777b', '55545b', '34363f', '8c8c90'))
    neck = next(y for y in range(40, 70) if sum(px[x, y] == hexa('88888a') for x in range(96)) > 1)
    head = [(x, y) for y in range(20, neck + 1) for x in range(96) if px[x, y] in HAIR]
    cx = (min(x for x, y in head) + max(x for x, y in head)) / 2
    top = min(y for x, y in head) + 9
    long = neck + 3 - top
    for y in range(96):
        for x in range(96):
            if px[x, y][3] == 255 and y >= neck - 1 and px[x, y] not in HAIR: new.putpixel((x, y), px[x, y])
    for y in range(top, top + long):
        t = (y - top + .5) / long
        # A soft peak that leans a little aside, widest at the ears, drawn in at the neck, open over the shoulders.
        half = 9.8 * (1 - (1 - t / .42) ** 2.2) ** .5 if t < .42 else 9.8 - 1.4 * ((t - .42) / .33) if t < .75 else 8.4 + 1.8 * ((t - .75) / .25)
        lean = .8 * max(0, .25 - t) * 4
        for x in range(96):
            d = x - cx - lean
            if abs(d) > half: continue
            edge = abs(d) > half - 1 or y == top
            fold = t > .3 and abs(abs(d) - (1.5 + 5 * (1 - t))) < .6 and t < .8
            tone = D if edge else S if d > half * .45 or t > .84 or fold else L if d < -half * .35 and t < .45 else M
            new.putpixel((x, y), tone)
    dim = new.load()
    for y in range(96):      # it is dark there
        for x in range(96):
            r, g, b, a = dim[x, y]
            if a and r > g * 1.35: r, g, b = (96, 84, 84) if r > 150 else (40, 36, 42)      # hands and boots, not red in the dark
            if a: dim[x, y] = (int(r * .62), int(g * .64), int(b * .76), 255)
    return new


def dream():
    back = ground()
    plain = Image.open(root / 'Assets/_Project/Art/Character/Hero/Body_Boots.png').convert('RGBA')
    steps = [hooded(plain.crop((c * 96, 3 * 96, (c + 1) * 96, 4 * 96))) for c in range(3, 9)]
    sheet, frames = Image.new('RGB', (W * 6, H * 4)), []
    for f in range(FRAMES):
        im = back.copy().convert('RGBA')
        y = 46 - f * 2
        shade = Image.new('RGBA', im.size)
        ImageDraw.Draw(shade).ellipse((W // 2 - 12, y + 70, W // 2 + 11, y + 76), fill=(4, 4, 8, 150))
        im.alpha_composite(shade)
        im.alpha_composite(steps[f % 6], (W // 2 - 48, y))
        px = im.load()
        for yy in range(H):      # only the middle is seen, in four clean steps of dark
            for xx in range(W):
                d = (((xx - W / 2) / (W * .52)) ** 2 + ((yy - H * .46) / (H * .6)) ** 2) ** .5
                k = 1 if d < .5 else .78 if d < .68 else .52 if d < .86 else .26 if d < 1 else .1
                if k < 1: r, g, b, a = px[xx, yy]; px[xx, yy] = (int(r * k), int(g * k), int(b * k), 255)
        frames.append(im.convert('RGB'))
        sheet.paste(frames[-1], (f % 6 * W, f // 6 * H))
    return sheet, frames


# In the order of CloseFaces and EldaCloseFaces (EldaArtBuilder), four across.
HIS = 'serious deadpan half_smile resolute puzzled wonder uneasy sorrow shocked awkward tired stunned confused scared proud frozen_smile'.split()
HERS = 'polite_smile unimpressed commanding determined sad cold anxious sweet_smile hidden_shadow hidden_tears hidden_back armour_quiet armour_dry armour_smile armour_glare'.split()


def portraits(names, file):
    sheet = Image.new('RGBA', (384, 384))
    for i, name in enumerate(names):
        im = Image.open(str(file) % name).convert('RGBA')
        assert im.size == (96, 96), name
        sheet.paste(im, (i % 4 * 96, i // 4 * 96))
    return sheet


if __name__ == '__main__':
    COUNTER.save(out / 'Armour_On_Counter.png')
    HINT.save(out / 'hint_cape.png')
    portraits(HIS, here / 'final/Swordsman_Wide_%s.png').save(out / 'Swordsman_Wide_Faces.png')
    portraits(HERS, here.parent / 'Wide_Portraits/cut/approved/%s.png').save(out / 'Elda_Wide_Faces.png')
    sheet, frames = dream()
    sheet.save(out / 'Dream_Hood.png')
    look = Image.new('RGB', (1440, 760), (92, 66, 48))
    look.paste(frames[2].resize((720, 405), 0), (0, 0)); look.paste(frames[20].resize((720, 405), 0), (720, 0))
    a = COUNTER.resize((COUNTER.width * 8, COUNTER.height * 8), 0); look.paste(a, (40, 450), a)
    b = HINT.resize((144, 144), 0); look.paste(b, (500, 450), b)
    m = frames[4].crop((130, 65, 190, 125)).resize((300, 300), 0); look.paste(m, (720, 430))
    look.save(here / 'Scene_Art.png')
