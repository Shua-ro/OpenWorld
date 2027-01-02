using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Inn: the two floors of the inn (zones Inn and InnUpstairs) from the art in Tools/Redesign/Inn/final, the
/// innkeeper, the two scenes of "A Place to Stay" and the inn's door in town. Safe to run again: it replaces everything in both scenes.
/// All numbers are those of Tools/Redesign/Inn/BRIEF.md, in tiles, x right and y DOWN from the top left, a position is the foot of the piece.
/// Made like <see cref="ArmourShopBuilder"/>.
/// </summary>
public static class InnBuilder
{
    const string Scenes = "Assets/_Project/Scenes/", Art = "Assets/_Project/Art/World/Inn/", Npc = "Assets/_Project/Art/Npc/Innkeeper/",
        From = "Tools/Redesign/Inn/final/", Places = "Assets/_Project/Resources/Places/";
    static readonly string[] FaceNames = { "Calm", "Curious", "Smile" };
    /// <summary>Her faces in the talks (EldaArtBuilder.AllFaces).</summary>
    internal static string[] Faces => FaceNames.Select(f => Npc + "Innkeeper_" + f + ".png").ToArray();

    const float W = 20f, H = 11.25f, People = EldaShopBuilder.People, Feet = TownBuilder.HeroRoot * People;
    const string Standing = "Players", Flat = "FrontObjects";

    // The brief's lights are for pictures multiplied in sRGB, Unity adds in linear colours.
    const float Falloff = 0.3f;
    static readonly Vector3 RoomDay = new(0.93f, 0.92f, 0.93f), RoomEvening = new(0.50f, 0.49f, 0.66f);
    static readonly Vector3 LampDay = new(1f, 0.86f, 0.62f), LampEvening = new(1f, 0.80f, 0.50f), Sunshine = new(1f, 0.93f, 0.75f);
    static readonly (string name, float x, float y, float reach, float day, float evening)[] GroundLights =
    {
        ("Lamp_Left", 8.25f, 1.562f, 3.6f, 0.15f, 0.38f), ("Lamp_Right", 11.875f, 1.562f, 3.4f, 0.11f, 0.29f), ("Fire", 13.5f, 2.875f, 5f, 0.17f, 0.44f),
        ("Middle", 10f, 5.938f, 7.9f, 0.12f, 0.31f), ("Left", 6.719f, 5.938f, 4.5f, 0.07f, 0.17f), ("Right", 13.438f, 5.938f, 5.6f, 0.10f, 0.26f),
    };
    static readonly (string name, float x, float y, float reach, float day, float evening)[] UpLights =
    {
        ("Candle", 15.125f, 2.375f, 4.7f, 0f, 0.49f), ("Lantern", 16.75f, 9.062f, 4f, 0.09f, 0.46f), ("His_Room", 13.75f, 5.312f, 5.6f, 0.10f, 0.26f),
        ("Hall_Right", 12.5f, 9.375f, 6.8f, 0.11f, 0.29f), ("Hall_Left", 5.625f, 9.375f, 6.8f, 0.09f, 0.25f),
    };
    // Smaller than in the brief: its soft edge reaches out from here.
    static readonly Vector2[] SunPatch = { new(12.8f, 3.34f), new(13.9f, 3.34f), new(13.13f, 7.1f), new(11.45f, 7.1f) };

    static Vector3 At(float x, float y) => EldaShopBuilder.At(x, y);
    static Vector3 At(Vector2 v) => At(v.x, v.y);
    /// <summary>Where his root is when his feet are here.</summary>
    internal static Vector2 Root(float x, float y) => At(x, y - Feet);
    internal static Rect Area(float left, float top, float right, float bottom) => Rect.MinMaxRect(left, H - bottom, right, H - top);

    [MenuItem("Tools/OpenWorld/Ashford/Build Inn")]
    static void Build()
    {
        Import();
        EldaArtBuilder.RefreshTalkFaces();
        Place(Town.Inn, "Inn");
        Place(Town.InnUpstairs, "Inn");
        Zone(Town.Inn, Ground);
        Zone(Town.InnUpstairs, Upstairs);
        MapSorting.InScene(Scenes + "Village.unity", scene => TownBuilder.ShopDoor(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] The inn built.");
    }

    internal static void Place(string zone, string label)
    {
        string path = Places + zone + ".asset";
        var place = AssetDatabase.LoadAssetAtPath<PlaceData>(path);
        bool fresh = place == null;
        if (fresh) place = ScriptableObject.CreateInstance<PlaceData>();
        (place.label, place.isRoom, place.stoneFloor) = (label, true, true);
        if (fresh) AssetDatabase.CreateAsset(place, path);
        else EditorUtility.SetDirty(place);
    }

    internal static void Zone(string name, System.Action<Transform> fill)
    {
        string path = Scenes + name + ".unity";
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
            var root = new GameObject(name).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            var edges = root.gameObject.AddComponent<ZoneLimits>();
            edges.area = new Rect(0f, 0f, W, H); // one view: the camera stands still
            edges.lostThings = At(10f, 9f);
            edges.heroSize = People;
            fill(root);
        });
    }

    // ------------------------------------------------------------ the ground floor

    static void Ground(Transform root)
    {
        var room = root.gameObject.AddComponent<InnRoom>();
        var back = TownBuilder.Group(root, "Pictures");
        Pic(back, "Ground_Back", At(0f, 0f), "Default", -100);
        Pic(back, "Rug_Red", At(10f, 8.375f), "Default", -95);
        Pic(back, "Ground_Shadows", At(0f, 0f), "Default", -90);
        foreach (var (name, x, y) in new[] { ("Stairs_Up", 6.438f, 3.188f), ("Lamp", 8.188f, 2.25f), ("Keys", 10f, 1.875f), ("Lamp", 11.812f, 2.25f), ("Hearth", 13.5f, 3.219f) })
            Pic(back, name, At(x, y), Flat, 0);
        Pic(back, "Ground_Front", At(0f, 0f), Standing, 100);
        room.doorClosed = Pic(back, "Door_Closed", At(10f, 10f), Standing, 101).gameObject;
        room.doorOpen = Pic(back, "Door_Open", At(10f, 10f), Standing, 101).gameObject;
        room.doorOpen.SetActive(false);

        var things = TownBuilder.Group(root, "Things");
        foreach (var (name, x, y, solid) in new[]
        {
            ("Stool", 5.688f, 6.688f, new Vector4(5.156f, 6.25f, 6.219f, 6.688f)), ("Table", 6.938f, 6.875f, new Vector4(6.5f, 6.625f, 7.375f, 6.875f)),
            ("Stool", 8.188f, 6.688f, new Vector4(7.656f, 6.25f, 8.719f, 6.688f)), ("Chair", 12.562f, 7.5f, new Vector4(12.094f, 7.062f, 13.031f, 7.5f)),
            ("Table", 13.938f, 7.5f, new Vector4(13.5f, 7.25f, 14.375f, 7.5f)), ("Barrels", 6.062f, 8.938f, new Vector4(5.594f, 8.5f, 6.531f, 8.938f)),
        })
            Thing(things, name, x, y, solid);
        var counter = TownBuilder.Group(things, "Counter");
        counter.position = At(10f, 5.219f);
        counter.gameObject.AddComponent<SortingGroup>().sortingLayerName = Standing;
        TownBuilder.Box(counter.gameObject, FromFoot(new(8.219f, 4.094f, 11.781f, 5.219f), new(10f, 5.219f)));
        Pic(counter, "Counter", At(10f, 5.219f), Standing, 0);
        Pic(counter, "Ledger", At(10.938f, 4.469f), Standing, 1);

        // His collider reaches 0.76 over his feet and 0.31 to the left, 0.47 to the right: feet stay inside 5.25, 3.35, 14.75, 9.1.
        Walls(root, (-2f, -2f, W + 2f, 2.59f), (-2f, 2.59f, 4.935f, H + 2f), (15.215f, 2.59f, W + 2f, H + 2f), (4.935f, 9.1f, 15.215f, H + 2f),
            (5.438f, 3.094f, 5.625f, 3.188f), (12.25f, 3.094f, 14.75f, 3.344f));

        var cells = EldaShopBuilder.Grid(Npc + "Innkeeper.png", 3, 1, new Vector2(0.5f, 20f / 96f));
        var her = TownBuilder.Stand(root, "Innkeeper", cells[0], At(10f, 4f), new(-0.3f, -0.3f, 0.3f, 0f));
        her.localScale = new Vector3(People, People, 1f);
        var idle = her.gameObject.AddComponent<GuardIdle>();
        idle.body = her.Find("Sprite").GetComponent<SpriteRenderer>();
        (idle.stand, idle.breath, idle.blink) = (cells[0], cells[1], cells[2]);
        Target(her, "Innkeeper", new Vector2(0f, 1.9f));

        Lights(root, room, GroundLights, false);

        var scene = TownBuilder.Group(root, "Story").gameObject.AddComponent<InnCounterScene>();
        scene.heTalks = Root(10f, 6.156f);
        scene.reach = Area(8.8f, 5.4f, 11.2f, 7f);
        scene.herFeet = At(10f, 4f);

        Spawn(root, Root(10f, 8.438f));
        var street = Way(root, "Door_Street", new Rect(At(9.5f, 9.2f), new Vector2(1f, 0.3f)), Vector2.down, "Village", "Door_" + Town.Inn, Root(10f, 8.438f));
        street.room = room;
        var stairs = Way(root, "Door_Stairs", new Rect(At(5.8f, 3.5f), new Vector2(1.3f, 0.3f)), Vector2.up, Town.InnUpstairs, "Door_Stairs", Root(6.438f, 3.625f));
        stairs.opensWith = InnStay.Paid;
        stairs.quiet = true;
    }

    // ------------------------------------------------------------ upstairs

    static void Upstairs(Transform root)
    {
        var room = root.gameObject.AddComponent<InnRoom>();
        var back = TownBuilder.Group(root, "Pictures");
        Pic(back, "Up_Back", At(0f, 0f), "Default", -100);
        Pic(back, "Rug_Moss", At(13.875f, 6.25f), "Default", -95);
        Pic(back, "Up_Shadows", At(0f, 0f), "Default", -90);
        room.window = Pic(back, "Window", At(13.375f, 2.312f), Flat, 0);
        room.windowDay = Load("Window");
        room.windowNight = File.Exists(Art + "Window_Night.png") ? Load("Window_Night") : room.windowDay;
        Pic(back, "Stairs_Down", At(3.125f, 10.75f), Flat, 0);

        // The front wall of his room and its door sort with the people at the wall's foot.
        var front = TownBuilder.Group(root, "Front");
        front.position = At(11.688f, 8.281f);
        front.gameObject.AddComponent<SortingGroup>().sortingLayerName = Standing;
        Pic(front, "Up_Front", At(0f, 8.281f), Standing, 0);
        var door = front.gameObject.AddComponent<InnRoomDoor>();
        door.closed = Pic(front, "Door_Closed", At(11.688f, 8.281f), Standing, 1).gameObject;
        door.open = Pic(front, "Door_Open", At(11.688f, 8.281f), Standing, 1).gameObject;
        door.open.SetActive(false);
        door.near = Area(10.9f, 6.4f, 12.5f, 9.6f);

        var things = TownBuilder.Group(root, "Things");
        Thing(things, "Wash_Stand", 11.375f, 3.938f, new(10.625f, 3.188f, 12.125f, 3.938f));
        var table = Thing(things, "Night_Table", 15.125f, 3.938f, new(14.656f, 3.25f, 15.594f, 3.938f));
        room.nightTable = table.Find("Sprite").GetComponent<SpriteRenderer>();
        room.candleLit = Load("Night_Table");
        room.candleOut = Load("Night_Table_Out");
        var bed = Thing(things, "Bed", 16.531f, 5.562f, new(15.781f, 3.25f, 17.281f, 5.562f));
        Thing(things, "Chair", 16.875f, 7.312f, new(16.406f, 6.875f, 17.344f, 7.312f));
        var stool = Thing(things, "Stool", 16.75f, 10.062f, new(16.219f, 9.625f, 17.281f, 10.062f));
        Pic(stool, "Lantern", At(16.75f, 9.5f), Standing, 1);

        // The doorway is wider than in the brief (11.4 to 12): he is 0.78 wide and would not fit through.
        Walls(root, (-2f, -2f, 10.245f, 7.37f), (10.245f, -2f, W + 2f, 2.59f), (17.715f, 2.59f, W + 2f, H + 2f), (-2f, 7.37f, 11.1f, 7.79f),
            (12.35f, 7.37f, 17.715f, 7.79f), (-2f, 7.79f, 1.485f, H + 2f), (1.485f, 10.87f, 17.715f, H + 2f), (1.812f, 8.875f, 4.438f, 10.87f));

        Lights(root, room, UpLights, true);

        var scene = TownBuilder.Group(root, "Story").gameObject.AddComponent<InnBedScene>();
        scene.beside = Root(15.3f, 5.625f);
        scene.wake = Root(15.062f, 6.438f);
        scene.reach = Area(14.3f, 4.2f, 15.8f, 6.8f);
        scene.bed = bed.Find("Sprite").GetComponent<SpriteRenderer>();
        scene.bedMade = Load("Bed");
        scene.bedSlept = Load("Bed_Slept");
        // Over the bed: him, then the blanket.
        scene.eyesClosed = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Character/Hero/Body.png").OfType<Sprite>().First(s => s.name == "Body_2");
        scene.sleeper = TownBuilder.Picture(bed, "Sleeper", scene.eyesClosed, At(16.531f, 3.78f), Standing, 1); // by the approved picture: his head on the pillow
        scene.sleeper.transform.localScale = new Vector3(People, People, 1f);
        scene.blanket = TownBuilder.Picture(bed, "Blanket", Load("Blanket_Over"), At(16.531f, 5.562f), Standing, 2);
        scene.sleeper.enabled = scene.blanket.enabled = false;
        var target = TownBuilder.Group(root, "Target_Bed");
        target.position = At(16.531f, 3.6f);
        Target(target, "InnBed", new Vector2(0f, 1.1f));

        Spawn(root, Root(5.1f, 10.312f));
        var stairs = Way(root, "Door_Stairs", new Rect(At(4.4f, 10.7f), new Vector2(0.45f, 1.3f)), Vector2.left, Town.Inn, "Door_Stairs", Root(5.1f, 10.312f));
        stairs.quiet = true;
    }

    // ------------------------------------------------------------ pieces

    static Transform Thing(Transform parent, string name, float x, float y, Vector4 solid)
        => TownBuilder.Stand(parent, name, Load(name), At(x, y), FromFoot(solid, new Vector2(x, y)));

    internal static void Target(Transform on, string id, Vector2 offset)
    {
        var t = on.gameObject.AddComponent<QuestTarget>();
        t.id = id;
        t.offset = offset;
    }

    internal static void Walls(Transform root, params (float x0, float y0, float x1, float y1)[] boxes)
    {
        var walls = TownBuilder.Group(root, "Walls").gameObject;
        foreach (var (x0, y0, x1, y1) in boxes)
        {
            var box = walls.AddComponent<BoxCollider2D>();
            box.size = new Vector2(x1 - x0, y1 - y0);
            box.offset = At((x0 + x1) / 2f, (y0 + y1) / 2f);
        }
    }

    internal static void Spawn(Transform root, Vector2 at)
    {
        var spawn = TownBuilder.Group(root, "SpawnPoint");
        spawn.tag = "RespawnPoint";
        spawn.position = at;
    }

    internal static Door Way(Transform root, string name, Rect step, Vector2 way, string zone, string arriveAt, Vector2 arriveSpot)
    {
        var door = TownBuilder.Group(root, name).gameObject.AddComponent<Door>();
        door.transform.position = step.center;
        (door.step, door.way, door.zone, door.arriveAt, door.arriveSpot) = (step, way, zone, arriveAt, arriveSpot);
        return door;
    }

    static Vector3 Linear(Vector3 v) => new(Mathf.Pow(v.x, 2.2f), Mathf.Pow(v.y, 2.2f), Mathf.Pow(v.z, 2.2f));
    static Vector3 Added(Vector3 room, Vector3 colour, float strength) => Linear(room + colour * strength) - Linear(room);

    internal static void Lights(Transform root, InnRoom room, (string name, float x, float y, float reach, float day, float evening)[] lights, bool sunny)
    {
        var parent = TownBuilder.Group(root, "Lights");
        ArmourShop.Lamp Lamp(Light2D light, Vector3 day, Vector3 evening)
        {
            DungeonBuilder.SetLayers(light, SortingLayer.layers);
            ArmourShop.Set(light, day); // the editor shows it by day
            return new ArmourShop.Lamp { light = light, day = day, evening = evening };
        }

        var all = lights.Select(l =>
        {
            var light = DungeonBuilder.NewLight(parent, l.name, At(l.x, l.y), Color.white, 1f, Light2D.LightType.Point);
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = l.reach;
            light.falloffIntensity = Falloff;
            return Lamp(light, l.day > 0f ? Added(RoomDay, LampDay, l.day) : Vector3.zero, Added(RoomEvening, LampEvening, l.evening));
        }).ToList();
        all.Add(Lamp(DungeonBuilder.NewLight(parent, "Room", At(W / 2f, H / 2f), Color.white, 1f, Light2D.LightType.Global), Linear(RoomDay), Linear(RoomEvening)));
        if (sunny)
        {
            var sun = DungeonBuilder.NewLight(parent, "Sun", Vector2.zero, Color.white, 1f, Light2D.LightType.Freeform);
            sun.SetShapePath(SunPatch.Select(p => At(p)).ToArray());
            sun.shapeLightFalloffSize = 0.8f;
            all.Add(Lamp(sun, Added(RoomDay, Sunshine, 0.2f), Vector3.zero));
        }
        room.lamps = all.ToArray();
    }

    internal static Vector4 FromFoot(Vector4 solid, Vector2 foot) => new(solid.x - foot.x, solid.y - foot.y, solid.z - foot.x, solid.w - foot.y);

    static SpriteRenderer Pic(Transform parent, string name, Vector3 at, string layer, int order) => TownBuilder.Picture(parent, name, Load(name), at, layer, order);

    static Sprite Load(string name) => AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png").OfType<Sprite>().First();

    // ------------------------------------------------------------ art

    // Takes the pictures from the art folder of the redesign and cuts them.
    static void Import()
    {
        Directory.CreateDirectory(Art);
        Directory.CreateDirectory(Npc);
        foreach (var file in Directory.GetFiles(From, "*.png").Select(p => p.Replace('\\', '/')))
            File.Copy(file, (Path.GetFileName(file).StartsWith("Innkeeper") ? Npc : Art) + Path.GetFileName(file), true);
        AssetDatabase.Refresh();

        foreach (var path in Directory.GetFiles(Art, "*.png").Select(p => p.Replace('\\', '/')))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            bool wall = name is "Ground_Back" or "Ground_Front" or "Ground_Shadows" or "Up_Back" or "Up_Shadows";
            // Up_Front is placed by its foot line, x left.
            var (align, pivot) = wall ? (SpriteAlignment.TopLeft, new Vector2(0f, 1f))
                : name == "Up_Front" ? (SpriteAlignment.Custom, new Vector2(0f, 1f - 8.281f / H))
                : (SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            EldaArtBuilder.Slice(path, new() { (name, new Rect(0, 0, t.width, t.height)) }, align, pivot);
            Object.DestroyImmediate(t);
        }
        foreach (string face in FaceNames)
            EldaArtBuilder.Slice(Npc + "Innkeeper_" + face + ".png", new() { ("Innkeeper_" + face.ToLower(), new Rect(0, 0, 560, 560)) },
                SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true, maxSize: 2048);
    }
}
