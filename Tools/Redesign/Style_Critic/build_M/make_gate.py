"""The magic gate's place and the road of the ride in the clearing's colours (card 87). Reads the originals from git, writes the sources RankBuilder copies from. Usage: py -B make_gate.py (repo root), copy the two gate pictures to Art/World/GatePlace, then in Unity Tools > OpenWorld > Ashford > Build Ride To The Gate"""
import sys
sys.path[:0]=['Tools/Redesign/Style_Critic/build_M']; sys.dont_write_bytecode=True
import make
# living grass, half dead grass around the gate, road; the grey dead ground stays. Right side: the clearing's own colours (World/Map/Ground)
MAP={(77,84,36):(101,119,60),(93,97,38):(110,130,65),(107,109,41):(122,143,71),(119,118,49):(132,152,75),(131,130,58):(145,161,80),
     (104,101,59):(112,120,74),(91,90,54):(99,108,67),(76,77,48):(85,94,59),(130,111,80):(173,128,91),(122,103,74):(165,120,85),(101,85,60):(124,86,61)}
def f(c):
    if c[:3] in MAP: return MAP[c[:3]]+(c[3],)
    r,g,b,a=c
    if a and r>g>b and r-b>=36: return (min(255,round(r*1.35)),min(255,round(g*1.165)),min(255,round(b*1.15)),a)     # other road browns
    return c
if __name__=='__main__':
    OUT=sys.argv[1]+'/' if len(sys.argv)>1 else ''                       # a folder: only look; none: write the sources
    for src,p,grow in(('World/GatePlace/Gate_Place_Ground.png','Tools/Redesign/Rank_Unconfirmed/final/Gate_Place_Ground.png',True),('World/GatePlace/Gate_Ground.png','Tools/Redesign/Rank_Unconfirmed/final/Gate_Ground.png',False),('World/Ride/Ride_Road.png','Tools/Redesign/Ride/final/Ride_Road.png',True)):
        s=make.old(src); p=OUT+p.split('/')[-1] if OUT else p; o=make.recolour(s,f); n=0
        if grow:
            live=s.copy(); q=live.load()
            for x in range(s.width):
                for y in range(s.height):
                    if s.getpixel((x,y))[:3] in((104,101,59),(91,90,54),(76,77,48)): q[x,y]=(0,0,0,255)                # nothing blooms on half dead ground
            o,n=make.flowers(o,live)
        o.save(p); print(p,s.size,'flower spots',n,'colours unchanged',sum(k for k,c in o.getcolors(1<<20) if c[3]))
