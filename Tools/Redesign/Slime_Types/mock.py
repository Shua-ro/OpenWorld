"""Card 79: a moving picture of the four slime ideas on the game's own meadow, real sizes and the planned times. Writes Concepts.gif and Concepts.png.  py -3.14 mock.py"""
import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from slimes import draw, COLOURS, ROOT
here = Path(__file__).parent; ART = ROOT / 'Assets/_Project/Art'
W, H, BAR, Z, STEP = 164, 96, 46, 3, 0.06
T = round(4.8 / STEP)
shot = Image.open(ROOT / 'Tools/Playtest_27_31/pack_large.png').convert('RGB').resize((640, 360), 0).crop((40, 112, 284, 230))
def patch(b, by): shot.paste(shot.crop((b[0] + by[0], b[1] + by[1], b[2] + by[0], b[3] + by[1])), b[:2])
patch((93, 5, 116, 23), (-25, 0)); patch((58, 30, 81, 48), (26, 2)); patch((147, 2, 170, 19), (-24, 6))
patch((24, 62, 46, 79), (24, 4)); patch((112, 56, 143, 82), (-44, -4)); patch((184, 60, 206, 76), (-32, -3))
GROUND = shot.crop((0, 12, W, 12 + H)).convert('RGBA')
body = Image.open(ART / 'Character/Hero/Body_Boots.png').convert('RGBA'); body.alpha_composite(Image.open(ART / 'Character/Hero/Sword2.png').convert('RGBA'))
FONT = ImageFont.truetype(str(ROOT / 'Assets/_Project/Fonts/Pixel/monogram.ttf'), 16)
small = Image.open(ART / 'Enemy/Slime/Slime_Small_Red.png').convert('RGBA').crop((0, 32, 32, 64))
mirror = lambda im: im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

def shade(im, x, y, w):
    s = Image.new('RGBA', im.size); ImageDraw.Draw(s).ellipse((x - w // 2, y - 3, x + w // 2, y + 2), (20, 30, 20, 90)); im.alpha_composite(s)
def put(im, pic, x, feet, left=False):
    x, feet = round(x), round(feet); shade(im, x, feet, pic.width - 2)
    im.alpha_composite(mirror(pic) if left else pic, (x - pic.width // 2, feet - pic.height))
def hero(im, x, y, col=0, row=2):
    shade(im, round(x), round(y), 16); im.alpha_composite(body.crop((col * 96, row * 96, col * 96 + 96, row * 96 + 96)), (round(x) - 48, round(y) - 65))
def walk(k): return 3 + k // 2 % 6
def over(im, f):
    s = Image.new('RGBA', im.size); f(ImageDraw.Draw(s)); im.alpha_composite(s)
def oval(im, x, y, a, b, line, fill): over(im, lambda d: d.ellipse((x - a, y - b, x + a, y + b), fill, line))
def drops(im, x, y, u, c, n=9):
    for k in range(n):
        a = k * 2.4; r = 15 * math.sqrt(u) * (.6 + .4 * (k % 3) / 2)
        px, py = x + r * math.cos(a), y + r * .55 * math.sin(a) - 14 * 4 * u * (1 - u) * (.4 + .2 * (k % 4))
        ImageDraw.Draw(im).rectangle((px, py, px + 1, py + 1), COLOURS[c][k % 2])
RED, REDF = (226, 52, 52, 230), (226, 52, 52, 70)

def spitter(im, t):
    sx, sy, c = 32, 52, 'Green'; aim = (112, 66); k = round(t / STEP)
    hx, hy = (112, 66) if t < 1.5 else (min(138, 112 + (t - 1.5) * 60), 66 + min(8, (t - 1.5) * 16)) if t < 3.6 else (138 - (t - 3.6) * 22, 74 - (t - 3.6) * 7)
    moving = 1.5 <= t < 1.95 or t >= 3.6
    if .6 <= t < 1.9:
        f = (t - .6) / 1.3; oval(im, *aim, 19, 13, RED, (0, 0, 0, 0)); oval(im, *aim, 19 * f, 13 * f, (0, 0, 0, 0), REDF)
    if 1.9 <= t < 4.4: oval(im, *aim, 17, 11, COLOURS[c][2] + (255,), COLOURS[c][1] + (190,)); oval(im, aim[0] - 5, aim[1] - 3, 5, 2, (0, 0, 0, 0), COLOURS[c][0] + (230,))
    pic = 'Spitter_puff' if .6 <= t < 1.2 else 'Spitter_spit' if 1.2 <= t < 1.45 else 'Spitter_rest'
    put(im, draw(pic, c), sx + (1 if pic == 'Spitter_puff' and k % 2 else 0), sy)
    hero(im, hx, hy, walk(k) if moving else 0, 2 if t < 3.6 else 1)
    if 1.2 <= t < 1.9:
        p = (t - 1.2) / .7; x, y = sx + 10 + (aim[0] - sx - 10) * p, sy - 9 + (aim[1] - sy + 9) * p - 120 * p * (1 - p)
        d = ImageDraw.Draw(im); d.ellipse((x - 4, y - 4, x + 4, y + 4), COLOURS[c][1], (24, 20, 26)); d.rectangle((x - 2, y - 2, x - 1, y - 1), COLOURS[c][0])
    if 1.9 <= t < 2.4: drops(im, *aim, (t - 1.9) / .5, c)
def dasher(im, t):
    c, y = 'Red', 60; k = round(t / STEP); a, b = 28, 128
    if .7 <= t < 1.4:
        f = (t - .7) / .7; over(im, lambda d: (d.rectangle((a, y - 12, b + 10, y + 3), None, RED), d.rectangle((a, y - 12, a + (b + 10 - a) * f, y + 3), REDF)))
    x = a if t < 1.4 else a + (b - a) * min(1, (t - 1.4) / .33)
    dash = 1.4 <= t < 1.73
    hy = 62 if t < 1.05 else 62 + min(1, (t - 1.05) / .35) * 22 if t < 2.2 else 84 - min(1, (t - 2.2) / .5) * 18
    hx = 92 if t < 2.2 else 92 + min(1, (t - 2.2) / .5) * 12
    swing = [9, 10, 11, 12, 13, 14, 15, 16]; u = int((t - 2.75) / STEP)
    hc = walk(k) if 1.05 <= t < 1.4 or 2.2 <= t < 2.7 else swing[u] if 0 <= u < 8 else 0
    pic = draw('Dasher_aim' if .7 <= t < 1.4 else 'Dasher_dash' if dash else 'Dasher_rest', c)
    if dash:
        for g in (1, 2):
            gh = pic.copy(); gh.putalpha(gh.getchannel('A').point(lambda v: 90 // g if v else 0)); im.alpha_composite(gh, (round(x - g * 14) - pic.width // 2, y - pic.height)) if x - g * 14 > a - 6 else None
    fig = lambda: put(im, pic, x + (k % 2 if .7 <= t < 1.4 else 0) + (min(8, (t - 2.95) * 60) if t > 2.95 else 0), y, left=t > 3.4)
    if hy > y: fig()
    hero(im, hx, hy, hc)
    if hy <= y: fig()
    if 1.73 <= t < 2.9:
        for q in range(3):
            g = t * 6 + q * 2.1; px, py = x + 9 * math.cos(g), y - 13 + 3 * math.sin(g); ImageDraw.Draw(im).rectangle((px, py, px + 1, py + 1), (255, 236, 150))
    if 2.95 <= t < 3.4: drops(im, x + 4, y - 4, (t - 2.95) / .45, c)
def splitter(im, t):
    c, y = 'Red', 62; k = round(t / STEP); hits = (.9, 1.9); hx = 62 if t < 3.2 else 62 - min(1, (t - 3.2) / 1.2) * 24
    u = next((int((t - h + .24) / STEP) for h in hits if 0 <= t - h + .24 < .48), -1)
    x = 98 + sum(min(5, max(0, t - h) * 60) for h in hits)
    if t < 1.9: put(im, draw('Splitter_rest', c), x, y, left=True)
    else:
        p = min(1, (t - 1.9) / .35); back = max(0, t - 3) * 20
        for s in (-1, 1):
            o = mirror(small); yy = y + s * 15 * p + 4; xx = x + 12 * p - back; shade(im, round(xx), round(yy), 12)
            im.alpha_composite(o, (round(xx) - 16, round(yy - 20 - 12 * math.sin(p * math.pi)) ))
    hero(im, hx, 66, 9 + u if u >= 0 else walk(k) if t >= 3.2 else 0, 2)
    for h in hits:
        if 0 <= t - h < .45: drops(im, x - 4, y - 5, (t - h) / .45, c, 9 if h < 1 else 16)
def sticky(im, t):
    c, y = 'Blue', 44; k = round(t / STEP); x = 20 + t * 22
    for q in range(0, 40):
        px = 14 + q * 7
        if px < x - 4 and t - (px - 20) / 22 < 4: oval(im, px, y + (q * 5 % 3) - 2, 7, 4, (0, 0, 0, 0), COLOURS[c][1] + (255,)); 
    for q in range(0, 40, 2):
        px = 14 + q * 7
        if px < x - 6: over(im, lambda d: d.line((px - 3, y - 3, px + 1, y - 3), COLOURS[c][0] + (255,)))
    slow = 1.9; hy = 88 - t * 20 if t < slow else 50 - (t - slow) * 7 if t < 3.5 else 39 - (t - 3.5) * 8
    f = lambda: put(im, draw('Sticky_rest', c), x, y + 1)
    g = lambda: hero(im, 46, hy, walk(k if t < slow else k // 2), 3)
    for q in sorted(((y, f), (hy, g)), key=lambda v: v[0]): q[1]()
CARDS = ((spitter, 'SPITTER', ('Keeps away and spits.', 'Its puddle hurts a while.')), (dasher, 'DASHER', ('Shows its line, dashes.', 'Dizzy after: hit it then.')),
         (splitter, 'SPLITTER', ('Big and slow. Killed, it', 'becomes two small ones.')), (sticky, 'STICKY', ('Leaves slime behind it.', 'In it you walk half speed.')))
def board(k):
    g = 5; out = Image.new('RGB', (2 * W + 3 * g, 2 * (H + BAR) + 3 * g), (36, 32, 44)); t = k * STEP
    for i, (f, title, rows) in enumerate(CARDS):
        im = GROUND.copy(); f(im, t); p = Image.new('RGB', (W, H + BAR), (252, 243, 235)); p.paste(im.convert('RGB'), (0, 0)); d = ImageDraw.Draw(p); d.fontmode = '1'
        d.text((5, H + 14), f'{i + 1}. {title}', (62, 46, 38), FONT, 'ls')
        for j, r in enumerate(rows): d.text((5, H + 27 + 12 * j), r, (112, 90, 78), FONT, 'ls')
        out.paste(p, (g + i % 2 * (W + g), g + i // 2 * (H + BAR + g)))
    return out.resize((out.width * Z, out.height * Z), 0)
if __name__ == '__main__':
    fs = [board(k) for k in range(T)]; pal = fs[22].quantize(255, dither=0)
    q = [f.quantize(palette=pal, dither=0) for f in fs]; q[0].save(here / 'Concepts.gif', save_all=True, append_images=q[1:], duration=60, loop=0, optimize=False)
    fs[17].save(here / 'Concepts.png')
    show = Image.new('RGB', (fs[0].width, fs[0].height * 3 // 1)); [show.paste(fs[k], (0, n * fs[0].height)) for n, k in enumerate((18, 26, 48))]; show.save(here / 'check.png')
