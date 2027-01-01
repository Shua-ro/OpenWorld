"""Card 80: the pictures the elites need. Run: python art.py   (needs Pillow). Writes cut/Bubble_1..4.png (3 pictures side by side: whole, cracked, nearly broken)
and cut/Light_1..4.png (pools of light in steps). White: the game gives them the colour. Also prints every enemy's body for EnemyData."""
import os, random
from PIL import Image, ImageDraw
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', '..', 'Assets', '_Project', 'Art', 'Enemy'); C = os.path.join(H, 'cut'); os.makedirs(C, exist_ok=True)
SIZES = [(24, 24), (40, 34), (54, 62), (92, 104)]
def bubble(w, h, cracks):
    o = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(o); b = (0, 0, w - 1, h - 1)
    d.ellipse(b, (255, 255, 255, 34), (255, 255, 255, 235)); d.arc((3, 3, w - 4, h - 4), 195, 250, (255, 255, 255, 235))
    random.seed(w)
    for i in range(cracks):                                     # a crooked line from the edge inwards
        x, y = (w * .5 + w * .49 * (1, -.75, .2, -.3)[i % 4], h * .5 + h * .4 * (.1, .4, -.95, .95)[i % 4]); tx, ty = w / 2, h / 2
        for _ in range(max(3, min(w, h) // 9)):
            nx, ny = x + (tx - x) * .22 + random.uniform(-2, 2), y + (ty - y) * .22 + random.uniform(-2, 2); d.line((x, y, nx, ny), (255, 255, 255, 235)); x, y = nx, ny
    inside = Image.new('L', (w, h)); ImageDraw.Draw(inside).ellipse(b, 255); o.putalpha(Image.composite(o.split()[3], Image.new('L', (w, h)), inside)); return o
for n, (w, h) in enumerate(SIZES, 1):
    s = Image.new('RGBA', (w * 3, h))
    for i, c in enumerate((0, 2, 4)): s.paste(bubble(w, h, c), (i * w, 0))
    s.save(os.path.join(C, f'Bubble_{n}.png'))
for n, (w, h) in enumerate([(40, 22), (64, 36), (88, 48), (136, 74)], 1):
    L = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(L)
    for i in range(6, 0, -1): d.ellipse((w / 2 - w / 2 * i / 6, h / 2 - h / 2 * i / 6, w / 2 - 1 + w / 2 * i / 6, h / 2 - 1 + h / 2 * i / 6), (255, 255, 255, int(255 * (7 - i) / 6)))
    L.save(os.path.join(C, f'Light_{n}.png'))
def body(name, f, cell, scale=1):
    s = Image.open(os.path.join(R, f)).convert('RGBA').crop((0, 0, cell, cell)); b = s.split()[3].point(lambda a: 255 if a > 200 else 0).getbbox()
    print(f'{name:18} size {(b[2]-b[0])*scale/32:.2f} x {(b[3]-b[1])*scale/32:.2f}  middle {((b[0]+b[2])/2-cell/2)*scale/32:+.2f} {(cell/2-(b[1]+b[3])/2)*scale/32:+.2f}  pixels {b[2]-b[0]} x {b[3]-b[1]}')
body('slime small', 'Slime/Slime_Small_Blue.png', 32); body('slime medium', 'Slime/Slime_Medium_Blue.png', 32); body('slime medium x1.6', 'Slime/Slime_Medium_Blue.png', 32, 1.6)
for n, c in (('Warrior', 96), ('Archer', 96), ('Mage', 96), ('Giant', 144)): body('skeleton ' + n.lower(), f'Skeleton/Skeleton_{n}.png', c)
