# Guide for Google Flow: his real face and his small sprite side by side on green. py -3.14 -B guides.py
import os,sys
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(H,"..","Hero_Faces"))
from guides import drawn
R=os.path.join(H,"../../../Assets/_Project/Art/")
o=Image.new("RGBA",(1920,1080),(0,255,0,255))
f=drawn("Swordsman_Faces.png",0).resize((960,960),0); o.alpha_composite(f,(20,120))
b=Image.open(R+"Character/Hero/Body_Boots.png").convert("RGBA").crop((32,32,64,80)).resize((640,960),0); o.alpha_composite(b,(1160,60))
o.convert("RGB").save(os.path.join(H,"source","Guide_Face_And_Sprite.png"))
