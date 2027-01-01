"""How large is one drawn pixel in a Flow picture read from the screen: pitch.py <picture> [left top right bottom]. Prints the best sizes across and down."""
import sys
from PIL import Image
im=Image.open(sys.argv[1]).convert("L")
if len(sys.argv)>2: im=im.crop(tuple(map(int,sys.argv[2:6])))
p=im.load(); W,H=im.size
for n,L,M,f in(("across",W,H,lambda i,k:abs(p[i,k]-p[i-1,k])),("down",H,W,lambda i,k:abs(p[k,i]-p[k,i-1]))):
    e=[0]+[sum(f(i,k) for k in range(0,M,2)) for i in range(1,L)]; m=sum(e)/L; r=[]
    for s in range(280,760):
        s/=100
        for o in range(0,int(s*4)):
            o/=4; c=int((L-1-o)/s); r.append((round(sum(max(e[int(o+s*i)],e[min(L-1,int(o+s*i)+1)]) for i in range(c))/c/m,2),s,o))
    r.sort(reverse=True); print(n,r[:6])
