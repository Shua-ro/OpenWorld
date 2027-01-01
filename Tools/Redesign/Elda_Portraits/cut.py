# Elda's Flow sheets become exact close-up pixel faces in one fixed set of her colours; no repainting. py -3.14 -B cut.py [folder with the screen reads, only for new sheets]
import os,sys,json
from PIL import Image,ImageDraw,ImageFont
H=os.path.dirname(os.path.abspath(__file__)); S=os.path.join(H,"source"); sys.path.insert(0,os.path.join(H,"..","Palette"))
from palette import lab
K=7  # screen pixels per drawn pixel at 1344x756
# sheet: the two screen reads (left half, right half) and the faces in it: top left, top right, bottom left, bottom right
SHEETS={"Flow_1_Smile_Unimpressed_Sad_Commanding":(("1798793234839-ydne1y","1798793234839-nixmgq"),("polite_smile","unimpressed","sad",None)),
 "Flow_2_Determined_Cold_Anxious":(("1798793901077-24hq18","1798793901077-qfwcbc"),(None,"determined","cold","anxious")),
 "Flow_3_Sweet_Hidden":(("1798793901077-kmx9xv","1798793901077-p13sp3"),("sweet_smile","hidden_shadow",None,"hidden_back")),
 "Flow_4_Armour":(("1798793901077-xqcj40","1798793901077-pesau1"),("armour_quiet",None,"armour_smile","armour_glare")),
 "Flow_5_Redraw_Commanding_Dry":(("1798793998056-yu4u05","1798793998056-l5w4p1"),(None,"armour_dry","commanding",None)),
 "Flow_6_Tear_Takes":(("1798794136336-kwbnw8","1798794136336-3djiwr"),("hidden_tears",None,None,None))}
ORDER="polite_smile unimpressed commanding determined sad cold anxious sweet_smile hidden_shadow hidden_tears hidden_back armour_quiet armour_dry armour_smile armour_glare".split()
if __name__=="__main__" and len(sys.argv)>1:
    for n,((l,r),_) in SHEETS.items():
        o=Image.new("RGB",(1344,756))
        try:
            for i,f in enumerate((l,r)): o.paste(Image.open(os.path.join(sys.argv[1],"mcp-claude-in-chrome-blob-"+f+".jpg")).convert("RGB").crop((0,0,672,756)),(i*672,0))
            o.save(os.path.join(S,n+".png"))
        except FileNotFoundError: print("no screen read for",n)
def cells(n):
    im=Image.open(os.path.join(S,n+".png")).convert("RGB"); p=im.load(); w,h=96,54; out=[]
    for i in range(4):
        g={}
        for y in range(h):
            for x in range(w):
                X,Y=x+i%2*w,y+i//2*h
                v=[p[min(1343,int((X+a)*K)),min(755,int((Y+b)*K))] for a in(.35,.5,.65) for b in(.35,.5,.65)]
                c=tuple(sorted(t)[4] for t in zip(*v))
                if c[1]>max(c[0],c[2])+40: continue
                if max(c)<190 and c[1]>c[2]+6: c=(c[0],c[2],c[2])  # green of the background bleeding into a dark edge
                g[x,y]=c
        out.append(g)
    return out
PAL=os.path.join(H,"colours.json")
def palette():  # made once from all sheets, then fixed, so every face shares it; her hair's stray purple is left out
    if os.path.exists(PAL): return [tuple(c) for c in json.load(open(PAL))]
    a=[c for n in SHEETS for g in cells(n) for c in g.values() if not(c[2]>c[1]+30 and c[2]>c[0]-50)]; raw=a
    n={}  # rare colours count too (square root), or the hair takes all places and her eyes and lips turn gray
    for c in a: q=tuple(v//8*8+4 for v in c); n[q]=n.get(q,0)+1
    a=[c for c,k in n.items() for _ in range(max(1,round(k**.5)))]
    im=Image.new("RGB",(len(a),1)); im.putdata(a); q=im.quantize(24,method=Image.Quantize.MEDIANCUT,kmeans=10).convert("RGB")
    cs=list({q.getpixel((x,0)) for x in range(len(a))}); L={c:lab(c) for c in n}
    b=max((c for c in n if c[0]>200),key=n.get); m=[c for c in raw if all(abs(x-y)<=4 for x,y in zip(c,b))]; skin=tuple(sum(v)//len(m) for v in zip(*m)); print('skin',skin)
    cs=[c for c in cs if sum((x-y)**2 for x,y in zip(lab(c),lab(skin)))>.0009]+[skin]  # her skin is exact, nothing almost like it beside it
    while len(cs)<44:  # then the colour served worst is added, again and again: eye teal, steel, the tear
        P=[lab(c) for c in cs]; e={c:min(sum((a-b)**2 for a,b in zip(L[c],t)) for t in P)*min(n[c],12)**.5 for c in n if n[c]>1 and sum((a-b)**2 for a,b in zip(L[c],lab(skin)))>.0009}; cs.append(max(e,key=e.get))
    cs=sorted(cs,key=sum); json.dump(cs,open(PAL,"w")); return cs
def face(g,cs,memo={}):
    xs=[x for x,y in g]; ys=[y for x,y in g]; x0=(min(xs)+max(xs)+1)//2-24; y1=max(ys)
    o=Image.new("RGBA",(48,48)); d=o.load()
    for (x,y),c in g.items():
        X,Y=x-x0,y-y1+47
        if 0<=X<48 and 0<=Y<48:
            if c not in memo: q=lab(c); memo[c]=min(cs,key=lambda t:sum((a-b)**2 for a,b in zip(lab(t),q)))
            d[X,Y]=memo[c]+(255,)
    return o,(max(xs)-min(xs)+1,max(ys)-min(ys)+1)
if __name__=="__main__":
    cs=palette(); F=os.path.join(H,"faces"); os.makedirs(F,exist_ok=True); print(len(cs),"colours")
    for n,(_,names) in SHEETS.items():
        for g,m in zip(cells(n),names):
            if m: o,s=face(g,cs); o.resize((96,96),0).save(os.path.join(F,"Elda_"+m+".png")); print(m,s,len({c for c in o.get_flattened_data() if c[3]}))
    W=Image.new("RGBA",(384,384))
    for i,m in enumerate(ORDER): W.paste(Image.open(os.path.join(F,"Elda_"+m+".png")),(i%4*96,i//4*96))
    os.makedirs(os.path.join(H,"final"),exist_ok=True); W.save(os.path.join(H,"final","Elda_Close_Faces.png"))
    a=W.resize((192,192),0).resize((384,384),0); print("even pixels",list(a.get_flattened_data())==list(W.get_flattened_data()),"alpha",{c[3] for c in W.get_flattened_data()},"colours",len({c for c in W.get_flattened_data() if c[3]}))
