from PIL import Image,ImageDraw,ImageFont
import cut3
R='C:/Users/Shua/Projects/OpenWorld/Tools/Redesign/';I='C:/Users/Shua/Downloads/Pixel_art_expression_sheet_man_1dd13c33.jpg'
im=Image.open(I).convert('RGB');im.save(R+'Swordsman_Expressions.png');sx,sy=im.width/480,im.height/270;print(im.size)
G=Image.new('RGBA',(480,270))
for y in range(270):
    for x in range(480):
        c=[im.getpixel((min(im.width-1,int((x+a)*sx)),min(im.height-1,int((y+b)*sy)))) for a in(.35,.5,.65) for b in(.35,.5,.65)]
        r,g,b=(sorted(v[i] for v in c)[4] for i in range(3))
        if g-max(r,b)>60: continue
        G.putpixel((x,y),(r,min(g,max(r,b)+6) if g-max(r,b)>10 else g,b,255))
for y in range(270):
    for x in range(480):
        r,g,b,a=G.getpixel((x,y))
        if a and g>max(r,b): G.putpixel((x,y),(r,max(r,b),b,255))
cut3.snap(G,22)
NAMES=['serious','shocked','confused','awkward_laugh','frozen_smile','resolute','soft_smile','afraid']
S=Image.new('RGBA',(384,192));F=[]
for i,n in enumerate(NAMES):
    c=G.crop((12+i%4*120,20+i//4*134,108+i%4*120,116+i//4*134));bb=c.getbbox();o=Image.new('RGBA',(96,96));o.paste(c,(3,0));c=o;F.append(c);S.paste(c,(i%4*96,i//4*96))
    print(n,bb,len(c.getcolors(9999)),'green',sum(1 for q in c.get_flattened_data() if q[3] and q[1]>max(q[0],q[2])+8))
def H(h): return tuple(int(h[j:j+2],16) for j in(0,2,4))+(255,)
n=0
for c in F:                                             # olive squares left on the jaw by the green background
    for y in range(96):
        for x in range(96):
            r,g,b,a_=c.getpixel((x,y))
            if a_ and g>=r-22 and b<min(r,g)-18: c.putpixel((x,y),H('61372b'));n+=1
print('jaw squares fixed',n)
c=F[1]                                                  # caught off guard: calmer eyes, mouth barely open
def row(y,x,cells):
    for k,h in enumerate(cells.split()):
        if h!='-': c.putpixel((x+k,y),H(h))
row(40,52,'b58975 a77864 a77864 a77864 a77864 a77864 b58975')
row(41,51,'604c47 212323 2f3543 2f3543 2f3543 2f3543 212323 413332 6c544f')
row(42,51,'2e2e30 8b8c90 b1a7a8 3a4450 212323 2f3543 b1a7a8 b1a7a8')
row(43,52,'cccbd1 ececed 3a4450 212323 535f6c ececed fcfcf8')
row(44,53,'ececed 535f6c 3a4450 6b6b6b ececed f9f1e7')
row(45,52,'c6967f b39c92 d8dade d8dade d8dade d2bfb5 c6967f')
row(46,52,'dfb18d c6967f a77864 a77864 a77864 c6967f dfb18d')
row(41,70,'a77864 c6967f c6967f c6967f a77864')
row(42,70,'413332 2e2e30 212323 212323 2e2e30 413332')
row(43,71,'b1a7a8 3a4450 212323 b1a7a8 cccbd1 c1c2c6')
row(44,70,'ececed 3a4450 212323 6b6b6b fcfcf8 c1c2c6')
row(45,70,'d2bfb5 535f6c 5d5d5f d8dade d2bfb5 c6967f')
row(46,70,'dfb18d a77864 a77864 a77864 c6967f')
row(47,70,'dfb18d dfb18d dfb18d dfb18d dfb18d')
row(58,60,'dfb18d dfb18d dfb18d dfb18d dfb18d dfb18d dfb18d dfb18d')
row(59,60,'dfb18d b58975 825343 754a39 754a39 825343 b77f68 c6967f')
row(60,60,'dfb18d dfb18d c19072 b77f68 b77f68 c19072 dfb18d dfb18d')
for i,q in enumerate(F): S.paste(q,(i%4*96,i//4*96))
import os;os.makedirs(R+'Swordsman_Game',exist_ok=True);S.save(R+'Swordsman_Game/Portraits.png')
src=open('dlg.py').read().split("a,b=big(),framed()")[0].split('F=ImageFont')
P='C:/Users/Shua/Projects/OpenWorld/Assets/_Project/';U=P+'Art/UI/LiteUI/'
exec('F_=None\nFONT=ImageFont'+src[1].replace('font=F,','font=FONT,').replace('font=F)','font=FONT)'),globals())
LN=["I'm listening.","...That wasn't there before.","And you expect me to buy that?","Not bad.","Are you done?","Move.","...Thanks.","I've had worse."]
B=Image.new('RGB',(1300,1330),(44,46,58))
for i,f in enumerate(F):
    W=Image.new('RGBA',(640,360),(104,120,60,255));nine(W,'Panel',16,248,608,96);nine(W,'Panel',20,234,108,108);ImageDraw.Draw(W).rectangle((26,240,121,335),fill=(126,136,160,255));W.alpha_composite(f,(26,240));d=ImageDraw.Draw(W);d.rectangle((26,240,121,335),outline=(38,38,50,255));d.fontmode='1'
    nine(W,'Panel_2',134,258,478,76);nine(W,'Title_Panel_1',134,236,104,24);d.text((186,239),'Hero',font=FONT,fill=CREAM,anchor='ma');d.text((146,270),LN[i],font=FONT,fill=INK)
    B.paste(W.crop((10,228,330,346)).convert('RGB').resize((640,236),0) if 0 else W.crop((10,228,325,346)).convert('RGB').resize((630,236),0) if 0 else W.crop((10,226,224,346) if 0 else (10,226,330,346)).convert('RGB').resize((640,240),0),(6+i%2*648,10+i//2*250))
B=B.crop((0,0,1300,1010));B.save('hero2/faces.png')
