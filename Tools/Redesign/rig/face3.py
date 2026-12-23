"""Replaces only face 3 (confused) in Portraits.png with the user's fixed one, in the colours of the sheet."""
from PIL import Image,ImageChops
import shutil,os
I='C:/Users/Shua/AppData/Local/Temp/claude/b2aac950d15d85e0/10dee74a-847d-4658-a9a5-32a74162ee54/images/24.webp'
im=Image.open(I).convert('RGB');im.save('Swordsman_Expressions_v2.png');P='Swordsman_Game/Portraits.png'
if not os.path.exists('Swordsman_Game/Portraits_v1.png'): shutil.copy(P,'Swordsman_Game/Portraits_v1.png')
S=Image.open('Swordsman_Game/Portraits_v1.png').convert('RGBA');old=S.crop((192,0,288,96));px=im.load();sx,sy=im.width/480,im.height/270
pal=list({c for _,c in S.getcolors(99999) if c[3]});new=Image.new('RGBA',(96,96))
for y in range(96):
    for x in range(3,96):
        X,Y=252+x-3,20+y;c=[px[min(im.width-1,int((X+a)*sx)),min(im.height-1,int((Y+b)*sy))] for a in(.35,.5,.65) for b in(.35,.5,.65)]
        r,g,b=(sorted(v[i] for v in c)[4] for i in range(3))
        if g-max(r,b)>60: continue
        g=min(g,max(r,b));new.putpixel((x,y),min(pal,key=lambda p:(p[0]-r)**2+(p[1]-g)**2+(p[2]-b)**2))
out=old.copy();n=0                                    # only the face may change; hair outline, neck and hoodie stay as they were
for y in range(36,64):
    for x in range(38,82):
        a,b=old.getpixel((x,y)),new.getpixel((x,y))
        if a[3] and b[3] and a!=b: out.putpixel((x,y),b);n+=1
print('changed pixels',n,'silhouette differs',sum(1 for y in range(96) for x in range(96) if (old.getpixel((x,y))[3]>0)!=(new.getpixel((x,y))[3]>0)))
S.paste(out,(192,0));S.save(P)
v=Image.open('Swordsman_Game/Portraits_v1.png').convert('RGBA');print('sheet diff box',ImageChops.difference(S.convert('RGB'),v.convert('RGB')).getbbox(),'alpha same',S.getchannel('A').tobytes()==v.getchannel('A').tobytes())
W=Image.new('RGB',(1830,610),(126,136,160))
for i,f in enumerate((old,out)): q=f.resize((576,576),0);W.paste(q,(10+i*610,17),q)
q=im.crop((1050,83,1450,483)).resize((576,576));W.paste(q,(1240,17));W.save('rig/face3_check.png')
