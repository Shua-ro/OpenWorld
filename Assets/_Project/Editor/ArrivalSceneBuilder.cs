using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Build Arrival Scene
/// The Swordsman's opening: Elda at the clearing exit, 3 slimes on the road, an invisible
/// gate until they're dead, and the automatic conversations. Puts back exactly 3 slimes: ones added by hand go.
///
/// Tools > OpenWorld > Update Elda
/// Only Elda: her conversations (the locked script, Story_Handoff.md section 5), what starts them, and
/// her place in Ashford. Slimes, sword and gate stay as they are. Use this one after changing a line.
/// </summary>
public static class ArrivalSceneBuilder
{
    const string Folder = "Assets/_Project/Dialogue/";
    const string InAshford = "Elda_InAshford"; // set the first time the hero sees her there
    static readonly Vector3 AshfordSpot = new Vector3(1.6f, 1.4f); // on the grass beside the altar he arrives on

    static DialogueLine L(string speaker, string text) => new DialogueLine { speaker = speaker, text = text };
    static DialogueLine Thought(string text) => L("You", "<i>" + text + "</i>");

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
        Vector3 At(int x, int y) => ground.GetCellCenterWorld(new Vector3Int(x, y, 0));

        SaveTalks();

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
            InClearing(elda);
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
        PlaceInAshford();
        Debug.Log("Arrival scene built: Elda, 3 slimes, road gate, 5 conversations in " + Folder);
    }

    [MenuItem("Tools/OpenWorld/Update Elda")]
    static void UpdateElda()
    {
        SaveTalks();
        InScene("WorldMap", scene =>
        {
            var elda = FindElda(scene);
            if (elda == null) { Debug.LogError("Update Elda: she is not in WorldMap. Run Build Arrival Scene."); return; }
            InClearing(elda);
        });
        PlaceInAshford();
        Debug.Log("Elda updated: 5 conversations, the clearing and Ashford.");
    }

    // ------------------------------------------------------------ the script (locked words)

    static void SaveTalks()
    {
        Save("Elda_Arrival", false, new[]
        {
            L("???", "Wait... it worked? You're real?"),
            Thought("(That voice...)"),
            L("You", "...Why am I wearing armor?"),
            L("???", "No time! They followed me here. Please, they'll be on us any second!"),
            new DialogueLine { speaker = "You", text = "<i>(Is that... a sword on the ground?)</i>", choices = new[]
            {
                new DialogueChoice { text = "Grab the sword.", goTo = -1, setFlag = "Arrival_Brave" },
                new DialogueChoice { text = "What's going on?!", goTo = 5 },
            }},
            new DialogueLine { speaker = "???", text = "Slimes! Grab that sword, quick!", endHere = true },
        });
        Save("Elda_AfterFight", true, new[] // must be finished: he gets his name here
        {
            L("???", "You... you actually beat them."),
            L("You", "Okay. Who are you, and where am I?"),
            L("Elda", "I'm Elda. You're near Ashford, my village."),
            Thought("(Ashford. Like the game. Ha.)"),
            Thought("(...Ha.)"),
            L("Elda", "I thought I was going to die. I just... begged for someone. And then you were there."),
            L("You", "...I heard you."),
            L("Elda", "You heard me. You actually heard me!"),
            new DialogueLine { speaker = "Elda", text = "What do I call you?", askName = true }, // 8
            new DialogueLine { speaker = "Elda", text = "So your name is {name}?", choices = new[]
            {
                new DialogueChoice { text = "Yes.", goTo = 10 },
                new DialogueChoice { text = "No, wait.", goTo = 8 },
            }},
            L("Elda", "{name}... That's a good name."), // 10
            L("You", "Can you send me back?"),
            L("Elda", "...I don't know how. I'm sorry."),
            L("Elda", "But I know someone who might."),
            L("You", "Where?"),
            new DialogueLine { speaker = "Elda", text = "In Ashford. It's just down the road ahead.", setFlag = "Arrival_Done", endHere = true },
        });
        Save("Elda_Hurry", false, new[] { new DialogueLine { speaker = "???", text = "Please, the slimes!", endHere = true } });
        Save("Elda_EquipTip", false, new[]
        {
            new DialogueLine { speaker = "???", text = "Now hold it properly!" },
            new DialogueLine { speaker = "Tip", text = "Press B to open your bag, then drag the sword onto the weapon slot to equip it. Left click to attack.", endHere = true },
        });
        Save("Elda_Idle", false, new[] { new DialogueLine { speaker = "Elda", text = "Go on, I'm right behind you.", endHere = true } });
    }

    static DialogueData Talk(string name) => AssetDatabase.LoadAssetAtPath<DialogueData>(Folder + name + ".asset");

    // ------------------------------------------------------------ where she is

    static void InClearing(GameObject elda)
    {
        var talk = Need<NpcDialogue>(elda);
        talk.npcName = "Elda";
        talk.dialogue = Talk("Elda_Hurry");
        talk.byFlag = new[] { new NpcDialogue.FlagDialogue { requiredFlag = "Arrival_Done", dialogue = Talk("Elda_Idle") } };
        Need<StoryPresence>(elda).goneAfter = InAshford;

        foreach (var old in elda.GetComponents<DialogueTrigger>()) Object.DestroyImmediate(old);
        var start = elda.AddComponent<DialogueTrigger>();
        start.dialogue = Talk("Elda_Arrival"); start.when = DialogueTrigger.When.SceneStart; start.delay = 1f;
        var tip = elda.AddComponent<DialogueTrigger>();
        tip.dialogue = Talk("Elda_EquipTip"); tip.when = DialogueTrigger.When.FlagSet; tip.flag = "Picked_Weapon"; tip.delay = 0.3f;
        // Plays again until it was finished. Only near her: an older save may have left it half done and be far away.
        var after = elda.AddComponent<DialogueTrigger>();
        after.dialogue = Talk("Elda_AfterFight"); after.when = DialogueTrigger.When.FlagSet; after.flag = "SlimesCleared"; after.delay = 1f;
        after.doneFlag = "Arrival_Done"; after.within = 20f;
    }

    // She has no lines there yet: without a conversation F does nothing, she only turns to the hero.
    static void PlaceInAshford() => InScene("Village", scene =>
    {
        var elda = FindElda(scene);
        if (elda == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Npc.prefab");
            var props = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "WorldProps");
            elda = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (props != null) elda.transform.SetParent(props.transform);
            elda.name = "Elda";
            elda.transform.position = AshfordSpot;
        }
        Need<NpcDialogue>(elda).npcName = "Elda";
        var here = Need<StoryPresence>(elda);
        here.needs = "Arrival_Done";
        here.setWhenHere = InAshford;
    });

    static T Need<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

    static GameObject FindElda(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Elda")?.gameObject;

    // Opens the scene beside the current one if it isn't open, changes and saves it.
    static void InScene(string name, System.Action<Scene> change)
    {
        string path = AssetDatabase.FindAssets("t:Scene " + name).Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/" + name + ".unity"));
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        change(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
    }

    static void Save(string name, bool mustFinish, DialogueLine[] lines)
    {
        string path = Folder + name + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
        if (d == null) { d = ScriptableObject.CreateInstance<DialogueData>(); AssetDatabase.CreateAsset(d, path); }
        d.lines = lines;
        d.mustFinish = mustFinish;
        EldaArtBuilder.SetPortraits(d, name);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
    }
}
