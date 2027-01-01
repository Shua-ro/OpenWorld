"""Turns the hero's 16 APPROVED close-up faces wide: face pixels unchanged, top of the hair, cloak and steel from a drawing that faces the same way (turned right, front, turned left). Saves cut/approved/ and Approved_Wide.png. py -3.14 -B Tools/Redesign/Hero_Cape/approved_wide.py"""
import os
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); F=os.path.join(H,"..","Hero_Portraits","final_B")
NAMES="serious deadpan half_smile resolute puzzled wonder uneasy sorrow shocked awkward tired stunned confused scared proud frozen_smile".split()
OY=11  # the face's top row; its eyes and chin fall on those of the drawing
FRONT_FACES="resolute sorrow stunned proud frozen_smile".split(); LEFT_FACES="wonder awkward".split()
# per direction: picture, screen pixel where it starts, drawn pixels to shift, left edge of the face, columns with steel
ANGLES={"right":("Wide_serious_deadpan",0,6,33,(36,68)),"front":("Body_front_left",0,5,27,(26,66)),"left":("Body_front_left",303,1,15,(15,51))}
way=lambda n:"front" if n in FRONT_FACES else "left" if n in LEFT_FACES else "right"
HAIR=[(30,37,50),(39,45,64),(53,64,83),(85,102,123)]; HOOD=[(97,96,101),(56,59,67),(136,136,138)]
CLOAK=[(24,26,36),(34,42,74),(47,59,96),(65,82,129)]; STEEL=[(24,26,36),(42,43,51),(74,78,88),(116,121,132),(169,173,179)]
near=lambda c,row:min(row,key=lambda t:sum((a-b)**2 for a,b in zip(c,t)))
src=open(os.path.join(H,"preview.py"),encoding="utf8").read(); exec(src[src.index("green=lambda"):src.index("def parts")])
def setup(a):
    """Makes one direction current: its drawing w, where the face goes, the body without the head."""
    global w,OX,CH,SX,BODY,FRONT
    name,ox,dx,OX,SX=ANGLES[a]; q=cut(name,340/99,ox,0); q=q.crop((0,q.height-96,90,q.height)); z=q.load()
    if a!="left":
        for x in range(87 if a=="front" else 86,90):
            for y in range(96): z[x,y]=(0,0,0,0)
    else:
        for x in range(6):
            for y in range(96): z[x,y]=(0,0,0,0)
    t=Image.new("RGBA",(96,96)); t.paste(q,(dx,0)); w=t.load(); CH={"right":61,"front":51,"left":38}[a]; BODY,FRONT=body()
blue=lambda c:c[3] and c[2]>c[0]+14 and c[2]>c[1]+8
def body():
    """Cloak and steel without the head; where his neck was, the dark inside of the cloak."""
    o=Image.new("RGBA",(96,96)); q=o.load(); front=set()
    for y in range(43,96):
        xs=[x for x in range(96) if w[x,y][3]]
        for x in xs:
            c=w[x,y]; e=min(x-xs[0],xs[-1]-x)
            if y<62 and c[0]>c[2]+8 or y<50 and not blue(c) and CH-23<x<CH+19: q[x,y]=CLOAK[0]+(255,) if y>46 and CH-19<x<CH+13 else (0,0,0,0); continue
            steel=y>74 and SX[0]<x<SX[1] and c[2]-c[0]<30; q[x,y]=(CLOAK[0] if e==0 else near(c[:3],STEEL if steel else CLOAK))+(255,)
            if blue(c): front.add((x,y))
    return o,front
def head(f):
    """The face without the hoodie: below the ears only skin and what it encloses stays."""
    p=f.load(); skin=lambda c:c[3] and c[:3] not in HAIR and c[:3] not in HOOD
    hood={(x,y) for x in range(48) for y in range(24,48) if p[x,y][3] and p[x,y][:3] in HOOD}
    todo=list(hood)
    while todo:  # the dark folds that touch the hoodie, never above its top edge
        x,y=todo.pop()
        for i,j in((1,0),(-1,0),(0,1),(0,-1)):
            k=(x+i,y+j)
            if k not in hood and 0<=k[0]<48 and 28<=k[1]<48 and p[k][3] and p[k][:3] in HAIR and any((k[0]+a,b) in hood for a in range(-5,6) for b in range(k[1]-4,k[1]+1)): hood.add(k); todo.append(k)
    for k in hood: p[k]=(0,0,0,0)
    if p[20,38][:3]==(201,218,228):  # scared: two scraps of the hood beside the ear
        for y in range(29,48):
            for x in range(9):
                if p[x,y][:3] in HAIR or x<7: p[x,y]=(0,0,0,0)
    return f
def trim(f):
    """Straight cut edges of the hair get the uneven edge of the drawing's own hair."""
    p=f.load()
    L=[min((x for x in range(96) if w[x,y+OY][3]),default=40) for y in range(32)]; R=[max((x for x in range(96) if w[x,y+OY][3]),default=70) for y in range(32)]
    for side,prof in((0,[v-min(L) for v in L]),(1,[max(R)-v for v in R])):
        col=47*side; run=[y for y in range(30) if p[col,y][3] and p[col,y][:3] in HAIR]
        if len(run)<12: continue
        for y in run:
            n=min(prof[y],6)
            for i in range(n): p[abs(col-i),y]=(0,0,0,0)
            k=(abs(col-n),y)
            if p[k][:3] in HAIR: p[k]=HAIR[0]+(255,)
    return f
def crown(t):
    q=t.load()
    for y in range(OY+6):
        xs=[x for x in range(96) if w[x,y][3]]
        for x in xs:
            if y<OY or not q[x,y][3] and OX<=x<OX+48:
                q[x,y]=(HAIR[0] if x in(xs[0],xs[-1]) or not w[x,y-1][3] else near(w[x,y][:3],HAIR))+(255,)
def make(n):
    setup(way(n)); f=trim(head(Image.open(os.path.join(F,f"Swordsman_{n}.png")).convert("RGBA").resize((48,48),0))); t=BODY.copy(); crown(t); t.alpha_composite(f,(OX,OY)); q=t.load(); b=BODY.load()
    for x,y in FRONT:
        if y>=OY+44: q[x,y]=CLOAK[1]+(255,) if y==OY+44 and q[x,y-1][3] and q[x,y-1][0]>q[x,y-1][2] else b[x,y]
    for _ in range(4):  # loose hair pixels sticking out sideways
        for y in range(OY-2,OY+30):
            for x in range(1,95):
                if q[x,y][3] and q[x,y][:3] in HAIR and not q[x,y-1][3] and not q[x,y+1][3] and not(q[x-1,y][3] and q[x+1,y][3]): q[x,y]=(0,0,0,0)
    return t
if __name__=="__main__":
    os.makedirs(os.path.join(H,"cut","approved"),exist_ok=True); S=Image.new("RGB",(4*390,4*404),(20,18,24)); d=ImageDraw.Draw(S)
    for i,n in enumerate(NAMES):
        t=make(n); t.save(os.path.join(H,"cut","approved",n+".png")); a=Image.open(os.path.join(F,f"Swordsman_{n}.png")).convert("RGBA").resize((48,48),0)
        bad=sum(a.getpixel((x,y))!=t.getpixel((x+OX,y+OY)) for x in range(8,40) for y in range(8,42) if a.getpixel((x,y))[3] and a.getpixel((x,y))[:3] not in HAIR+HOOD)
        g=Image.new("RGBA",(96,96),(47,73,123,255)); g.alpha_composite(t); S.paste(g.resize((384,384),0).convert("RGB"),(i%4*390,i//4*404)); d.text((i%4*390+4,i//4*404+388),n,(230,230,230)); print(n,"changed face pixels:",bad,end="; ")
    S.save(os.path.join(H,"Approved_Wide.png"))
    os.chdir(os.path.join(H,"..","..","..")); src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
    get=lambda a:Image.open(os.path.join(H,a)).convert("RGBA"); scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
    rows=[(get(f"cut/approved/{n}.png"),"You",l) for n,l in(("half_smile","Half smile: turned to the right."),("resolute","Resolute: to the front."),("awkward","Awkward: turned to the left."),("proud","Proud: to the front."))]
    o=Image.new("RGB",(1000,len(rows)*330),(20,18,24))
    for i,(f,who,l) in enumerate(rows):
        w2=Image.new("RGB",(1920,1080)); w2.paste(scene,(0,0)); w2=box(w2,who,l,f.resize((288,288),0)); o.paste(w2.crop((0,705,1000,1030)),(0,i*330))
    o.save(os.path.join(H,"Approved_In_The_Box.png"))
