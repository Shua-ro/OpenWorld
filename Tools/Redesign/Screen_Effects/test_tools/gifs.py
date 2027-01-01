"""Card 85: one film per choice from the test frames: cave above, road by day below. python gifs.py <frames folder> <key> <out.gif> <label>"""
import sys
from PIL import Image, ImageDraw, ImageFont
S, key, out, label = sys.argv[1:5]
f = ImageFont.truetype('arialbd.ttf', 22); F = []
n = 15 if key[0] == 'h' else {'l00': 3, 'l01': 36, 'l02': 44}[key]  # whole breaths, so it loops
for i in range(n):
    o = Image.new('RGB', (960, 1084), (20, 20, 24))
    for j, p in enumerate(('dun', 'day')):
        o.paste(Image.open(f'{S}/{p}_{key}/{i + 1:03}.png').convert('RGB').resize((960, 540), 0), (0, j * 544))
    d = ImageDraw.Draw(o); w = d.textlength(label, font=f); d.rectangle((270, 6, 290 + w, 38), fill=(20, 20, 24)); d.text((280, 9), label, font=f, fill='white')
    F.append(o)
pal = F[min(4, n - 1)].quantize(255, dither=0)
P = [x.quantize(palette=pal, dither=0) for x in F]
P[0].save(out, save_all=True, append_images=P[1:], duration=[50] * (n - 1) + [700 if key[0] == 'h' else 50], loop=0, optimize=False)
