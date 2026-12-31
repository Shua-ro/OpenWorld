"""Pose guides for Google Flow: every cell holds the approved skeleton; Flow changes only the pose. Six columns, two rows, feet on one line."""
from PIL import Image
W={"Warrior":(384,216,5),"Archer":(384,216,5),"Mage":(384,216,5),"Giant":(480,270,4)}
def ember(s,x,y):
    for i,j,c in((0,0,(255,206,96)),(1,0,(240,130,40)),(0,1,(240,130,40)),(1,1,(200,80,30))): s.putpixel((x+i,y+j),c+(255,))
def views(n):
    v=[Image.open(f"views/{n}_{k}.png") for k in("front","side","back")]
    if n=="Mage": ember(v[0],29,11); ember(v[1],29,10); ember(v[2],3,10)
    return v
if __name__=="__main__":
    for n,(w,h,z) in W.items():
        o=Image.new("RGB",(w,h),(0,255,0)); cw,ch=w//6,h//2; v=views(n)
        for i in range(12):
            s=v[i%3 if i<9 else 0]; x=(i%6)*cw+cw//2; y=(i//6+1)*ch-6
            o.paste(s,(x-s.width//2,y-s.height),s)
        o.resize((w*z,h*z),0).save(f"source/Poses_{n}.png"); print(n,o.size)
