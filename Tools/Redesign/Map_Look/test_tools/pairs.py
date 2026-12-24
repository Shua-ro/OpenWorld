import sys
from PIL import Image, ImageDraw, ImageFont
f=ImageFont.truetype('arialbd.ttf',34); O=sys.argv[1]
def pair(name,a,b,la,lb):
    s=Image.new('RGB',(1920,2170),(20,20,24))
    for i,(k,l) in enumerate(((a,la),(b,lb))):
        im=Image.open(k+'.png').convert('RGB'); d=ImageDraw.Draw(im); w=d.textlength(l,font=f)
        d.rectangle((16,16,w+48,68),fill=(20,20,24)); d.text((32,22),l,font=f,fill=(255,255,255)); s.paste(im,(0,i*1090))
    s.save(f'{O}/{name}.png')
pair('1_clearing_night','b_clear','a_clear','BEFORE','AFTER')
pair('2_road_day','b_road','a_road','BEFORE','AFTER')
pair('3_empty_forest_gaps','b_clearedge','a_clearedge','BEFORE','AFTER')
pair('4_ponds_day','b_edge','a_edge','BEFORE','AFTER')
pair('5_night_strength','a_clear','a_clear2','A: SOFT (recommended)','B: STRONG')
pair('6_day_strength','a_road','a_road2','A: SOFT (recommended)','B: STRONG')
