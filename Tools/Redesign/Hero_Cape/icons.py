"""Cuts the three item icons (vest, trousers, cape) from the Flow sheet, one pixel per drawn pixel, and shows them beside the worn leather set. py -3.14 -B Tools/Redesign/Hero_Cape/icons.py"""
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); im=Image.open(H+"/source/Flow_8_Item_Icons_screen.png").convert("RGB"); p=im.load(); W,T=im.size
g=im.convert("L").load(); found=[]
for L,M,f in((W,T,lambda i,k:abs(g[i,k]-g[i-1,k])),(T,W,lambda i,k:abs(g[k,i]-g[k,i-1]))):
    e=[0]+[sum(f(i,k) for k in range(0,M,2)) for i in range(1,L)]; m=sum(e)/L
    found.append(max((sum(e[int(round(o/4+s/100*i))] for i in range(int((L-2-o/4)/(s/100))))/int((L-2-o/4)/(s/100))/m,s/100,o/4) for s in range(350,700) for o in range(0,s//25)))
print("pixel size",found); (_,kx,ox),(_,ky,oy)=found
w,h=int((W-ox)/kx),int((T-oy)/ky); o=Image.new("RGBA",(w,h))
for y in range(h):
    for x in range(w):
        v=[p[min(W-1,int(ox+(x+a)*kx)),min(T-1,int(oy+(y+b)*ky))] for a in(.3,.5,.7) for b in(.3,.5,.7)]; c=tuple(sorted(t)[4] for t in zip(*v))
        if not c[1]>max(c[0],c[2])+40: o.putpixel((x,y),c+(255,))
# green edges become the dark outline
q=o.copy()
for y in range(1,h-1):
    for x in range(1,w-1):
        c=q.getpixel((x,y))
        if c[3] and c[1]>max(c[0],c[2]) and any(not q.getpixel((x+i,y+j))[3] for i,j in((1,0),(-1,0),(0,1),(0,-1))): o.putpixel((x,y),(24,20,26,255))
third=w//3; icons=[]
for i,n in enumerate(("Vest","Trousers","Cape")):
    a=o.crop((i*third,0,(i+1)*third,h)); a=a.crop(a.getbbox()); al=a.getchannel("A"); a=a.convert("RGB").quantize(16,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE).convert("RGBA"); a.putalpha(al)
    print(n,a.size); f=Image.new("RGBA",(36,36)); f.paste(a,((36-a.width)//2,(36-a.height)//2)); a=f; a.save(f"{H}/cut/Icon_{n}.png"); icons.append(a)
old=[Image.open(f"{H}/../../../Assets/_Project/Art/Items/Armour/WornLeather{n}.png").convert("RGBA") for n in("Vest","Trousers")]
b=Image.new("RGBA",(5*54,58),(58,52,60,255))
for i,a in enumerate(old+icons): b.alpha_composite(a,(i*54+27-a.width//2,29-a.height//2))
b.resize((b.width*4,b.height*4),0).convert("RGB").save(H+"/Item_Icons.png")
