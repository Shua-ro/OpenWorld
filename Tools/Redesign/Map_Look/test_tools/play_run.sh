# commands on stdin; waits for the editor to be free first; ends as soon as they are done, or fails after $1 seconds
S=C:/Users/Shua/AppData/Local/Temp/claude/s/839420189029/scratchpad; cd $S
for i in $(seq 1 200); do [ -f busy.txt ] || break; [ -f done.txt ] && { rm -f busy.txt; break; }; sleep 0.25; done
rm -f done.txt; touch busy.txt; cat > tmp.txt; mv tmp.txt cmd.txt
for i in $(seq 1 $((${1:-50}*4))); do [ -f done.txt ] && { sleep 0.1; cut -c1-1500 done.txt; rm -f busy.txt; exit 0; }; sleep 0.25; done; echo TIMEOUT; exit 1
