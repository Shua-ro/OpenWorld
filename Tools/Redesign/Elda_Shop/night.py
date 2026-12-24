# The night in the shop (part 7b) and the crooked lamp behind the curtain (5b). Same method and numbers as light.py, which stays as it is.
# py -3.14 night.py -> Assets/_Project/Art/World/EldaShop/Light_Night, Light_Night_1 to 3, Light_Moon, Light_Window
# Light_Evening without its counter lamp = Light_Night + Light_Night_1 (right panel lamp) + _2 (left one) + _3 (chandelier),
# so she can put them out one by one and nothing jumps when the room changes over.
import os
from PIL import Image,ImageChops,ImageDraw,ImageFilter
import room as R
H=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(H,"..","..","..","Assets","_Project","Art","World","EldaShop")
EVE=[(145,55,3.5,.4),(282,55,3.5,.45),(504,55,3.5,.3),(422,165,4.5,.5)]
def lightmap(tint,pts,k,warm):
    m=Image.new("RGB",(640,360),tuple(int(v*160) for v in tint)); g=R.glow(pts,k)
    m=ImageChops.add(m,Image.merge("RGB",[g.point(lambda v,c=c:int(v*c)) for c in warm]))
    return [tuple((v/160)**2.2 for v in p) for p in m.resize((160,90),Image.BOX).getdata()]
def enc(v):
    v=max(0,min(1,v/2.8)); return round(255*(12.92*v if v<=.0031308 else 1.055*v**(1/2.4)-.055))
def save(px,n):
    i=Image.new("RGB",(160,90)); i.putdata([tuple(enc(v) for v in p) for p in px]); i.save(os.path.join(OUT,n+".png"))
sub=lambda a,b:[tuple(max(0,x-y) for x,y in zip(p,q)) for p,q in zip(a,b)]
left,right,counter,chand=R.LAMPS; seats,front,middle=R.ROOM; boxes,stones,parcels,on_counter=EVE
E=lambda pts,tint=(.50,.49,.66): lightmap(tint,pts,.44,(1,.80,.50))   # the room itself gets darker with every lamp
s1=E([left,right,chand]+R.ROOM+EVE)                               # what Light_Evening is
s2=E([left,chand,seats,middle,boxes,stones,on_counter],(.43,.43,.61))           # right panel lamp out, and the soft light that belongs to it
s3=E([chand,seats,middle,stones],(.35,.37,.55))                           # left one out
# Moonlight through the curtain: blue, a pale patch on the floor below the window where he lies.
moon=Image.new("L",(640,360)); ImageDraw.Draw(moon).polygon([(190,100),(240,100),(292,236),(212,236)],fill=60)
moon=moon.filter(ImageFilter.GaussianBlur(9)); cur=Image.new("L",(640,360)); ImageDraw.Draw(cur).rectangle((193,26,234,77),fill=70); cur=cur.filter(ImageFilter.GaussianBlur(3))
m=Image.new("RGB",(640,360),tuple(int(v*160) for v in (.28,.31,.49))); night=[tuple((v/160)**2.2 for v in p) for p in m.resize((160,90),Image.BOX).getdata()]
for q in (moon,cur): m=ImageChops.add(m,Image.merge("RGB",[q.point(lambda v,c=c:int(v*c*.63)) for c in (.62,.78,1)]))
moonlit=[tuple((v/160)**2.2 for v in p) for p in m.resize((160,90),Image.BOX).getdata()]; save(sub(moonlit,night),"Light_Moon")   # comes up when the last lamp goes out
save(night,"Light_Night"); save(sub(s1,s2),"Light_Night_1"); save(sub(s2,s3),"Light_Night_2"); save(sub(s3,night),"Light_Night_3")
# The crooked lamp: warm on the curtain, a little on the sill, the cabinets beside it and the floor below.
w=Image.new("L",(640,360)); ImageDraw.Draw(w).rectangle((193,27,234,77),fill=235); w=w.filter(ImageFilter.GaussianBlur(3))
g=Image.new("L",(640,360)); ImageDraw.Draw(g).ellipse((172,20,254,190),fill=70); w=ImageChops.add(w,g.filter(ImageFilter.GaussianBlur(16)))
save([tuple((v/255)**2.2*c for c in (1.5,.92,.36)) for v in w.resize((160,90),Image.BOX).getdata()],"Light_Window")
# check: the parts add up to the picture in the game
def dec(n): 
    f=lambda v:(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4)
    return [tuple(f(c/255) for c in p) for p in Image.open(os.path.join(OUT,n+".png")).convert("RGB").getdata()]
a=dec("Light_Evening"); b=[dec(n) for n in ("Light_Night","Light_Night_1","Light_Night_2","Light_Night_3")]
print("largest difference to Light_Evening:",round(max(abs(x-sum(q[i][c] for q in b)) for i,p in enumerate(a) for c,x in enumerate(p)),4),"of",round(max(max(p) for p in a),3))
