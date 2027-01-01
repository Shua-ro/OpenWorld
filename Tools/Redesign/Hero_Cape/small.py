"""The small hero in steel chest and wrapped cloak (card 102), all his movements: his own head, legs and sword arm from Body_Boots.png, the body and the cloak of the three drawn views (cut/Small_*.png).
Writes armour/Body_Armour.png and armour/Drink_Armour.png (cells like the plain sheets) and Small_Figure_All.png. py Tools/Redesign/Hero_Cape/small.py"""
import math
from pathlib import Path
from PIL import Image

here = Path(__file__).parent
hero = here.parents[2] / 'Assets/_Project/Art/Character/Hero'
CELL, COLS = 96, 17
hexa = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
LINE, FOLD, CLOTH, LIGHT = map(hexa, ('181a24', '222a44', '2f3b60', '415281'))      # the cloak
DARK, STEEL, SHINE, GLINT = map(hexa, ('2a2b33', '4a4e58', '747984', 'a9adb3'))     # leather and steel
CLOAK = {LINE, FOLD, CLOTH, LIGHT}
SKIN = {hexa(c) for c in ('fcdab1', 'eba482', '6f3635')}
HOODIE = {hexa(c) for c in ('88888a', '616065', '383b43', '3f4f5d', '2b2b31')}
SLEEVE = {hexa('88888a'): hexa('3a3d49'), hexa('616065'): DARK, hexa('383b43'): LINE, hexa('3f4f5d'): LINE, hexa('2b2b31'): LINE}
NEAR, FAR, INNER, EDGE = map(hexa, ('363943', '2a2b33', '12131b', '565b70'))     # near and far leg, inside of the cloak, light on the forearm
LEG = {hexa('383b43'): NEAR, hexa('272d40'): LINE, hexa('1e2532'): LINE, hexa('2b2b31'): FAR, hexa('1c1b20'): hexa('22232b'), hexa('354053'): LINE}
NECK, GROUND = 56, 73                # of him standing: the first row under his chin, the last row of his boots
VIEWS = {0: ('front', 36), 2: ('side', 35), 3: ('back', 36)}
SHOULDER = {0: (41, 60), 2: (46, 60), 3: (54, 60)}   # of the sword arm, standing


def template(view):
    """The drawn view as {(x, row under the neck): colour}, without its head, and the same without its sword hand."""
    im = Image.open(here / f'cut/Small_{view}.png').convert('RGBA')
    body = {(x, y - 20): im.getpixel((x, y)) for y in range(20, im.height) for x in range(im.width) if im.getpixel((x, y))[3]}
    for (x, y), c in list(body.items()):
        if y == 0: body[x, y] = LINE if c[2] < 60 else FOLD      # hair of the drawn head: here the cloak begins
        if c in SKIN and y < 4: body[x, y] = FOLD
    bare = dict(body)
    if view == 'front':
        for y in range(6, 11):
            for x in range(2, 7):
                if (x, y) in bare: bare[x, y] = CLOTH if x == 3 else LINE if x == 6 else FOLD
    if view == 'side':
        for y in range(5, 11):
            for x in range(8, 12):
                if (x, y) in bare: bare[x, y] = LINE if x == 8 else DARK if x == 9 else STEEL
    return body, bare


def moved(stand, cell):
    """How far his head has moved from where it is when he stands."""
    a, b = stand.load(), cell.load()
    spots = [(x, y) for y in range(34, 52) for x in range(36, 62)]
    miss = lambda dx, dy: sum(a[x, y] != b[x + dx, y + dy] for x, y in spots)
    return min(((dx, dy) for dy in range(-1, 5) for dx in range(-5, 8)), key=lambda d: (miss(*d), abs(d[0]) + abs(d[1])))


def hand(stand, cell, dx, dy, side):
    """The skin that is not his head: his sword hand with its dark edge, or nothing. side: where it is looked for."""
    a, b = stand.load(), cell.load()
    def head(x, y): return y - dy < NECK and a[x - dx, y - dy] in SKIN
    found = {(x, y) for y in range(46, 68) for x in range(30, 68) if b[x, y] in SKIN and not head(x, y)}
    groups = []
    while found:
        todo, group = [found.pop()], set()
        while todo:
            x, y = todo.pop(); group.add((x, y))
            for p in [(x + i, y + j) for i in (-1, 0, 1) for j in (-1, 0, 1)]:
                if p in found: found.remove(p); todo.append(p)
        if sum(b[p] != hexa('6f3635') for p in group) >= 3: groups.append(group)
    return groups


def sway(k, view, swing):
    """How far the hem hangs aside, in pixels. Walking: cells 3 to 8."""
    if swing: return {'side': (0, 0, -1, -2, -2, -1, -1, 0), 'front': (0, 1, 1, 0, -1, -1, -1, 0), 'back': (0, -1, -1, 0, 1, 1, 1, 0)}[view][k - 9]
    if k < 3: return 0
    return {'side': (-2, -3, -2, -1, -2, -2), 'front': (1, 1, 0, -1, -1, 0), 'back': (1, 1, 0, -1, -1, 0)}[view][k - 3]


def dress(stand, cell, row, k, swing):
    view, left = VIEWS[row]
    body, bare = template(view)
    dx, dy = moved(stand, cell)
    px, out = cell.load(), Image.new('RGBA', (CELL, CELL))
    put = lambda x, y, c: out.putpixel((x, y), c)
    hang = sway(k, view, swing)
    hands = hand(stand, cell, dx, dy, row)
    sx, sy = SHOULDER[row][0] + dx, SHOULDER[row][1] + dy
    sword = None
    if swing:       # the hand that is not where it hangs when he stands
        still = [(53, 65)] if row == 0 else [(41, 64)] if row == 3 else []
        middle = lambda g: (sum(x for x, y in g) / len(g), sum(y for x, y in g) / len(g))
        others = [g for g in hands if not any(math.dist(middle(g), (x + dx, y + dy)) < 3.5 for x, y in still)] if row != 2 else hands
        if others: sword = max(others, key=len)

    # His own shadow on the ground stays.
    for y in range(CELL):
        for x in range(CELL):
            if px[x, y][3] and px[x, y] == hexa('281e32')[:3] + (px[x, y][3],): put(x, y, px[x, y])

    def cloak(source, only, low):
        """The drawn body, hung under his neck. Its last rows stay over the ground when he bends, and the hem hangs aside."""
        last, top = max(y for x, y in source), NECK + dy
        for ty in range(top, GROUND + 1):
            y = ty - top if ty - top <= 8 else 8 + round((ty - top - 8) * (last - 8) / (GROUND - top - 8))
            aside = round(hang * max(0, y - 6) / 10)
            for x in range(26):
                c = source.get((x, y))
                if c and only(x, y, c) and (low or y < 11): put(x + left + dx + aside, ty, c)

    def legs():
        """Trousers with plates on thigh and knee, and his boots. Only what hangs together with a boot: no hem of the hoodie, no far hand."""
        boots = {hexa('a55c3b'), hexa('824530'), hexa('5f3026')}
        here_ = {(x, y) for y in range(NECK + dy + 10, CELL) for x in range(CELL)
                 if px[x, y][3] == 255 and px[x, y] not in SKIN and px[x, y] not in (hexa('88888a'), hexa('616065'))}
        todo = [p for p in here_ if px[p] in boots and p[1] >= GROUND - 2]
        kept = set(todo)
        while todo:
            x, y = todo.pop()
            for p in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if p in here_ and p not in kept: kept.add(p); todo.append(p)
        for x, y in kept:
            c = px[x, y]
            if sum((x + i, y + j) in kept for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))) < 2 and y < GROUND - 2: continue
            if y <= GROUND - 2 and c in LEG:
                plate = c == hexa('383b43')
                c = (SHINE if y == GROUND - 4 and px[x - 1, y] != c else STEEL) if plate and GROUND - 6 <= y <= GROUND - 3 else STEEL if c == hexa('2b2b31') and y == GROUND - 4 and px[x - 1, y] != c else LEG[c]
            elif y < GROUND - 2: c = LINE if c not in HOODIE else DARK
            put(x, y, c)

    def arm():
        if not sword: return
        hx, hy = sum(x for x, y in sword) / len(sword), sum(y for x, y in sword) / len(sword)
        long = max(1e-6, (hx - sx) ** 2 + (hy - sy) ** 2)
        drawn = set()
        for y in range(NECK + dy - 2, 70):
            for x in range(30, 68):
                t = min(1, max(0, ((x - sx) * (hx - sx) + (y - sy) * (hy - sy)) / long))
                far = math.dist((x, y), (sx + t * (hx - sx), sy + t * (hy - sy)))
                if far <= 2.7 and px[x, y] in SLEEVE and t > 0.12: put(x, y, SLEEVE[px[x, y]]); drawn.add((x, y))
                elif row == 3 and far <= 1.7 and y >= NECK + dy - 1: put(x, y, SLEEVE[hexa('88888a')] if far < 1 else LINE); drawn.add((x, y))
        if row == 0:        # a light upper edge, or the sleeve melts into the cloak
            for x, y in drawn:
                if (x, y - 1) not in drawn and (x, y - 1) not in sword: put(x, y, EDGE)
        for p in sword: put(*p, px[p])

    def close():
        """The dark inside of the cloak behind his legs, and no loose pixels."""
        for y in range(NECK + dy + 9, GROUND - 2):
            row_ = [x for x in range(30, 68) if out.getpixel((x, y))[3] == 255]
            if not row_: continue
            for x in range(row_[0], row_[-1]):
                if out.getpixel((x, y))[3] == 255: continue
                left_ = next(n for n in range(x, 0, -1) if out.getpixel((n, y))[3] == 255)
                right_ = next(n for n in range(x, CELL) if out.getpixel((n, y))[3] == 255)
                if row == 0 or right_ - left_ <= 6 and {out.getpixel((left_, y)), out.getpixel((right_, y))} & CLOAK: gaps.append((x, y))
        for p in gaps: put(*p, INNER)
        low = {(x, y) for y in range(GROUND - 5, GROUND + 1) for x in range(30, 68) if out.getpixel((x, y))[3] == 255}
        for x, y in sorted(low):
            around = [(x + i, y + j) for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1)) if out.getpixel((x + i, y + j))[3] == 255]
            if y > GROUND - 4 and out.getpixel((x, y)) in CLOAK | {INNER} and len(around) < 2:
                under = px[x, y]; put(x, y, under if 0 < under[3] < 255 else (0, 0, 0, 0))

    gaps = []
    behind = row == 3 and sword and sum(x for x, y in sword) / len(sword) < 47
    source = bare if sword else body
    cloth = lambda x, y, c: c in CLOAK
    if row == 3:
        legs()
        cloak(source, lambda x, y, c: c in CLOAK, True)
        if not behind: arm()
    else:
        cloak(source, cloth, True)
        legs()
        cloak(source, lambda x, y, c: y < 10 or c in SKIN or c in {hexa('5f3026'), hexa('824530'), hexa('2a1c1b')} and y < 11, False)
        arm()
    if row != 3: close()
    if row != 3: arm()
    # His head over the cloak: everything above the chin. The cloak is piled up around his neck.
    for y in range(20, NECK + dy):
        for x in range(CELL):
            if px[x, y][3] < 255 or sword and (x, y) in sword: continue
            cloth_ = px[x, y] in HOODIE and px[x, y] != hexa('616065') and y > NECK + dy - 3      # the rim of the hood: cloak now
            if not cloth_: put(x, y, px[x, y])
            elif not out.getpixel((x, y))[3]: put(x, y, FOLD if row == 3 else LINE)
    if sword and not behind:
        for p in sword: put(*p, px[p])
    return out


def mirrored(cell): return cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def sheet():
    plain = Image.open(hero / 'Body_Boots.png').convert('RGBA')
    at = lambda c, r: plain.crop((c * CELL, r * CELL, (c + 1) * CELL, (r + 1) * CELL))
    out = Image.new('RGBA', plain.size)
    for r in VIEWS:
        for c in range(COLS): out.paste(dress(at(0, r), at(c, r), r, c, c >= 9), (c * CELL, r * CELL))
    same = sum(mirrored(at(c, 2)).tobytes() == at(c, 1).tobytes() for c in range(COLS))
    print('left is the mirror of right in', same, 'of', COLS, 'cells')
    # Left: the right view mirrored, moved to where his plain left picture stands.
    for c in range(COLS):
        m, goal = mirrored(at(c, 2)), at(c, 1)
        shift = min(range(-3, 4), key=lambda d: sum(m.getpixel((x - d, y)) != goal.getpixel((x, y)) for y in range(30, 76) for x in range(20, 76)))
        flipped = Image.new('RGBA', (CELL, CELL)); flipped.paste(mirrored(out.crop((c * CELL, 2 * CELL, (c + 1) * CELL, 3 * CELL))), (shift, 0))
        out.paste(flipped, (c * CELL, CELL))
    return plain, out


def drinking(plain, body):
    """The tea: he stands as in the right view, and what the drinking changes (his far arm and the cup) is laid over it."""
    cups = Image.open(hero / 'Drink_Boots.png').convert('RGBA')
    stand, dressed = (im.crop((0, 2 * CELL, CELL, 3 * CELL)) for im in (plain, body))
    out = Image.new('RGBA', cups.size)
    for c in range(3):
        cell, new = cups.crop((c * CELL, 0, (c + 1) * CELL, CELL)), dressed.copy()
        dx, dy = moved(stand, cell)
        assert (dx, dy) == (0, 0), (c, dx, dy)
        for y in range(44, 66):
            for x in range(50, CELL):
                p = cell.getpixel((x, y))
                if p[3] == 255 and p != stand.getpixel((x, y)): new.putpixel((x, y), SLEEVE.get(p, p))
        out.paste(new, (c * CELL, 0))
    return out


if __name__ == '__main__':
    (here / 'armour').mkdir(exist_ok=True)
    plain, body = sheet()
    body.save(here / 'armour/Body_Armour.png')
    cups = drinking(plain, body)
    cups.save(here / 'armour/Drink_Armour.png')
    look = Image.new('RGBA', (9 * 46, 8 * 50), (122, 112, 84, 255))
    for c in range(COLS):
        for r in range(4): look.alpha_composite(body.crop((c * CELL + 25, r * CELL + 30, c * CELL + 71, r * CELL + 78)), (c % 9 * 46, (r + 4 * (c // 9)) * 50))
    for c in range(3): look.alpha_composite(cups.crop((c * CELL + 25, 30, c * CELL + 71, 78)), (8 * 46, 200 + c * 50))
    look.resize((look.width * 4, look.height * 4), 0).convert('RGB').save(here / 'Small_Figure_All.png')
