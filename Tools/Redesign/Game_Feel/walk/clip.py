"""The clips of card 88: the walk of today above, the new one below, in his real speed (3.8 tiles a second) and setup B's pixel size
(4 screen pixels for one). Street: a real screenshot of Ashford. Writes Soft.gif, Strong.gif, All_Three.gif.  python clip.py"""
import subprocess, sys, tempfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import imageio_ffmpeg
from walk import HERO, N, cell, DOWN, RIGHT, UP, here
TICKS, STEP, WIDE, HIGH, Z = 120, 4, 292, 72, 4      # 20 ms a tick, a new picture every 80 ms (the game: 78)
shot = Image.open(here.parents[1] / 'Ashford_South/game/inn_guild_day.png').convert('RGB')
street = Image.new('RGB', (WIDE, HIGH)); road = street.load()
for y in range(HIGH):
    for x in range(WIDE): road[x, y] = shot.getpixel((1016 + x * 3 + 1, 462 + y * 3 + 1))
F = ImageFont.truetype('arialbd.ttf', 26)
def load(k):
    b = Image.open(here / f'Body_Boots_{k}.png' if k else HERO / 'Body_Boots.png').convert('RGBA')
    s = Image.open(here / f'Sword2_{k}.png' if k else HERO / 'Sword2.png').convert('RGBA'); b.alpha_composite(s)
    return {r: [cell(b, r, 3 + i) for i in range(6)] for r in (DOWN, RIGHT, UP)}
NAMES = {None: 'TODAY', 'soft': 'NEW, SOFT', 'strong': 'NEW, STRONG'}
def tag(d, x, y, t): d.rectangle((x, y, x + d.textlength(t, font=F) + 20, y + 36), fill=(20, 20, 24)); d.text((x + 10, y + 3), t, font=F, fill='white')
def clip(name, kinds):
    art = {k: load(k) for k in kinds}; lane = HIGH * Z + 6; close = 300
    W, H = WIDE * Z, lane * len(kinds) + close * (1 if len(kinds) == 2 else 0)
    with tempfile.TemporaryDirectory() as t:
        for n in range(TICKS):
            pic = Image.new('RGB', (W, H), (20, 20, 24)); i = n // STEP % 6
            at = round(n * WIDE / TICKS)
            for l, k in enumerate(kinds):
                s = street.copy()
                for x in (at, at - WIDE, at + WIDE): s.paste(art[k][RIGHT][i], (x - 48, 62 - 74), art[k][RIGHT][i])
                pic.paste(s.resize((W, HIGH * Z), 0), (0, l * lane))
                d = ImageDraw.Draw(pic); tag(d, 10, l * lane + 10, NAMES[k])
            if len(kinds) == 2:
                for c, (r, k) in enumerate((r, k) for r in (RIGHT, DOWN, UP) for k in kinds):
                    g = Image.new('RGB', (32, 49), (112, 104, 88)); f = art[k][r][i]; g.paste(f, (-32, -30), f)
                    pic.paste(g.resize((192, 294), 0), (c * 195, lane * 2)); tag(ImageDraw.Draw(pic), c * 195, lane * 2, 'NEW' if k else 'TODAY')
            pic.save(f'{t}/{n:03}.png')
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-loglevel', 'error', '-framerate', '50', '-i', f'{t}/%03d.png', '-vf',
                        'split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle', str(here / f'{name}.gif')], check=True)
    print(name, (here / f'{name}.gif').stat().st_size // 1024, 'KB')
{'Soft': lambda: clip('Soft', (None, 'soft')), 'Strong': lambda: clip('Strong', (None, 'strong')), 'All_Three': lambda: clip('All_Three', (None, 'soft', 'strong'))}[sys.argv[1]]()
