#!/bin/bash
# shots.sh <before|after> [ashford|forest]  real game pictures of card 87: Ashford and the forest, day and evening, in a throw-away save folder
cd /c/Users/Shua/Projects/OpenWorld; O=C:/Users/Shua/Projects/OpenWorld/Tools/Redesign/Style_Critic/build_M/$1; mkdir -p $O
R="/c/Users/Shua/AppData/Local/Unity/bin/unity.exe command --result-only --non-interactive"; ev() { $R script eval "$1" --timeout 60 2>&1; }
F=$(grep '^FLAGS=' Tools/Architecture/proof/run.sh | cut -d"'" -f2)
[ "$(ev 'return UnityEditor.EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;' | tail -1)" = "false" ] || { echo "Unity is in use or the scene has changes"; exit 1; }
ev 'UnityEditor.SessionState.SetString("SaveFolder", System.IO.Path.GetFullPath("Library/Card87").Replace((char)92, (char)47)); System.Action<UnityEditor.PlayModeStateChange> once = null; once = st => { if (st != UnityEditor.PlayModeStateChange.ExitingEditMode) return; UnityEditor.SessionState.SetString("PlayZone", "Village"); UnityEditor.EditorApplication.playModeStateChanged -= once; }; UnityEditor.EditorApplication.playModeStateChanged += once; return 1;' >/dev/null
$R editor.playmode start >/dev/null 2>&1; sleep 5
ev "UnityEngine.Application.runInBackground = true; StoryFlags.Load(\"$F\".Split(' ')); HeroName.Set(\"Tester\"); return UnityEditor.SessionState.GetString(\"SaveFolder\",\"none\");" | tail -1
zone() { for i in $(seq 20); do ev "return Zones.Current == \"$1\" && !Zones.Travelling;" | grep -qi true && return; sleep 1; done; echo "zone $1 not reached"; }
shot() { $R script eval "DayClock.Set(DayClock.Today, $4f); if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen) DialogueSystem.Instance.CloseNow(); Player.Instance.Health.Heal(999); Waypoint.MovePlayer(new UnityEngine.Vector3($2f, $3f, 0f)); return 1;" --timeout 60 2>&1 | grep -i error; sleep 0.6; $R capture game_view --output-path $O/$1.png --width 1920 --height 1080 | grep -i error; }
zone Village
if [ "$2" != forest ]; then
# the story holds the night in Ashford at this point: the test lets the clock decide
ev 'var t = UnityEngine.Object.FindFirstObjectByType<Town>(); typeof(Town).GetField("storyNight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(t, false); return 1;' | grep -i error
for t in day:720 evening:1290; do shot street_${t%:*} 15.6 -2.9 ${t#*:}; shot square_${t%:*} 12.6 10.5 ${t#*:}; shot gate_${t%:*} 9.6 -5.2 ${t#*:}; done
fi
if [ "$2" != ashford ]; then
ev 'Zones.Travel("WorldMap"); return 1;' >/dev/null; sleep 1; zone WorldMap
[ -f $O/../places.txt ] || ev 'var s=""; foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.SpriteRenderer>(UnityEngine.FindObjectsSortMode.None)) if (r.sprite != null && (r.sprite.name.StartsWith("WarpStone") || r.sprite.name.StartsWith("Rock_") || r.sprite.name.StartsWith("Slime_"))) s += r.sprite.name + " " + r.transform.position + "; "; return s + " hero " + Player.Instance.transform.position;' | tail -1 > $O/../places.txt
while read n x y; do for t in day:720 evening:1290; do shot ${n}_${t%:*} $x $y ${t#*:}; done; done < $O/../forest.txt
fi
$R console get --level error 2>&1 | tail -5
$R editor.playmode stop >/dev/null 2>&1; sleep 4
ev 'UnityEditor.SessionState.EraseString("SaveFolder"); UnityEditor.SessionState.EraseString("PlayZone"); return UnityEditor.EditorApplication.isPlaying;' | tail -1
