"""Moving comparison: today's box above, the proposed one below. Run from the repo root."""
import sys; sys.path.insert(0,'Tools/Redesign/Dialogue_Polish')
from mock import *
FPS=20; S=(960,540)
L=light(C,890,540,560,400,(120,120,150))
def small(i): return i.resize(S,Image.LANCZOS)
plain,lit=C,L
def new(t):
    ease=lambda x:1-(1-min(1,max(0,x)))**3
    if t<.5: return plain
    if t<4.2:
        a=ease((t-.5)/.35); bg=Image.blend(plain,lit,a)
        i=box(bg.copy(),'Elda',Q,E_,side='right',other=H,shown=int(max(0,t-1.0)/.045),mark=t>3.2,up=int((1-a)*60))
        return Image.blend(bg,i,a)
    a=ease((t-4.2)/.3)
    b=nobox(lit.copy(),T,H,shown=int(max(0,t-4.7)/.045))
    return Image.blend(box(lit.copy(),'Elda',Q,E_,side='right',other=H),b,a) if a<1 else b
def old(t):
    if t<.5: return plain
    if t<4.2:
        return oldbox('elda',Q[:int((t-.5)/.045)])
    return oldbox('hero',T[:int((t-4.2)/.045)] or '(')
fr=[]
for n in range(int(8.5*FPS)):
    t=n/FPS; W=Image.new('RGB',(960,1160),(16,16,24))
    text(W,(16,-4),'NOW',(255,225,150),2); W.paste(small(old(t)),(0,36))
    text(W,(16,580),'NEW',(255,225,150),2); W.paste(small(new(t)),(0,620)); fr.append(W)
pal=fr[60].quantize(255); q=[f.quantize(palette=pal,dither=0) for f in fr]
q[0].save(OUT+'6_Motion.gif',save_all=True,append_images=q[1:],duration=1000//FPS,loop=0)
