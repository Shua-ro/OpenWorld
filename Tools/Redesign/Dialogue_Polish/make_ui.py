"""The pictures of the conversation box: the small bubble and a light arrow (the frame is Art/UI/Box). Run from the repo root."""
from PIL import Image, ImageDraw
OUT='Assets/_Project/Art/UI/Talk/'
D=(38,38,54,255); C=(245,236,226,255)
b=Image.new('RGBA',(17,13)); d=ImageDraw.Draw(b)
for r in((1,0,15,9),(0,1,16,8),(6,10,9,11),(7,12,8,12)): d.rectangle(r,D)
for r in((1,1,15,8),(7,9,8,10)): d.rectangle(r,C)
for x in(3,7,11): d.rectangle((x,4,x+1,5),D)
b.save(OUT+'Bubble.png')
c=Image.open('Assets/_Project/Art/UI/LiteUI/Arrow_Icon.png').convert('RGBA'); p=c.load()
for y in range(c.height):
    for x in range(c.width):
        if p[x,y][3]: p[x,y]=(226,206,166,255)
c.save(OUT+'Arrow_Light.png') # for thoughts, on the dark
