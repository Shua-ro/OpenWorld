"""Cuts Elda's four pictures with hidden eyes (Elda_Hidden_v1_source.webp, 4x1 cells of 336x756) to cells of 500x500 that fit the sheet of
12 (faces_12.py). The source is smaller than that sheet, so it is made bigger first: her pixels get the same size and she stands in the same
place. Nothing is redrawn; only pixels next to the green are touched. py faces_hidden.py -> Assets."""
import os
from PIL import Image,ImageChops,ImageFilter
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','')
A=os.path.join(R,'..','..','Assets','_Project','Art','Npc','Elda','')
N=500
src=Image.open(R+'Elda_Hidden_v1_source.webp').convert('RGB')
CW,CH=src.width//4,src.height
def key(q): return q[1]-max(q[0],q[2])
def mask(im,limit):
    m=Image.new('L',im.size);m.putdata([255 if key(q)<limit else 0 for q in im.getdata()]);return m
def box(im): return mask(im,100).filter(ImageFilter.MedianFilter(5)).getbbox()
ref=Image.open(A+'Elda_Expressions.png').convert('RGBA').crop((0,0,N,N)).getchannel('A').point(lambda v:255 if v>128 else 0).filter(ImageFilter.MedianFilter(5)).getbbox()
cells=[src.crop((i*CW,0,(i+1)*CW,CH)) for i in range(4)]
b=box(cells[1])                        # number 2 stands exactly like the twelve
scale=(ref[2]-ref[0])/(b[2]-b[0])
print('12:',ref,'hidden:',[box(c) for c in cells],'scale',round(scale,3))
S=Image.new('RGBA',(N*4,N))
for i,c in enumerate(cells):
    big=c.resize((round(CW*scale),round(CH*scale)),Image.LANCZOS)
    two=box(cells[1])
    x0=round(two[0]*scale)-ref[0]      # the same shift for all four
    y0=round(two[1]*scale)-ref[1]-1      # her hat is as high as in the twelve
    wide=Image.new('RGB',(N,N),(0,255,0));wide.paste(big,(-x0,-y0))
    out=wide.convert('RGBA');p=out.load()
    near=ImageChops.invert(mask(wide,45)).filter(ImageFilter.MaxFilter(9)).load()
    for y in range(N):
        for x in range(N):
            if not near[x,y]: continue
            r,g,bl,_=p[x,y];d=key((r,g,bl))
            if d<=8: p[x,y]=(r,min(g,round(1.05*bl)),bl,255);continue   # the small source has blurred colours: no olive rim
            a=1-d/255
            if a<.4: p[x,y]=(0,0,0,0);continue
            if a>.92: a=1
            r,bl=(min(255,round(v/a)) for v in(r,bl));p[x,y]=(r,min(bl,max(0,round((g-(1-a)*255)/a))),bl,round(a*255))
    S.paste(out,(i*N,0));print(i+1,out.getbbox())
S.save(A+'Elda_Hidden.png')
print('left green',sum(1 for r,g,b,a in S.getdata() if a and g-max(r,b)>40))
