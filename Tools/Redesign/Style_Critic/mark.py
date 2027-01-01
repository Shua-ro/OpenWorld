"""Draws the numbered marks on real game screenshots and lines up real sprites at game size. No new art. Usage: py -B mark.py (from the repo root)"""
from PIL import Image,ImageDraw,ImageFont
R='Tools/Redesign/';A='Assets/_Project/Art/';O=R+'Style_Critic/'
F=lambda s,b=True:ImageFont.truetype('C:/Windows/Fonts/'+('segoeuib.ttf' if b else 'segoeui.ttf'),s)
RED=(232,48,64)
def box(d,n,x0,y0,x1,y1):
    d.rectangle((x0-2,y0-2,x1+2,y1+2),outline='white',width=8); d.rectangle((x0,y0,x1,y1),outline=RED,width=4)
    d.ellipse((x0-22,y0-22,x0+22,y0+22),fill=RED,outline='white',width=3); d.text((x0,y0),str(n),font=F(28),fill='white',anchor='mm')
def page(name,title,im,notes):
    s=Image.new('RGB',(im.width,im.height+80+44*len(notes)+20),(24,24,30)); d=ImageDraw.Draw(s)
    d.text((24,16),title,font=F(34),fill='white'); s.paste(im,(0,80))
    for i,t in enumerate(notes):
        y=im.height+92+44*i; n,t=t.split('|'); d.text((28,y),n,font=F(28),fill=RED); d.text((66,y),t,font=F(28,False),fill='white')
    s.save(O+name)
def spr(p,b=None,k=3):
    i=Image.open(p).convert('RGBA'); i=i.crop(b) if b else i; i=i.crop(i.getbbox()); return i.resize((round(i.width*k),round(i.height*k)),0)
# 1 two worlds
a=Image.open(R+'Map_Look/8_built_road_day.png').convert('RGB').crop((640,1290,1600,2010)); b=Image.open(R+'Ashford_South/game/inn_guild_day.png').convert('RGB').crop((560,360,1520,1080))
m=Image.new('RGB',(1930,720),'white'); m.paste(a,(0,0)); m.paste(b,(970,0)); d=ImageDraw.Draw(m)
box(d,1,26,250,300,690); box(d,1,1438,305,1630,570); box(d,2,430,230,800,560); box(d,2,1000,190,1350,340)
page('1_Two_Worlds.png','Forest road and Ashford: two different games',m,['1|Trees: leaf by leaf, no black line, mustard yellow. In town: a smooth ball in a black line, dark green.','2|Paths: big soft painted patches. In town: every stone drawn with its own edge.'])
# 2 portraits at talk box size
P=[('Hero now',A+'Character/Portraits/Swordsman_Faces.png',(0,0,400,400)),('Hero new',R+'Hero_Portraits/final/Swordsman_serious.png',None),('Elda',A+'Npc/Elda/Elda_Portraits.png',(0,0,500,500)),('Elda, armour',A+'Npc/Party/Elda_Armour_Quiet.png',None),('Bertram',A+'Npc/Bertram/Bertram_Portrait.png',None),('Innkeeper',A+'Npc/Innkeeper/Innkeeper_Calm.png',None),('Tilly',A+'Npc/Party/Tilly_Calm.png',None)]
m=Image.new('RGB',(1920,380),(56,58,86)); d=ImageDraw.Draw(m)
for i,(n,p,c) in enumerate(P):
    im=Image.open(p).convert('RGBA'); im=im.crop(c) if c else im; im=im.resize((264,264),0 if 'new' in n else Image.BILINEAR if im.width in(400,500) else 0); m.paste(im,(10+i*272,60),im); d.text((142+i*272,350),n,font=F(26),fill='white',anchor='mm')
box(d,1,16,56,270,326); box(d,2,290,56,540,326); box(d,3,562,56,1084,326); box(d,4,1106,56,1906,326)
page('2_Portraits.png','The faces: two ways of drawing today, and the new hero makes a third',m,['1|Hero now: smooth painting, tan skin, thin adult face.','2|Hero new (approved, not in the game yet): blocks 3 times as large as on everyone else. He cannot stand beside 3 or 4.','3|Elda: smooth painting like the old hero, about 50,000 to 80,000 colours in the files.','4|Others: clean pixel portraits, 30 to 50 colours, soft brown line. The best set in the game.'])
# 3 everything shouts
m=Image.open(R+'Ashford_South/game/inn_guild_day.png').convert('RGB'); d=ImageDraw.Draw(m)
box(d,1,905,478,1012,604); box(d,2,1050,210,1600,520); box(d,3,40,560,480,960); box(d,4,690,860,1010,1010)
page('3_Everything_Shouts.png','Nothing is allowed to be quiet',m,['1|The hero: dark hair, grey hoodie. As light as the paving, and with the same black line as the houses.','2|The guild: each stone, beam and window drawn with full care. It beats the hero.','3|Paving: hundreds of outlined stones, all equally important.','4|The grass next to it has almost no drawing at all. So detail follows the picture, not what matters in play.'])
# 4 field
m=Image.open('Tools/Playtest_27_31/pack_large.png').convert('RGB'); d=ImageDraw.Draw(m)
box(d,1,455,500,545,580); box(d,1,405,350,460,402); box(d,2,1020,200,1540,520); box(d,3,918,476,1002,606); box(d,4,1615,700,1800,950)
page('4_Field.png','The first field: four hands drew this',m,['1|Slimes: toy colours, 5 to 8 flat tones, no dark line.','2|Grass: large soft camouflage patches. They look like a blurred photo, not like grass.','3|Hero: small careful strokes and a dark line.','4|Warp stone: smooth and grey, soft brown line, light glow.'])
# 5 doors
c=Image.open(R+'Ashford_South/game/inn_guild_day.png').convert('RGB').crop((420,240,1500,620)).resize((1920,676),0); k=1920/1080; d=ImageDraw.Draw(c)
Q=lambda n,a,b,e,f:box(d,n,(a-420)*k,(b-240)*k,(e-420)*k,(f-240)*k)
Q(1,576,404,635,490); Q(2,928,484,994,597); Q(3,1316,308,1444,498)
page('5_Doors.png','Sizes do not agree',c,['1|Inn door: about 29 pixels high.','2|Hero: about 38 pixels high. He is taller than the door he goes through.','3|Guild door, next building: about 63 pixels high.'])
# 6 creatures side by side, all in game size
L=[('Slime',A+'Enemy/Slime/Slime_Medium_Blue.png',(0,0,32,32),3),('Old Gulper',A+'Enemy/Boss/OldGulper.png',(0,0,192,144),3),('Hero',A+'Character/Hero/Body_Boots.png',(0,0,96,96),3),('Skeleton',A+'Enemy/Skeleton/Skeleton_Warrior.png',(0,0,96,96),3),('Giant',A+'Enemy/Skeleton/Skeleton_Giant.png',(0,0,144,144),3),('Ashford tree',A+'World/Ashford/Tree_Large.png',None,3),('Forest tree',A+'Tiles/TopdownBasic/TX Plant.png',(0,0,160,160),3)]
I=[(n,spr(p,b,k)) for n,p,b,k in L]; W=sum(max(i.width,150) for _,i in I)+40*(len(I)+1); m=Image.new('RGB',(max(W,1700),520),(92,104,84)); d=ImageDraw.Draw(m); x=40; B={}
for n,i in I:
    w=max(i.width,150); m.paste(i,(x+(w-i.width)//2,450-i.height),i); d.text((x+w//2,485),n,font=F(26),fill='white',anchor='mm'); B[n]=(x+(w-i.width)//2-6,444-i.height,x+(w+i.width)//2+6,456); x+=w+40
box(d,1,*B['Slime']); box(d,2,*B['Old Gulper']); box(d,3,*B['Skeleton']); box(d,3,*B['Giant']); box(d,4,*B['Ashford tree']); box(d,4,*B['Forest tree'])
page('6_Side_By_Side.png','Real sprites, drawn at one pixel size (skeletons at the size card 86 gives them)',m,['1|Slime: simple toy, no dark line.','2|Old Gulper, its own family: glossy, realistic, black line.','3|Skeletons: dry and scratchy. About half of their pixels are single specks; the slime has 15 percent.','4|Two trees of one world. One is nearly twice as large and has another light and colour.'])
# 7 interface
m=Image.open('Tools/Boss_Lesson/5_Still_Works.png').convert('RGB'); d=ImageDraw.Draw(m)
box(d,1,26,30,490,138); box(d,2,1622,28,1894,298); box(d,3,812,952,1108,1002); box(d,4,612,758,1308,822); box(d,5,1420,986,1890,1052)
page('7_Interface.png','The interface: five kinds of box in one picture',m,['1|Life bar: thick cream frame, the brightest thing on the screen.','2|Map: same frame, but open and unfinished at two sides.','3|Boss name: flat brown box without a frame.','4|Spoken line: see-through black strip.','5|Skill slots: thin cream line, brown inside.'])
