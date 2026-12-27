import os
from PIL import Image,ImageDraw,ImageFont
H=os.path.dirname(os.path.abspath(__file__));P=H+'/../../../';A=P+'Assets/_Project/Art/Npc/Elda/'
ex=Image.open(A+'Elda_Expressions.png');hi=Image.open(A+'Elda_Hidden.png').convert('RGBA');base=Image.open(A+'Elda.png').convert('RGBA');S=Image.open(H+'/Elda_Faces.png')
O=['smile','happy','cold','shocked','sad','shy','upset','shadow','tears']
G=[('smile','Smile',[1,10]),('happy','Happy, eyes closed',[2]),('cold','Cold',[3,5,6,8]),('shocked','Shocked',[4]),('sad','Sad',[7,11]),('shy','Shy',[9]),('upset','Upset',[12]),('shadow','Eyes in shadow',[13,14]),('tears','Tears',[15]),('back','From behind (has already)',[16])]
floor=Image.open(H+'/../Boss_Room/door/ingame/2_door_half.png').convert('RGBA').crop((960,850,1152,946))
def por(n):
    i=n-1;c=ex.crop((i%6*500,i//6*500,i%6*500+500,i//6*500+500)) if n<13 else hi.crop(((n-13)*500,0,(n-13)*500+500,500))
    b=Image.new('RGBA',(420,420),(58,58,86,255));b.alpha_composite(c.crop((40,20,460,440)));return b.resize((130,130),1)
def chib(k):
    if k=='back': c=base.crop((0,96,48,144));return [c]
    i=O.index(k);x,y=i%3*144,i//3*96;return [S.crop((x,y,x+48,y+48)),S.crop((x,y+48,x+48,y+96))]
f=ImageFont.truetype('arialbd.ttf',30);g=ImageFont.truetype('arial.ttf',24)
R=212;W=Image.new('RGBA',(1200,R*10+60),(30,31,38,255));d=ImageDraw.Draw(W)
for x,t in ((20,'Her portraits'),(590,'Small Elda, enlarged'),(985,'Real size')):d.text((x,14),t,font=g,fill=(170,175,185))
for r,(k,t,ns) in enumerate(G):
    y=56+r*R;d.line((0,y,1200,y),fill=(60,62,72),width=2);d.text((20,y+8),t,font=f,fill='white')
    for j,n in enumerate(ns):W.paste(por(n),(20+j*138,y+52))
    fl=floor.copy()
    for j,c in enumerate(chib(k)):
        W.alpha_composite(c.crop((8,0,40,28)).resize((224,196),0) if 0 else c.crop((9,0,39,28)).resize((180,168),0),(585+j*190,y+30));fl.alpha_composite(c.resize((96,96),0),(j*96,0))
    W.paste(fl,(985,y+70))
W.convert('RGB').save(H+'/Faces_Preview.png')
