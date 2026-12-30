"""MOCKUP of the date box under the minimap, by day and at night, on a real screenshot. Writes mockup.png beside this file."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageEnhance
here = Path(__file__).parent; root = here.parents[2]
font = ImageFont.truetype(str(root/"Assets/_Project/Fonts/Pixel/monogram.ttf"), 16)
shot = Image.open(root/"Tools/Redesign/Rank_Unconfirmed/game/6_Back_In_Town.png").convert("RGBA")
INK, CREAM, DARK, GOLD = (52,50,62,255), (252,242,230,255), (38,34,46,255), (255,206,92,255)
SUN = ["....#....",".#.....#.","...###...","..#####..","#.#####.#","..#####..","...###...",".#.....#.","....#...."]
MOON = ["...###...",".###.....",".##......","###......","###......","###.....#",".###...##",".#######.","...###..."]
def box(date, hour, icon, colour):
    im = Image.new("RGBA", (640, 360)); d = ImageDraw.Draw(im); d.fontmode = "1"
    x, y, w, h = 541, 103, 91, 31
    d.rectangle((x, y, x+w-1, y+h-1), fill=INK); d.rectangle((x+1, y+1, x+w-2, y+h-2), fill=CREAM); d.rectangle((x+2, y+2, x+w-3, y+h-3), fill=DARK)
    for r, row in enumerate(icon):
        for c, p in enumerate(row):
            if p == "#": d.point((x+7+c, y+11+r), fill=colour)
    d.text((x+23, y+1), date, font=font, fill=CREAM); d.text((x+23, y+13), hour, font=font, fill=GOLD)
    return im.resize((1920, 1080), Image.NEAREST)
# The quest list stands a little lower: its text, without the ground behind it.
def lower(im):
    b = (1595, 398, 1905, 470); part = im.crop(b); clean = im.crop((1595, 480, 1905, 552))
    mask = part.convert("RGB").point(lambda v: v).split(); m = Image.eval(mask[0], lambda v: 255 if v > 200 else 0)
    im.paste(clean, b[:2]); shade = Image.new("RGBA", (530, 90), (10, 8, 15, 170)); im.alpha_composite(shade, (1390, 412)); im.paste(part, (1595, 422), m)
    return im
def make(date, hour, icon, colour, night):
    im = lower(shot.copy())
    if night:
        hud = im.copy(); im = Image.blend(ImageEnhance.Brightness(im).enhance(.5), Image.new("RGBA", im.size, (20,28,70,255)), .3)
        for b in ((20,20,497,216),(1614,18,1900,306),(20,980,175,1060),(1415,980,1900,1060),(1390,412,1905,502)): im.paste(hud.crop(b), b[:2])
    im.alpha_composite(box(date, hour, icon, colour)); return im
a = make("Fri Jan 5", "6:10 AM", SUN, GOLD, False); b = make("Mon Jan 29", "9:40 PM", MOON, (170,196,240,255), True)
out = Image.new("RGB", (1920, 1750), (24,22,30))
out.paste(a.convert("RGB"), (0,0))
for i, im in enumerate((a, b)): out.paste(im.crop((1590, 230, 1920, 470)).resize((890, 648), Image.NEAREST).convert("RGB"), (40+i*940, 1090))
out.save(here/"mockup.png")
