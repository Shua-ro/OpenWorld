"""Elda_Walk_Shadow.png: the game's Elda_Walk.png with the approved 'shadow' face on every front and side picture. The back row is untouched.
Her head in the walk is Elda.png pasted 24 from the left and 32 from the top, 1 lower in the breathing cells; the left row is the right row mirrored."""
import os
from PIL import Image
import faces as f
walk=Image.open(f.P+'Assets/_Project/Art/Npc/Elda/Elda_Walk.png').convert('RGBA');out=walk.copy();base=f.SRC
patch=f.block('shadow')
def cells(sheet,oy): return {(x,y):sheet.getpixel((x,y+oy)) for y in range(48) for x in range(48)}
bad=0
for row,oy,mirror in ((0,0,0),(1,48,1),(2,48,0)):
    old,new=cells(base,oy),cells(patch,oy);diff=[k for k in old if old[k]!=new[k]]
    blink=cells(base.crop((96,0,144,96)),oy)
    for col in range(9):
        at=lambda x,y,dy: (col*96+(95-24-x if mirror else 24+x),row*96+32+y+dy)
        hits=[(sum(walk.getpixel(at(x,y,dy))!=ref[x,y] for x,y in diff),dy,b) for dy in (-2,-1,0,1,2) for b,ref in ((0,old),(1,blink))]
        miss,dy,b=min(hits)
        if miss: bad+=1
        print('row',row,'col',col,'lower by',dy,'blink' if b else '','wrong pixels',miss)
        for x,y in new:
            if old[x,y]!=new[x,y] or (b and blink[x,y]!=new[x,y] and 12<=y<=22 and 18<=x<=29): out.putpixel(at(x,y,dy),new[x,y])
out.save(f.H+'/Elda_Walk_Shadow.png');print(out.size,'cells that did not match:',bad)
n=0
for y in range(384):
    for x in range(864):
        if out.getpixel((x,y))!=walk.getpixel((x,y)):
            cx,cy=x%96,y%96;cx=95-cx if y//96==1 else cx
            if y>=288 or not(18<=cx-24<=29 and 12<=cy-32<=23): n+=1
print('changed outside the face',n,'| shape same',out.getchannel('A').tobytes()==walk.getchannel('A').tobytes(),'| back row same',out.crop((0,288,864,384)).tobytes()==walk.crop((0,288,864,384)).tobytes(),'| new colours',len({p for _,p in out.getcolors(9999)}-{p for _,p in base.getcolors(9999)}-{p for _,p in walk.getcolors(9999)}))
W=Image.new('RGBA',(9*48,4*52),(80,76,68,255))
for r in range(4):
    for c in range(9): W.alpha_composite(out.crop((c*96+24,r*96+30,c*96+72,r*96+82)),(c*48,r*52))
W.resize((W.width*3,W.height*3),0).convert('RGB').save(f.H+'/Walk_Shadow_Preview.png')
