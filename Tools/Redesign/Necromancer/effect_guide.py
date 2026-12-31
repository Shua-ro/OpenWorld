"""Guide for the bone hands: the five pictures of the mage's fire (approved, card 70), 3 on top, 2 below. 192x108 drawn pixels, 10 px each."""
from PIL import Image
b=Image.open("../Skeletons/Skeleton_Burst.png").convert("RGBA"); o=Image.new("RGB",(192,108),(0,255,0))
for i,(x,y) in enumerate(((32,40),(96,40),(160,40),(64,94),(128,94))):
    s=b.crop((i*56,0,i*56+56,56)); o.paste(s,(x-28,y-42),s)
o.resize((1920,1080),0).save("source/Guide_Hands.png")
