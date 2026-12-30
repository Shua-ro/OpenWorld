# The guide for Google Flow: the approved carriage horse four times beside a town house and Bram as the style. 480x270 drawn pixels, 4 screen pixels each. py -3.14 guide.py
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(H,"..")
A=os.path.join(R,"..","..","Assets","_Project","Art","World","Ashford")
car=Image.open(os.path.join(R,"Ashford_South","Horse_Carriage.png")).convert("RGBA")
horse=car.crop((0,0,62,car.height)); horse=horse.crop(horse.getbbox())
g=Image.new("RGBA",(480,270),(0,255,0,255))
def put(i,x,y): g.alpha_composite(i,(x,y-i.height))
put(Image.open(os.path.join(A,"Elda_Shop.png")).convert("RGBA"),4,262)
for x,y,m in((210,120,0),(330,120,1),(210,240,0),(330,240,1)): put(horse.transpose(0) if m else horse,x,y)
g.convert("RGB").resize((1920,1080),0).save(os.path.join(H,"source","Flow_Horses_Base.png")); print(horse.size)
