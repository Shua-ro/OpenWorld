from PIL import Image,ImageDraw,ImageFont
import hrig
P='C:/Users/Shua/Projects/OpenWorld/Assets/_Project/'
f=ImageFont.truetype(P+'Fonts/Pixel/monogram.ttf',48)
el=Image.open('elda2/Elda.png');SH=(40,30,50,90)
S=Image.new('RGBA',(48,48))
for y in range(41,47):
    for x in range(48):
        if ((x+.5-24)/10)**2+((y+.5-44)/2.5)**2<1: S.putpixel((x,y),SH)
def fr(i,k,walk=True,flip=False):
    a=S.copy();h=(hrig.WALK if walk else hrig.IDLE)[i][k]
    a.alpha_composite(h.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if flip else h);return a
bg0=Image.open('play3/S1/world1.png').convert('RGBA').crop((560,460,1190,1080)).crop((0,20,630,330))
import sys
# hide the old hero with a clean strip of the same road
bg0.paste(bg0.crop((275,170,460,285)),(275,30))
def board(t):
    B=Image.new('RGBA',(1300,900),(44,46,58,255));d=ImageDraw.Draw(B);d.fontmode='1'
    B.paste((130,150,74),(0,50,1300,500))
    for n,(i,fl,name) in enumerate(((0,0,'Down'),(1,0,'Right'),(1,1,'Left'),(2,0,'Up'))):
        d.text((130+n*260,2),name,font=f,fill=(255,214,84),anchor='ma');B.alpha_composite(fr(i,t%6,True,fl).crop((8,0,40,48)).resize((288,432),0),(-14+n*260,60))
    idle=[0]*8+[1]*8+[0]*6+[2]*2;d.text((1170,2),'Standing',font=f,fill=(255,214,84),anchor='ma')
    B.alpha_composite(fr(0,idle[t%24],False).crop((8,0,40,48)).resize((288,432),0),(1026,60))
    d.text((20,500),'In the game, at game size',font=f,fill=(255,214,84));bg=bg0.copy()
    bg.alpha_composite(el.crop((0,0,48,48)).resize((96,96),0),(480,60))
    x=t*22 if t<24 else (47-t)*22;x=int(x)
    bg.alpha_composite(fr(1,t%6,True,t>=24).resize((96,96),0),(x-20,150));B.paste(bg,(20,550))
    a=min(max(0,x-60),427);z=bg.crop((a,143,a+203,246)).resize((609,309),0);B.paste(z,(670,550));return B.convert('RGB')
F=[board(t) for t in range(48)];F[2].save('hero2/board.png')
pal=F[2].quantize(256,dither=0);g=[x.quantize(palette=pal,dither=0) for x in F];g[0].save('hero2/hero_walk.gif',save_all=True,append_images=g[1:],duration=70,loop=0)
