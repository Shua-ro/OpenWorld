#!/bin/bash
# shots_gate.sh <start|ride|gate|stop> [before|after]  real game pictures of the ride and the magic gate (card 87), day and evening, in a throw-away save folder. Four short steps, in this order
cd /c/Users/Shua/Projects/OpenWorld; O=C:/Users/Shua/Projects/OpenWorld/Tools/Redesign/Style_Critic/build_M/$2; mkdir -p $O
R="/c/Users/Shua/AppData/Local/Unity/bin/unity.exe command --result-only --non-interactive"; ev() { $R script eval "$1" --timeout 60 2>&1; }
zone() { for i in $(seq 20); do ev "return Zones.Current == \"$1\" && !Zones.Travelling;" | grep -qi true && return; sleep 1; done; echo "zone $1 not reached"; }
# the story may hold the night: the test stops the clock and lets the hour decide
clock() { ev 'foreach (var c in UnityEngine.Object.FindObjectsByType<DayClock>(UnityEngine.FindObjectsSortMode.None)) c.enabled = false; var t = UnityEngine.Object.FindFirstObjectByType<Town>(); typeof(Town).GetField("storyNight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(t, false); DayClock.Set(DayClock.Today, '$1'f); return 1;' | grep -i error; sleep 0.7; }
snap() { $R capture game_view --output-path $O/$1.png --width 1920 --height 1080 | grep -i error; }
case $1 in
start)
F="$(grep '^FLAGS=' Tools/Architecture/proof/run.sh | cut -d"'" -f2) Ashford_AfterFight RankUnconfirmed_Read RankUnconfirmed_Accepted RankUnconfirmed_Met"
[ "$(ev 'return UnityEditor.EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;' | tail -1)" = "false" ] || { echo "Unity is in use or the scene has changes"; exit 1; }
ev 'UnityEditor.SessionState.SetString("SaveFolder", System.IO.Path.GetFullPath("Library/Card87").Replace((char)92, (char)47)); System.Action<UnityEditor.PlayModeStateChange> once = null; once = st => { if (st != UnityEditor.PlayModeStateChange.ExitingEditMode) return; UnityEditor.SessionState.SetString("PlayZone", "Village"); UnityEditor.EditorApplication.playModeStateChanged -= once; }; UnityEditor.EditorApplication.playModeStateChanged += once; return 1;' >/dev/null
$R editor.playmode start >/dev/null 2>&1; sleep 4; zone Village
ev "UnityEngine.Application.runInBackground = true; StoryFlags.Load(\"$F\".Split(' ')); HeroName.Set(\"Tester\"); return UnityEditor.SessionState.GetString(\"SaveFolder\",\"none\") + \" ride due: \" + Story.IsDue(\"RankUnconfirmed_Ride\");" | tail -1;;
ride) ev 'Zones.Travel("AshfordRide"); return 1;' | grep -i error; sleep 2; zone AshfordRide; clock 720; snap ride_day; clock 1290; snap ride_evening;;
gate)
ev 'StoryFlags.Set("RankUnconfirmed_Rode"); StoryFlags.Set("RankUnconfirmed_Arrived"); if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen) DialogueSystem.Instance.CloseNow(); Zones.Travel("AshfordGate"); return 1;' | grep -i error; sleep 3; zone AshfordGate
for p in gatetop:10:12.2 gateroad:10:6; do IFS=: read n x y <<< "$p"; ev "Waypoint.MovePlayer(new UnityEngine.Vector3(${x}f, ${y}f, 0f)); return 1;" | grep -i error; for t in day:720 evening:1290; do clock ${t#*:}; snap ${n}_${t%:*}; done; done;;
stop)
$R console get --level error 2>&1 | grep -E 'returned|message'
$R editor.playmode stop >/dev/null 2>&1; sleep 4
ev 'UnityEditor.SessionState.EraseString("SaveFolder"); UnityEditor.SessionState.EraseString("PlayZone"); return UnityEditor.EditorApplication.isPlaying;' | tail -1;;
esac
