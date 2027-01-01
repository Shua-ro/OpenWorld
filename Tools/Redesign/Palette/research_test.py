"""Research test on real screenshots: palette alone, one pixel size alone, both."""
import sys;sys.path.insert(0,'Tools/Redesign/Palette')
from PIL import Image,ImageDraw,ImageFont
from palette import snap
f=ImageFont.truetype('arialbd.ttf',22)
S={'day':('Tools/Redesign/Ashford_South/game/inn_guild_day.png',(640,400)),'evening':('Tools/Redesign/Ashford_South/game/gate_evening.png',(640,300)),'boss':('Tools/Boss_Lesson/5_Still_Works.png',(300,330))}
def low(im):return im.resize((640,360),Image.NEAREST)
for n,(p,(x,y)) in S.items():
    im=Image.open(p).convert('RGB')
    v=[('Now',im),('Palette only',snap(im,'resurrect-64')),('One pixel size only',low(im).resize((1920,1080),0)),('Both',snap(low(im),'resurrect-64').resize((1920,1080),0))]
    o=Image.new('RGB',(1810,1210))
    for i,(t,q) in enumerate(v):
        c=q.crop((x,y,x+900,y+600));d=ImageDraw.Draw(c);d.rectangle((0,0,16+d.textlength(t,font=f),30),fill=(0,0,0));d.text((8,3),t,font=f,fill='white');o.paste(c,(i%2*910,i//2*610))
        print(n,t,len(q.getcolors(1<<24)))
    o.save(f'Tools/Redesign/Palette/research_{n}.png')
