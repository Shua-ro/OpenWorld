# Flow sheets of Bertram, Bram, Tilly and the innkeeper become exact close-up pixel faces, one fixed colour set per person; no repainting. py -3.14 -B cut.py [folder with the screen reads, only for new sheets]
import os,sys,json
from PIL import Image
H=os.path.dirname(os.path.abspath(__file__)); S=os.path.join(H,"source"); sys.path.insert(0,os.path.join(H,"..","Palette"))
from palette import lab
K=7  # screen pixels per drawn pixel at 1344x756
# sheet: the two screen reads (left half, right half) and the faces in it: top left, top right, bottom left, bottom right
SHEETS={"Flow_1_Bertram":(("1798794697407-z84t04","1798794697407-8nsgbu"),("Bertram_calm","Bertram_appraising",None,None)),
 "Flow_2_Bram":(("1798794697407-4m0weh","1798794697407-kxa1j6"),("Bram_calm","Bram_firm",None,"Bram_fond")),
 "Flow_3_Tilly":(("1798794697406-zhp9tl","1798794697407-0b7eaa"),(None,"Tilly_surprised","Tilly_proud","Tilly_flat")),
 "Flow_4_Innkeeper":(("1798794697406-unjj62","1798794697406-a4kemu"),("Innkeeper_calm",None,"Innkeeper_smile",None)),
 "Flow_5_Redraw_Puzzled_Curious_Approving":(("1798794861930-oemsff","1798794861931-auucti"),("Bram_puzzled","Innkeeper_curious","Bertram_approving",None)),
 "Flow_6_Redraw_Tilly":(("1798794861929-2wsiyp","1798794861930-tfb2pf"),(None,None,"Tilly_calm","Tilly_happy"))}
ORDER={"Bertram":"calm appraising approving","Bram":"calm firm puzzled fond","Tilly":"calm surprised proud flat happy","Innkeeper":"calm curious smile"}
ORDER={p:[p+"_"+m for m in v.split()] for p,v in ORDER.items()}
def stitch(d):
    for n,((l,r),_) in SHEETS.items():
        o=Image.new("RGB",(1344,756))
        try:
            for i,f in enumerate((l,r)): o.paste(Image.open(os.path.join(d,"mcp-claude-in-chrome-blob-"+f+".jpg")).convert("RGB").crop((0,0,672,756)),(i*672,0))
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
                g[x,y]=c
        for (x,y),c in list(g.items()):  # green of the background bleeding into an edge; browns inside stay as drawn
            if c[1]>(c[0]+c[2])//2+4 and any((x+a,y+b) not in g for a in(-1,0,1) for b in(-1,0,1)): g[x,y]=(c[0],(c[0]+c[2])//2+4,c[2])
        out.append(g)
    return out
def palette(p,faces):  # made once from all faces of the person, then fixed
    P=os.path.join(H,"colours.json"); J=json.load(open(P)) if os.path.exists(P) else {}
    if p in J: return [tuple(c) for c in J[p]]
    raw=[c for g in faces for c in g.values()]; n={}
    for c in raw: q=tuple(v//8*8+4 for v in c); n[q]=n.get(q,0)+1
    a=[c for c,k in n.items() for _ in range(max(1,round(k**.5)))]  # rare colours count too
    im=Image.new("RGB",(len(a),1)); im.putdata(a); q=im.quantize(24,method=Image.Quantize.MEDIANCUT,kmeans=10).convert("RGB")
    cs=list({q.getpixel((x,0)) for x in range(len(a))}); L={c:lab(c) for c in n}
    b=max((c for c in n if c[0]>200 and c[0]>c[2]+50),key=n.get); m=[c for c in raw if all(abs(x-y)<=4 for x,y in zip(c,b))]; skin=tuple(sum(v)//len(m) for v in zip(*m)); print(p,"skin",skin)
    d=lambda s,t:sum((x-y)**2 for x,y in zip(s,t)); K0=lab(skin)
    cs=[c for c in cs if d(lab(c),K0)>.0009]+[skin]  # the skin is exact, nothing almost like it beside it
    while len(cs)<44: Q=[lab(c) for c in cs]; e={c:min(d(L[c],t) for t in Q)*min(n[c],12)**.5 for c in n if n[c]>1 and d(L[c],K0)>.0009}; cs.append(max(e,key=e.get))
    J[p]=sorted(cs,key=sum); json.dump(J,open(P,"w")); return J[p]
def face(g,cs):
    xs=[x for x,y in g]; ys=[y for x,y in g]; x0=(min(xs)+max(xs)+1)//2-24; y1=max(ys); o=Image.new("RGBA",(48,48)); d=o.load(); memo={}
    for (x,y),c in g.items():
        X,Y=x-x0,y-y1+47
        if 0<=X<48 and 0<=Y<48:
            if c not in memo: q=lab(c); memo[c]=min(cs,key=lambda t:sum((a-b)**2 for a,b in zip(lab(t),q)))
            d[X,Y]=tuple(memo[c])+(255,)
    return o,(max(xs)-min(xs)+1,max(ys)-min(ys)+1)
if __name__=="__main__":
    if len(sys.argv)>1: stitch(sys.argv[1])
    for d in("faces","final"): os.makedirs(os.path.join(H,d),exist_ok=True)
    G={m:g for n,(_,names) in SHEETS.items() for g,m in zip(cells(n),names) if m}
    for p,ms in ORDER.items():
        cs=palette(p,[G[m] for m in ms]); W=Image.new("RGBA",(384,96*((len(ms)+3)//4)))
        for i,m in enumerate(ms):
            o,s=face(G[m],cs); o=o.resize((96,96),0); o.save(os.path.join(H,"faces",m+".png")); W.paste(o,(i%4*96,i//4*96)); print(m,s)
        W.save(os.path.join(H,"final",p+"_Close_Faces.png")); px=list(W.get_flattened_data()); a=W.resize((192,W.height//2),0).resize(W.size,0)
        print(p,W.size,"even pixels",list(a.get_flattened_data())==px,"alpha",{c[3] for c in px},"colours",len({c for c in px if c[3]}))
