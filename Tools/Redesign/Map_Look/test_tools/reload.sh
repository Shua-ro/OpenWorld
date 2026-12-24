S=C:/Users/Shua/AppData/Local/Temp/claude/s/353490796697/scratchpad; D=C:/Users/Shua/Projects/OpenWorld/Library/ScriptAssemblies/Assembly-CSharp-Editor.dll
L=C:/Users/Shua/Projects/OpenWorld/Logs/Editor.log; n=$(grep -ac "Domain Reload Prof" $L); rm -f $S/done.txt; echo refresh > $S/cmd.txt
for i in $(seq 1 55); do sleep 1; [ $(grep -ac "Domain Reload Prof" $L) -gt $n ] && { echo reloaded ${i}s; sleep 1; exit; }; done; echo "no reload"; grep -a "error CS" $L | tail -3
