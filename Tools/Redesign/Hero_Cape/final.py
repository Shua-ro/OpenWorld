"""FINAL cut of the hero's 16 wide faces: reads one colour per drawn pixel from the Flow downloads in source/flow/, clear background, 96x96, one shared set of colours, no repainting. Saves final/Swordsman_Wide_<name>.png, Final_Wide.png and Final_In_The_Box.png. py -3.14 -B Tools/Redesign/Hero_Cape/final.py"""
import os
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); F=os.path.join(H,"..","Hero_Portraits","final_B"); N=96
NAMES="resolute sorrow stunned proud frozen_smile wonder awkward serious deadpan half_smile uneasy tired puzzled shocked confused scared".split()
way=lambda n:"front" if NAMES.index(n)<5 else "left" if NAMES.index(n)<7 else "right"
# size of a drawn pixel across and down; drawn pixels left out at the left and the top so that 96 stay (same for a whole direction)
PITCH={"front":(9.72,9.70),"left":(10.20,9.96),"right":(10.20,10.10)}; CROP={"front":(5,1),"left":(4,1),"right":(0,1)}; BODY=58; STEP=lambda c:7 if max(c)<110 else 16  # the most one pixel's colour may change (0 to 255); hair and cloak are close to each other
# these two heads were drawn slightly tilted on a grid of their own: first corner, pixel size, shift across per row, shift down per column, column and row of that corner in the 96x96 picture
OWN={"half_smile":(437.137,294.625,9.813,10.0,.26,-.25,42,28),"uneasy":(452.7,295.438,9.885,9.862,.31,-.29,44,28)}; PART=(26,0,75,55)
# drawn half a pixel beside the grid, so the reading loses them: put back where the original shows them (pupils, upper lip, teeth)
DARK,WHITE=(23,27,42),(254,250,240); FIX={"scared":{**{k:DARK for k in((46,32),(62,33),(51,47),(57,47))},**{(x,46):DARK for x in range(52,58)},**{(x,47):WHITE for x in range(52,57)}}}
def start(im,k,axis):
    """Where the first whole drawn pixel begins: the offset whose lines fall on the most colour edges."""
    q=(im if axis==0 else im.transpose(Image.TRANSPOSE)).convert("L"); p=q.load(); L=q.width
    e=[0]+[sum(abs(p[i,j]-p[i-1,j]) for j in range(0,L,2)) for i in range(1,L)]; best=[]
    for o in range(int(k*4)):
        o/=4; xs=[round(o+k*i) for i in range(int((L-1-o)/k)+1)]; best.append((sum(e[x] for x in xs)/len(xs),o))
    return max(best)[1]
def read(n):
    im=Image.open(os.path.join(H,"source","flow",n+".jpg")).convert("RGB"); p=im.load(); kx,ky=PITCH[way(n)]; ox,oy=start(im,kx,0),start(im,ky,1)
    if ox>kx/2: ox-=kx
    if oy>ky/2: oy-=ky
    cx,cy=CROP[way(n)]; o=Image.new("RGBA",(N,N)); q=o.load()
    for y in range(N):
        for x in range(N):
            X,Y,sx,sy=ox+(x+cx)*kx,oy+(y+cy)*ky,kx,ky
            if n in OWN and PART[0]<=x<PART[2] and PART[1]<=y<PART[3]: fx,fy,sx,sy,sh,tv,i,j=OWN[n]; i,j=x-i,y-j; X,Y=fx+i*sx+(j+.5)*sh,fy+j*sy+(i+.5)*tv
            v=[p[max(0,min(1023,int(X+a*sx))),max(0,min(1023,int(Y+b*sy)))] for a in(.2,.35,.5,.65,.8) for b in(.2,.35,.5,.65,.8)]
            c=min(v,key=lambda t:sum(abs(t[0]-u[0])+abs(t[1]-u[1])+abs(t[2]-u[2]) for u in v))  # the colour most like all others, never a mixture
            if c[1]>max(c[0],c[2])+40: continue
            m=max(c[0],c[2]); q[x,y]=(c if c[1]<=m+6 else (24,27,38) if m<70 else (c[0],m,c[2]))+(255,)  # no green shine on the outline
    for k,c in FIX.get(n,{}).items(): q[k]=c+(255,)
    return o
def main():
    os.makedirs(os.path.join(H,"final"),exist_ok=True); T={n:read(n) for n in NAMES}
    from collections import Counter
    gap=lambda a,b:max(abs(i-j) for i,j in zip(a,b)); S={}; memo={}
    for part in(0,1):  # head (fine steps in the dark: hair and cloak are close) and body (coarser: no specks in the cloak)
        step=(lambda c:14) if part else STEP; P=[]; count=Counter(c[:3] for m,t in T.items() if m not in OWN for c in t.crop((0,BODY*part,N,N if part else BODY)).get_flattened_data() if c[3])
        for c,_ in count.most_common():  # a colour joins when none so far is close, so rare ones (pupils, eye whites, ice-blue skin) stay
            if all(gap(c,t)>step(c) for t in P): P.append(c)
        S[part]=(P,step); print("shared colours:",len(P))
    def near(c,part):
        if (c,part) not in memo: P,step=S[part]; memo[c,part]=min(P,key=lambda t:(gap(c,t)>step(c),sum((a-b)**2 for a,b in zip(c,t))))
        return memo[c,part]
    for n,t in T.items():
        q=t.load(); far=0
        for y in range(N):
            for x in range(N):
                if q[x,y][3]: c=q[x,y][:3]; d=near(c,int(y>=BODY)); far=max(far,max(abs(a-b) for a,b in zip(c,d))); q[x,y]=d+(255,)
        t.save(os.path.join(H,"final",f"Swordsman_Wide_{n}.png")); print(n,"box",t.getbbox(),"colours",len(set(t.get_flattened_data()))-1,"largest colour change",far)
    S=Image.new("RGB",(4*484,4*404),(20,18,24)); d=ImageDraw.Draw(S)
    for i,n in enumerate(NAMES):
        x,y=i%4*484,i//4*404
        for im,at,size in((T[n],(x,y),384),(Image.open(os.path.join(F,f"Swordsman_{n}.png")).convert("RGBA"),(x+386,y),96)):
            g=Image.new("RGBA",im.size,(47,73,123,255)); g.alpha_composite(im); S.paste(g.resize((size,size),0).convert("RGB"),at)
        d.text((x+4,y+387),n,(230,230,230))
    S.save(os.path.join(H,"Final_Wide.png"))
    os.chdir(os.path.join(H,"..","..","..")); src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); g={}; exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"),g)
    bg=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGBA").crop((0,1090,1920,2120)); o=Image.new("RGB",(1000,975))
    for i,n in enumerate("resolute confused awkward".split()): w=bg.copy(); g["box"](w,"You",n,T[n].resize((288,288),0)); o.paste(w.convert("RGB").crop((0,705,1000,1030)),(0,325*i))
    o.save(os.path.join(H,"Final_In_The_Box.png"))
if __name__=="__main__": main()
