"""Card 104: the speech bubble emotes. Draws final/<name>.png (a strip of 24x24 cells) and the two moving previews. Run from the repo root."""
from PIL import Image, ImageDraw, ImageFont
import os
HERE = 'Tools/Redesign/Emotes/'
N = 24
INK, CREAM, SHADE = (24, 20, 26, 255), (245, 236, 226, 255), (214, 198, 184, 255)
NIGHT, NIGHT2 = (44, 34, 62, 255), (30, 24, 44, 255)
C = {'k': (52, 46, 72, 255), 'r': (206, 66, 62, 255), 'd': (150, 40, 52, 255), 'b': (98, 172, 224, 255), 'B': (56, 112, 176, 255),
     'w': (255, 255, 255, 255), 'y': (240, 184, 62, 255), 'o': (190, 124, 36, 255), 'p': (236, 98, 128, 255), 'P': (176, 54, 92, 255), 't': (150, 240, 226, 255), 'T': (58, 150, 150, 255)}

def bubble(dark=False, grow=3):
    """grow 1, 2: coming in. 3: whole. Tail at the bottom, its tip in the middle of the cell."""
    im = Image.new('RGBA', (N, N)); d = ImageDraw.Draw(im)
    fill, low = (NIGHT, NIGHT2) if dark else (CREAM, SHADE)
    x0, y0, x1, y1 = {1: (8, 13, 15, 18), 2: (4, 6, 19, 18), 3: (1, 2, 22, 18)}[grow]
    d.rectangle((x0 + 2, y0, x1 - 2, y1), INK); d.rectangle((x0, y0 + 2, x1, y1 - 2), INK); d.rectangle((x0 + 1, y0 + 1, x1 - 1, y1 - 1), INK)
    d.rectangle((x0 + 2, y0 + 1, x1 - 2, y1 - 1), fill); d.rectangle((x0 + 1, y0 + 2, x1 - 1, y1 - 2), fill)
    d.line((x0 + 2, y1 - 1, x1 - 2, y1 - 1), low)
    for i, half in enumerate((2, 1, 0)):   # the tail
        y = y1 + i
        d.line((11 - half - 1, y, 12 + half + 1, y), INK); d.line((11 - half, y, 12 + half, y), low if i == 0 else fill)
    d.line((11, y1 + 3, 12, y1 + 3), INK)
    return im

def put(im, rows, x=None, y=None):
    rows = [r for r in rows.strip('\n').split('\n')]
    w = max(map(len, rows))
    x = 12 - w // 2 if x is None else x
    y = 10 - len(rows) // 2 if y is None else y
    for j, r in enumerate(rows):
        for i, c in enumerate(r):
            if c in C and 0 <= x + i < N and 0 <= y + j < N: im.putpixel((x + i, y + j), C[c])

Q = """
.kkkkkk.
kkkkkkkk
kk....kk
......kk
....kkkk
...kkkk.
...kk...
........
...kk...
...kk..."""
EX = """
rrrr
rrrr
rrrr
rrrr
.rr.
.rr.
....
.rr.
.rr."""
DROP = """
....bb....
....bb....
...bbbb...
...bbbb...
..bbbbbb..
.bwwbbbbb.
.bwbbbbbb.
bbwbbbbbbB
bbbbbbbbbB
.bbbbbbBB.
..bBBBBB.."""
VEIN = """
..rr.rr..
..rr.rr..
rrrr.rrrr
rrr...rrr
.........
rrr...rrr
rrrr.rrrr
..rr.rr..
..rr.rr.."""
VEIN_S = """
.r.r.
rr.rr
.....
rr.rr
.r.r."""
EYES = """
tt...........tt
ttttt.....ttttt
.twwtt...ttwwt.
..ttwT...Twtt..
....T.....T...."""
EYES_W = """
tt...........tt
tttt.......tttt
.twwttt.tttwwt.
.ttwwwT.Twwwtt.
..tttT...Tttt.."""
SHUT = """
...............
...............
.ttt.......ttt.
...ttT...Ttt...
..............."""
STAR = """
....y....
....y....
...yyy...
..yywyy..
yyywwwyyy
..yywyy..
...yyo...
....o....
....o...."""
STAR_S = """
..y..
..y..
yywyy
..y..
..y.."""
TINY = """
.y.
ywy
.y."""
HEART = """
.pp...pp.
pppp.pppp
pwwpppppp
pwppppppP
ppppppppP
.pppppPP.
..pppPP..
...pPP...
....P...."""
HEART_S = """
.pp.pp.
pwppppp
pppppPP
.pppPP.
..pPP..
...P..."""
Z = """
kkkkkk
kkkkkk
...kk.
..kk..
.kk...
kkkkkk
kkkkkk"""
ZS = """
kkkk
..k.
.k..
kkkk"""

def one(*parts, dark=False):
    im = bubble(dark)
    for p in parts: put(im, *p)
    return im

def dots(n): return one(*[('kkkk\nkkkk\nkkkk\nkkkk', 4 + 6 * i, 8) for i in range(n)])

# name: (loop frames, seconds a frame). The first frame already shows the meaning.
SET = {
    'question': ([one((Q, 8, 4)), one((Q, 8, 5))], .35),
    'surprise': ([one((EX, 10, 5)), one((EX, 10, 4)), one((EX, 10, 5)), one((EX, 10, 5))], .12),
    'glare':    ([one((SHUT, 4, 8), dark=True), one((EYES, 4, 8), dark=True), one((EYES_W, 4, 8), dark=True), one((EYES_W, 5, 8), dark=True), one((EYES_W, 4, 8), dark=True), one((EYES_W, 3, 8), dark=True)], .11),
    'sweat':    ([one((DROP, 7, 4)), one((DROP, 7, 5)), one((DROP, 7, 6)), one((DROP, 7, 5))], .22),
    'dots':     ([dots(1), dots(2), dots(3), dots(3)], .35),
    'annoyed':  ([one((VEIN, 8, 5)), one((VEIN_S, 10, 7))], .3),
    'happy':    ([one((STAR, 7, 5), (TINY, 17, 4)), one((STAR_S, 9, 7), (TINY, 4, 12)), one((STAR, 7, 5), (TINY, 3, 4)), one((STAR_S, 9, 7), (TINY, 16, 12))], .22),
    'heart':    ([one((HEART_S, 8, 7)), one((HEART, 7, 5)), one((HEART_S, 8, 7)), one((HEART, 7, 5)), one((HEART_S, 8, 7)), one((HEART_S, 8, 7))], .16),
    'sleep':    ([one((ZS, 5, 11)), one((ZS, 5, 11), (Z, 11, 5)), one((ZS, 5, 10), (Z, 12, 4))], .45),
}

def at(name, t, stays=2.2):
    """The picture after t seconds, or None."""
    dark = name == 'glare'
    if t < 0: return None
    if t < .06: return bubble(dark, 1)
    if t < .12: return bubble(dark, 2)
    frames, sec = SET[name]
    if t < stays:
        i = int((t - .12) / sec)
        if name == 'glare' and i >= 2: i = 2 + (i - 2) % 4 if i < 8 else 2   # opens once, trembles, then stares
        return frames[i % len(frames)]
    return bubble(dark, 2) if t < stays + .06 else None

def font(s): return ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', s)

def paste(pic, em, x, y, k):
    if em is not None: e = em.resize((N * k, N * k), 0); pic.paste(e, (x, y), e)

def save(frames, path):
    frames = [f.convert('RGB').quantize(128, dither=0) for f in frames]
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=60, loop=0)

if __name__ == '__main__':
    for name, (frames, _) in SET.items():
        all_ = [bubble(name == 'glare', 1), bubble(name == 'glare', 2)] + frames
        strip = Image.new('RGBA', (N * len(all_), N))
        for i, f in enumerate(all_): strip.paste(f, (i * N, 0))
        strip.save(HERE + f'final/{name}.png')
    SAY = dict(question='confused', surprise='startled', glare='scary eyes', sweat='awkward', dots='silence', annoyed='annoyed', happy='delighted', heart='touched', sleep='sleepy')
    out = []
    for n in range(50):
        pic = Image.new('RGB', (1200, 470), (86, 92, 70)); d = ImageDraw.Draw(pic)
        for i, name in enumerate(SET):
            x, y = i % 5 * 240, 10 + i // 5 * 230
            paste(pic, at(name, n * .06 - .1, 2.6), x + 30, y, 7)
            d.text((x + 114, y + 176), f'{i + 1}. {name}: {SAY[name]}', font=font(18), fill=(250, 244, 232), anchor='ma')
        out.append(pic)
    save(out, HERE + '1_Bubble_Set.gif')
    # In the game's own picture: one art pixel is 3 on the screen. Heads measured in this screenshot.
    shot = Image.open('Tools/Redesign/Rank_Unconfirmed/3_Glare_Talk.png').convert('RGB')
    out = []
    for n in range(85):
        t = n * .06; pic = shot.copy()
        paste(pic, at('glare', t - .5, 3.9), 884 - 36, 240 - 66, 3)
        paste(pic, at('sweat', t - 2.3, 2.2), 752 - 36, 338 - 66, 3)
        out.append(pic.crop((480, 90, 1280, 590)))
    save(out, HERE + '2_Glare_In_Game.gif')
    out[62].save(HERE + '2_still.png'); 
    w = Image.new('RGB', (N * 6 * 6, N * 6 * 8), (86, 92, 70))
    for r, name in enumerate(SET):
        for c, f in enumerate(SET[name][0]): paste(w, f, c * N * 6, r * N * 6, 6)
    w.save(HERE + '2_frames.png')
