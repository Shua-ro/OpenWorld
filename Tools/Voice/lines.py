# Every spoken line of the game -> LINES.csv: what to record, in the order of the story, and what the file must be called.
# Run again after a recording is added or a talk is changed: py Tools/Voice/lines.py
import csv, glob, os, re
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..",".."); os.chdir(R)
D="Assets/_Project/Dialogue/Resources/Talks/"; V="Assets/_Project/Resources/Voice/"
plain=lambda x:re.sub(r"\s+"," ",re.sub(r"</?i>|\*","",x)).strip()
script="".join(plain(open(f,encoding="utf8").read())+" " for f in("Clearing_Script.md","Ashford_Script.md"))
talks=[]
people=sorted((l.split("|")[0].strip() for l in open(D+"People.txt",encoding="utf8") if l.strip() and l[0]!="#"),key=len,reverse=True)
faces=dict(re.findall(r"(?m)^(\w[^|\n]*?) \|.*?faces (\w+)",open(D+"People.txt",encoding="utf8").read()))
for f in glob.glob(D+"*/*.txt"): # the format: Tools/Dialogue_System/RULES.md
    for block in re.split(r"(?m)^== ",open(f,encoding="utf8").read().replace("\r",""))[1:]:
        head,*body=block.split("\n"); name=os.path.basename(f)[:-4]+"_"+head.strip(); rows=[]
        if "@summary" in body: continue
        for l in body:
            if l[:1] in (" ","\t") and l.strip() and rows: rows[-1][2]=plain(rows[-1][2]+" "+l)
            elif l and l[0] not in "#@- \t":
                left,w=l.split(":",1); who=next(p for p in people if left==p or left.startswith((p+" ",p+"?")))
                face=left[len(who):].lstrip("?").strip(); rows.append([who,faces[who]+"_"+face if face else "",plain(w)])
        rows=[("" if who=="Narrator" else who,face,w) for who,face,w in rows]
        at=min([script.find(w) for _,_,w in rows if len(w)>7 and script.find(w)>=0] or [10**9])
        talks.append((at,name,rows))
after=min(a for a,n,_ in talks if n=="Clearing_Level")+1 # said aloud after the blue screen
talks=[(after if n=="Clearing_AfterScreen" else a,n,r) for a,n,r in talks]
out=[]; have=set(os.path.splitext(x)[0] for x in os.listdir(V) if x.endswith((".mp3",".wav",".ogg"))) if os.path.isdir(V) else set()
for at,name,rows in sorted(talks):
    for i,(who,face,w) in enumerate(rows):
        thought=w.startswith("(") and w.endswith(")"); f=f"{name}_{i+1}"
        note=("with a subtitle, 7 seconds after the blue screen","with a subtitle, 5 seconds after the first one ends")[i] if name=="Clearing_AfterScreen" else "contains the player's name: do not record" if "{name}" in w else "stop at the blocked word, the game plays the static" if "\u25a0" in w else "a silence: nothing to record" if not re.search(r"\w",w) else "cut off suddenly" if w.rstrip(")").endswith("--") else ""
        out.append((f,"Hero" if who=="You" else "Elda" if "Elda" in face else who or "(no speaker)","thought" if thought else "spoken",face.split("_",1)[-1],w.strip("()") if thought else w,note,"no" if at==10**9 or name=="Clearing_AfterScreen" else "yes","recorded" if f in have else ""))
with open("Tools/Voice/LINES.csv","w",newline="",encoding="utf-8-sig") as o:
    c=csv.writer(o); c.writerow(("File name","Speaker","Kind","Face","Words","Watch out","In a locked script","Status")); c.writerows(out)
print(len(out),"lines,",sum(r[7]!="" for r in out),"recorded"); lost=have-{r[0] for r in out}
if lost: print("Recordings no line asks for:",sorted(lost))
