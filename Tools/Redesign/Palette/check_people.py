"""Are the people in the pictures drawn 1 sheet pixel to 1 art pixel? Matches sheet frames against the 640x360 screenshots."""
import sys;sys.path.insert(0,'Tools/Redesign/Pixel_Setup')
from PIL import Image
from mockup import small
A='Assets/_Project/Art/';S='Tools/Redesign/'
def fit(pic,sheet,rows,box,cols,scale=1):
    p=pic.load();best=(9,)
    for r in rows:
        for c in range(cols):
            f=Image.open(A+sheet).convert('RGBA').crop((c*96,r*96,c*96+96,r*96+96));b=f.getbbox()
            if not b:continue
            f=f.crop(b)
            if scale!=1:f=f.resize((round(f.width*scale),round(f.height*scale)),0)
            q=f.load();pts=[(x,y,q[x,y]) for x in range(f.width) for y in range(f.height) if q[x,y][3]==255]
            for ox in range(box[0],box[2]-f.width+1):
                for oy in range(box[1],box[3]-f.height+1):
                    # dark pixels of the sheet must be dark in the picture, light ones light: correlation
                    n=len(pts);a=[sum(t[2][:3]) for t in pts];v=[sum(p[ox+t[0],oy+t[1]]) for t in pts];ma=sum(a)/n;mv=sum(v)/n
                    s=sum((i-ma)*(j-mv) for i,j in zip(a,v));d=(sum((i-ma)**2 for i in a)*sum((j-mv)**2 for j in v))**.5 or 1
                    if 1-s/d<best[0]:best=(1-s/d,r,c,ox,oy)
    return f'match {1-best[0]:.3f} row,frame,x,y {best[1:]}'
J={'town':(S+'Ashford_South/game/gate_day.png','Character/Hero/Body.png',[0],(286,152,330,206),3),
'hero':(S+'Rank_Unconfirmed/game/5_Gate_Evening.png','Character/Hero/Body_Boots.png',[3],(266,154,312,206),3),
'elda':(S+'Rank_Unconfirmed/game/5_Gate_Evening.png','Npc/Party/Elda_Armour.png',[3],(322,142,366,202),3)}
pic,sh,rows,box,cols=J[sys.argv[1]];im=small(Image.open(pic).convert('RGB'))
for s in(1,2/3):print(sys.argv[1],'scale',round(s,2),fit(im,sh,rows,box,cols,s))
