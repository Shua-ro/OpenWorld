# The ride put together at game size: 2_Ride.png (1920x1080) and 3_Ride_Moving.gif (1280x720), 4_Poses.png. py -3.14 ride.py
import os,random
from PIL import Image,ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); W,HH=640,360; A=os.path.join(H,"..","..","..","Assets","_Project","Art","World","Ashford")
L=lambda n:Image.open(os.path.join(H,"final",n+".png")).convert("RGBA")
T=[Image.open(os.path.join(A,n+".png")).convert("RGBA") for n in("Tree_Large","Tree_Small","Bush")]
random.seed(4); land=Image.new("RGBA",(W*3,HH)); front=Image.new("RGBA",(W*3,HH))
def put(o,i,x,y):
    for k in range(3): o.alpha_composite(i,(int(x-i.width/2+k*W)%(W*3-200) if 0 else max(0,int(x-i.width/2+k*W)),0),(0,max(0,int(i.height-y)))) if y<i.height else o.alpha_composite(i,(max(0,int(x-i.width/2+k*W)),int(y-i.height)))
for y,n in((38,11),(70,10),(104,9)):
    for k in range(n):
        i=T[0] if random.random()<.7 else T[1]; put(land,i.transpose(0) if random.random()<.5 else i,60+k*W/n+random.randint(-9,9),y+random.randint(-6,6))
for k in range(7): put(front,T[2] if random.random()<.4 else T[0],60+k*W/7+random.randint(-15,15),356+random.randint(0,3)) if k%2 else put(front,T[2],60+k*W/7,340)
road=L("Ride_Road"); C={n:L("Trot_"+n) for n in("Brown","Grey","Tan","Black")}; P={n:L("Ride_"+n) for n in("Hero","Elda","Elda_Look","Tilly","Bram")}
WHO=[("Tan","Tilly",500,186,2),("Grey","Elda",250,186,4),("Black","Bram",420,222,5),("Brown","Hero",170,222,0)]
UP=[1,0,0,1,0,0]
def frame(t,look=False):
    s=round(t*W/108)%W; o=Image.new("RGBA",(W,HH))
    for x in(-s,W-s): o.paste(road,(x,0))
    o.alpha_composite(land.crop((W+s-0,0,W+s+W,HH)))
    for h,p,x,y,a in WHO:
        k=(t+a)%6; o.alpha_composite(C[h].crop((k*96,0,k*96+96,80)),(x-54,y-79-UP[k])); q=P["Elda_Look" if p=="Elda" and look else p]; o.alpha_composite(q,(x-54,y-79-UP[k]))
    return o
if __name__=="__main__":
    o=frame(0); o.alpha_composite(front.crop((W,0,2*W,HH))); o=o.convert("RGB").resize((1920,1080),0); d=ImageDraw.Draw(o,"RGBA"); d.rectangle((50,805,1870,1030),fill=(214,197,184,235),outline=(60,50,50),width=4); d.text((90,840),"conversation box",fill=(50,40,40),font_size=40); o.save(os.path.join(H,"2_Ride.png"))
    F=[]
    for t in range(108):
        f=frame(t,50<=t<74); f.alpha_composite(front.crop((W+round(t*W/108)%W,0,2*W+round(t*W/108)%W,HH))); F.append(f.convert("RGB"))
    m=Image.new("RGB",(W,HH*2)); m.paste(F[0],(0,0)); m.paste(F[60],(0,HH)); pal=m.quantize(255,dither=0)
    F=[f.quantize(palette=pal,dither=0).resize((1280,720),0) for f in F]; F[0].save(os.path.join(H,"3_Ride_Moving.gif"),save_all=True,append_images=F[1:],duration=80,loop=0)
    o=Image.new("RGBA",(300,100)); o.paste(road.crop((100,140,400,240)),(0,0)); s=L("Stand_Brown"); s.alpha_composite(L("Down_Hero")); o.alpha_composite(s,(2,12)); o.alpha_composite(L("Bram_Sleeve"),(105,15)); o.alpha_composite(L("Tilly_Strap"),(195,15)); o.convert("RGB").resize((1500,500),0).save(os.path.join(H,"4_Poses.png"))
    S=Image.new("RGB",(1920,1080)); 
    for k in range(4): S.paste(F[[0,1,50,99][k]].convert("RGB").resize((960,540),0),(k%2*960,k//2*540))
    import sys
    if len(sys.argv)>1: S.save(sys.argv[1]+"/m.png")
