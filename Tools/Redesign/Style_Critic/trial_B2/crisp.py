"""Second trial of direction B, "Quiet world, drawn people", with hard pixels: a stone or line is drawn or left out, never faded. No blur, no blending of drawings. Today's colours. South gate and inn street at pixel setup B (480x270, shown 4x). Usage: py -B crisp.py (from the repo root)"""
import sys
sys.dont_write_bytecode=True; sys.path[:0]=['Tools/Redesign/Style_Critic/trial','Tools/Redesign/Ashford_South','Tools/Redesign/Ashford_Town']
import random
from PIL import Image,ImageDraw,ImageFilter,ImageChops as C
import quiet as Q, south as S, groundart as G
OUT='Tools/Redesign/Style_Critic/trial_B2/'; W,H=480,270; FL=Image.FLIP_LEFT_RIGHT
lum=lambda c:(.299*c[0]+.587*c[1]+.114*c[2])/255
hard=lambda m,t:m.point(lambda v:255*(v>t))
STONE,STONE_D,STONE_DD,LINE=(150,145,138),(132,125,123),(114,107,107),(122,114,110)
def fill(im,shape,tone,keep=(),n=0,line=LINE,seed=1,step=9,w=(9,15)):
    """one flat tone inside a shape, except the places to keep, then n stones or tiles as corners only"""
    a=im.getchannel('A'); m=Image.new('L',im.size); d=ImageDraw.Draw(m); d.polygon(shape,fill=255) if len(shape)>2 else d.rectangle(shape[0]+shape[1],fill=255)
    for k in keep: (d.ellipse if k[0]=='o' else d.polygon if k[0]=='p' else d.rectangle)(k[1:] if k[0]!='p' else k[1],fill=0) if isinstance(k[0],str) else d.rectangle(k,fill=0)
    m=C.multiply(m,hard(a,200)); im.paste(tone+(255,),(0,0),m); l=Image.new('L',im.size); e=ImageDraw.Draw(l); r=random.Random(seed); b=m.getbbox(); done=[]; M=m.load()
    for _ in range(n*30):
        if len(done)>=n: break
        y=b[1]+2+step*r.randrange(max(1,(b[3]-b[1]-4)//step)); x=r.randrange(b[0]+2,max(b[0]+3,b[2]-w[1]-2)); k=r.randrange(*w)
        if not all(0<=u<im.width and 0<=v<im.height and M[u,v] for u,v in((x,y),(x+k,y),(x+k,min(im.height-1,y+step-2)),(x,min(im.height-1,y+step-2)))) or any(abs(x-p)<17 and abs(y-q)<step for p,q in done): continue
        done.append((x,y)); e.line((x,y,x+k,y),fill=255); e.line((x+k,y,x+k,y+step-2),fill=255)
        if r.random()<.45: e.line((x+k-5,y+step-1,x+k,y+step-1),fill=255)
    im.paste(line+(255,),(0,0),C.multiply(l,m))
def few(im):
    """the sprite's own colours; only the black rim becomes one dark tone of the thing itself"""
    a=hard(im.getchannel('A'),200); A=a.load(); p=im.convert('RGB').load(); px=[p[x,y] for x in range(im.width) for y in range(im.height) if A[x,y] and lum(p[x,y])>.2] or [(90,80,80)]
    mean=[sum(c[i] for c in px)/len(px) for i in range(3)]; rim=tuple(round(v*.42+t*.10) for v,t in zip(mean,(60,40,80))); o=Image.new('RGBA',im.size); d=o.load()
    for x in range(im.width):
        for y in range(im.height):
            if A[x,y]:
                edge=any(not(0<=x+i<im.width and 0<=y+j<im.height) or not A[x+i,y+j] for i,j in((1,0),(-1,0),(0,1),(0,-1))); d[x,y]=(rim if edge and lum(p[x,y])<.25 else p[x,y])+(255,)
    return o
def inn(i):
    i=i.copy(); fill(i,[(11,9),(120,9),(129,44),(3,44)],(124,64,57),[('p',[(44,18),(53,27),(51,38),(38,38),(36,27)]),('p',[(88,18),(97,27),(95,38),(82,38),(80,27)]),(105,0,116,17)],15,(98,45,42),3,7,(6,9))
    fill(i,[(8,94),(121,127)],(152,141,125),[(14,96,49,123),(81,96,117,123),(44,99,50,112),(79,99,87,112),(48,96,81,129),(8,84,18,128)],5,(122,108,98),5)
    return few(i)
def guild(i):
    i=i.copy(); flip=lambda b:(339-b[2],b[1],339-b[0],b[3])
    for side in(0,1):
        if side: i=i.transpose(FL)
        fill(i,[(15,32),(126,32),(93,64),(93,72),(103,77),(4,77)],(84,88,98),[('p',[(34,38),(49,52),(46,71),(24,71),(20,52)]),('p',[(79,38),(94,52),(91,71),(69,71),(65,52)])],13,(64,66,76),11+side,8,(7,11))
        fill(i,[(10,138),(104,186)],STONE,[(21,142,49,176),(63,142,91,176)],9,LINE,21+side); q=i.load()
        for x in range(13,104):
            for y in range(85,128):
                c=q[x,y]
                if c[3] and (lum(c)>.53 or lum(c)>.40 and c[0]-c[2]<36) and not(36<=x<=54 and y>100) and not(60<=x<=79 and y>100): q[x,y]=(206,190,150,255)
        if side: i=i.transpose(FL)
    fill(i,[(170,15),(224,66),(224,75),(115,75),(115,66)],STONE,[('o',156,34,184,63)],8,LINE,31)
    fill(i,[(115,84),(224,183)],STONE,[(115,84,138,148),(202,84,225,148),(147,86,193,107),(141,108,199,183),(134,122,145,140),(195,122,206,140)],7,LINE,37); return few(i)
def towerface(i,x0,x1,y1,seed,keep):
    s=x0+round((x1-x0)*.68); fill(i,[(x0,25),(s,y1)],STONE,keep,max(4,(y1-25)//18),LINE,seed); fill(i,[(s+1,25),(x1,y1)],STONE_D,keep,2,STONE_DD,seed+1)
    for a,b in((x0,x0+13),(x0+22,x0+34),(x0+43,x0+55),(x0+65,x1)): fill(i,[(a,1),(b,13)],STONE if b<x1 else STONE_D)
def gate(i):
    i=i.copy()
    for x0,x1,b in((2,78,31),(206,282,235)): towerface(i,x0,x1,181,x0+50,[(b-1,44,b+20,49),('p',[(b+1,49),(b+18,49),(b+18,84),(b+10,92),(b+9,92),(b+1,84)]),(b+8,113,b+12,128)])
    arch=('p',[(91,182),(91,110),(97,98),(110,88),(122,84),(133,83),(133,79),(153,79),(153,83),(164,84),(177,88),(189,98),(195,110),(195,182)]); fill(i,[(82,71),(203,181)],STONE,[arch],7,LINE,9); return few(i)
def wall(i):
    i=i.copy(); fill(i,[(0,32),(i.width,91)],STONE,(),max(4,i.width//24),LINE,i.width)
    return few(i)
def stub(i): i=i.copy(); towerface(i,2,77,116,77,()); return few(i)
def ground():
    got=[]; old=Q.OLD[0]; G.GR.update(Q.OLD[1])
    def pave(g,tile,field,*a,**k): m=old(g,tile,field,*a,**k); got.append((m,tile)); return m
    G.pave=pave; S.ground.cache_clear(); S.T.ground.cache_clear(); S.ground(); G.pave=old; Z=S.Z
    m,tile=next((m,t) for m,t in got if m.size==Z); road=m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(3)); cl=hard(G.noise(Z,52,12),162)
    rim=C.subtract(road,road.filter(ImageFilter.MinFilter(17)))
    st=old(Image.new('RGB',Z),tile,C.multiply(C.lighter(cl,C.multiply(rim,hard(G.noise(Z,30,7),112))),road),Image.new('L',Z),34,1,False); joints=C.multiply(C.subtract(st.filter(ImageFilter.MaxFilter(3)),st),road)
    one=old(Image.new('RGB',Z),tile,C.multiply(hard(G.noise(Z,9,77),188),road),Image.new('L',Z),35,1,False)                # a few single stones, a little lighter
    g=Image.new('RGB',Z,(107,109,41)); g.paste((94,98,39),(0,0),hard(G.noise(Z,170,5,3),158)); band=C.add(road.filter(ImageFilter.MaxFilter(9)),G.noise(Z,12,3).point(lambda v:0)); g.paste((88,90,36),(0,0),hard(road.filter(ImageFilter.MaxFilter(13)),128)); g.paste((101,85,60),(0,0),band)
    d=ImageDraw.Draw(g); R=random.Random(4); B=band.load(); n=G.noise(Z,90,6).load()
    for _ in range(420):
        x,y=R.randrange(Z[0]-6),R.randrange(5,Z[1])
        if not B[x,y] and n[x,y]>150: c=(84,91,36) if R.random()<.7 else (131,130,58); d.line((x,y,x,y-2),fill=c); d.line((x+2,y,x+2,y-3),fill=c); d.line((x+4,y,x+4,y-1),fill=c)
    g.paste((162,145,115),(0,0),road); g.paste((168,151,121),(0,0),C.multiply(one,road)); g.paste((137,119,94),(0,0),joints)
    k=round((15.8-S.TOP)*32); t=S.P('Ashford_Town/Ground_Town.png').convert('RGB'); return g
DAY=lambda c:tuple(int(max(0,min(255,v*k+p))) for v,k,p in zip(c,(.97,.94,.85),(-7,-6,1)))
def scene(cam):
    g=ground().convert('RGBA'); who=lambda x,y,n:(x,y,S.who(n),'Person'); L=S.things()
    if cam=='gate': L+=[who(8.1,27.0,S.ELDA),who(11.3,27.1,'Village_Guards/Sprites/Guard3_Old.png')]
    else: L=[t for t in L if t[3]!='Person']+[who(15.6,24.6,S.HERO),who(17.0,24.5,S.ELDA),who(11.4,26.6,'Village_Guards/Sprites/Guard3_Old.png'),who(20.6,25.2,'Ashford_Town/People/Lady.png'),who(10.8,22.0,'Ashford_Town/People/Worker.png')]
    L=sorted(L,key=lambda t:t[1]); g.alpha_composite(S.shadow(L)); 
    for x,y,im,n in L:
        if n=='Person': im=im.crop((0,0,96,S.feet(im)+2)) if im.height==96 else im
        elif (x,y)==S.INN: im=inn(im)
        elif (x,y)==S.GUILD: im=guild(im)
        elif n=='Gate': im=gate(im)
        elif n=='Castle': im=stub(im) if im.width==81 else wall(im)
        else: im=few(im)
        px,py=round(x*32-im.width/2),round(S.Y(y)-im.height+(2 if n=='Person' else 0)); c=(max(0,-px),max(0,-py)); im=im.crop((c[0],c[1],min(im.width,g.width-px),min(im.height,g.height-py)))
        if im.width>0 and im.height>0: g.alpha_composite(im,(max(0,px),max(0,py)))
    x,y=round(Q.CAMS[cam][0]*32-240),round(S.Y(Q.CAMS[cam][1])-135); g=g.convert('RGB').crop((x,y,x+W,y+H)); memo={}; p=g.load()
    for u in range(W):
        for v in range(H): p[u,v]=memo.setdefault(p[u,v],DAY(p[u,v]))
    return g
if __name__=='__main__':
    if len(sys.argv)<2:                                                   # both views at the same time
        import subprocess
        sys.exit(max(p.wait() for p in [subprocess.Popen([sys.executable,'-B',__file__,c]) for c in Q.CAMS]))
    for cam in sys.argv[1:]:
        t=Image.open(f'Tools/Redesign/Style_Critic/trial/{cam}_today_480x270.png').convert('RGB'); c=scene(cam); c.save(OUT+f'{cam}_crisp_480x270.png')
        a=Image.new('RGB',(1920,2280))
        for j,(n,i,f) in enumerate((('TODAY',t,'today'),('B: QUIET WORLD, CRISP',c,'crisp'))): k=Q.label(i.resize((1920,1080),0),n); k.save(OUT+f'{cam}_{f}.png'); a.paste(k,(0,1140*j))
        a.save(OUT+f'Today_And_B_{cam}.png')
        B={'gate':{'paving':(130,60,350,90),'wall':(100,180,170,260),'hero':(228,92,252,132)},'houses':{'inn':(95,0,215,118),'guild':(255,20,470,125),'hero':(180,126,212,168)}}[cam]
        def busy(im,b): i=im.convert('L').crop(b); q=i.load(); w,h=i.size; return round(sum(abs(q[x,y]-q[x+1,y])+abs(q[x,y]-q[x,y+1]) for x in range(w-1) for y in range(h-1))/(w*h),1)
        big=Image.open(OUT+f'{cam}_crisp.png').crop((0,60,1920,1140)); uneven=sum(len(big.crop((x,y,x+4,y+4)).getcolors())>1 for x in range(0,1920,4) for y in range(0,1080,4))
        print(cam,'busy today/crisp',{n:(busy(t,b),busy(c,b)) for n,b in B.items()},'uneven blocks',uneven,'colours',len(t.getcolors(10**6)),len(c.getcolors(10**6)))
