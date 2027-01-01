"""Lists every picture in Assets/_Project/Art and Resources: size, pixels per unit, filter, compression, colours."""
import re, os, sys, csv
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
R='Assets/_Project'
def one(p):
    try: m=open(p+'.meta',encoding='utf8').read()
    except OSError: return None
    g=lambda k,d='?':(re.search(r'^\s*'+k+r': (\S+)',m,re.M) or [0,d])[1]
    comp=re.findall(r'DefaultTexturePlatform.*?textureCompression: (\d)',m,re.S)
    im=Image.open(p); w,h=im.size
    s=im.convert('RGBA'); s.thumbnail((10**6,10**6))
    if w*h>600*600: s=s.crop((w//2-300 if w>600 else 0,h//2-300 if h>600 else 0,min(w,w//2+300),min(h,h//2+300)))
    cols=s.getcolors(10**6) or []
    opaque=[(n,c) for n,c in cols if c[3]>0]; semi=sum(n for n,c in opaque if c[3]<255); tot=sum(n for n,c in opaque) or 1
    return [p[len(R)+1:].replace('\\','/'),w,h,float(g('spritePixelsToUnits','0')),{'0':'Point','1':'Bilinear','2':'Tri'}.get(g('filterMode'),'default'),max(comp or ['?']),g('enableMipMap'),g('maxTextureSize'),len({c[:3] for n,c in opaque}),round(100*semi/tot)]
if __name__=='__main__':
    ps=[os.path.join(d,f) for b in ('Art','Resources') for d,_,fs in os.walk(f'{R}/{b}') for f in fs if f.lower().endswith('.png')]
    with ProcessPoolExecutor(4) as e: rows=[r for r in e.map(one,ps,chunksize=8) if r]
    with open('Tools/Redesign/Pixel_Setup/textures.csv','w',newline='') as f: csv.writer(f).writerows([['file','w','h','ppu','filter','compression','mips','maxsize','colours','semi_transparent_pct']]+sorted(rows))
    from collections import Counter
    print(len(rows)); 
    for i,n in ((3,'ppu'),(4,'filter'),(5,'compression'),(6,'mips')): print(n,Counter(r[i] for r in rows).most_common())
    for r in sorted(rows):
        if r[0].startswith(('Art/World','Art/Character','Art/Enemy','Art/Npc','Art/Tiles')): print(*r)
