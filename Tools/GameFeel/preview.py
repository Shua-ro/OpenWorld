"""Preview GIFs at true speed (50 pictures a second). Usage: python preview.py now medium Preview.gif"""
import math, sys
from PIL import Image, ImageDraw, ImageFont, ImageChops
from sim import SETS, cyc
P = '../../Assets/_Project/Art/'
U, TILES, LANE = 96, 8, 118           # pixels a tile (hero drawn 2x), lane width in tiles, lane height
names, out = sys.argv[1:-1], sys.argv[-1]
LEGS = {'now': .42, 'soft': .44, 'medium': .467, 'strong': .49}
BODY = Image.open(P + 'Character/Hero/Body.png').convert('RGBA'); SWORD = Image.open(P + 'Character/Hero/Sword1.png').convert('RGBA')
def cell(n):
    b = (n % 17 * 96, n // 17 * 96, n % 17 * 96 + 96, n // 17 * 96 + 96)
    c = BODY.crop(b); c.alpha_composite(SWORD.crop(b)); return c.resize((192, 192), 0)
CELLS = {n: cell(n) for n in range(34, 51)}
SLIME = Image.open(P + 'Enemy/Slime/Slime_Medium_Blue.png').convert('RGBA').crop((0, 0, 32, 32)).resize((96, 96), 0)
RED = ImageChops.multiply(SLIME, Image.new('RGBA', SLIME.size, (255, 80, 80, 255)))
F = lambda s: ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', s)

def slash(p):                         # the same arc as SwordSlashVfx.cs, to the right
    im = Image.new('RGBA', (64, 64)); px = im.load()
    h = 1 - min(1, p / .55); head = 1 - h * h; tail = max(0, min(1, (p - .3) / .7)); span = max(head - tail, 1e-4)
    al = int(255 * (1 if p < .75 else 1 - (p - .75) / .25))
    for y in range(64):
        for x in range(64):
            dx, dy = x + .5 - 32, 32 - y - .5; r = math.hypot(dx, dy)
            if r > 27 or r < 16: continue
            s = 1 - (math.degrees(math.atan2(dy, dx)) / 165 + .5)
            if s < tail or s > head: continue
            a = (s - tail) / span; th = max(1, 11 * a ** .8 * min(1, (1 - a) * 7 + .15)); d = 27 - r
            if d > th: continue
            px[x, y] = ((250,) * 3 if d < 2 and a > .45 else (157,) * 3 if a < .3 or d > th - 1.5 else (224,) * 3) + (al,)
    return im.resize((192, 192), 0)

def put(im, pic, x, foot): im.alpha_composite(pic, (int(x - pic.width / 2), int(foot))) if -20 < x < im.width + 20 and x - pic.width / 2 >= 0 and x + pic.width / 2 <= im.width else im.paste(pic, (int(x - pic.width / 2), int(foot)), pic)

def lane(kind, name, t):
    s = SETS[name]; im = Image.new('RGBA', (TILES * U, LANE), (92, 128, 78, 255)); d = ImageDraw.Draw(im)
    for i in range(TILES + 1): d.line((i * U, LANE - 12, i * U, LANE), fill=(60, 88, 52, 255), width=2)
    top = LANE - 12 - 152             # feet line: the drawn hero ends at row 76 of 96
    if kind == 'WALK':
        x = (t * s['walk']) % (TILES + 1) - .5
        put(im, CELLS[37 + int(t / LEGS[name] * 6) % 6], x * U, top)
    elif kind == 'SWING':
        full = cyc(s) + s['stop']; n, a = int(t / full), t % full; hitAt = s['w'] + (.0 if name == 'now' else .02)
        since = a - hitAt
        if 0 < since < s['stop']: a = hitAt
        elif since >= s['stop']: a -= s['stop']
        end = s['w'] + s['h'] + s['r']
        if name == 'now': c = 43 + int(a / .1333 * 8) if a < .1333 else 34
        elif a < s['w']: c = 43
        elif a < s['w'] + s['h']: c = 44 + min(2, int((a - s['w']) / s['h'] * 3))
        elif a < end: c = 47 + min(3, int((a - s['w'] - s['h']) / s['r'] * 4))
        else: c = 34
        hx = 2.2 * U; put(im, CELLS[c], hx, top)
        hop = .3 * (1 - (1 - min(1, max(0, since) / .15)) ** 2) * max(0, 1 - max(0, since - .1) / max(.05, full - .1 - hitAt)) if since >= 0 else 0
        lift = math.sin(min(1, max(0, since) / .15) * math.pi) * .15 * U
        put(im, RED if 0 <= since < .12 else SLIME, hx + (1.0 + hop) * U, LANE - 12 - 78 - lift)
        dur = .1333 if name == 'now' else s['h'] + .06
        if s['w'] <= a < s['w'] + dur: put(im, slash((a - s['w']) / dur), hx, top + 82 - 96 + 6)
        d.text((5.0 * U, 34), f'hits: {n + (since >= 0)}', font=F(40), fill='white')
    else:
        every = 1.5; a = t % every - .35; x0 = .8
        x = x0 + s['d'] * max(0, min(1, a / s['dt']))
        for g in range(8):
            ga = a - g * .035
            if g * .035 < s['dt'] and 0 <= ga < .22 and a > 0:
                m = CELLS[37].copy(); m.putalpha(m.getchannel('A').point(lambda v, k=(1 - ga / .22) * .5: int(v * k)))
                put(im, ImageChops.multiply(m, Image.new('RGBA', m.size, (140, 217, 255, 255))), (x0 + s['d'] * g * .035 / s['dt']) * U, top)
        d.line((x0 * U, LANE - 6, (x0 + s['d']) * U, LANE - 6), fill=(255, 226, 120, 255), width=5)
        d.text(((x0 + s['d']) * U + 40, LANE - 44), f"{s['d']:.1f} tiles", font=F(26), fill=(255, 226, 120, 255))
        put(im, CELLS[37 if 0 < a < s['dt'] else 34], x * U, top)
    lab = {'now': 'NOW', 'medium': 'MEDIUM', 'soft': 'SOFT', 'strong': 'STRONG'}[name]
    d.rectangle((0, 0, 18 + d.textlength(lab, font=F(22)), 28), fill=(160, 60, 50, 255) if name == 'now' else (44, 96, 150, 255)); d.text((8, 1), lab, font=F(22), fill='white')
    return im

def frame(t):
    H = 46 + 3 * (34 + len(names) * (LANE + 4)); im = Image.new('RGBA', (TILES * U, H), (28, 30, 36, 255)); d = ImageDraw.Draw(im)
    d.text((10, 8), 'PREVIEW, not the game. True speed.', font=F(26), fill=(255, 226, 120, 255)); y = 46
    for k in ('WALK', 'SWING', 'DASH'):
        d.text((10, y + 3), k, font=F(24), fill='white'); y += 34
        for n in names: im.paste(lane(k, n, t), (0, y)); y += LANE + 4
    return im.convert('RGB')

if __name__ == '__main__':
    N = 300                           # 6 seconds, 0.02 s each
    pal = frame(.42).quantize(96)
    fr = [frame(i * .02).quantize(palette=pal, dither=0) for i in range(N)]
    fr[0].save(out, save_all=True, append_images=fr[1:], duration=20, loop=0, optimize=False)
    if out.startswith('Preview'):
        sheet = Image.new('RGB', (4 * TILES * U // 2, fr[0].height // 2))
        for i, k in enumerate((21, 24, 27, 33)): sheet.paste(fr[k].convert('RGB').resize((TILES * U // 2, fr[0].height // 2)), (i * TILES * U // 2, 0))
        sheet.save(sys.argv[-1].replace('.gif', '_check.png'))
