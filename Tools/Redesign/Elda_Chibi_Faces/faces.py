"""Elda's small faces: only face pixels of Assets/.../Elda.png change (front and side; idle, breathe, blink). Colours are her own.
python Tools/Redesign/Elda_Chibi_Faces/faces.py -> Elda_Faces.png, one block of 144x96 per face: like the first two rows of Elda.png."""
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__));P=os.path.join(H,'..','..','..','')
SRC=Image.open(P+'Assets/_Project/Art/Npc/Elda/Elda.png').convert('RGBA')
C=dict(o='fddbb4',n='f1ae8d',D='36201e',I='2c7477',X='4fc5bd',W='f7f4e7',T='c4bdbd',B='d86677',M='bf5365',K='612736',R='f8acaa',H='e8798a',V='8a4442')
# (y, x, letters); '.' leaves the pixel. Front eyes are x 18-21 and 26-29, side eye x 25-28.
FCLR=[(15,20,'oooooooo'),(16,19,'oooooooooo'),(17,18,'noooooooooon'),(18,18,'noooooooooon'),(19,18,'noooooooooon')]
SCLR=[(15,25,'nnooo'),(16,25,'noooo'),(17,24,'nooooo'),(18,24,'oooooo'),(19,24,'oooooo')]
FEYE=[(16,19,'DDDooooDDD'),(17,18,'DTIIooooIITD'),(18,18,'DWIIooooIIWD'),(19,18,'nWXXooooXXWn')]
SEYE=[(16,26,'DDD'),(17,25,'DTI'),(18,25,'DWI'),(19,26,'WX')]
FBL=[(18,18,'DDDDooooDDDD')];SBL=[(18,25,'DDDD')]
fsmile=[(20,22,'MooM'),(21,23,'MM')];ssmile=[(20,27,'M'),(21,28,'MM')]
fdark=[(12,21,'DDDDDD'),(13,21,'DDDDDD'),(14,20,'DDDDDDDD'),(15,20,'DDDDDDDD'),(16,19,'DDDDDDDDDD'),(17,18,'KKKKKKKKKKKK'),(18,18,'VVVVVVVVVVVV'),(19,18,'nnnnnnnnnnnn'),(20,19,'oooooooooo')]
sdark=[(12,28,'DD'),(13,27,'DDD'),(14,26,'DDDD'),(15,25,'DDDDD'),(16,25,'DDDDD'),(17,24,'KKKKKK'),(18,24,'VVVVVV'),(19,24,'nnnnnn'),(20,25,'ooooo')]
fsadb=[(14,20,'oMMooMMo'),(15,20,'MooooooM')];ssadb=[(14,26,'oMM'),(15,26,'M')]
# name: front eyes, front rest, side eyes, side rest, blinks
F={
 'smile':(FEYE,fsmile,SEYE,ssmile,1),
 'happy':([(17,19,'DDooooooDD'),(18,18,'DooDooooDooD')],fsmile+[(20,18,'nRR'),(20,27,'RRn')],[(17,26,'DD'),(18,25,'DooD')],ssmile,0),
 'cold':([(17,18,'DDDDooooDDDD'),(18,19,'WIIooooIIW'),(19,19,'TXXooooXXT')],[(14,20,'MooooooM'),(15,21,'MMooMM'),(20,19,'oo'),(20,27,'oo'),(21,23,'MM')],
         [(17,25,'DDDD'),(18,26,'WI'),(19,26,'TX')],[(14,26,'Moo'),(15,27,'MM'),(20,25,'oo'),(21,28,'M')],1),
 'shocked':([(15,19,'nDDooooDDn'),(16,18,'nWWWooooWWWn'),(17,18,'DWIWooooWIWD'),(18,18,'DWIWooooWIWD'),(19,18,'nWWWooooWWWn')],[(20,19,'oo'),(20,27,'oo'),(20,23,'KK'),(21,23,'KK'),(22,23,'MM')],
         [(15,26,'DD'),(16,25,'nWWW'),(17,25,'DWIW'),(18,25,'DWIW'),(19,25,'oWWW')],[(20,25,'oo'),(20,28,'K'),(21,28,'K')],1),
 'sad':([(16,20,'DDooooDD'),(17,18,'DDIIooooIIDD'),(18,19,'WIIooooIIW'),(19,19,'WXXooooXXW')],fsadb+[(20,19,'oo'),(20,27,'oo'),(20,23,'MM'),(21,22,'MooM')],
        [(16,27,'DD'),(17,25,'DDI'),(18,26,'WI'),(19,26,'WX')],ssadb+[(20,25,'oo'),(20,28,'M'),(21,27,'M')],1),
 'shy':([(16,19,'DDDooooDDD'),(17,18,'DIITooooIITD'),(18,18,'DIIWooooIIWD'),(19,18,'nXXWooooXXWn')],[(20,18,'HHHooooooHHH'),(21,19,'HHooMMooHH')],
        [(16,26,'DDD'),(17,25,'DIT'),(18,25,'DIW'),(19,26,'XW')],[(20,25,'HHH'),(21,25,'HH'),(21,28,'M')],1),
 'upset':(FEYE,fsadb+[(21,23,'KK'),(22,23,'MM')],SEYE,ssadb+[(21,28,'K'),(22,28,'M')],1),
 'shadow':(fdark,[(21,23,'MM')],sdark,[(21,28,'M')],0),
 'tears':(fdark,[(21,23,'KK'),(19,20,'W'),(20,20,'W'),(21,20,'W'),(19,27,'W'),(20,27,'W'),(21,27,'W')],sdark,[(21,28,'K'),(19,26,'W'),(20,26,'W'),(21,26,'W')],0),
}
def put(im,ox,oy,ops):
    for y,x,s in ops:
        for i,ch in enumerate(s):
            if ch!='.': im.putpixel((ox+x+i,oy+y),tuple(bytes.fromhex(C[ch]))+(255,))
def block(name):
    b=SRC.crop((0,0,144,96));fe,fr,se,sr,bl=F[name]
    for col in range(3):
        blink=col==2 and bl
        put(b,col*48,col%2,FCLR+(FBL if blink else fe)+fr);put(b,col*48,48+col%2,SCLR+(SBL if blink else se)+sr)
    return b
if __name__=='__main__':
    S=Image.new('RGBA',(144*3,96*3));ref=SRC.crop((0,0,144,96));own={p for _,p in SRC.getcolors(9999)}
    for i,n in enumerate(F):
        b=block(n);S.paste(b,(i%3*144,i//3*96));out=0
        for y in range(96):
            for x in range(144):
                if b.getpixel((x,y))!=ref.getpixel((x,y)):
                    fy=y%48-(x//48)%2
                    if not(12<=fy<=22 and 18<=x%48<=29): out+=1
        print(n,'outside face',out,'shape same',b.getchannel('A').tobytes()==ref.getchannel('A').tobytes(),'new colours',len({p for _,p in b.getcolors(9999)}-own))
    S.save(H+'/Elda_Faces.png')
