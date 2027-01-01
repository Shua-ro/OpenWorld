"""Before/after sheet of the pixel cleanup test on one dungeon gate frame: today on the 32 grid, then soft and strong from proper-pixel-art, all at one scale."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
D=Path(__file__).parent
BG=(92,88,84,255)                                   # plain stone grey, only for looking
def load(n):
    im=Image.open(D/n).convert('RGBA'); return im.crop(im.getbbox())
cols=[('Before (today, on the grid)',load('before_on_grid.png')),('After: soft',load('raw_soft.png')),('After: strong',load('raw_strong.png'))]
font=ImageFont.truetype('arial.ttf',24)
W=max(i.width for _,i in cols)+12; H=max(i.height for _,i in cols)+12
def row(s,title):
    out=Image.new('RGBA',(W*s*3,H*s+70),BG); d=ImageDraw.Draw(out)
    d.text((12,8),title,font=font,fill='white')
    for k,(name,im) in enumerate(cols):
        d.text((k*W*s+12,40),name,font=font,fill='white')
        b=im.resize((im.width*s,im.height*s),Image.NEAREST)
        out.alpha_composite(b,(k*W*s+(W*s-b.width)//2,70+(H-6)*s-b.height))
    return out
a=row(4,'Game size (1080p, setup B)'); b=row(8,'Twice as big, to see the pixels')
s=Image.new('RGBA',(b.width,a.height+b.height),BG); s.alpha_composite(a,((b.width-a.width)//2,0)); s.alpha_composite(b,(0,a.height))
s.convert('RGB').save(D/'before_after.png')
for n,i in cols: print(n,i.size)
