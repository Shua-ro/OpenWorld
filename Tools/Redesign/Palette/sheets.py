"""One sheet per choice out of look_*.png: left now, right new; town by day, town in the evening, magic gate."""
from PIL import Image
H='Tools/Redesign/Palette/';N=['town_day','town_evening','magic_gate'];I={n:Image.open(f'{H}look_{n}.png') for n in N}
for name,pick in {'A_soft':(1,1,1),'B_strong':(2,2,2),'C_day_strong_night_soft':(2,1,1)}.items():
    o=Image.new('RGB',(3850,3260),(20,20,24))
    for r,(n,k) in enumerate(zip(N,pick)):
        for c,v in((0,0),(1,k)):o.paste(I[n].crop((0,v*1090,1920,v*1090+1080)),(c*1930,r*1090))
    o.save(f'{H}{name}.png',optimize=True)
