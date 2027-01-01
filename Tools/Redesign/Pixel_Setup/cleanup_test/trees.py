"""Before/after sheet of the pixel cleanup test on two trees: usage py trees.py path/to/ppa.exe. Soft keeps all the tree's colours, strong asks for 5; both only use colours the tree already has."""
import sys,subprocess,tempfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
D=Path(__file__).parent; A=D.parents[3]/'Assets/_Project/Art'; T=Path(tempfile.mkdtemp())
BG=(92,88,84,255)
trees=[('Ashford tree',Image.open(A/'World/Ashford/Tree_Large.png').convert('RGBA')),
       ('Forest tree',Image.open(A/'Tiles/TopdownBasic/TX Plant.png').convert('RGBA').crop((0,0,144,160)))]
def clean(im,k,*extra):
    im.resize((im.width*8,im.height*8),Image.NEAREST).save(T/'in.png')
    subprocess.run([sys.argv[1],str(T/'in.png'),'-t','-o',str(T/'out.png'),*extra],check=True,capture_output=True)
    out=Image.open(T/'out.png').convert('RGBA')
    own=[c[:3] for _,c in im.getcolors(1<<16) if c[3]==255]
    out.putdata([(min(own,key=lambda o:sum((a-b)**2 for a,b in zip(o,p[:3])))+(255,)) if p[3]>127 else (0,0,0,0) for p in out.getdata()])
    return out
font=ImageFont.truetype('arial.ttf',24); rows=[]
for name,im in trees:
    got=[('Before',im),('After: soft',clean(im,8)),('After: strong',clean(im,8,'-c','5'))]
    got=[(n,i.crop(i.getbbox())) for n,i in got]
    for n,i in got: print(name,n,i.size,len(i.getcolors(1<<16)))
    W=max(i.width for _,i in got)*4+40; H=max(i.height for _,i in got)*4
    r=Image.new('RGBA',(W*3,H+50),BG); d=ImageDraw.Draw(r)
    for x,(n,i) in enumerate(got):
        d.text((x*W+12,8),f'{name}: {n}',font=font,fill='white')
        b=i.resize((i.width*4,i.height*4),Image.NEAREST); r.alpha_composite(b,(x*W+(W-b.width)//2,50+H-b.height))
    rows.append(r)
s=Image.new('RGBA',(max(r.width for r in rows),sum(r.height+20 for r in rows)),BG); y=0
for r in rows: s.alpha_composite(r,((s.width-r.width)//2,y)); y+=r.height+20
s.convert('RGB').save(D/'trees_before_after.png')
