# The Guild hall as one 640x360 view (people 1 sheet pixel = 1 room pixel), and the pictures for the user. py -3.14 -B hall.py
import os
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); T=os.path.join(H,".."); ROOT=os.path.join(H,"..","..","..")
INK=(24,20,26,255)
def load(*f): return Image.open(os.path.join(*f)).convert("RGBA")
P=lambda n: load(H,"pieces",n+".png"); I=lambda n: load(T,"Inn","final",n+".png")
def person(n,k=1):
    c=P(n); o=c.resize((round(c.width*k),round(c.height*k)),0); return o
def mirror(c): return c.transpose(Image.FLIP_LEFT_RIGHT)
def swap(c):
    """red cloak -> blue"""
    o=c.copy(); p=o.load()
    for x in range(o.width):
        for y in range(o.height):
            r,g,b,a=p[x,y]
            if a and r>g*1.7 and r>b*1.4: p[x,y]=(b,g+12,r,a)
    return o
def tile(im,t,x0,y0,x1,y1):
    c=Image.new("RGBA",(x1-x0,y1-y0))
    for y in range(0,c.height,t.height):
        for x in range(0,c.width,t.width): c.paste(t,(x,y))
    im.paste(c,(x0,y0))
def put(im,c,x,y): im.alpha_composite(c,(int(x-c.width//2),int(y-c.height)))
def shadow(im,x,y,w):
    s=Image.new("RGBA",im.size); ImageDraw.Draw(s).ellipse((x-w//2,y-5,x+w//2,y+4),fill=(24,14,18,80)); im.alpha_composite(s)
WY=110
def bust(n): c=person(n); return c.crop((0,0,c.width,32))
def low(n): c=person(n); return c.crop((0,0,c.width,c.height-9))
def room(extra=None,people=True,glow=None,hx=300):
    im=Image.new("RGBA",(640,360),(30,24,26,255))
    floor=load(T,"Armour_Shop","pieces","Floor.png").crop((1,1,71,57)); tile(im,floor,0,WY,640,336)
    wall=P("Wall"); tile(im,wall.crop((1,0,79,86)),0,WY-86,640,WY); d=ImageDraw.Draw(im); d.rectangle((0,0,639,WY-86),fill=(50,36,34,255))
    s=Image.new("RGBA",im.size); ImageDraw.Draw(s).rectangle((0,WY,639,WY+5),fill=(24,14,18,70)); im.alpha_composite(s)
    for x in(48,148,492): put(im,P("Banner"),x,92)
    put(im,I("Hearth"),566,WY+4); put(im,I("Lamp"),186,66); put(im,I("Lamp"),462,66)
    put(im,P("Board"),100,WY-14)
    counter=P("Counter"); cx,cy=320,WY+14; left,topy=cx-counter.width//2,cy-counter.height
    global TOPY; TOPY=topy
    put(im,counter,cx,cy)
    # the clerk stands in the open window: only what is inside the dark opening
    box=(88,16,116,46)                    # the opening of the third window in Counter.png
    global DESK; DESK=left+102
    if people:
        c=person("Clerk"); win=Image.new("RGBA",(28,30)); win.alpha_composite(c,((28-c.width)//2,2)); im.alpha_composite(win,(left+box[0],topy+box[1]))
    if glow: 
        g=Image.new("RGBA",im.size); gd=ImageDraw.Draw(g)
        for r,a in((22,40),(15,60),(9,90)): gd.ellipse((glow[1]-r,glow[2]-r,glow[1]+r,glow[2]+r),fill=glow[0]+(a,))
        im.alpha_composite(g)
    L=[]
    def add(c,x,y,w=0): L.append((y+43 if y%1 else y,len(L),c,x,int(y),w))
    cr=P("Crystal").resize((11,27),0); add(cr,324,topy+54); L[-1]=(WY+15,)+L[-1][1:]
    # empty tables of a hall built for hundreds, without mugs; seven adventurers share the two near the fire
    tb=P("Table"); bare=tb.copy(); q=bare.load(); o=tb.load()
    strip=tb.crop((4,14,14,29))
    for x in range(12,102,10): bare.paste(strip,(x,14))
    for x,y in((62,196),(184,196),(62,262),(184,262),(62,328),(184,328)): add(bare,x,y)
    for x,y in((540,202),(540,290)): add(tb,x,y)
    if people:
        add(bust("Man"),512,202.5-42); add(bust("Woman"),568,202.5-42); add(low("Cloak"),510,207); add(low("Mail"),566,207)
        add(mirror(bust("Man")),566,290.5-42); add(mirror(low("Mail")),512,295); add(swap(mirror(low("Cloak"))),566,295)
        hero=load(ROOT,"Assets","_Project","Art","Character","Hero","Body_Armour.png").crop((0,288,96,384))
        add(hero.crop(hero.getbbox()),hx,154,22)
    door=I("Door_Closed")
    for y,_,c,x,yy,w in sorted(L,key=lambda v:(v[0],v[1])):
        if w: shadow(im,x,yy,w)
        put(im,c,x,yy)
    tile(im,wall.crop((1,58,79,86)),0,336,640,360); ImageDraw.Draw(im).line((0,335,639,335),fill=INK)
    put(im,door,320,362)
    return im
if __name__=="__main__":
    room().resize((1920,1080),0).convert("RGB").save(os.path.join(H,"1_Hall.png"))
