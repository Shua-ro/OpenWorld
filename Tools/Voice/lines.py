# Every spoken line of the game -> LINES.csv: what to record, in the order of the story, and what the file must be called.
# Run again after a recording is added or a conversation is rebuilt: py Tools/Voice/lines.py
import csv, glob, os, re
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..",".."); os.chdir(R)
D="Assets/_Project/Dialogue/"; V="Assets/_Project/Resources/Voice/"
faces={}
for m in glob.glob("Assets/_Project/Art/**/*.png.meta",recursive=True):
    t=open(m,encoding="utf8").read()
    if "Swordsman_" not in t and "Elda_" not in t: continue
    g=re.search(r"guid: (\w+)",t).group(1)
    for n,i in re.findall(r"name: (\S+)\n(?:.*\n)*?\s+internalID: (-?\d+)",t): faces[g,i]=n
def unquote(x):
    x=re.sub(r"\n\s+"," ",x).strip()
    if x[:1]=='"': return re.sub(r"\\u([0-9A-Fa-f]{4})|\\x([0-9A-Fa-f]{2})|\\(.)",lambda m:chr(int(m[1] or m[2],16)) if m[1] or m[2] else {"n":"\n","t":" "}.get(m[3],m[3]),x[1:-1])
    return x[1:-1].replace("''","'") if x[:1]=="'" else x
plain=lambda x:re.sub(r"\s+"," ",re.sub(r"</?i>|\*","",x)).strip()
script="".join(plain(open(f,encoding="utf8").read())+" " for f in("Clearing_Script.md","Ashford_Script.md"))
talks=[]
for f in glob.glob(D+"**/*.asset",recursive=True):
    t=open(f,encoding="utf8").read().replace("\r",""); name=os.path.basename(f)[:-6]; rows=[]
    for b in re.split(r"\n  - speaker:",t)[1:]:
        who=b.split("\n")[0].strip().strip("'\""); p=re.search(r"portrait: \{fileID: (-?\d+), guid: (\w+)",b)
        w=plain(unquote(re.search(r"    text: ((?:.*\n)(?:      .*\n|\n)*)",b).group(1)))
        rows.append((who,faces.get((p[2],p[1]),"") if p else "",w))
    at=min([script.find(w) for _,_,w in rows if len(w)>7 and script.find(w)>=0] or [10**9])
    talks.append((at,name,rows))
# Voice only, no words on the screen: started by a scene itself.
talks.append((min(a for a,n,_ in talks if n=="Clearing_Level")+1,"Clearing_AfterScreen",[("You","","(Slimes, XP, a window floating in my face... either I'm in a game, or I really need to sleep more.)"),("You","","(Ow. ...Okay, pinching myself hurts. So it's not the sleep.)")]))
for name,rows in (("Ashford_9_Entrance",[("You","","(...It's cold.)"),("Elda","","It looks like an E."),("You","","It always does."),("You","","(Every dungeon looks almost the same anyway.)"),("Elda","","Then lead the way. You claim to know this place.")]),("Ashford_10_Fight",[("You","","(Sorry, Elda. I have to beat this one alone.)")])):
    talks.append((script.find(rows[0][2]),name,rows)) # subtitles, from DungeonStory.cs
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
