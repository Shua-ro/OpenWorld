"""Clearing and Ashford street next to each other: today above, "meet in the middle" below. Run after meet.py, from the repo root"""
from PIL import Image,ImageDraw,ImageFont
D='Tools/Redesign/Style_Critic/trial_M/'; f=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',34); s=Image.new('RGB',(2580,1580),(26,25,32)); d=ImageDraw.Draw(s)
for i,n in enumerate(('field','street')):
    b=Image.open(D+f'Today_And_Middle_{n}.png')
    for j,t in enumerate(('TODAY','MEET IN THE MIDDLE')):
        p=b.crop((0,1140*j+60,1920,1140*j+1140)).resize((640,360),0).resize((1280,720),0); s.paste(p,(1300*i,790*j+64)); d.text((1300*i+14,790*j+10),t+(': clearing' if n=='field' else ': Ashford'),font=f,fill='white')
s.save(D+'Both_Places.png')
