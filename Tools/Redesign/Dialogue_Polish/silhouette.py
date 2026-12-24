"""Part 2 before he turns around: her face as it is now, and as a dark shape. Run from the repo root with the game shot as argument."""
import sys; sys.path.insert(0,'Tools/Redesign/Dialogue_Polish')
from mock import *
now=Image.open(sys.argv[1]).convert('RGB'); new=now.copy()
f=face('elda','shop_smile'); w=Image.new('RGB',(288,288),(55,59,87)); w.paste((16,16,28),(0,0),f.getchannel('A')); new.paste(w,(1566,726))
pairs('7_Before_He_Turns.png',[('NOW: we see her before he does',now),('SHAPE: her face comes when he turns around',new)])
