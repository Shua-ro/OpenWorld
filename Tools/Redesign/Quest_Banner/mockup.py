# Quest completed banner mockup (card 62): python mockup.py. 1 pixel = 1 canvas unit (640x360), saved 3 times as big.
import os
from PIL import Image, ImageDraw, ImageFont
D=os.path.dirname(os.path.abspath(__file__))+'/'; R=D+'../../../'; A=R+'Assets/_Project/'
FP=A+'Fonts/Pixel/monogram.ttf'; BIG=ImageFont.truetype(FP,32); F=ImageFont.truetype(FP,16)
GOLD=(255,206,92); GOLDD=(184,128,52); CREAM=(245,236,226); DARK=(20,16,26)
coins=Image.open(A+'Art/UI/LiteUI/Coins.png').convert('RGBA')
def coin(i): c=coins.crop((i*10,0,i*10+10,coins.height)); return c.crop(c.getbbox())
def stone(g):
    s=Image.open(A+f'Art/Items/ManaStones/ManaStone_{g}.png').convert('RGBA'); s=s.crop((0,0,min(s.width,s.height),s.height)); s=s.crop(s.getbbox()); s.thumbnail((14,14),Image.NEAREST); return s

def banner(name,title,kind,rewards):
    im=Image.open(R+'Tools/Redesign/Quest_Log/HUD_Followed.png').convert('RGBA').resize((640,360),Image.NEAREST)
    # dark band that fades out to both sides
    band=Image.new('RGBA',im.size); d=ImageDraw.Draw(band)
    for x in range(640):
        k=min(1,max(0,(300-abs(x-320))/170))
        d.line((x,62,x,166),fill=DARK+(int(205*k),))
        for y in (62,166): d.point((x,y),fill=GOLDD+(int(255*k),))
    im=Image.alpha_composite(im,band); d=ImageDraw.Draw(im); d.fontmode='1'
    def centre(words,y,c,f):
        w=d.textlength(words,font=f); x=int(320-w/2)
        d.text((x+1,y+1),words,font=f,fill=DARK); d.text((x,y),words,font=f,fill=c); return int(w)
    def diamond(x,y,r,c):
        d.polygon([(x,y-r),(x+r,y),(x,y+r),(x-r,y)],fill=c,outline=DARK)
    diamond(320,62,8,GOLD); diamond(320,62,3,CREAM); diamond(306,62,3,GOLDD); diamond(334,62,3,GOLDD)
    centre(kind,70,GOLDD,F)
    w=centre(title,82,CREAM,BIG)
    for s in (-1,1):   # a rule and diamonds on each side of the title
        a=320+s*(w//2+12); b=a+s*46
        d.line((a,99,b,99),fill=GOLD); d.line((a,102,a+s*28,102),fill=GOLDD); diamond(a,99,4,GOLD); diamond(b,99,2,GOLD)
    d.line((250,113,390,113),fill=GOLDD); diamond(320,113,4,GOLD)
    centre('COMPLETED',118,GOLD,F)
    parts=[(i,t) for i,t in rewards]
    wid=[(i.width+3 if i else 0)+int(d.textlength(t,font=F)) for i,t in parts]
    x=320-(sum(wid)+16*(len(parts)-1))//2
    for (i,t),w in zip(parts,wid):
        if i: im.alpha_composite(i,(x,151-i.height//2)); 
        d.text((x+(i.width+3 if i else 0),143),t,font=F,fill=CREAM); x+=w+16
    im.convert('RGB').resize((1920,1080),Image.NEAREST).save(D+name)

banner('1_Old_Gulper.png','The One That Swallows','SUB QUEST',[(None,'200 EXP'),(coin(1),'1'),(stone('E'),'x1'),(None,'Elda +30')])
banner('2_Nine_Days_Late.png','Nine Days Late','MAIN QUEST',[(None,'100 EXP'),(coin(0),'50'),(stone('F'),'x3')])
