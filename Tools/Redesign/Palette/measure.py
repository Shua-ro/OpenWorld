"""Measures real game screenshots and art: colours, closeness to a palette, lightness and colour strength of hero and ground."""
import csv,collections,glob,os,statistics as st
from PIL import Image
R='Tools/Redesign/'
def lab(c):
    l=[(v/255/12.92 if v<=10 else ((v/255+.055)/1.055)**2.4) for v in c]
    a=.4122*l[0]+.5363*l[1]+.0515*l[2]; b=.2119*l[0]+.6807*l[1]+.1074*l[2]; d=.0883*l[0]+.2817*l[1]+.63*l[2]
    a,b,d=(x**(1/3) for x in(a,b,d))
    return(.2105*a+.7936*b-.0041*d,1.978*a-2.4286*b+.4506*d,.0259*a+.7828*b-.8087*d)
def crop(p,box=None):
    im=Image.open(p).convert('RGB'); return im.crop(box) if box else im
print('SCREENS (HUD cut off): colours, colours needed for 90% of the picture')
for p in [R+'Ashford_South/game/inn_guild_day.png',R+'Ashford_South/game/gate_day.png',R+'Ashford_South/game/gate_evening.png',R+'Map_Look/8_built_road_day.png',R+'Map_Look/7_built_clearing_night.png','Tools/Boss_Lesson/5_Still_Works.png',R+'Inn/game/1_ground_evening.png',R+'Armour_Shop/game/Game_Room_Day.png']:
    im=Image.open(p).convert('RGB'); y0=1090 if im.size[1]>2000 else 0
    im=im.crop((500,y0+170,1500,y0+900)); c=sorted((n for n,_ in im.getcolors(1<<24)),reverse=True)
    t=sum(c);s=0
    for i,n in enumerate(c):
        s+=n
        if s>=.9*t:break
    print(os.path.basename(p),im.size,len(c),i+1)
print('HERO vs GROUND in Ashford (OKLab L mean/spread, chroma)')
im=Image.open(R+'Ashford_South/game/inn_guild_day.png').convert('RGB')
for n,b in {'hero':(930,488,992,596),'path':(1000,570,1500,700),'grass':(700,740,1020,900),'guild front':(900,200,1180,520),'inn':(440,140,790,490),'roof':(900,60,1150,190)}.items():
    q=[lab(x) for _,x in [(0,v) for v in im.crop(b).get_flattened_data()]]
    L=[x[0] for x in q]; C=[(x[1]**2+x[2]**2)**.5 for x in q]
    print(f'{n:12} L {st.mean(L):.2f} spread {st.pstdev(L):.3f} chroma {st.mean(C):.3f}')
g=collections.defaultdict(list)
for r in csv.DictReader(open(R+'Pixel_Setup/textures.csv',encoding='utf8')):
    k='/'.join(r['file'].split('/')[1:3]); g[k].append(r)
print('ART by folder: files, ppu, filter, median and max colours')
for k,v in sorted(g.items()):
    c=[int(x['colours']) for x in v]
    print(k,len(v),dict(collections.Counter(x['ppu'] for x in v)),dict(collections.Counter(x['filter'] for x in v)),st.median(c),max(c),max(v,key=lambda x:int(x['colours']))['file'].split('/')[-1])
