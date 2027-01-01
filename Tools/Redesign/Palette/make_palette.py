"""Makes our own palette: ramps with cool shadows and warm lights. Writes openworld-64.hex, .gpl and palette.png."""
import math,os
from PIL import Image,ImageDraw,ImageFont
H=os.path.dirname(os.path.abspath(__file__))
# name: (L, chroma, hue) from dark to light, OKLCH
R={
'Dark and cool grey (outline, stone at night)':[(.17,.025,285),(.25,.032,285),(.33,.036,284),(.42,.038,282),(.52,.036,280),(.63,.03,275),(.75,.022,265)],
'Warm stone and bone':[(.36,.022,330),(.46,.022,20),(.57,.025,70),(.67,.035,82),(.77,.042,86),(.87,.04,90),(.96,.02,95)],
'Paving and dirt':[(.34,.035,350),(.43,.042,30),(.52,.05,60),(.61,.058,72),(.70,.064,78),(.79,.066,82)],
'Wood':[(.26,.035,350),(.35,.055,25),(.44,.075,42),(.54,.092,52),(.65,.1,62)],
'Brick and red':[(.33,.08,10),(.42,.12,18),(.52,.155,25),(.64,.17,32)],
'Grass':[(.27,.035,150),(.34,.05,132),(.415,.068,121),(.49,.09,116),(.57,.108,112),(.67,.12,109)],
'Leaves':[(.235,.028,185),(.31,.04,165),(.38,.055,155),(.45,.073,142),(.54,.095,135),(.70,.15,128)],
'Navy and blue (hero hair, cloak, water)':[(.24,.06,275),(.32,.08,268),(.41,.09,262),(.52,.095,255),(.66,.085,245)],
'Magic ice':[(.60,.09,225),(.75,.1,212),(.88,.07,205),(.97,.02,210)],
'Purple':[(.30,.09,300),(.41,.12,303),(.55,.12,308)],
'Pink':[(.55,.13,0),(.70,.13,5)],
'Skin':[(.62,.075,40),(.76,.075,55),(.87,.06,70)],
'Gold and fire':[(.62,.15,52),(.74,.155,68),(.85,.155,88),(.94,.1,100)],
'Acid':[(.45,.08,180),(.65,.12,168)],
}
def rgb(L,C,h):
    a=C*math.cos(math.radians(h));b=C*math.sin(math.radians(h))
    l=(L+.3963*a+.2158*b)**3;m=(L-.1056*a-.0639*b)**3;s=(L-.0895*a-1.2915*b)**3
    v=(4.0767*l-3.3077*m+.2310*s,-1.2685*l+2.6098*m-.3413*s,-.0042*l-.7034*m+1.7076*s)
    return tuple(round(255*max(0,min(1,12.92*x if x<.0031308 else 1.055*x**(1/2.4)-.055))) for x in v)
def main():
    rows={k:[rgb(*c) for c in v] for k,v in R.items()};al=[c for v in rows.values() for c in v]
    assert len(al)==len(set(al))==64,len(al)
    open(H+'/openworld-64.hex','w',newline='\n').write('\n'.join('%02x%02x%02x'%c for c in al)+'\n')
    open(H+'/openworld-64.gpl','w',newline='\n').write('GIMP Palette\nName: OpenWorld 64\nColumns: 8\n#\n'+''.join('%3d %3d %3d %s\n'%(*c,k.split(' (')[0]) for k,v in rows.items() for c in v))
    f=ImageFont.truetype('arial.ttf',24);o=Image.new('RGB',(1120,len(rows)*70+10),(40,40,46));d=ImageDraw.Draw(o)
    for i,(k,v) in enumerate(rows.items()):
        for j,c in enumerate(v):d.rectangle((10+j*70,10+i*70,79+j*70,69+i*70),fill=c)
        d.text((520,26+i*70),k,font=f,fill='white')
    o.save(H+'/palette.png')
if __name__=='__main__':main()
