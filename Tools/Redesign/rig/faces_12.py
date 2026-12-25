"""Cuts the two sheets of 12 faces (6x2, cells of 448x756) like faces_elda.py: nothing is redrawn, shrunk or recoloured, only the green
goes, and only pixels next to the green are touched. py faces_12.py -> Assets."""
import os
from PIL import Image,ImageFilter
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','')
A=os.path.join(R,'..','..','Assets','_Project','Art','')
CW,CH=448,756
def key(r,g,b): return g-max(r,b)
def sheet(name,N,out):
    src=Image.open(R+name).convert('RGB');assert src.size==(CW*6,CH*2)
    cells=[src.crop((i%6*CW,i//6*CH,(i%6+1)*CW,(i//6+1)*CH)) for i in range(12)]
    boxes=[]
    for c in cells:
        m=Image.new('L',c.size);m.putdata([255 if key(*q)<100 else 0 for q in c.getdata()])
        boxes.append(m.filter(ImageFilter.MedianFilter(5)).getbbox())
    print(name,boxes)
    S=Image.new('RGBA',(N*6,N*2))
    for row in(0,1):   # all of a row stand the same: one cut for the six
        b=boxes[row*6:row*6+6];y0=min(q[3] for q in b)-N-4;mid=sum(q[0]+q[2] for q in b)//12;x0=mid-N//2 if N!=CW else 0
        for i in range(6):
            wide=Image.new('RGB',(N,N),(0,255,0));wide.paste(cells[row*6+i],(-x0,-y0))
            c=wide.convert('RGBA');p=c.load()
            bg=Image.new('L',(N,N));bg.putdata([255 if key(*q[:3])>45 else 0 for q in c.getdata()])
            near=bg.filter(ImageFilter.MaxFilter(7)).load()
            for y in range(N):
                for x in range(N):
                    if not near[x,y]: continue
                    r,g,bl,_=p[x,y];d=key(r,g,bl)
                    if d<=8: p[x,y]=(r,min(g,max(bl,round(.7*r))),bl,255);continue
                    a=1-d/255
                    if a<.3: p[x,y]=(0,0,0,0);continue
                    if a>.92: a=1
                    r,bl=(min(255,round(v/a)) for v in(r,bl));p[x,y]=(r,min(max(bl,round(.7*r)),max(0,round((g-(1-a)*255)/a))),bl,round(a*255))
            S.paste(c,(i*N,row*N))
    S.save(A+out)
    print('left green',sum(1 for r,g,b,a in S.getdata() if a and g-max(r,b)>40),'size',S.size)
sheet('Elda_Expressions_v2_source.jpg',500,'Npc/Elda/Elda_Expressions.png')
sheet('Swordsman_Expressions_v3_source.jpg',448,'Character/Portraits/Swordsman_Expressions.png')
