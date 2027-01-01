"""The bent tufts and flowers of card 88, from Decor.png: Decor_Sway.png has a column for each of Decor_00 to 15 and the rows
bent +1, +2, -1, -2 pixels. The top third of a plant moves the whole way, the middle half of it, the foot stays.  python sway.py [out]"""
import sys
from pathlib import Path
from PIL import Image
here = Path(__file__).parent; ART = here.parents[3] / 'Assets/_Project/Art/World/Map'
N = 32


def bend(tile, lean):
    box = tile.getbbox()
    out = Image.new('RGBA', (N, N))
    if not box: return out
    foot, tall = box[3] - 1, max(1, box[3] - 1 - box[1])
    for y in range(N):
        for x in range(N):
            p = tile.getpixel((x, y))
            if not p[3]: continue
            up = (foot - y) / tall
            k = 0 if up < .34 else lean if abs(lean) < 2 or up > .67 else lean // 2
            if 0 <= x + k < N: out.putpixel((x + k, y), p)
    return out


if __name__ == '__main__':
    decor = Image.open(ART / 'Decor.png').convert('RGBA')
    sheet = Image.new('RGBA', (16 * N, 4 * N))
    for i in range(16):
        tile = decor.crop((i % 8 * N, i // 8 * N, i % 8 * N + N, i // 8 * N + N))
        for row, lean in enumerate((1, 2, -1, -2)): sheet.paste(bend(tile, lean), (i * N, row * N))
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else ART / 'Resources/Decor_Sway.png'
    sheet.save(out); print(out)
