"""The hero's walk, redrawn in two strengths (card 88): hair and hood follow late, the body dips, the weight shifts.
Starts from his sheets in the game and changes only the walk (columns 3 to 8). Whole pixels and his own colours only.
Writes Body_Boots_soft/strong.png, Body_soft/strong.png and the sword sheets, in the same grid as the game.  python walk.py"""
import sys
from pathlib import Path
from PIL import Image
here = Path(__file__).parent
HERO = here.parents[3] / 'Assets/_Project/Art/Character/Hero'
N = 96
DOWN, LEFT, RIGHT, UP = range(4)
hx = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
HAIR = {hx(h) for h in ('1e2532', '272d40', '354053', '3f4f5d', '55667b', '383b43', '2a1c1b', '6f3635')} - {hx('2a1c1b'), hx('6f3635'), hx('383b43')}
SHADOW = (40, 30, 50, 90)

# One step, three pictures: the foot lands, the body sinks, the legs pass. The second step repeats it with the other leg.
# torso/head: pixels down. tips: loose hair up (-) or down (+). back: hair blown back. hood, hem: same idea. lean: forwards. sway: to the standing foot.
SETS = {
    'soft':   dict(torso=(1, 1, 0), head=(1, 2, 0), tips=(-1, 0, 1), back=(0, 1, 0), hood=(-1, 0, 0), hem=(0, 0, 1), lean=0, sway=0, legs='old'),
    'strong': dict(torso=(2, 1, 0), head=(2, 2, 0), tips=(-2, 1, 2), back=(1, 2, 1), hood=(-1, 1, 1), hem=(0, 0, 1), lean=1, sway=1, legs='new'),
}
# Longer steps for the strong set. Small letters: the leg in front; capitals: the other one. Starts at x 36, y 66.
LEGS = {0: '''
......HSSSSSsssH......
.....HFFFFFsffffH.....
....HFFFFSHHsfffH.....
...HFFFSH...HsfffH....
..HFFFH......HsfffH...
.BPFFH........HsffB...
.BOPH..........BoooB..
..BB...........BBBBBB.''', 1: '''
.......HSSSSsssH......
......HFFFFsffffH.....
.....HFFFSHHsffffH....
...HHFFFH...HsfffH....
.BPFFFHH....HsfffH....
.BOPHH......HsssH.....
.BBB........BpoooB....
............BBBBBB....''', 2: '''
.......HSsssSSSH......
.......HsffffFFFH.....
........HsfffFFFFH....
........HsfffHFFFH....
........HssffHFFH.....
.........HsssBPOB.....
.........BpoooBB......
.........BBBBBB.......'''}
NEAR = dict(f=hx('383b43'), s=hx('1e2532'), o=hx('a55c3b'), p=hx('824530'))
FAR = dict(f=hx('2b2b31'), s=hx('1c1b20'), o=hx('824530'), p=hx('5f3026'))


# Loose locks drawn by hand, in the places of the 'legs pass' picture: c edge, f dark, l light, _ empty. One per picture of a step.
# side: from x 32, y 35. front (also back view, and mirrored to the other ear): from x 32, y 44.
LOCKS = {'side': ({35: '..........cc', 36: '..........cl_', 43: '...cc', 44: '...cff', 45: '....cf', 50: '....cc'},
                  {37: '.........ccl', 47: '...cff', 48: '..ccff', 49: '...ccf', 51: '....ccf'},
                  {36: '...........__', 37: '.........cf_', 49: '....cf', 50: '....cff', 51: '.....cf', 52: '.....ccf', 53: '.....c'}),
         'front': ({45: '...cc', 46: '...cff'}, {}, {49: '....cf', 50: '....c'})}
LOCK = dict(c=hx('1e2532'), f=hx('272d40'), l=hx('354053'))

SOCK = {hx('a55c3b'): hx('cdd0cf'), hx('824530'): hx('a7a9ac'), hx('5f3026'): hx('85878c')}


def cell(sheet, row, col): return sheet.crop((col * N, row * N, col * N + N, row * N + N))
def new(): return Image.new('RGBA', (N, N))
def keep(im, f):
    o = new()
    for y in range(N):
        for x in range(N):
            if im.getpixel((x, y))[3] == 255 and f(x, y): o.putpixel((x, y), im.getpixel((x, y)))
    return o
def put(w, im, dx, dy):
    t = new(); t.paste(im, (dx, dy)); w.alpha_composite(t)


def bend(im, move, ok):
    """Every pixel is taken from where move says it came from; only loose stuff (ok) and empty places change, so the face stays as it is."""
    o = im.copy()
    for y in range(30, 76):
        for x in range(28, 68):
            dx, dy = move(x, y)
            if not (dx or dy): continue
            here_, there = im.getpixel((x, y)), im.getpixel((x - dx, y - dy))
            if (here_[3] and not ok(here_)) or (there[3] and not ok(there)): continue
            o.putpixel((x, y), there)
    return lone(o)


def lone(im):
    """Pixels left hanging in the air by the bending go."""
    for _ in range(2):
        gone = [(x, y) for y in range(1, N - 1) for x in range(1, N - 1) if im.getpixel((x, y))[3]
                and sum(im.getpixel((x + i, y + j))[3] > 0 for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))) == 0]
        for p in gone: im.putpixel(p, (0, 0, 0, 0))
    return im


def locks(h, row, step, small):
    """small: the soft set shows them one pixel shorter."""
    for y, line in LOCKS['side' if row == RIGHT else 'front'][step].items():
        for x, ch in enumerate(line):
            if ch == '.' or (small and y < 39): continue
            at = [(32 + x + small, y)]
            if row != RIGHT: at.append((95 - at[0][0], y))
            for p in at:
                q = h.getpixel(p)
                if q[3] and q not in HAIR: continue                                          # never over the face or an ear
                h.putpixel(p, (0, 0, 0, 0) if ch == '_' else LOCK[ch])
    return lone(h)


def head(ref, row, tips, back):
    h = keep(ref, lambda x, y: y <= 54 or (row == RIGHT and y <= 56 and x >= 47) or (row in (DOWN, UP) and y == 55))
    half = lambda v: int(v / 2)
    if row == RIGHT:
        def move(x, y):
            if x <= 41 and y >= 42: return -back if y >= 44 else -half(back), tips          # ends at the back of the head
            if x <= 44 and y >= 40: return -half(back), half(tips)
            if y <= 38: return -min(back, 1), 0                                              # the tuft on top
            if x >= 55 and y <= 50: return 0, max(-1, min(1, tips))                          # the fringe in front
            return 0, 0
    else:
        def move(x, y):
            far = max(37 - x, x - 56)
            if far >= 1 and y >= 41: return 0, tips                                          # ends over the ears
            if far >= -2 and y >= 40: return 0, half(tips)
            if y <= 38: return -back + (1 if back > 1 else 0), 0
            return 0, 0
    return bend(h, move, lambda c: c in HAIR)


def legs(pose, near, boots):
    """boots off: the white socks of Body.png."""
    sock = lambda d: d if boots else dict(d, o=SOCK[d['o']], p=SOCK[d['p']])
    w = new(); a, b = map(sock, (NEAR, FAR) if near else (FAR, NEAR))
    for y, line in enumerate(LEGS[pose].strip('\n').split('\n')):
        for x, ch in enumerate(line):
            if ch == '.': continue
            c = hx('1c1b20') if ch == 'H' else hx('2a1c1b' if boots else '383b43') if ch == 'B' else a[ch] if ch.islower() else b[ch.lower()]
            w.putpixel((36 + x, 66 + y), c)
    return w


def frame(sheet, sword, row, i, s, boots=True):
    step, side = i % 3, row == RIGHT
    old, blade, ref = cell(sheet, row, 3 + i), cell(sword, row, 3 + i), cell(sheet, row, 5)
    bob = 1 if step == 0 else 0                                                              # how far the old picture was already down
    waist = 65 + bob
    body = keep(old, lambda x, y: y <= waist)
    top = keep(ref, lambda x, y: y <= 54 or (side and y <= 56 and x >= 47) or (not side and y == 55))
    for y in range(N):                                                                       # the old head goes, the new one comes on top
        for x in range(N):
            if y >= bob and top.getpixel((x, y - bob))[3]: body.putpixel((x, y), (0, 0, 0, 0))
    down, hood, hem = s['torso'][step] - bob, s['hood'][step], s['hem'][step]
    if side and hood:
        body = bend(body, lambda x, y: (0, hood) if x <= 44 and y <= 59 + bob else (0, 0), lambda c: True)
    lean = s['lean'] if side else 0
    sway = 0 if side else s['sway'] * (1 if i < 3 else -1) * (0 if step == 0 else 1)
    if sway: sway *= foot(old)
    w = new()
    low = keep(old, lambda x, y: y > waist)
    put(w, legs(step, i < 3, boots) if side and s['legs'] == 'new' else low, 0, 0)
    if hem:                                                                                  # the hem comes up later than the body
        put(w, keep(body, lambda x, y: y == waist and (43 if side else 42) <= x <= (52 if side else 53)), lean + sway, down + 1)
    put(w, body, lean + sway, down)
    put(w, locks(head(ref, row, s['tips'][step], s['back'][step]), row, step, int(s['legs'] == 'old')), lean + sway, s['head'][step])
    out = cell(sheet, row, 0)
    out = keepshadow(out)
    out.alpha_composite(w)
    b = new(); put(b, blade, lean + sway, down)
    return out, b


def foot(im):
    """Which side he stands on: the lower shoe. -1 left, 1 right."""
    left = max((y for y in range(66, 76) for x in range(38, 48) if im.getpixel((x, y))[3] == 255), default=0)
    right = max((y for y in range(66, 76) for x in range(48, 58) if im.getpixel((x, y))[3] == 255), default=0)
    return -1 if left > right else 1


def keepshadow(im):
    o = new()
    for y in range(N):
        for x in range(N):
            if ((x + .5 - 48) / 10) ** 2 + ((y + .5 - 74) / 2.5) ** 2 < 1: o.putpixel((x, y), SHADOW)
    return o


def build(name, body='Body_Boots', swords=('Sword1', 'Sword2', 'Sword3', 'GulpersTooth')):
    s, src = SETS[name], Image.open(HERO / f'{body}.png').convert('RGBA')
    out, blades = src.copy(), {}
    for k in swords:
        sw = Image.open(HERO / f'{k}.png').convert('RGBA'); new_sw = sw.copy()
        for row in (DOWN, RIGHT, UP):
            for i in range(6):
                f, b = frame(src, sw, row, i, s, body == 'Body_Boots')
                x = (3 + i) * N
                out.paste(f, (x, row * N)); new_sw.paste(b, (x, row * N))
                if row == RIGHT:
                    flip = Image.Transpose.FLIP_LEFT_RIGHT
                    out.paste(f.transpose(flip), (x, LEFT * N)); new_sw.paste(b.transpose(flip), (x, LEFT * N))
        blades[k] = new_sw
    return out, blades


def paint(im):
    """The nearest colours of card 87's palette. Provisional until the user picks it."""
    sys.path.insert(0, str(here.parents[1] / 'Palette'))
    from palette import snap
    solid = snap(im.convert('RGB'), 'openworld-64').convert('RGBA'); px, src = solid.load(), im.load()
    for y in range(im.height):
        for x in range(im.width):
            if src[x, y][3] < 255: px[x, y] = src[x, y]
    return solid


if __name__ == '__main__':
    for name in SETS:
        out, blades = build(name)
        if 'palette' in sys.argv: out, blades = paint(out), {k: paint(b) for k, b in blades.items()}
        out.save(here / f'Body_Boots_{name}.png')
        build(name, 'Body', ('Sword2',))[0].save(here / f'Body_{name}.png')                  # before he gets her boots
        for k, im in blades.items(): im.save(here / f'{k}_{name}.png')
    big = Image.new('RGBA', (6 * 210, 9 * 300), (90, 110, 90, 255))
    for g, row in enumerate((RIGHT, DOWN, UP)):
        for v, suffix in enumerate((None, 'soft', 'strong')):
            b = Image.open(here / f'Body_Boots_{suffix}.png' if suffix else HERO / 'Body_Boots.png').convert('RGBA')
            b.alpha_composite(Image.open(here / f'Sword2_{suffix}.png' if suffix else HERO / 'Sword2.png').convert('RGBA'))
            for i in range(6):
                big.alpha_composite(cell(b, row, 3 + i).crop((31, 34, 66, 77)).resize((210, 258), 0), (i * 210, (g * 3 + v) * 300 + 20))
    big.save(here / 'sheet_check.png')
