using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Rank Unconfirmed: the art of card 50 from Tools/Redesign/Rank_Unconfirmed/final, the new notice in Elda's
/// shop, the three who wait in the yard, the gate place (zone AshfordGate) and the quest. Safe to run again. All numbers are those of
/// Tools/Redesign/Rank_Unconfirmed/BRIEF.md (the horses: Tools/Redesign/Horses/BRIEF.md; the ride and the arrival: Tools/Redesign/Ride/ART.md): tiles, x right and y DOWN from the top left, a position is the foot.
/// </summary>
public static class RankBuilder
{
    const string Scenes = "Assets/_Project/Scenes/", From = "Tools/Redesign/Rank_Unconfirmed/final/",
        Party = "Assets/_Project/Art/Npc/Party/", Art = "Assets/_Project/Art/World/GatePlace/", Town_ = "Assets/_Project/Art/World/Ashford/",
        LargeNotice = "Assets/_Project/Art/World/EldaShop/Notice_Large.png", Places = "Assets/_Project/Resources/Places/",
        QuestPath = "Assets/_Project/Resources/Quests/RankUnconfirmed.asset", EarnedPath = "Assets/_Project/Resources/Quests/AsInEarned.asset";
    public const string Zone = "AshfordGate", RideZone = "AshfordRide";
    const string RideFrom = "Tools/Redesign/Ride/final/", RideTo = "Assets/_Project/Art/World/Ride/";
    // The horses of the meeting: they are part of the group and go with it. Name, foot, mirrored.
    const string HorsesFrom = "Tools/Redesign/Horses/final/", HorsesTo = "Assets/_Project/Art/World/Horses/";
    static readonly (string name, float x, float y, bool mirrored)[] Horses =
    {
        ("Horse_Brown", 14.75f, 26.05f, false), ("Horse_Grey", 16.95f, 26.3f, false), ("Horse_Tan", 14.9f, 27.6f, true), ("Horse_Black", 16.9f, 27.7f, true),
    };
    const string HisRim = "Gate_Rim_His";
    const float H = 20f, People = EldaShopBuilder.People, Root = TownBuilder.HeroRoot;
    const string Standing = "Players", Under = "FrontObjects";

    static readonly string[] FaceFiles =
    {
        "Elda_Armour_Dry", "Elda_Armour_Glare", "Elda_Armour_Quiet", "Elda_Armour_Smile", "Bram_Calm", "Bram_Firm", "Bram_Puzzled",
        "Tilly_Calm", "Tilly_Proud", "Tilly_Surprised",
    };
    /// <summary>The faces of the talks (EldaArtBuilder.AllFaces). Once they are imported.</summary>
    internal static string[] Faces => FaceFiles.Select(f => Party + f + ".png").Where(File.Exists).ToArray();

    // The pieces of the gate place: picture, half width and depth of the solid part, then feet; a third number of 1 = mirrored.
    static readonly (string picture, float half, float up, string feet)[] Pieces =
    {
        ("Tree_Large", 0.45f, 0.45f, "7.02,2.04,m;4.77,2.2;0.98,2.22;17.16,2.25,m;15.02,2.39;19.98,3.63,m;1.99,3.68;4.01,3.76,m;18.4,3.9;0.82,5.43;17.68,5.74,m;" +
            "19.28,5.76,m;20,7.45,m;0.29,7.56,m;1.85,7.71,m;2.47,9.62,m;17.48,9.69,m;16.46,11.44;-0.01,11.51;19.83,11.52,m;3.88,11.56;15.75,13.47,m;2.94,13.55,m;" +
            "0.74,13.63,m;17.76,13.73,m;18.69,15.53,m;16.74,15.62,m;2.04,15.67,m;3.92,15.89,m;19.21,17.61;13.63,17.65,m;5.02,17.67,m;17.68,17.83,m;0.81,17.97,m;" +
            "14.97,20.14;6.02,20.29;16.96,20.35,m;0.18,20.39,m;4.13,20.4,m"),
        ("Tree_Small", 0.3f, 0.38f, "2.89,2.2;18.91,2.21,m;13.14,2.32;0.08,3.6,m;16.26,3.68,m;2.66,5.74,m;18.23,7.53;0.74,9.42;19.36,9.45,m;18.19,11.5;2.02,11.52;" +
            "5.18,13.59;19.18,13.7;14.68,15.6;19.92,15.84;-0.02,15.88;2.81,17.71,m;15.76,17.99;2.15,20.19;12.89,20.28;18.92,20.35"),
        ("Dead_Small", 0.32f, 0.35f, "11.5,2.4;8.6,2.5,m;4.4,8,m"),
        ("Dead_Tall", 0.42f, 0.4f, "5.9,5;14.2,5.1,m"),
        ("Stump", 0.36f, 0.4f, "15.9,8.3;14.7,10.9,m"),
        ("Bush", 0.6f, 0.45f, "3.9,9.9;16.2,10.4;6.4,12.9;14,13;6.6,16.2;12.3,16.9"),
        ("Log", 0.62f, 0.42f, "5.2,10.4"),
        ("Signpost", 0.11f, 0.15f, "11.6,18.3"),
    };

    // The edge of the walking space, one closed line.
    static readonly float[] Edge =
    {
        7.3f, 3.2f, 5f, 4.2f, 3.6f, 6f, 3.3f, 8f, 3.6f, 9.9f, 4.8f, 11.8f, 5.7f, 13.8f, 5.3f, 15.7f, 6f, 17.8f, 7.4f, 18.9f, 7.7f, 20f,
        10.7f, 20f, 10.9f, 18.9f, 12.9f, 17.8f, 13.9f, 15.7f, 14.9f, 13.8f, 15.6f, 11.8f, 16.7f, 9.9f, 17.1f, 8f, 16.7f, 6f, 15.4f, 4.2f, 12.9f, 3.2f,
    };

    static Vector3 At(float x, float y) => new(x, H - y);
    /// <summary>His root when his feet are here.</summary>
    static Vector2 His(Vector2 foot) => foot + Vector2.up * (Root * People);

    [MenuItem("Tools/OpenWorld/Ashford/Build Rank Unconfirmed")]
    static void Build()
    {
        Import();
        EldaArtBuilder.RefreshTalkFaces();
        TownBuilder.Materials();
        Place();
        Quest();
        GateZone();
        Ride();
        MapSorting.InScene(Scenes + "Village.unity", scene => InTown(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform));
        MapSorting.InScene(Scenes + "EldaShop.unity", scene =>
            InShop(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EldaShopScene>(true)).First().transform.parent));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Rank Unconfirmed built.");
    }

    /// <summary>Only the ride (zone AshfordRide), the gate place and the quest.</summary>
    [MenuItem("Tools/OpenWorld/Ashford/Build Ride To The Gate")]
    static void BuildRide()
    {
        ImportRide();
        TownBuilder.Materials();
        Place();
        Quest();
        GateZone();
        Ride();
        RidePoints();
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Ride to the gate built.");
    }

    /// <summary>Only what comes after the boss (card 95): the quests, the gate place and the scene in the boss room.</summary>
    [MenuItem("Tools/OpenWorld/Ashford/Build After The Gate")]
    static void BuildAfter()
    {
        TownBuilder.Materials();
        Quest();
        GateZone();
        RankDungeonBuilder.BuildAfterBoss();
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] After the gate built.");
    }

    /// <summary>Only the yard in town: the horses' art and the group with them.</summary>
    [MenuItem("Tools/OpenWorld/Ashford/Build Rank Unconfirmed (yard only)")]
    static void BuildYard()
    {
        ImportHorses();
        TownBuilder.Materials();
        MapSorting.InScene(Scenes + "Village.unity", scene => InTown(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Rank Unconfirmed: yard built.");
    }

    // ------------------------------------------------------------ art

    static void ImportHorses()
    {
        Directory.CreateDirectory(HorsesTo);
        foreach (var h in Horses) File.Copy(HorsesFrom + h.name + ".png", HorsesTo + h.name + ".png", true);
        AssetDatabase.Refresh();
        foreach (var h in Horses)
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(HorsesTo + h.name + ".png"));
            float hooves = 3f / t.height; // below them is only the shadow
            Object.DestroyImmediate(t);
            Whole(HorsesTo + h.name + ".png", h.name, SpriteAlignment.Custom, new Vector2(0.5f, hooves), 32);
        }
    }

    static void Import()
    {
        Directory.CreateDirectory(Party);
        Directory.CreateDirectory(Art);
        var people = FaceFiles.Concat(new[] { "Elda_Armour", "Tilly", "Elda_Gate_Rim", "Tilly_Gate_Rim", "Bram_Gate_Rim" }).ToArray();
        var world = new[]
        {
            "Gate_Place_Ground", "Gate_Place_Shadows", "Gate_Ground", "Gate_Crack_Light_1", "Gate_Crack_Light_2", "Gate_Crack_Light_3",
            "Dead_Tall", "Dead_Small", "Stump", "Log",
        };
        foreach (var name in people) File.Copy(From + name + ".png", Party + name + ".png", true);
        foreach (var name in world) File.Copy(From + name + ".png", Art + name + ".png", true);
        File.Copy(From + "Notice_Large.png", LargeNotice, true);
        // Not "Hero_..." here: that is what a sheet of his body is called (HeroOutfits).
        File.Copy(From + "Hero_Gate_Rim.png", Party + HisRim + ".png", true);
        AssetDatabase.Refresh();

        var waist = new Vector2(0.5f, 41f / 96f);
        foreach (var name in new[] { "Elda_Armour", "Tilly" })
            EldaArtBuilder.Slice(Party + name + ".png", Enumerable.Range(0, 12).Select(i => ($"{name}_{i:00}", new Rect(i % 3 * 96, 384 - (i / 3 + 1) * 96, 96, 96))).ToList(),
                SpriteAlignment.Custom, waist, ppu: 48);
        foreach (var name in new[] { "Elda_Gate_Rim", "Tilly_Gate_Rim", "Bram_Gate_Rim", HisRim })
            Whole(Party + name + ".png", name, SpriteAlignment.Custom, waist, 48);
        foreach (var file in FaceFiles)
        {
            // Elda_Armour_Dry is Elda's face "armour_dry", Bram_Firm is Bram's "firm".
            int cut = file.IndexOf('_');
            Whole(Party + file + ".png", file[..cut] + file[cut..].ToLower(), SpriteAlignment.Center, new Vector2(0.5f, 0.5f), 32, true);
        }
        var corner = new Vector2(0f, 1f);
        Whole(Art + "Gate_Place_Ground.png", "Gate_Place_Ground", SpriteAlignment.TopLeft, corner, 32);
        Whole(Art + "Gate_Place_Shadows.png", "Gate_Place_Shadows", SpriteAlignment.TopLeft, corner, 32);
        foreach (var name in new[] { "Dead_Tall", "Dead_Small", "Stump", "Log" })
            Whole(Art + name + ".png", name, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f), 32);
        foreach (var name in new[] { "Gate_Ground", "Gate_Crack_Light_1", "Gate_Crack_Light_2", "Gate_Crack_Light_3" })
        {
            Whole(Art + name + ".png", name, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), 32);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
            importer.spritePixelsPerUnit = 64f / 3f; // drawn 1.5 times bigger than the ground
            importer.SaveAndReimport();
        }
        Whole(LargeNotice, "Notice_Large", SpriteAlignment.Center, new Vector2(0.5f, 0.5f), 32);
        ImportHorses();
        ImportRide();
    }

    static readonly string[] Coats = { "Brown", "Grey", "Tan", "Black" };

    static void ImportRide()
    {
        Directory.CreateDirectory(RideTo);
        Directory.CreateDirectory(Party);
        var single = Coats.Select(c => "Stand_" + c).Concat(new[] { "Ride_Hero", "Ride_Elda", "Ride_Elda_Look", "Ride_Tilly", "Ride_Bram", "Down_Hero" }).ToArray();
        foreach (var name in single.Concat(Coats.Select(c => "Trot_" + c)).Append("Ride_Road")) File.Copy(RideFrom + name + ".png", RideTo + name + ".png", true);
        foreach (var name in new[] { "Bram_Sleeve", "Tilly_Strap" }) File.Copy(RideFrom + name + ".png", Party + name + ".png", true);
        foreach (var name in Walks) File.Copy(From + name + ".png", Party + name + ".png", true);
        AssetDatabase.Refresh();
        var saddle = new Vector2(0.5625f, 0.0125f); // one cell for horse and rider
        foreach (var name in single) Whole(RideTo + name + ".png", name, SpriteAlignment.Custom, saddle, 32);
        foreach (var c in Coats)
            EldaArtBuilder.Slice(RideTo + "Trot_" + c + ".png", Enumerable.Range(0, 6).Select(i => ($"Trot_{c}_{i}", new Rect(i * 96, 0, 96, 80))).ToList(), SpriteAlignment.Custom, saddle, ppu: 32);
        Whole(RideTo + "Ride_Road.png", "Ride_Road", SpriteAlignment.TopLeft, new Vector2(0f, 1f), 32);
        var waist = new Vector2(0.5f, 41f / 96f);
        foreach (var name in new[] { "Bram_Sleeve", "Tilly_Strap" }) Whole(Party + name + ".png", name, SpriteAlignment.Custom, waist, 48);
        foreach (var name in Walks)
            EldaArtBuilder.Slice(Party + name + ".png", Enumerable.Range(0, 16).Select(i => ($"{name}_{i:00}", new Rect(i % 4 * 96, 384 - (i / 4 + 1) * 96, 96, 96))).ToList(),
                SpriteAlignment.Custom, waist, ppu: 48);
    }

    static readonly string[] Walks = { "Elda_Armour_Walk", "Tilly_Walk", "Bram_Walk" };

    static void Whole(string path, string name, SpriteAlignment alignment, Vector2 pivot, int ppu, bool smooth = false)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(path));
        var rect = new Rect(0, 0, t.width, t.height);
        Object.DestroyImmediate(t);
        EldaArtBuilder.Slice(path, new() { (name, rect) }, alignment, pivot, smooth: smooth, ppu: ppu, maxSize: smooth ? 2048 : 4096);
    }

    static Sprite One(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    static Sprite[] Sheet(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();

    // ------------------------------------------------------------ the place and the quest

    static void Place()
    {
        foreach (string zone in new[] { Zone, RideZone }) Place(zone);
    }

    static void Place(string zone)
    {
        string path = Places + zone + ".asset";
        var place = AssetDatabase.LoadAssetAtPath<PlaceData>(path);
        bool fresh = place == null;
        if (fresh) place = ScriptableObject.CreateInstance<PlaceData>();
        // Not on the map and as safe as the town: it lies right before it.
        (place.label, place.isRoom, place.stoneFloor) = ("Ashford", true, false);
        if (fresh) AssetDatabase.CreateAsset(place, path);
        else EditorUtility.SetDirty(place);
    }

    internal static void Quest()
    {
        var quest = AssetDatabase.LoadAssetAtPath<QuestData>(QuestPath);
        bool fresh = quest == null;
        if (fresh) quest = ScriptableObject.CreateInstance<QuestData>();
        QuestData.Step Step(string text, string flag, string target, string scene)
            => new() { text = text, goals = new[] { new QuestData.Goal { flag = flag, target = target, scene = scene } } };
        (quest.id, quest.title, quest.kind, quest.order) = ("RankUnconfirmed", "Rank Unconfirmed", QuestData.Kind.Main, 40);
        quest.affinityFlag = ""; // the ride's +50 is not shown as a reward (user, 2026-12-30)
        quest.startsWith = new[] { InnStay.Slept };
        quest.steps = new[]
        {
            Step("Read the notice", RankStory.Read, "RankNotice", "EldaShop"),
            Step("Meet Elda at the gate", RankStory.Met, "PartyElda", "Village"),
            Step("Ride to the gate", RankStory.Rode, "MagicGate", Zone),
            Step("Arrive at the gate", RankStory.Arrived, "MagicGate", Zone),
            Step("Enter the gate", RankStory.Entered, "MagicGate", Zone),
            Step("Clear the gate", RankStory.Done, "", ""), // over when they have ridden off
        };
        if (fresh) AssetDatabase.CreateAsset(quest, QuestPath);
        else EditorUtility.SetDirty(quest);

        // The next one begins there: ArmourPromiseScene (ArmourPromiseBuilder).
        var next = AssetDatabase.LoadAssetAtPath<QuestData>(EarnedPath);
        fresh = next == null;
        if (fresh) next = ScriptableObject.CreateInstance<QuestData>();
        (next.id, next.title, next.kind, next.order) = ("AsInEarned", "As in Earned", QuestData.Kind.Main, 50);
        next.startsWith = new[] { RankStory.Done };
        next.steps = new[] { Step("Meet Elda for her promise", RankStory.Earned, "Elda", "EldaShop") };
        if (fresh) AssetDatabase.CreateAsset(next, EarnedPath);
        else EditorUtility.SetDirty(next);
    }

    /// <summary>Elda's points for listening on the ride, as much as for her first evening. Added once; the asset is changed by hand after that.</summary>
    static void RidePoints() => ListenPoints(RankStory.RideCounts, "Listened to her on the ride");

    internal static void ListenPoints(string scene, string words)
    {
        var elda = AssetDatabase.LoadAssetAtPath<AffinityData>("Assets/_Project/Resources/Affinity/Elda.asset");
        string flag = Affinity.ListenedFlag(Affinity.Elda, scene);
        if (elda == null || elda.rewards.Any(r => r.flag == flag)) return;
        elda.rewards = elda.rewards.Append(new AffinityData.Reward { flag = flag, points = 50, words = words }).ToArray();
        EditorUtility.SetDirty(elda);
    }

    // ------------------------------------------------------------ one of the three

    /// <summary>Standing, breathing, blinking, as the guards. row: down, left, right, up. rim: the gate's light on the edge, may be null.</summary>
    static Transform Person(Transform parent, string name, Sprite[] cells, int row, Vector2 foot, Sprite rim = null)
    {
        // Cut like the hero: the root is at the waist, z makes them count from their feet.
        var at = (Vector3)foot + new Vector3(0f, Root, -Root) * People;
        var who = TownBuilder.Stand(parent, name, cells[row * 3], at, new(-0.2f, -0.2f + Root, 0.2f, Root));
        var idle = who.gameObject.AddComponent<GuardIdle>();
        idle.body = who.Find("Sprite").GetComponent<SpriteRenderer>();
        (idle.stand, idle.breath, idle.blink) = (cells[row * 3], cells[row * 3 + 1], cells[row * 3 + 2]);
        if (rim != null) TownBuilder.Picture(who, "Rim", rim, at, Standing, 1);
        who.localScale = new Vector3(People, People, 1f);
        return who;
    }

    static Sprite[] Bram => TownBuilder.Cells("People/Guard3_Old");

    static void Target(Transform on, string id, float over)
    {
        var t = on.gameObject.AddComponent<QuestTarget>();
        t.id = id;
        t.offset = new Vector2(0f, over);
    }

    // ------------------------------------------------------------ in town: the yard and the ways

    internal static void InTown(Transform town)
    {
        if (!File.Exists(Party + "Tilly.png")) return;
        foreach (var name in new[] { "RankUnconfirmed", "Door_Gate" })
        {
            var old = town.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        Vector2 Yard(float x, float y) => new(x, TownBuilder.H - y);
        var root = TownBuilder.Group(town, "RankUnconfirmed");
        var scene = root.gameObject.AddComponent<RankMeetScene>();
        var party = TownBuilder.Group(root, "Party");
        var elda = Person(party, "Elda", Sheet(Party + "Elda_Armour.png"), 0, Yard(9.6f, 26.4f));
        Target(elda, "PartyElda", 1.9f);
        Person(party, "Tilly", Sheet(Party + "Tilly.png"), 1, Yard(10.95f, 27.1f));
        Person(party, "Bram", Bram, 1, Yard(9.75f, 28.05f));
        foreach (var (name, x, y, mirrored) in Horses.Where(h => File.Exists(HorsesTo + h.name + ".png")))
            TownBuilder.Stand(party, name, One(HorsesTo + name + ".png"), Yard(x, y), new(-0.75f, -0.3f, 0.75f, 0f)).Find("Sprite").GetComponent<SpriteRenderer>().flipX = mirrored;
        var lantern = TownBuilder.Lamp(party.Find("Bram"), "Lantern", party.Find("Bram").position + new Vector3(-0.09f, -0.24f) * People, 0.9f, 0.5f);
        var lit = town.GetComponent<Town>();
        lit.nightLights = lit.nightLights.Where(g => g != null).Append(lantern.gameObject).ToArray(); // the old one of an earlier run is gone
        lantern.gameObject.SetActive(false);
        EditorUtility.SetDirty(lit);
        scene.party = party.gameObject;
        scene.guard = town.Find("People/Guard3_Old").gameObject;
        scene.heStands = His(Yard(8.25f, 27.15f));
        scene.around = His(Yard(8.25f, 25.2f));
        scene.near = Rect.MinMaxRect(5f, TownBuilder.H - 30f, 14f, TownBuilder.H - 23.8f);

        // Down against the closed gate: the way to the gate place once he has been there.
        var door = TownBuilder.Group(town, "Door_Gate").gameObject.AddComponent<Door>();
        door.transform.position = Yard(9.5f, 28.4f);
        door.zone = Zone;
        door.arriveAt = "Door_Road";
        door.step = new Rect(Yard(8.6f, 28.8f), new Vector2(1.8f, 0.8f));
        door.way = Vector2.down;
        door.arriveSpot = His(Yard(9.6f, 27.2f));
        door.opensWith = RankStory.Met;
        door.quiet = true;
    }

    // ------------------------------------------------------------ Elda's shop: the notice

    internal static void InShop(Transform shop)
    {
        if (!File.Exists(LargeNotice)) return;
        var old = shop.Find("RankNotice");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var story = shop.GetComponentInChildren<EldaShopScene>(true);
        var root = TownBuilder.Group(shop, "RankNotice");
        var scene = root.gameObject.AddComponent<RankNoticeScene>();
        // Where the old notice hung.
        scene.notice = TownBuilder.Picture(root, "Paper", story.notice.sprite, story.notice.transform.position, Under, 1);
        Target(scene.notice.transform, "RankNotice", 0.75f);
        scene.reach = story.noticeReach;
        scene.elda = story.elda.gameObject;
        scene.large = One(LargeNotice);
    }

    // ------------------------------------------------------------ the gate place

    static void GateZone() => Fresh(Zone, Fill);

    /// <summary>The zone, empty and in the build list, then filled.</summary>
    static void Fresh(string zone, System.Action<Scene, Transform> fill)
    {
        string path = Scenes + zone + ".unity";
        if (!File.Exists(path))
        {
            var fresh = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(fresh, path);
            EditorSceneManager.CloseScene(fresh, true);
        }
        if (EditorBuildSettings.scenes.All(s => s.path != path))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(path, true)).ToArray();
        MapSorting.InScene(path, scene =>
        {
            foreach (var old in scene.GetRootGameObjects()) Object.DestroyImmediate(old);
            var root = new GameObject(zone).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            fill(scene, root);
        });
    }

    static void Fill(Scene scene, Transform root)
    {
        var edges = root.gameObject.AddComponent<ZoneLimits>();
        edges.area = new Rect(0f, 0f, 20f, H);
        edges.lostThings = At(10f, 9f);
        edges.heroSize = People;

        var town = root.gameObject.AddComponent<Town>();
        town.sky = DungeonBuilder.NewLight(root, "Sun", Vector2.zero, MapLook.SunColor, 1f, Light2D.LightType.Global);
        DungeonBuilder.SetLayers(town.sky, SortingLayer.layers);
        town.dayColor = MapLook.SunColor;
        var (day, night) = MapLook.Filters();
        town.look = MapLook.Look(scene, day, night);
        MapLook.ThingsForTown(town.look);

        var flat = TownBuilder.Group(root, "Pictures");
        TownBuilder.Picture(flat, "Ground", One(Art + "Gate_Place_Ground.png"), At(0f, 0f), "Default", -100);
        TownBuilder.Picture(flat, "Cracks", One(Art + "Gate_Ground.png"), At(10f, 6.35f), "Default", -95);
        town.shadows = TownBuilder.Picture(flat, "Shadows", One(Art + "Gate_Place_Shadows.png"), At(0f, 0f), "Default", -90);

        var line = TownBuilder.Group(root, "Edge").gameObject.AddComponent<EdgeCollider2D>();
        var points = Enumerable.Range(0, Edge.Length / 2).Select(i => (Vector2)At(Edge[i * 2], Edge[i * 2 + 1])).ToList();
        points.Add(points[0]);
        line.points = points.ToArray();
        line.edgeRadius = 0.05f;

        var things = TownBuilder.Group(root, "Things");
        foreach (var (picture, half, up, feet) in Pieces)
        {
            var sprite = One((File.Exists(Art + picture + ".png") ? Art : Town_) + picture + ".png");
            foreach (var foot in feet.Split(';').Select(f => f.Split(',')))
            {
                float Number(int i) => float.Parse(foot[i], System.Globalization.CultureInfo.InvariantCulture);
                var thing = TownBuilder.Stand(things, picture, sprite, At(Number(0), Number(1)), new Vector4(-half, -up, half, 0f));
                thing.Find("Sprite").GetComponent<SpriteRenderer>().flipX = foot.Length > 2;
            }
        }

        // The gate: everything that stands in Ashford, with the light in the cracks instead of in the paving.
        var at = TownBuilder.Group(root, "Gate");
        at.position = At(10f, 6.2f);
        var gate = TownBuilder.Aura(at, town);
        var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/PlainGlow.mat");
        gate.joints = Enumerable.Range(1, 3).Select(i =>
        {
            var j = TownBuilder.Picture(gate.moving.transform, "Cracks_" + i, One(Art + "Gate_Crack_Light_" + i + ".png"), At(10f, 6.35f), Under, 3);
            j.sharedMaterial = glow;
            return j;
        }).ToArray();
        Target(at, "MagicGate", 3.2f);

        RankDungeonBuilder.WayIn(root);

        // The four. Hero 8.95,8.75 looking up.
        var people = TownBuilder.Group(root, "Party");
        var elda = Person(people, "Elda", Sheet(Party + "Elda_Armour.png"), 3, At(10.75f, 8.6f), One(Party + "Elda_Gate_Rim.png"));
        var tilly = Person(people, "Tilly", Sheet(Party + "Tilly.png"), 2, At(7.35f, 8f), One(Party + "Tilly_Gate_Rim.png"));
        var bram = Person(people, "Bram", Bram, 1, At(12.6f, 8.05f), One(Party + "Bram_Gate_Rim.png"));
        gate.watchers = new[] { elda, tilly, bram }.Select(who =>
        {
            var rim = who.Find("Rim").GetComponent<SpriteRenderer>();
            rim.sharedMaterial = glow;
            return new GateAura.Watcher { body = who.Find("Sprite").GetComponent<SpriteRenderer>(), rim = rim };
        }).ToArray();
        var lantern = TownBuilder.Lamp(bram, "Lantern", bram.position + new Vector3(-0.09f, -0.24f) * People, 0.9f, 0.5f);
        town.nightLights = new[] { lantern.gameObject };
        lantern.gameObject.SetActive(false);

        var story = TownBuilder.Group(root, "Story").gameObject.AddComponent<RankGatePlace>();
        story.elda = Member(elda, "Elda_Armour_Walk", null);
        story.tilly = Member(tilly, "Tilly_Walk", "Tilly_Strap");
        story.bram = Member(bram, "Bram_Walk", "Bram_Sleeve");
        story.eldaToHim = Sheet(Party + "Elda_Armour.png").Skip(3).Take(3).ToArray(); // the row to the left
        story.edge = His(At(10.75f, 7.3f));
        story.before = His(At(10f, 7.1f));
        story.into = His(At(10f, 6.3f));
        // The horses beside the road. He still sits on the brown one.
        var horses = TownBuilder.Group(root, "Horses");
        story.horses = horses.gameObject;
        foreach (var (coat, x, y) in new[] { ("Brown", 8f, 11.3f), ("Tan", 7.8f, 14.3f), ("Grey", 12.6f, 11.2f), ("Black", 12.7f, 12.8f) })
            TownBuilder.Stand(horses, "Horse_" + coat, One(RideTo + "Stand_" + coat + ".png"), At(x, y), new(-0.75f, -0.3f, 0.75f, 0f));
        story.rider = TownBuilder.Picture(horses.Find("Horse_Brown"), "Rider", One(RideTo + "Ride_Hero.png"), At(8f, 11.3f), Standing, 1);
        // After the boss they ride home: each to the own horse, past his, then down the road and out of sight.
        RankGatePlace.Steed Steed(string coat, string who, Vector2[] to, Vector2[] off)
        {
            var horse = horses.Find("Horse_" + coat);
            return new()
            {
                horse = horse, body = horse.Find("Sprite").GetComponent<SpriteRenderer>(), trot = Sheet(RideTo + "Trot_" + coat + ".png"),
                rider = TownBuilder.Picture(horse, "Rider", One(RideTo + "Ride_" + who + ".png"), horse.position, Standing, 1),
                to = to, off = off,
            };
        }
        story.tillyRides = Steed("Tan", "Tilly", new[] { His(At(9.3f, 9.9f)), His(At(9.3f, 14.2f)), His(At(8.6f, 14.5f)) }, new Vector2[] { At(9.2f, 16.4f), At(9.3f, 20.5f) });
        story.bramRides = Steed("Black", "Bram", new[] { His(At(11.1f, 9.6f)), His(At(11.1f, 12.9f)), His(At(11.9f, 13.1f)) }, new Vector2[] { At(10.4f, 15.2f), At(9.6f, 20.5f) });
        story.eldaRides = Steed("Grey", "Elda", new[] { His(At(11.2f, 10f)), His(At(11.2f, 11.4f)), His(At(11.8f, 11.5f)) }, new Vector2[] { At(10f, 13.4f), At(9.4f, 18f) });
        story.eldaLooksBack = One(RideTo + "Ride_Elda_Look.png");
        story.farewell = At(10.7f, 10.4f);
        story.lootLies = At(7.6f, 9.7f);
        story.gettingDown = One(RideTo + "Down_Hero.png");
        story.beside = His(At(8.2f, 11.95f));
        story.way = new[] { His(At(9.9f, 11.7f)), His(At(9.7f, 9.6f)) };
        story.hisPlace = His(At(8.95f, 8.75f));
        story.hisRim = TownBuilder.Picture(story.transform, "HisRim", One(Party + HisRim + ".png"), story.hisPlace, Standing, 50);
        story.hisRim.sharedMaterial = glow;
        story.hisRim.color = new Color(0.69f, 0.84f, 0.91f, 0.3f);

        var spawn = TownBuilder.Group(root, "SpawnPoint");
        spawn.tag = "RespawnPoint";
        spawn.position = story.hisPlace;

        // The road out, down: into the yard of Ashford.
        var door = TownBuilder.Group(root, "Door_Road").gameObject.AddComponent<Door>();
        door.transform.position = At(9.2f, 19.75f);
        door.zone = "Village";
        door.arriveAt = "Door_Gate";
        door.step = new Rect(At(7.7f, 20.2f), new Vector2(3f, 0.7f));
        door.way = Vector2.down;
        door.arriveSpot = His(At(9.3f, 17.9f));
        door.quiet = true;
    }

    static RankGatePlace.Member Member(Transform who, string walk, string pose = null)
    {
        var rim = who.Find("Rim");
        return new()
        {
            idle = who.GetComponent<GuardIdle>(), rim = rim == null ? null : rim.GetComponent<SpriteRenderer>(), walk = Sheet(Party + walk + ".png"),
            pose = pose == null ? null : One(Party + pose + ".png"),
        };
    }

    // ------------------------------------------------------------ in the boss room of the E Rank gate

    /// <summary>The three come in after the fight (RankAfterScene, card 95). The places count from the middle of the doorway, where the floor begins.</summary>
    internal static void AfterBoss(Transform things, BossRoom room)
    {
        var old = things.Find("AfterBoss");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = TownBuilder.Group(things, "AfterBoss");
        var door = new Vector2(room.door.transform.position.x, room.floor.yMin);
        Vector2 Foot(float x, float y) => door + new Vector2(x, y);

        var scene = root.gameObject.AddComponent<RankAfterScene>();
        scene.room = room;
        scene.eldaStands = Sheet(Party + "Elda_Armour.png");
        scene.elda = Member(Person(root, "Elda", scene.eldaStands, 2, Foot(-0.5f, 3.2f)), "Elda_Armour_Walk");
        scene.tilly = Member(Person(root, "Tilly", Sheet(Party + "Tilly.png"), 1, Foot(3.3f, 1.9f)), "Tilly_Walk");
        scene.bram = Member(Person(root, "Bram", Bram, 2, Foot(-2.3f, 1.9f)), "Bram_Walk");
        foreach (Transform who in root) who.gameObject.SetActive(false);
        scene.inDoor = His(Foot(0f, -1.4f));
        scene.eldaStops = His(Foot(-0.5f, 3.2f));
        scene.tillyStops = His(Foot(3.3f, 1.9f));
        scene.bramStops = His(Foot(-2.3f, 1.9f));
        scene.heStands = His(Foot(0.8f, 3.2f));
        scene.below = His(Foot(0.8f, 2.3f));
        scene.otherSide = His(Foot(2.1f, 3.2f));
        scene.view = Foot(0.5f, 3f);
    }

    // ------------------------------------------------------------ the ride

    const float RideH = 11.25f; // exactly what the camera sees

    static void Ride() => Fresh(RideZone, FillRide);

    static void FillRide(Scene scene, Transform root)
    {
        // Pixels of the 640x360 picture, y down, as in ART.md.
        static Vector3 Px(float x, float y) => new(x / 32f, RideH - y / 32f);

        var edges = root.gameObject.AddComponent<ZoneLimits>();
        edges.area = new Rect(0f, 0f, 20f, RideH);
        edges.lostThings = new Vector2(10f, 5f);
        edges.heroSize = People;

        var town = root.gameObject.AddComponent<Town>();
        town.sky = DungeonBuilder.NewLight(root, "Sun", Vector2.zero, MapLook.SunColor, 1f, Light2D.LightType.Global);
        DungeonBuilder.SetLayers(town.sky, SortingLayer.layers);
        town.dayColor = MapLook.SunColor;
        var (day, night) = MapLook.Filters();
        town.look = MapLook.Look(scene, day, night);
        MapLook.ThingsForTown(town.look);
        town.shadows = TownBuilder.Picture(root, "NoShadows", null, Vector3.zero, "Default", -90); // the pictures have their own

        var story = TownBuilder.Group(root, "Story").gameObject.AddComponent<RankRideScene>();
        var road = TownBuilder.Group(root, "Road");
        story.road = Enumerable.Range(0, 4).Select(i => TownBuilder.Picture(road, "Road_" + i, One(RideTo + "Ride_Road.png"), new Vector3(i * 20f - 40f, RideH), "Default", -100).transform).ToArray();
        story.roadLength = 80f;

        // Three rows of trees behind the road, and some trees and bushes before it, under the words. The same again only after 80 tiles.
        story.treesLength = 80f;
        var random = new System.Random(4);
        var trees = TownBuilder.Group(root, "Trees");
        var all = new List<Transform>();
        void Row(float y, int count, System.Func<int, string> which, int across, int down)
        {
            float step = 2560f / count;
            for (int k = 0; k < count; k++)
            {
                string name = which(k);
                var tree = TownBuilder.Stand(trees, name, One(Town_ + name + ".png"),
                    Px(Mathf.Round(k * step) - 640f + random.Next(-across, across + 1), y + random.Next(-down, down + 1)), default);
                tree.Find("Sprite").GetComponent<SpriteRenderer>().flipX = random.Next(2) == 0;
                all.Add(tree);
            }
        }
        string Tree(int k) => random.NextDouble() < 0.7 ? "Tree_Large" : "Tree_Small";
        Row(38f, 44, Tree, 9, 6);
        Row(70f, 40, Tree, 9, 6);
        Row(104f, 36, Tree, 9, 6);
        Row(362f, 28, k => k % 2 == 1 && random.NextDouble() < 0.6 ? "Tree_Large" : "Bush", 15, 4); // the highest stays behind the box
        story.trees = all.ToArray();

        var riders = TownBuilder.Group(root, "Riders");
        story.pairs = new[] { ("Brown", "Ride_Hero", 170f, 222f, 0), ("Grey", "Ride_Elda", 250f, 186f, 4), ("Tan", "Ride_Tilly", 500f, 186f, 2), ("Black", "Ride_Bram", 420f, 222f, 5) }.Select(p =>
        {
            var (coat, who, x, y, first) = p;
            var trot = Sheet(RideTo + "Trot_" + coat + ".png");
            var horse = TownBuilder.Stand(riders, who, trot[0], Px(x, y), default);
            return new RankRideScene.Pair
            {
                horse = horse.Find("Sprite").GetComponent<SpriteRenderer>(), trot = trot, first = first,
                rider = TownBuilder.Picture(horse, "Rider", One(RideTo + who + ".png"), horse.position, Standing, 1),
            };
        }).ToArray();
        story.elda = story.pairs[1].rider;
        story.ahead = One(RideTo + "Ride_Elda.png");
        story.atHim = One(RideTo + "Ride_Elda_Look.png");
        story.heSits = His(Px(170f, 222f));
        var lantern = TownBuilder.Lamp(riders.Find("Ride_Bram"), "Lantern", Px(415f, 184f), 0.9f, 0.5f);
        town.nightLights = new[] { lantern.gameObject };
        lantern.gameObject.SetActive(false);

        var spawn = TownBuilder.Group(root, "SpawnPoint");
        spawn.tag = "RespawnPoint";
        spawn.position = story.heSits;
    }
}
