using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Build Arrival Scene
/// The Swordsman's opening: Elda at the clearing exit, 3 slimes on the road, an invisible
/// gate until they're dead, and the two automatic conversations. Safe to run again.
/// </summary>
public static class ArrivalSceneBuilder
{
    const string Folder = "Assets/_Project/Dialogue/";
    static Sprite you;

    static DialogueLine L(string speaker, string text, bool think = false) => new DialogueLine
    {
        speaker = speaker, text = think ? "<i>" + text + "</i>" : text, portrait = think ? you : null
    };

    [MenuItem("Tools/OpenWorld/Build Arrival Scene")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WorldMap")
        {
            string path = AssetDatabase.FindAssets("t:Scene WorldMap").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/WorldMap.unity"));
            if (path == null) return;
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
        var world = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "World");
        var groundT = world != null ? world.transform.Find("Ground") : null;
        var ground = groundT != null ? groundT.GetComponent<Tilemap>() : null;
        if (ground == null) { Debug.LogError("Build Arrival Scene: World/Ground not found."); return; }
        // The hero lives in the Bootstrap scene, not in a zone.
        you = AssetDatabase.LoadAssetAtPath<DialogueData>(Folder + "Elda_Arrival.asset")?.lines.Where(l => l.speaker == "You").Select(l => l.portrait).FirstOrDefault(p => p != null);
        Vector3 At(int x, int y) => ground.GetCellCenterWorld(new Vector3Int(x, y, 0));

        // ---- conversations
        var arrival = Save("Elda_Arrival", new[]
        {
            L("???", "Wait... it worked? You're real?"),
            L("You", "(Where... am I? Wasn't I just in my room?)", true),
            L("???", "No time! They followed me here. Please, they'll be on us any second!"),
            new DialogueLine { speaker = "You", portrait = you, text = "<i>(Is that... a sword on the ground?)</i>", choices = new[]
            {
                new DialogueChoice { text = "Grab the sword.", goTo = -1, setFlag = "Arrival_Brave" },
                new DialogueChoice { text = "What's going on?!", goTo = 4 },
            }},
            new DialogueLine { speaker = "???", text = "Slimes! Grab that sword, quick!", endHere = true },
        });
        var afterFight = Save("Elda_AfterFight", new[]
        {
            L("???", "You... you actually beat them."),
            L("Elda", "I'm Elda, the priestess from the village down the road. I'm the one who summoned you."),
            L("You", "(Elda...? Why does that name sound familiar?)", true),
            new DialogueLine { speaker = "Elda", text = "You must have so many questions. Come to the village, it isn't safe out here.", setFlag = "Arrival_Done", endHere = true },
        });
        var hurry = Save("Elda_Hurry", new[] { new DialogueLine { speaker = "???", text = "Please, the slimes!", endHere = true } });
        var tip = Save("Elda_EquipTip", new[]
        {
            new DialogueLine { speaker = "???", text = "Now hold it properly!" },
            new DialogueLine { speaker = "Tip", text = "Press B to open your bag, then drag the sword onto the weapon slot to equip it. Left click to attack.", endHere = true },
        });
        var idle = Save("Elda_Idle", new[] { new DialogueLine { speaker = "Elda", text = "The village is just down the road. I'll explain everything there.", endHere = true } });

        // ---- remember where things were (you may have moved them by hand), then clear the previous build
        var kept = new System.Collections.Generic.Dictionary<string, Vector3>();
        foreach (var t in all.Where(t => t != null && t.gameObject.activeInHierarchy))
        {
            if (t.name == "Elda" || t.name == "RoadGate" || t.name == "ArrivalSword") kept[t.name] = t.position;
            if (t.parent != null && t.parent.name == "ArrivalSlimes") kept["Slime" + t.GetSiblingIndex()] = t.position;
        }
        Vector3 Pos(string key, int x, int y) => kept.TryGetValue(key, out var p) ? p : At(x, y);
        // ---- clear the previous build
        foreach (var name in new[] { "Elda", "ArrivalSlimes", "RoadGate", "Spawn_Npc", "ArrivalSword" })
            foreach (var t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t != null && t.name == name).ToList())
                if (t != null) Object.DestroyImmediate(t.gameObject);
        var props = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "WorldProps");

        // ---- Elda at the clearing exit
        var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Npc.prefab");
        if (npcPrefab != null)
        {
            var elda = (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab, props != null ? props.transform : null);
            elda.name = "Elda";
            elda.transform.position = Pos("Elda", 23, 26);
            var talk = elda.GetComponent<NpcDialogue>();
            if (talk == null) talk = elda.AddComponent<NpcDialogue>();
            talk.npcName = "Elda";
            talk.dialogue = hurry;
            talk.byFlag = new[] { new NpcDialogue.FlagDialogue { requiredFlag = "Arrival_Done", dialogue = idle } };
            var t1 = elda.AddComponent<DialogueTrigger>();
            t1.dialogue = arrival; t1.when = DialogueTrigger.When.SceneStart; t1.delay = 1f;
            var t2 = elda.AddComponent<DialogueTrigger>();
            var t3 = elda.AddComponent<DialogueTrigger>();
            t3.dialogue = tip; t3.when = DialogueTrigger.When.FlagSet; t3.flag = "Picked_Weapon"; t3.delay = 0.3f;
            t2.dialogue = afterFight; t2.when = DialogueTrigger.When.FlagSet; t2.flag = "SlimesCleared"; t2.delay = 1f;
        }

        // ---- the sword, on the ground next to the circle
        var swordPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items/Weapons/sword_lvl1.prefab");
        if (swordPrefab != null)
        {
            var sword = (GameObject)PrefabUtility.InstantiatePrefab(swordPrefab);
            sword.name = "ArrivalSword";
            foreach (var item in sword.GetComponentsInChildren<ItemPickup>(true)) item.onceId = "ArrivalSword"; // found once
            sword.transform.position = Pos("ArrivalSword", 22, 30);
        }

        // ---- invisible gate across the road until the slimes are dead
        var gate = new GameObject("RoadGate");
        gate.transform.position = kept.TryGetValue("RoadGate", out var gp) ? gp : (At(17, 18) + At(22, 18)) / 2f;
        gate.AddComponent<BoxCollider2D>().size = new Vector2(7, 1);

        // ---- 3 slimes on the road
        var slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemy/slime.prefab");
        var group = new GameObject("ArrivalSlimes");
        group.transform.position = Vector3.zero;
        var eg = group.AddComponent<EnemyGroup>();
        eg.flagWhenCleared = "SlimesCleared";
        eg.disableWhenCleared = new[] { gate };
        if (slimePrefab != null)
        {
            var cells = new[] { new Vector2Int(19, 22), new Vector2Int(21, 22), new Vector2Int(20, 20) };
            for (int i = 0; i < cells.Length; i++)
            {
                var s = (GameObject)PrefabUtility.InstantiatePrefab(slimePrefab, group.transform);
                s.transform.position = Pos("Slime" + i, cells[i].x, cells[i].y);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Arrival scene built: Elda, 3 slimes, road gate, 4 conversations in " + Folder);
    }

    static DialogueData Save(string name, DialogueLine[] lines)
    {
        string path = Folder + name + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
        if (d == null) { d = ScriptableObject.CreateInstance<DialogueData>(); d.lines = lines; AssetDatabase.CreateAsset(d, path); }
        else { d.lines = lines; EditorUtility.SetDirty(d); }
        EldaArtBuilder.SetPortraits(d, name);
        AssetDatabase.SaveAssets();
        return d;
    }
}
