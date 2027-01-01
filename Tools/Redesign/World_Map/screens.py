"""Card 105: the pictures to pick from: map looks, fog, gate icons, details panel. Needs map_*.png from world_map.py. Run from the repo root: python Tools/Redesign/World_Map/screens.py

Screens are drawn on the 640x360 canvas of the interface and enlarged 3 times. Gates, names and numbers are examples, not canon."""
import random, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter
sys.path.insert(0, 'Tools/Redesign/Interface'); sys.path.insert(0, 'Tools/Redesign/World_Map')
from mockup import Scene, DARK, PAPER, INK, CREAM, GOLD, F16, F32
from world_map import HERE, W, H, K, noise, above, mixed

VIEW = (640, 176)                      # top left of the screen on the map when it opens
NEAR = [(838, 262), (872, 226), (925, 236), (968, 268), (1040, 284), (1120, 288), (1160, 300), (1196, 352), (1204, 430), (1186, 478), (1130, 494), (1070, 486), (1010, 496), (950, 482), (905, 470), (912, 440), (904, 400), (868, 335)]
RANK = dict(F=((118, 104, 88), (70, 60, 54)), E=((206, 216, 212), (104, 118, 128)), D=((88, 176, 98), (34, 92, 58)), C=((92, 150, 216), (38, 74, 142)), B=((234, 158, 52), (158, 88, 26)), A=((214, 60, 62), (124, 28, 40)), S=((232, 188, 84), (40, 28, 48)))
LANDS = [('Valcrest Empire', 300, 152), ('Holy Kingdom', 850, 490), ('Frostspine Mountains', 1680, 400), ('Caldmere Empire', 1555, 905), ('Sylvaren', 200, 1215), ('Fallen Kingdom of Noxmar', 1280, 1290)]
SEAS = [('Northern Sea', 1290, 150), ("Pilgrim's Sea", 1180, 640), ('West Sea', 420, 715), ('Dead Sea', 770, 985)]


def words(im, x, y, t, c=CREAM, font=F16, anchor='mm', rim=INK):
    d = ImageDraw.Draw(im); d.fontmode = '1'
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            if rim: d.text((x + i, y + j), t, rim, font, anchor)
    d.text((x, y), t, c, font, anchor)


def names(im, ashford=True, dim=False):
    for t, x, y in LANDS: words(im, x * K, y * K, t, (176, 172, 182) if dim else CREAM, F16 if dim else F32)
    if not dim:
        for t, x, y in SEAS: words(im, x * K, y * K, t, (176, 204, 224))
    if ashford: words(im, 1632 * K, 634 * K, 'Ashford')
    return im


def fog(im, kind):
    """Everything outside NEAR under cloud: flat steps, puffs at the edge."""
    col = {'mist': ((132, 142, 162), (164, 174, 192), (194, 202, 214), .82), 'dark': ((18, 18, 32), (30, 30, 50), (42, 42, 68), .86), 'paper': ((150, 126, 98), (176, 152, 120), (196, 174, 142), .9)}[kind]
    r = random.Random(7); hole = Image.new('L', (W, H)); ImageDraw.Draw(hole).polygon(NEAR, fill=255)
    f = ImageChops.invert(hole); edge = ImageChops.darker(f, hole.filter(ImageFilter.MaxFilter(31))); ring = [(x, y) for y in range(190, 540, 6) for x in range(800, 1250, 6) if edge.getpixel((x, y))]
    layers = []
    for lift, chance in ((0, .8), (5, .6)):
        m = f.copy() if not lift else ImageChops.darker(f, ImageChops.invert(hole.filter(ImageFilter.MaxFilter(13)))); d = ImageDraw.Draw(m)
        for x, y in ring:
            if r.random() < chance * .5: q = r.randint(5, 13); d.ellipse((x - q, y - q - lift, x + q, y + q * .7 - lift), fill=255)
        layers.append(m)
    lumps = Image.new('L', (W, H)); d = ImageDraw.Draw(lumps)
    big = noise(31, 26)
    for y in range(0, H, 9):
        for x in range(0, W, 9):
            if big.getpixel((x, y)) > 138: q = r.randint(7, 15); d.ellipse((x - q, y - q, x + q, y + q * .6), fill=255)
    under = Image.new('L', (W, H)); under.paste(lumps, (0, 3))
    full = Image.new('RGB', (W, H), col[1]); full.paste(col[0], (0, 0), under); full.paste(col[2], (0, 0), ImageChops.darker(lumps, layers[1]))
    full.paste(col[0], (0, 0), ImageChops.darker(layers[0], ImageChops.invert(layers[1])))
    full = Image.blend(im, full, col[3])
    out = im.copy(); rim = layers[0].filter(ImageFilter.MaxFilter(3)); out.paste(tuple(v * 3 // 5 for v in col[0]), (0, 0), rim); out.paste(full, (0, 0), layers[0])
    return out


def portal(rank, k=1.0):
    im = Image.open(f'Tools/Redesign/Portals/sprites/Portal_{rank}.png').convert('RGBA').crop((0, 336, 144, 448)); im = im.crop(im.getbbox())
    return im if k == 1 else im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)


def icon(kind, rank, state=None):
    """state: None, 'on' (chosen), 'locked', 'done'."""
    im = Image.new('RGBA', (34, 42)); d = ImageDraw.Draw(im); d.fontmode = '1'; a, b = RANK[rank]
    if state == 'locked': a, b = (118, 116, 124), (70, 68, 78)
    if state == 'done': a, b = tuple(v * 2 // 3 for v in a), tuple(v * 2 // 3 for v in b)
    hole = (20, 18, 30); edge = GOLD if state == 'on' else INK
    if kind == 1:      # the gate itself, small: stone crystals, ring in the rank's colour
        d.ellipse((6, 8, 27, 34), edge); d.ellipse((7, 9, 26, 33), b); d.ellipse((8, 10, 24, 31), a); d.ellipse((11, 13, 22, 30), b); d.ellipse((12, 14, 21, 29), hole)
        for x, s in ((4, 1), (29, -1)):
            d.polygon([(x - 2 * s, 35), (x - s, 27), (x + s, 24), (x + 3 * s, 29), (x + 5 * s, 35)], INK); d.polygon([(x - s, 34), (x, 28), (x + s, 26), (x + 2 * s, 30), (x + 3 * s, 34)], a); d.line((x + 2 * s, 31, x + 3 * s, 34), b)
        d.line((14, 18, 14, 22), a); d.line((19, 21, 19, 26), b)
    elif kind == 2:    # a guild pin with the rank's letter
        d.polygon([(5, 9), (8, 6), (25, 6), (28, 9), (28, 24), (25, 27), (20, 28), (16, 36), (12, 28), (8, 27), (5, 24)], edge)
        d.polygon([(6, 9), (8, 7), (25, 7), (27, 9), (27, 24), (25, 26), (19, 27), (16, 34), (13, 27), (8, 26), (6, 24)], b); d.rectangle((8, 9, 25, 24), a); d.rectangle((9, 10, 24, 23), (38, 36, 46))
        d.text((17, 16), rank, a if state != 'done' else (150, 146, 150), F16, 'mm')
    else:              # a tear: a bare crack of light
        q = [(18, 5), (22, 11), (20, 15), (25, 20), (20, 27), (22, 31), (15, 37), (15, 30), (10, 23), (15, 17), (13, 12)]
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): d.polygon([(x + dx, y + dy) for x, y in q], edge)
        d.polygon(q, a); d.polygon([(18, 10), (19, 15), (21, 20), (18, 27), (17, 31), (17, 27), (14, 22), (17, 17)], hole)
    if kind != 2: 
        t = Image.new('RGBA', (34, 42))
    if state == 'done': d.line((20, 31, 23, 34), INK, 4); d.line((23, 34, 29, 26), INK, 4); d.line((20, 31, 23, 34), (130, 190, 110), 2); d.line((23, 34, 29, 26), (130, 190, 110), 2)
    if state == 'locked': d.rectangle((20, 29, 30, 37), INK); d.rectangle((21, 30, 29, 36), GOLD); d.arc((22, 24, 28, 33), 180, 360, INK, 2); d.point((25, 33), INK)
    return im


# example gates: map pixels, rank, state
GATES = [(1140, 345, 'E', 'done'), (1022, 462, 'D', None), (938, 330, 'D', None), (1150, 420, 'F', None), (1000, 308, 'C', 'locked')]


def screen(look, mist, kind, chosen=1):
    im = fog(Image.open(f'{HERE}map_{look}.png').convert('RGB'), mist); names(im, True, True)
    for i, (x, y, r, st) in enumerate(GATES):
        g = icon(kind, r, 'on' if i == chosen and st is None else st); im.paste(g, (x - 17, y - 36), g)
        if kind != 2: words(im, x, y + 7, r, RANK[r][0] if st != 'locked' else (150, 146, 150))
    return im.crop((VIEW[0], VIEW[1], VIEW[0] + 640, VIEW[1] + 360))


class Page(Scene):
    def __init__(s, im): s.bg = im.resize((1920, 1080), 0).convert('RGB'); s.im = Image.new('RGBA', (640, 360)); s.d = ImageDraw.Draw(s.im); s.d.fontmode = '1'


def frame(s, hints=True):
    s.box(250, 8, 140, 22, DARK); s.text(320, 18, "GUILD MAP", CREAM, anchor='mm'); s.box(614, 8, 18, 18, PAPER, fill=(188, 170, 150)); s.d.line((619, 13, 626, 20), (62, 46, 38)); s.d.line((626, 13, 619, 20), (62, 46, 38))
    if hints: s.box(8, 334, 236, 18, DARK); s.text(16, 342, 'Drag  Move map    Click  Look at gate', DARK['soft'], anchor='lm')


def button(s, x, y, w, t, main=False):
    s.box(x, y, w, 20, DARK if main else PAPER, fill=None if main else (188, 170, 150), line=GOLD if main else None); s.text(x + w // 2, y + 9, t, CREAM if main else PAPER['text'], anchor='mm')


ROWS = [('Rank', 'D', (34, 110, 62)), ('State', 'Open, not cleared', None), ('Seen inside', 'Skeletons', None), ('Last party', '1 of 4 back', (150, 44, 44)), ('Mana stones', 'D Rank', None), ('Guild pays', '2 silver', None)]
NOTE = (104, 82, 70)


def panel_side(s):
    """P1: a guild sheet on the left, over the fogged sea, the gate large on top."""
    x, y, w, h = 8, 36, 202, 316; s.box(x, y, w, h, PAPER)
    s.box(x + 8, y + 8, w - 16, 84, DARK, fill=(34, 34, 52)); s.im.alpha_composite(p := portal('D'), (x + w // 2 - p.width // 2, y + 86 - p.height))
    s.text(x + w // 2, y + 104, 'HILL MINE GATE', PAPER['text'], anchor='mm'); s.d.line((x + 10, y + 115, x + w - 11, y + 115), PAPER['line'])
    for i, (a, b, c) in enumerate(ROWS):
        yy = y + 128 + i * 22; s.text(x + 10, yy, a, NOTE, anchor='lm'); s.text(x + w - 10, yy, b, c or PAPER['text'], anchor='rm')
    s.text(x + w // 2, y + 264, 'Your rank: D', NOTE, anchor='mm'); button(s, x + 8, y + 286, 110, 'F  Enter', True); button(s, x + 122, y + 286, 72, 'Not now')


def panel_card(s, gx, gy):
    """P2: a small dark card next to the gate; the map stays in view."""
    x, y, w, h = gx - 222, gy - 104, 196, 132; s.box(x, y, w, h, DARK); s.box(x + 6, y + 6, 22, 22, DARK, deep=True, line=RANK['D'][0]); s.text(x + 17, y + 16, 'D', RANK['D'][0], anchor='mm')
    s.text(x + 34, y + 11, 'Hill Mine Gate', CREAM, anchor='lm'); s.text(x + 34, y + 23, 'Open, not cleared', DARK['soft'], anchor='lm'); s.d.line((x + 6, y + 34, x + w - 7, y + 34), DARK['line'])
    for i, (a, b, c) in enumerate((('Inside', 'Skeletons', None), ('Last party', '1 of 4 back', (222, 110, 100)), ('Stones', 'D Rank', None))): s.text(x + 8, y + 46 + i * 16, a, DARK['soft'], anchor='lm'); s.text(x + w - 8, y + 46 + i * 16, b, c or CREAM, anchor='rm')
    s.box(x + 6, y + 104, 104, 20, DARK, line=GOLD); s.text(x + 58, y + 113, 'F  Enter', CREAM, anchor='mm'); s.box(x + 114, y + 104, 76, 20, DARK); s.text(x + 152, y + 113, 'Not now', DARK['soft'], anchor='mm')


def out(s, n): s.save().save(HERE + n); print(n)


if __name__ == '__main__':
    for n, look in (('A_Living', 'land'), ('B_Old_Paper', 'paper'), ('C_Night', 'night')): names(Image.open(f'{HERE}map_{look}.png').convert('RGB')).save(f'{HERE}1_Look_{n}.png')
    for n, m in (('A_Pale_Mist', 'mist'), ('B_Dark_Cloud', 'dark')): s = Page(screen('land', m, 1)); frame(s); out(s, f'2_Fog_{n}.png')
    for n, k in (('A_Small_Gate', 1), ('B_Guild_Pin', 2), ('C_Tear', 3)): s = Page(screen('land', 'dark', k)); frame(s); out(s, f'3_Icon_{n}.png')
    s = Page(screen('land', 'dark', 1)); frame(s, False); panel_side(s); out(s, '4_Details_A_Sheet.png')
    s = Page(screen('land', 'dark', 1)); frame(s); panel_card(s, 1022 - VIEW[0], 462 - VIEW[1] - 14); out(s, '4_Details_B_Card.png')
