# Three "quest completed" sounds, made from nothing (card 62): python sounds.py
import os, math, random, wave, struct
D=os.path.dirname(os.path.abspath(__file__))+'/'; SR=44100; random.seed(7)
def hz(n): return 440*2**((n-69)/12)          # n = midi note

def add(buf,t,sig):
    i=int(t*SR)
    for k,v in enumerate(sig):
        if i+k<len(buf): buf[i+k]+=v
def tone(f,dur,amp,parts,decay,attack=0.004,vib=0.0,detune=0.0):
    out=[0.0]*int(dur*SR)
    for ratio,a,dk in parts:
        for d in ((-detune,detune) if detune else (0,)):
            ph=random.random()*6.28; w=2*math.pi*f*ratio*(1+d)/SR
            for k in range(len(out)):
                t=k/SR; e=min(1,t/attack)*math.exp(-t*decay*dk)*min(1,(dur-t)/0.05)
                out[k]+=amp*a*e*math.sin(ph+w*k+(vib*math.sin(2*math.pi*5*t) if vib else 0))/(2 if detune else 1)
    return out
BELL=[(1,1,1),(2.0,.45,1.6),(3.0,.22,2.4),(4.2,.14,3.5),(5.4,.07,5)]
SOFT=[(1,1,1),(2,.35,1.3),(3,.12,1.8),(4,.05,2.5)]
BRASS=[(1,1,1),(2,.7,1),(3,.5,1.2),(4,.32,1.4),(5,.2,1.7),(6,.12,2)]
def boom(amp=0.9):
    out=[]; ph=0
    for k in range(int(0.7*SR)):
        t=k/SR; ph+=2*math.pi*(45+75*math.exp(-t*25))/SR
        out.append(amp*math.exp(-t*6)*math.sin(ph)+ (random.uniform(-1,1)*0.25*amp*math.exp(-t*60)))
    return out
def swell(dur,amp):                            # air that rises into the hit
    out=[]; low=0
    for k in range(int(dur*SR)):
        x=k/SR/dur; n=random.uniform(-1,1); low+=(n-low)*(0.02+0.35*x*x)
        out.append(amp*x**3*low*min(1,(1-x)*30))
    return out
def sparkle(buf,t0,n,span,notes,amp):
    for i in range(n):
        add(buf,t0+span*i/n+random.uniform(0,.04),tone(hz(random.choice(notes)+24),0.5,amp*random.uniform(.5,1),[(1,1,1),(2.76,.3,2)],9))

def reverb(x,mix=0.3):
    wet=[0.0]*len(x)
    for d,g in ((1557,.80),(1617,.79),(1491,.81),(1423,.82),(1277,.80)):
        line=[0.0]*d; low=0
        for k,v in enumerate(x):
            y=line[k%d]; low+=(y-low)*0.55; line[k%d]=v+low*g; wet[k]+=y/5
    for d in (556,225):
        line=[0.0]*d
        for k,v in enumerate(wet):
            y=line[k%d]; line[k%d]=v+y*0.5; wet[k]=y-v*0.5
    return [a+mix*b for a,b in zip(x,wet)]

def save(name,buf,mix):
    buf=reverb(buf,mix); p=max(map(abs,buf)); g=0.89/p
    buf=[math.tanh(v*g*1.25)/math.tanh(1.25*0.89)*0.89 for v in buf]
    fade=int(0.3*SR)
    for k in range(fade): buf[-1-k]*=k/fade
    with wave.open(D+name,'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b''.join(struct.pack('<h',int(max(-1,min(1,v))*32767)) for v in buf))

def new(): return [0.0]*int(3.2*SR)
# A: bells. A quick climb, then a deep hit under a wide bright chord.
b=new(); add(b,0,swell(.42,.5))
for i,n in enumerate((67,72,76,79)): add(b,0.04+i*0.095,tone(hz(n),1.2,.3,BELL,4))
add(b,.45,boom(.8))
for n,a in ((48,.3),(60,.22),(72,.3),(76,.24),(79,.22),(84,.2)): add(b,.45,tone(hz(n),2.5,a,BELL,1.6,detune=.0025))
sparkle(b,.55,14,1.0,(72,76,79,84),.09); save('Sound_A_Bells.wav',b,.45)
# B: fanfare. Ta-ta-taaa on a warm horn.
b=new()
for t,ns,dur in ((0,(60,64,67),.16),(.17,(60,64,67),.16),(.36,(65,69,72),.3)):
    for n in ns: add(b,t,tone(hz(n),dur,.17,BRASS,2,attack=.02,detune=.003))
add(b,.68,boom(.7))
for n,a in ((48,.22),(55,.14),(67,.17),(72,.2),(76,.17)): add(b,.68,tone(hz(n),2.2,a,BRASS,1.1,attack=.03,vib=.25,detune=.004))
for n in (84,88): add(b,.68,tone(hz(n),2.0,.12,BELL,1.8))
sparkle(b,.75,8,.7,(72,76,79),.07); save('Sound_B_Fanfare.wav',b,.3)
# C: crystal. A long harp run upwards that lands on a soft glowing chord.
b=new()
for i,n in enumerate((60,64,67,71,72,76,79,83,84)): add(b,i*0.055,tone(hz(n),1.1,.14+i*.015,BELL,4.5))
add(b,.55,boom(.55))
for n,a in ((48,.3),(64,.2),(67,.2),(71,.14),(74,.17),(84,.2)): add(b,.55,tone(hz(n),2.5,a,SOFT,1.3,attack=.03,detune=.004))
sparkle(b,.65,22,1.4,(72,74,76,79,83),.08); save('Sound_C_Crystal.wav',b,.55)
