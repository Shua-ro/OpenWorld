"""How much of a real 1920x1080 or 1280x720 game screenshot sits on one pixel grid: share of 3x3 (2x2) blocks with one colour.
Usage: py grid_check.py [pixels per art pixel] pictures. Setup B is 4 at 1920x1080 and 2 at 1280x720; without a number it takes the old 640x360 view."""
import sys
from PIL import Image, ImageChops
def check(p,n=0):
    im=Image.open(p).convert('RGB'); w,h=im.size; n=n or w//640; best=None
    lo=hi=im
    for ox in range(n):
        for oy in range(n):
            s=[im.crop((ox+i,oy+j,ox+i+(w-n)//n*n,oy+j+(h-n)//n*n)) for i in range(n) for j in range(n)]
            s=[a.resize((a.width//n,a.height//n),Image.NEAREST,box=(0,0,a.width,a.height)) for a in s]
            a=b=s[0]
            for x in s[1:]: a=ImageChops.lighter(a,x); b=ImageChops.darker(b,x)
            d=ImageChops.difference(a,b); r,g,bb=d.split(); m=ImageChops.lighter(ImageChops.lighter(r,g),bb)
            H=m.histogram(); t=sum(H); v=(H[0]/t,sum(H[:9])/t,sum(H[25:])/t,(ox,oy))
            if best is None or v[1]>best[1]: best=v
    c=im.getcolors(1<<24)
    print(f'{p[15:]}: grid {n}x, offset {best[3]}, flat blocks {best[0]:.0%}, nearly flat(<=8) {best[1]:.0%}, clearly broken(>24) {best[2]:.0%}, colours {len(c)}')
if __name__=='__main__':
    a=sys.argv[1:]; n=int(a.pop(0)) if a[0].isdigit() else 0
    for p in a: check(p,n)
