"""Snaps a picture to a palette (nearest colour in OKLab, no dithering). snap(image, 'resurrect-64')."""
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__))
def lab(c):
    l=[(v/255/12.92 if v<=10 else ((v/255+.055)/1.055)**2.4) for v in c]
    a=(.4122*l[0]+.5363*l[1]+.0515*l[2])**(1/3);b=(.2119*l[0]+.6807*l[1]+.1074*l[2])**(1/3);d=(.0883*l[0]+.2817*l[1]+.63*l[2])**(1/3)
    return(.2105*a+.7936*b-.0041*d,1.978*a-2.4286*b+.4506*d,.0259*a+.7828*b-.8087*d)
def load(name):
    return [tuple(int(h[i:i+2],16) for i in(0,2,4)) for h in open(f'{H}/{name}.hex').read().split()]
def snap(im,name,lw=1.0):
    im=im.convert('RGB');p=[(lab(c),c) for c in load(name)];m={};out=[]
    for c in im.get_flattened_data():
        k=(c[0]>>2,c[1]>>2,c[2]>>2)
        if k not in m:
            q=lab(tuple(x*4+2 for x in k)); m[k]=min(p,key=lambda t:lw*(t[0][0]-q[0])**2+(t[0][1]-q[1])**2+(t[0][2]-q[2])**2)[1]
        out.append(m[k])
    r=Image.new('RGB',im.size);r.putdata(out);return r
