"""Cuts the guard's cap and Elda's boots out of the screen copies of Google Flow, and takes the loaves off the bakery table (card 49). py Tools/Redesign/Nine_Days_Late/cut.py"""
from pathlib import Path
from PIL import Image
here = Path(__file__).parent
art = here.parents[2] / 'Assets/_Project/Art/World'


def cut(source, x0, y0, pixel, w, h, to):
    im = Image.open(here / 'source' / source).convert('RGB')
    out = Image.new('RGBA', (w, h))
    for y in range(h):
        for x in range(w):
            cx, cy = x0 + (x + .5) * pixel, y0 + (y + .5) * pixel
            r = max(1, int(pixel * .2))
            block = [im.getpixel((int(cx) + i, int(cy) + j)) for i in range(-r, r + 1) for j in range(-r, r + 1)]
            c = tuple(sorted(b[k] for b in block)[len(block) // 2] for k in range(3))
            if not (c[1] > 150 and c[1] > c[0] + 60 and c[1] > c[2] + 60):
                out.putpixel((x, y), c + (255,))
    out.save(to)
    return out


cap = cut('Cap_Screen.jpg', 163.3, 184, 25.99, 22, 14, art / 'Ashford/Guard_Cap.png')
# So small it loses its dark edge: every pixel that touches nothing gets it back.
solid = {(x, y) for y in range(cap.height) for x in range(cap.width) if cap.getpixel((x, y))[3]}
for x, y in solid:
    if any(n not in solid for n in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))):
        cap.putpixel((x, y), (30, 20, 36, 255))
cap.save(art / 'Ashford/Guard_Cap.png')
boots = cut('Boots_Screen.jpg', 368, 82, 40.83, 18, 14, art / 'EldaShop/Boots.png')

# The same table: every pixel of a loaf becomes the cloth under it.
table = Image.open(art / 'Ashford/Bread_Table.png').convert('RGBA')
cloth = table.getpixel((10, 6))
edge, crumb = table.getpixel((2, 3)), table.getpixel((4, 5))
for y in range(3, 13):
    for x in range(2, 38):
        table.putpixel((x, y), edge if y == 3 else cloth)
for at in ((7, 6), (8, 6), (15, 10), (23, 5), (24, 9), (31, 11), (32, 6)):  # crumbs
    table.putpixel(at, crumb)
table.save(art / 'Ashford/Bread_Table_Empty.png')

look = Image.new('RGBA', (900, 460), (90, 90, 100, 255))
at = 10
for im in (cap, boots, table, Image.open(art / 'Ashford/Bread_Table.png').convert('RGBA')):
    look.alpha_composite(im.resize((im.width * 7, im.height * 7), 0), (at % 880, 10 if at < 600 else 220))
    at += im.width * 7 + 20
look.save(here / 'Preview.png')
