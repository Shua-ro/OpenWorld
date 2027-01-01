# Elda's close-up faces for the eye: new under today's, and in the real dialogue box beside the hero. py -3.14 -B preview.py first|all
import os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
H=os.path.dirname(os.path.abspath(__file__)); os.chdir(os.path.join(H,"..","..",".."))
src=open("Tools/Redesign/Dialogue_Polish/mock.py",encoding="utf8").read(); exec(src[:src.index("def pairs(")].replace("back=(48,52,80)","back=(47,73,123)"))
BLUE=(47,73,123); A="Assets/_Project/Art/"
big=lambda p:Image.open(p).convert("RGBA").resize((288,288),0)
new=lambda n:big(os.path.join(H,"faces",f"Elda_{n}.png")); him=lambda n:big(f"Tools/Redesign/Hero_Portraits/final_B/Swordsman_{n}.png")
E12="polite_smile sweet_smile cold stunned unimpressed commanding sad determined embarrassed teasing anxious upset".split(); HID="hidden_turned hidden_shadow hidden_tears hidden_back".split()
def today(n):
    import glob
    if n.startswith("armour"): im=Image.open(glob.glob(A+"**/Elda_Armour_"+n[7:].title()+".png",recursive=True)[0]).convert("RGBA"); return im.resize((288,288),1)
    im=Image.open(A+"Npc/Elda/"+("Elda_Hidden.png" if n in HID else "Elda_Expressions.png")).convert("RGBA"); s=500
    i=(HID if n in HID else E12).index(n); return im.crop((i%6*s+40,i//6*s+20,i%6*s+460,i//6*s+440)).resize((288,288),1)
scene=Image.open("Tools/Redesign/Pixel_Setup/town_day_B.png").convert("RGB").crop((0,1090,1920,2120))
def inbox(n,l,h): w=Image.new("RGB",(1920,1080)); w.paste(scene,(0,0)); return box(w,"Elda",l,new(n),other=him(h)).crop((0,0,1920,1030))
if __name__=="__main__":
    if sys.argv[1]=="first":
        N=["polite_smile","unimpressed","sad","commanding"]; o=Image.new("RGB",(1920,1030+880),(38,34,42)); o.paste(inbox("unimpressed","What are you staring at?","deadpan"),(0,0))
        for i,n in enumerate(N):
            x=390+i*380; text(o,(x+6,1050),n.replace("_"," "),(240,230,210),k=3); portrait(o,x,1115,today(n),False,(48,52,80)); portrait(o,x,1500,new(n),False,BLUE)
        text(o,(60,1240),"Today",(240,230,210),k=3); text(o,(60,1625),"New",(240,230,210),k=3); o.save(os.path.join(H,"First_Four.png"))
    else:
        from cut import ORDER
        o=Image.new("RGB",(5*380+40,3*420+10),(38,34,42))
        for i,n in enumerate(ORDER): x,y=30+i%5*380,70+i//5*420; text(o,(x+6,y-62),n.replace("_"," "),(240,230,210),k=3); portrait(o,x,y,new(n),False,BLUE)
        o.save(os.path.join(H,"All_15.png"))
        L=[("polite_smile","You will find Ashford very dull, I am afraid.","tired"),("commanding","Do not touch anything.","awkward"),("armour_dry","That strap is held on by hope.","deadpan"),("hidden_back","I am glad you are alive.","sorrow")]
        o=Image.new("RGB",(1920,1030+3*330),(20,18,24))
        for i,(n,l,h) in enumerate(L): w=inbox(n,l,h); o.paste(w if i==0 else w.crop((0,705,1920,1030)),(0,0 if i==0 else 1030+(i-1)*330))
        o.save(os.path.join(H,"In_The_Box.png"))
