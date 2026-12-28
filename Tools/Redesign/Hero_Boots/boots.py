"""Puts Elda's boots on the hero (card 51): reads his sheets, changes only his feet, writes a boots copy of each sheet in three versions,
and proves that nothing else changed. Colours are those of the pair on her counter (EldaShop/Boots.png). py Tools/Redesign/Hero_Boots/boots.py
A: only the socks turn brown.  B: also the dark edge of the feet turns to boot leather (in the game).  C: like B, with a shaft over the
ankles; it reads best as boots, but it covers two rows of his trousers, which were to stay as they are."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
here = Path(__file__).parent
art = here.parents[2] / 'Assets/_Project/Art'
SHEETS = {'Body': art / 'Character/Hero/Body.png', 'Drink': art / 'Character/Swordsman_Drink_Right.png'}
CELL = 96
hexa = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
SOCK = {hexa('cdd0cf'): hexa('a55c3b'), hexa('a7a9ac'): hexa('824530'), hexa('85878c'): hexa('5f3026')}  # light, shade, the far foot
EDGE, SHAFT, SHAFT_FAR = hexa('2a1c1b'), hexa('824530'), hexa('5f3026')
LOW = 60  # his feet are always under this row of a cell; the whites of his eyes and the cup are above


def feet(cell):
    """The sock pixels, their dark edge (beside and under them), and the ankles above them."""
    px = cell.load()
    solid = lambda x, y: 0 <= x < CELL and 0 <= y < CELL and px[x, y][3] == 255
    sock = {(x, y) for y in range(LOW, CELL) for x in range(CELL) if px[x, y] in SOCK}
    edge = {(x + i, y + j) for x, y in sock for i in (-1, 0, 1) for j in (0, 1)
            if solid(x + i, y + j) and (x + i, y + j) not in sock}
    # In a stride the trouser leg stands right beside the sock: only what lies at the rim of the foot, or between both feet, is its edge.
    rim = lambda x, y: not all(solid(*n) for n in ((x - 1, y), (x + 1, y), (x, y + 1))) or {(x - 1, y), (x + 1, y)} <= sock
    edge = {p for p in edge if rim(*p)}
    ankle = {}
    for x, y in sock:
        if solid(x, y - 1) and (x, y - 1) not in sock | edge:
            for up in (1, 2):
                if solid(x, y - up) and (x, y - up) not in sock | edge: ankle[(x, y - up)] = px[x, y] == hexa('85878c')
    return sock, edge, ankle


def dress(sheet, version):
    out = sheet.copy()
    for top in range(0, sheet.height, CELL):
        for left in range(0, sheet.width, CELL):
            cell = sheet.crop((left, top, left + CELL, top + CELL))
            sock, edge, ankle = feet(cell)
            assert sock, f'no feet in the cell at {left}, {top}'
            for x, y in sock: out.putpixel((left + x, top + y), SOCK[cell.getpixel((x, y))])
            if version in 'BC':
                for x, y in edge: out.putpixel((left + x, top + y), EDGE)
            if version == 'C':
                for (x, y), far in ankle.items(): out.putpixel((left + x, top + y), SHAFT_FAR if far else SHAFT)
    return out


def check(name, old, new, version):
    """Nothing but his feet changed, and his shape is the same in every cell."""
    assert old.size == new.size and old.getchannel('A').tobytes() == new.getchannel('A').tobytes(), name
    changed = 0
    for top in range(0, old.height, CELL):
        for left in range(0, old.width, CELL):
            box = (left, top, left + CELL, top + CELL)
            a, b = old.crop(box), new.crop(box)
            sock, edge, ankle = feet(a)
            allowed = sock | (edge if version != 'A' else set()) | (set(ankle) if version == 'C' else set())
            diff = {(x, y) for y in range(CELL) for x in range(CELL) if a.getpixel((x, y)) != b.getpixel((x, y))}
            assert diff <= allowed and sock <= diff, (name, left, top)
            assert not any(b.getpixel(p) in SOCK for p in diff)
            changed += len(diff)
    print(f'{version} {name}: {changed} pixels changed, all on his feet')


if __name__ == '__main__':
    for version in 'ABC':
        (here / version).mkdir(exist_ok=True)
        for name, path in SHEETS.items():
            old = Image.open(path).convert('RGBA')
            new = dress(old, version)
            check(name, old, new, version)
            new.save(here / version / f'{name}_Boots.png')
    old = Image.open(SHEETS['Body']).convert('RGBA')
    font = ImageFont.load_default(26)
    cells = [(0, 0), (4, 0), (1, 1), (3, 2), (12, 2), (0, 3)]  # column, row

    def picture(rows, to):
        """Large, and beside it at his size on a 1920x1080 screen (3 times)."""
        look = Image.new('RGBA', (len(cells) * 330 + 20, len(rows) * 340), (150, 112, 74, 255))
        for r, (words, sheet) in enumerate(rows):
            for i, (c, w) in enumerate(cells):
                him = sheet.crop((c * CELL + 30, w * CELL + 32, c * CELL + 66, w * CELL + 78))
                for k, x, y in ((6, 0, 50), (3, 210, 188)):
                    look.alpha_composite(him.resize((him.width * k, him.height * k), 0), (i * 330 + x, r * 340 + y))
            ImageDraw.Draw(look).text((16, r * 340 + 8), words, fill='white', font=font)
        look.convert('RGB').save(here / to)

    new = {v: Image.open(here / v / 'Body_Boots.png') for v in 'ABC'}
    picture([('Now: socks', old), ('A: only brown', new['A']), ('B: brown with a dark sole (in the game)', new['B']), ('C: with a shaft, covers some of the trousers', new['C'])], 'Preview.png')
    picture([('Before: socks', old), ('After: Elda\'s boots', new['B'])], 'Before_After.png')
