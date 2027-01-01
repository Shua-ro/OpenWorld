"""The hero's 16 wide faces DRAWN WHOLE in Flow: saves the screen reads as source/Whole_<name>.png, makes Whole_Faces.png (approved close-up beside each) and Whole_In_The_Box.png. py -3.14 -B Tools/Redesign/Hero_Cape/whole.py [folder with the screen reads]"""
import os,sys,glob
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); F=os.path.join(H,"..","Hero_Portraits","final_B")
NAMES="resolute sorrow stunned proud frozen_smile wonder awkward serious deadpan half_smile uneasy tired puzzled shocked confused scared".split()
READS=dict(resolute="xx27ci",sorrow="408esn",stunned="pbph08",proud="mnedat",frozen_smile="ija2b6",awkward="0su3uu",serious="v3exmj",deadpan="q2ybh7",half_smile="po4zkq",uneasy="s5ql43",tired="i434vw",puzzled="56n0xm",shocked="m4pwkx",confused="z2gvnz",scared="ppkg0m")
path=lambda n:os.path.join(H,"source",f"Whole_{n}.png")
if __name__=="__main__" and len(sys.argv)>1:
    for n,k in READS.items(): Image.open(glob.glob(os.path.join(sys.argv[1],f"*-{k}.jpg"))[0]).convert("RGB").crop((16,145,622,751)).save(path(n))
def clear(t,back=None):
    """Takes the green away; what is left keeps its colour."""
    t=t.convert("RGBA"); p=t.load()
    for y in range(t.height):
        for x in range(t.width):
            c=p[x,y]
            if c[1]>max(c[0],c[2])+30: p[x,y]=(0,0,0,0)
    return t
def on(t,size,back=(47,73,123)):
    g=Image.new("RGBA",(size,size),back+(255,)); g.alpha_composite(clear(t).resize((size,size),Image.BOX)); return g.convert("RGB")
if __name__=="__main__":
    W,C=300,150; S=Image.new("RGB",(4*(W+C+14),4*(W+24)),(20,18,24)); d=ImageDraw.Draw(S)
    for i,n in enumerate(NAMES):
        x,y=i%4*(W+C+14),i//4*(W+24); S.paste(on(Image.open(path(n)),W),(x,y))
        g=Image.new("RGBA",(96,96),(47,73,123,255)); g.alpha_composite(Image.open(os.path.join(F,f"Swordsman_{n}.png")).convert("RGBA")); S.paste(g.resize((C,C),0).convert("RGB"),(x+W+2,y)); d.text((x+W+6,y+C+6),n+"\n(today, above)",(230,230,230))
    S.save(os.path.join(H,"Whole_Faces.png"))
    os.chdir(os.path.join(H,"..","..","..")); src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
    bg=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGBA").crop((0,1090,1920,2120)); rows=[]
    for n in "resolute serious awkward".split():
        w=bg.copy(); box(w,"You",n,clear(Image.open(path(n))).resize((288,288),Image.BOX)); rows.append(w.convert("RGB").crop((0,705,1000,1030)))
    o=Image.new("RGB",(1000,325*len(rows)))
    for i,r in enumerate(rows): o.paste(r,(0,325*i))
    o.save(os.path.join(H,"Whole_In_The_Box.png"))
    # how far each body differs from the first of its direction (0 = same), below the chin
    for lead,group in (("resolute",NAMES[:5]),("wonder",NAMES[5:7]),("serious",NAMES[7:])):
        a=Image.open(path(lead)).convert("RGB").crop((0,400,606,606)).tobytes()
        for n in group: b=Image.open(path(n)).convert("RGB").crop((0,400,606,606)).tobytes(); print(n,round(sum(abs(i-j) for i,j in zip(a,b))/len(a),2),end="; ")
