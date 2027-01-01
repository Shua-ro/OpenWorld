"""Measures how each sprite is drawn: outline, fine detail, contrast, colour strength. Usage: py -3.14 -B measure.py (from the repo root)"""
import statistics
from PIL import Image
A='Assets/_Project/Art/'
# name, file, crop box or None (one frame or one clean piece)
L=[('Hero','Character/Hero/Body_Boots.png',(0,0,96,96)),('Elda (dress)','Npc/Elda/Elda_Walk.png',(0,0,96,96)),('Elda (armour)','Npc/Party/Elda_Armour.png',(0,0,96,96)),
('Tilly','Npc/Party/Tilly.png',(0,0,96,96)),('Bertram','Npc/Bertram/Bertram.png',(0,0,96,96)),('Guard, old','World/Ashford/People/Guard3_Old.png',(0,0,96,96)),('Market woman','World/Ashford/People/Market_Woman.png',(0,0,96,96)),
('Slime small blue','Enemy/Slime/Slime_Small_Blue.png',(0,0,32,32)),('Slime medium blue','Enemy/Slime/Slime_Medium_Blue.png',(0,0,32,32)),('Old Gulper','Enemy/Boss/OldGulper.png',(0,0,192,144)),
('Skeleton warrior','Enemy/Skeleton/Skeleton_Warrior.png',(0,0,96,96)),('Skeleton giant','Enemy/Skeleton/Skeleton_Giant.png',(0,0,144,144)),('Necromancer','Enemy/Boss/Necromancer.png',(0,0,128,128)),
('Tree, Ashford','World/Ashford/Tree_Large.png',None),('Tree, forest','Tiles/TopdownBasic/TX Plant.png',(0,0,160,160)),('Bush, Ashford','World/Ashford/Bush.png',None),('Shrub (hedge)','World/Ashford/Shrub.png',None),('Dead tree, gate place','World/GatePlace/Dead_Tall.png',None),
('Inn','World/Ashford/Inn.png',None),('Guild','World/Ashford/Adventurers_Guild.png',None),('Brick house','World/Ashford/House_Brick_South.png',None),('Tall house','World/Ashford/House_Tall_South.png',None),('Elda shop','World/Ashford/Elda_Shop.png',None),
('Barrels','World/Ashford/Barrels.png',None),('Lamp','World/Ashford/Lamp.png',None),('Warp stone','World/Clearing/WarpStone.png',None),
('Leather vest icon','Items/Armour/WornLeatherVest.png',None),('Health potion','Items/HealthPotion.png',None),('Tome icon','Items/Tomes/TomeWhirlwind.png',None),('Ring icon','Items/Rings/AmethystRing.png',None),('Slime gel','Items/Materials/SlimeGel.png',None)]
def one(p,box):
    im=Image.open(A+p).convert('RGBA'); im=im.crop(box) if box else im
    b=im.getbbox()
    if not b: return None
    im=im.crop(b); w,h=im.size; q=im.load()
    ok=lambda x,y:0<=x<w and 0<=y<h and q[x,y][3]>229
    lum=lambda c:(.299*c[0]+.587*c[1]+.114*c[2])/255
    far=lambda a,b:sum(abs(a[i]-b[i]) for i in range(3))>30
    edge=[];inner=[];lone=0
    for y in range(h):
        for x in range(w):
            if not ok(x,y): continue
            if ok(x-1,y) and ok(x+1,y) and ok(x,y-1) and ok(x,y+1):
                inner.append(q[x,y]); lone+=far(q[x,y],q[x-1,y]) and far(q[x,y],q[x+1,y])
            else: edge.append(lum(q[x,y]))
    if not inner: return None
    sat=statistics.mean((max(c[:3])-min(c[:3]))/255 for c in inner)
    return w,h,sum(v<.17 for v in edge)/len(edge),lone/len(inner),statistics.pstdev(map(lum,inner)),sat,len({c[:3] for c in inner})
if __name__=='__main__':
    print('| Picture | Size | Dark outline | Single pixels | Contrast inside | Colour strength | Colours |\n|---|---|---|---|---|---|---|')
    for n,p,b in L:
        try: r=one(p,b)
        except OSError: r=None
        print(f'| {n} | '+('missing |' if r is None else f'{r[0]}x{r[1]} | {r[2]:.0%} | {r[3]:.0%} | {r[4]:.2f} | {r[5]:.2f} | {r[6]} |'))
