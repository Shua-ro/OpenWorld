# The small soft pictures of the menu: glows, card shadow, dark sides, round corners. py -3.14 ui_bits.py
# Unity mixes colours in linear light, the design was drawn in plain screen colours: every value is turned round
# here so that it looks the same on screen.
import os
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../Assets/_Project/Art/UI/Title/")
G = 2.2

def dark(colour, a, low=.14, high=.34):
    """a dark colour laid over at strength a: right for the dark and middling backgrounds it lies on"""
    if a <= 0: return (0, 0, 0, 0)
    want = lambda c, u: ((1 - a) * u + a * c / 255) ** G
    keep = sum((want(c, high) - want(c, low)) / (high ** G - low ** G) for c in colour) / 3
    lit = [max(0, (want(c, low) + want(c, high) - keep * (low ** G + high ** G)) / 2 / (1 - keep)) for c in colour]
    return tuple(min(255, round(255 * v ** (1 / G))) for v in lit) + (round(255 * (1 - keep)),)

def light(g, under):
    """light g added over a background of about 'under' (all 0..1)"""
    want, u = (g + under * (1 - g)) ** G, under ** G
    return round(255 * max(0, (want - u) / (1 - u)) ** (1 / G))

def profile(w, h, m, blur, ellipse=False):
    im = Image.new("L", (w + 2 * m, h + 2 * m)); d = ImageDraw.Draw(im)
    (d.ellipse if ellipse else d.rectangle)((m, m, m + w - 1, m + h - 1), fill=255)
    return im.filter(ImageFilter.GaussianBlur(blur))

def glow(name, w, h, m, blur, colour, under):
    p = profile(w, h, m, blur); o = Image.new("RGBA", p.size); q, r = p.load(), o.load()
    for x in range(p.width):
        for y in range(p.height): r[x, y] = tuple(light(c / 255 * q[x, y] / 255, u / 255) for c, u in zip(colour, under)) + (255,)
    o.save(OUT + name)

def shade(name, colour, strength, edge):
    o = Image.new("RGBA", (160, 1))
    for x in range(160): o.putpixel((x, 0), dark(colour, strength * max(0, min(1, (edge - x / 160) / .22))))
    o.save(OUT + name)

def corner(name, n, cut):
    o = Image.new("RGBA", (n, n), (255, 255, 255, 255))
    for x in range(n):
        for y in range(n):
            if min(x, n - 1 - x) + min(y, n - 1 - y) < cut: o.putpixel((x, y), (255, 255, 255, 0))
    o.save(OUT + name)

shade("Shade_Main.png", (26, 18, 48), .52, .42)
shade("Shade_Load.png", (16, 22, 38), .62, .50)
glow("Glow_Row.png", 131, 11, 24, 8, (120, 66, 24), (46, 30, 44))
glow("Glow_Card.png", 116, 180, 21, 7, (150, 92, 36), (24, 16, 24))
glow("Glow_Slot.png", 246, 36, 15, 5, (107, 107, 107), (10, 14, 20))  # 0.42 of white: the class accent colours it
p = profile(87, 13, 9, 3, True); o = Image.new("RGBA", p.size)
for x in range(p.width):
    for y in range(p.height): o.putpixel((x, y), dark((12, 8, 26), p.getpixel((x, y)) / 255 * 190 / 255))
o.save(OUT + "Card_Shadow.png")
corner("Corner_1.png", 3, 1)
corner("Corner_2.png", 5, 2)
print("cards cover", dark((24, 16, 46), .5))
