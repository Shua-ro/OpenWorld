# Elda's smile for part 5: a few pixels round the mouth of approved cells, nothing else. py -3.14 smile.py -> Art/Npc/Elda/Elda_Smile.png
# 480x96: cells 0 to 3 = Elda_Door 0 to 3 smiling, 4 = Pair_Collar 3 (her grip has loosened) smiling.
import os
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); A=os.path.join(H,"..","..","..","Assets","_Project","Art","Npc","Elda")
door=Image.open(os.path.join(A,"Elda_Door.png")).convert("RGBA"); pair=Image.open(os.path.join(A,"Pair_Collar.png")).convert("RGBA")
out=Image.new("RGBA",(480,96)); LIP=(176,72,84,255)
for c,y in enumerate((53,53,54,54)):                 # with her head down the mouth is one lower
    cell=door.crop((c*96,0,c*96+96,96))
    for p in ((46,y-1),(47,y),(48,y),(49,y-1)): cell.putpixel(p,LIP)
    out.paste(cell,(c*96,0))
cell=pair.crop((288,0,384,96))
for p in ((38,53),(37,53),(36,52)): cell.putpixel(p,LIP)
box=cell.getbbox(); assert box[2]+14<=96,box   # her feet are 14 pixels left of the middle there: moved, so all cells have the same pivot
out.paste(cell.crop((0,0,82,96)),(384+14,0)); out.save(os.path.join(A,"Elda_Smile.png"))
