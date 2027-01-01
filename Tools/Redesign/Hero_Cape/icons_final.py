"""The three item icons in their last tones (the critic of card 102): lighter steel, cloth and cloak than the cut from Flow (cut/Icon_*.png, icons.py), same shapes.
Writes armour/Icon_*.png and Icons_Final.png (before above, after below, in the colour of a slot). py Tools/Redesign/Hero_Cape/icons_final.py"""
from pathlib import Path
from PIL import Image
here = Path(__file__).parent
hexa = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
TONES = {   # old tones, dark to light -> new ones
    'Vest': {'3a3539': '403f48', '3c4250': '4a5162', '464450': '545563', '57606c': '6d7785', '5c616d': '747d8b', '5d6471': '7c8594', '606873': '8790a0', '9098a2': 'b4bcc8'},
    'Trousers': {'191b24': '1f212c', '24242a': '363844', '2a2b2f': '3c3e4b', '32343a': '444654', '343439': '4a4c5b', '3c3b43': '545666', '555b68': '7d8696', '78808b': 'aab2bf'},
    'Cape': {'182640': '141c33', '242a4c': '28305a', '202f4e': '28386a', '232d4d': '2c3768', '273150': '141a30', '303f6e': '36467b', '30426f': '384a80', '353f6d': '3c4b83', '34416f': '40508a', '35426e': '445691', '35446e': '4c609e'},
}
Look = Image.new('RGBA', (3 * 54, 108), (58, 52, 60, 255))
for i, (name, tones) in enumerate(TONES.items()):
    old = Image.open(here / f'cut/Icon_{name}.png').convert('RGBA'); new = old.copy(); px = new.load()
    tones = {hexa(a): hexa(b) for a, b in tones.items()}
    for y in range(36):
        for x in range(36): px[x, y] = tones.get(px[x, y], px[x, y])
    if name == 'Vest':          # the shine was a plus: an emblem
        for p in ((13, 10), (12, 11), (13, 11), (14, 11), (13, 12)): px[p] = hexa('7c8594')
        for p in ((13, 10), (12, 11)): px[p] = hexa('c6ccd6')
    if name == 'Trousers':      # light along the left of each leg
        for y in range(9, 31):
            for side in (range(8, 18), range(18, 28)):
                solid = [x for x in side if old.getpixel((x, y))[3]]
                if len(solid) > 3 and px[solid[1], y][0] < 0x70: px[solid[1], y] = hexa('646778')
    if name == 'Cape':          # the shoulder fold and three long ones
        for p in ((12, 6), (11, 7), (12, 7), (10, 8), (11, 8), (10, 9), (9, 10), (9, 11)): px[p] = hexa('6277ba') if p[1] < 9 else hexa('5165a6')
        for x0, y0, y1, lean in ((9, 15, 27, -.18), (13, 17, 28, -.12), (24, 16, 28, .16)):
            for y in range(y0, y1):
                x = round(x0 + (y - y0) * lean)
                if px[x, y][3]: px[x, y] = hexa('5165a6')
    new.save(here / f'armour/Icon_{name}.png')
    for k, im in enumerate((old, new)): Look.alpha_composite(im, (i * 54 + 9, k * 54 + 9))
    lum = lambda im: sum(.2126 * p[0] + .7152 * p[1] + .0722 * p[2] for p in (im.getpixel((x, y)) for x in range(36) for y in range(36)) if p[3]) / sum(1 for x in range(36) for y in range(36) if im.getpixel((x, y))[3]) / 255
    print(name, 'mean brightness', round(lum(old), 3), '->', round(lum(new), 3))
Look.resize((Look.width * 6, Look.height * 6), 0).convert('RGB').save(here / 'Icons_Final.png')
