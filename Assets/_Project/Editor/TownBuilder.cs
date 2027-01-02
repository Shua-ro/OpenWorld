using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Town: the outside of Ashford (scene Village) from the locked art in Art/World/Ashford.
/// Safe to run again: it replaces everything under "Ashford". All positions are those of Tools/Redesign/Ashford_Town/LAYOUT.md,
/// in tiles, x right and y DOWN from the top left; At() turns them into the world. A position is the foot of the piece.
/// The gate's numbers come from Tools/Redesign/Portals/aura/BRIEF.md. The part south of the canal (inn, guild, castle wall) is
/// Tools/Redesign/Ashford_South: positions from south.py, art baked by bake.py.
/// </summary>
public static class TownBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Village.unity", Art = "Assets/_Project/Art/World/Ashford/", RootName = "Ashford";
    const string StoneArt = "Assets/_Project/Art/World/Clearing/WarpStone.png";
    const float Bottom = 33.75f; // the south edge of the map on the layout; H stays where the layout's y turns into the world's
    internal const float W = 28f, H = 22f, HeroRoot = 0.4375f; // his root is this far over his feet, at size 1
    const float People = EldaShopBuilder.People; // he and everybody in town: as big as everywhere else
    const string Standing = "Players", Under = "FrontObjects";

    // ------------------------------------------------------------ the layout (left, top, right, bottom)

    static readonly Vector4[] Walk =
    {
        new(6, 8.4f, 20.6f, 15.5f), new(10.4f, 7.6f, 15, 8.4f), new(15, 7.9f, 20.3f, 8.4f), new(20, 8.9f, 28, 11.7f), new(0.4f, 9.2f, 6.4f, 14.7f),
        new(11.9f, 6.2f, 13.3f, 7.7f), new(10.7f, 1.6f, 14.9f, 6.6f), new(8, 15.4f, 11, 18.6f), new(8, 18.4f, 11, 23.3f),
        new(0, 23.2f, 28, 30.25f), // south: the cross street, the gate yard and the green, down to the top of the castle wall
    };
    // What stands in the south and takes a piece out of Walk: the guild, the gate with its two towers, the small wall towers.
    static readonly Vector4[] SouthSolid =
    {
        new(17.05f, 18.4f, 27.65f, 23.45f),
        new(5.05f, 27.5f, 7.6f, 34), new(7.6f, 28.75f, 11.4f, 34), new(11.4f, 27.5f, 13.95f, 34),
        new(-0.4f, 29.45f, 2.17f, 34), new(21.13f, 29.45f, 23.67f, 34),
    };
    static readonly Vector4[] ShopWalls = { new(5, 4.4f, 10.25f, 8.4f), new(15, 3.9f, 20.25f, 7.9f), new(21, 4.9f, 26.25f, 8.9f) };

    static readonly (string name, float x, float y)[] Shops = { ("Bakery", 7.62f, 8.4f), ("Armour_Shop", 17.62f, 7.9f), ("Elda_Shop", 23.62f, 8.9f) };

    static readonly (string name, float x, float y, bool lit)[] South =
    {
        ("House_Tall_South", 1.55f, 23.1f, true), ("House_Brick_South", 4.9f, 23.15f, true), ("Inn", 14.45f, 23.1f, true), ("Adventurers_Guild", 22.35f, 23.4f, true),
        ("Castle_Wall_West", 2.7f, 32.88f, false), ("Castle_Wall_East", 20.8f, 32.88f, false), ("Castle_Tower", 0.9f, 32.98f, false), ("Castle_Tower", 22.4f, 32.98f, false),
        ("Castle_Gate_Closed", 9.5f, 33.12f, false), // always closed
    };

    // Picture, solid part from the foot, feet.
    static readonly (string name, Vector4 solid, float[] feet)[] Props =
    {
        ("Well", new(-0.79f, -0.86f, 0.79f, 0), new[] { 14.2f, 11.9f }),
        ("Tree_Small", new(-0.3f, -0.38f, 0.3f, 0), new[] { 11.7f, 3.8f, 20.6f, 15.3f, 20.72f, 8.6f, 7f, 20.3f, 12f, 20.4f, 17.9f, 29.4f }),
        ("Bush", new(-0.6f, -0.45f, 0.6f, 0), new[] { 13.8f, 2.6f, 10.95f, 6.75f, 14.35f, 6.75f, 0.55f, 9.6f, 3.2f, 19.8f, 1f, 19.4f, 2.2f, 29f, 25f, 28.9f, 17f, 28.8f }),
        ("Tree_Large", new(-0.45f, -0.45f, 0.45f, 0), new[] { 6.9f, 15.3f, 0.9f, 28.2f, 19.7f, 27.6f, 26.7f, 27.6f }),
        ("Bench", new(-0.64f, -0.38f, 0.64f, 0), new[] { 25.35f, 9.3f, 14f, 15.25f, 3.7f, 26.6f }),
        ("Flower_Box", new(-0.64f, -0.3f, 0.64f, 0), new[] { 12.75f, 15.25f, 15.25f, 15.25f, 6.25f, 8.7f, 2.35f, 26.6f, 20f, 23.75f, 24.7f, 23.75f, 6.75f, 23.4f }),
        ("Bread_Table", new(-0.64f, -0.3f, 0.64f, 0), new[] { 8.95f, 8.6f }), // eight loaves for the eight who are in the gate
        ("Crates", new(-0.56f, -0.52f, 0.56f, 0), new[] { 15.6f, 13.8f, 14.95f, 8.2f, 3.1f, 30f }),
        ("Sacks", new(-0.49f, -0.38f, 0.49f, 0), new[] { 14.8f, 14.15f, 4.3f, 30.05f }),
        ("Handcart", new(-0.56f, -0.38f, 0.56f, 0), new[] { 13.85f, 14.3f, 3.6f, 28.8f }),
        ("Crate_Small", new(-0.25f, -0.25f, 0.25f, 0), new[] { 20.3f, 13.28f }),
        ("Barrels", new(-0.49f, -0.45f, 0.49f, 0), new[] { 19.65f, 8.3f, 15f, 29.2f, 12.6f, 23.55f }),
        ("Signpost", new(-0.11f, -0.15f, 0.11f, 0), new[] { 11.4f, 14.75f, 27.4f, 9.5f, 4.75f, 25.75f }),
        ("Pillar", new(-0.38f, -0.38f, 0.38f, 0), new[] { 7.8f, 16.3f, 11.2f, 16.3f, 7.8f, 18.9f, 11.2f, 18.9f }),
        ("Shrub", new(-0.43f, -0.52f, 0.43f, 0), new[] { 10.72f, 2.5f, 10.72f, 3.3f, 10.72f, 4.1f, 10.72f, 4.9f, 10.72f, 5.7f, 14.88f, 2.5f, 14.88f, 3.3f, 14.88f, 4.1f, 14.88f, 4.9f, 14.88f, 5.7f, 3.2f, 23.35f, 16.75f, 23.35f, 22.6f, 28.9f }),
        ("Flower_Bed", new(-0.94f, -0.38f, 0.94f, 0), new[] { 5.9f, 19.5f }),
        ("Vegetable_Bed", new(-0.94f, -0.38f, 0.94f, 0), new[] { 21.4f, 26.9f, 23.6f, 26.9f }),
    };

    static readonly (float x, float y)[] Lamps = { (5.5f, 9.2f), (12.05f, 15.35f), (16.5f, 15.3f), (26.5f, 9.3f), (5.65f, 26.7f), (13.35f, 26.3f), (11.75f, 23.6f) }; // the first is the gate's

    // The townspeople, two of each and far apart: from stop to stop in straight lines, and the same way back. x, y, where they look (v < > ^), about
    // how many seconds they stay (0 = only a corner). The first stop is where they stand when the town loads.
    // After a change run Tools/Redesign/Ashford_Town/routes_check.py: it reads this table and says what is in the way.
    // AshfordStoryBuilder.Aside names a stop of each for part 8.
    static readonly (string name, (float x, float y, char look, float wait)[] way)[] Routes =
    {
        // chatting, the bakery's window, a look at the gate
        ("Lady", new[] { (7.2f, 10.8f, 'v', 5f), (7.2f, 9.5f, '^', 0f), (9.1f, 9.3f, '^', 4f), (7.2f, 9.6f, '<', 0f), (6.8f, 12.9f, '<', 4f) }),
        // chatting, the gate, the water
        ("Old_Woman", new[] { (7.9f, 11.1f, '<', 4f), (7.9f, 12.7f, '<', 4f), (8.7f, 14.4f, 'v', 5f) }),
        // the crooked lamp from both sides, a rest
        ("Worker", new[] { (9.4f, 10.4f, '>', 4f), (9.4f, 12.3f, '>', 3f), (8.9f, 12.9f, 'v', 5f) }),
        // her goods, the bridge from the side, the well
        ("Market_Woman", new[] { (9.5f, 13.8f, 'v', 4f), (10.7f, 14f, 'v', 3f), (10.7f, 12.6f, '>', 5f) }),
        // the bridge: the boats, the water on the other side, the way south
        ("Gentleman", new[] { (10.3f, 17.5f, '>', 5f), (8.7f, 17.4f, '<', 4f), (9.8f, 20.2f, 'v', 4f) }),
        // from the stall to the well
        ("Gentleman", new[] { (16.9f, 14.6f, '^', 5f), (16.7f, 13.4f, '^', 0f), (16.7f, 12.2f, '<', 0f), (15.7f, 11.6f, '<', 5f) }),
        // the armour shop's two windows
        ("Market_Woman", new[] { (18.8f, 8.9f, '^', 4f), (16.8f, 8.9f, '^', 5f) }),
        // the armour shop, Elda's bench
        ("Lady", new[] { (19.6f, 9f, 'v', 5f), (20.2f, 9.25f, '>', 0f), (22.3f, 9.25f, 'v', 0f), (22.4f, 10.1f, '>', 0f), (24.2f, 10.2f, '>', 4f) }),
        // the stall from the front and from the side
        ("Worker", new[] { (19.6f, 14.5f, '^', 4f), (17.9f, 14.6f, '^', 5f), (19.6f, 14.5f, '^', 0f), (20.1f, 13.8f, '<', 3f) }),
        // the road out, Elda's shop from afar, the back of the stall
        ("Old_Woman", new[] { (24.8f, 11.3f, '>', 4f), (22.8f, 11.2f, '^', 4f), (20.2f, 11.2f, '<', 0f), (20.15f, 12.2f, '<', 4f) }),
    };

    // How they walk (Tools/Redesign/Townspeople/PROGRESS.md): pixels of ground in one round of six steps, milliseconds a step.
    static readonly Dictionary<string, (int pixels, int step)> Gait = new()
    {
        ["Lady"] = (24, 100), ["Worker"] = (24, 100), ["Gentleman"] = (28, 110), ["Merchant"] = (36, 150), ["Market_Woman"] = (22, 100), ["Old_Woman"] = (22, 170),
    };

    static readonly (string name, float x, float y)[] Guards =
        { ("Guard1_Moustache", 1.15f, 13.55f), ("Guard2_Young", 5.45f, 13.55f), ("Guard3_Old", 11.2f, 8.25f), ("Guard4_Woman", 13.95f, 8.25f) };

    internal static readonly Vector2 Gate = new(3.3f, 12.5f);
    static readonly Vector2 Arch = new(12.6f, 7.65f), Stone = new(12.6f, 4.9f), Stall = new(18.5f, 13.3f), Crooked = new(10.3f, 11.5f);
    internal static readonly Vector2 Arrival = new(14f, 5.35f); // beside the warp stone: right in front of it the top of the arch hides him

    static readonly Color Lamplight = new(1f, 0.69f, 0.18f);

    internal static Vector3 At(float x, float y) => new(x, H - y);
    static Vector3 At(Vector2 v) => At(v.x, v.y);

    static Material unlit, glow, dim;
    static List<GameObject> atNight;

    // ------------------------------------------------------------ build

    [MenuItem("Tools/OpenWorld/Ashford/Build Town")]
    static void Build()
    {
        Import();
        Materials();
        atNight = new List<GameObject>();

        MapSorting.InScene(ScenePath, scene =>
        {
            foreach (var old in scene.GetRootGameObjects())
                if (old.name is RootName or "World" or "WorldProps" or "WorldBuildings" or "SpawnPoint" or "Waypoint_ToRoad") Object.DestroyImmediate(old);

            var root = new GameObject(RootName).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            var town = root.gameObject.AddComponent<Town>();
            var edges = root.gameObject.AddComponent<ZoneLimits>();
            edges.area = new Rect(0f, H - Bottom, W, Bottom);
            edges.lostThings = At(12.6f, 9.6f);
            edges.heroSize = People;

            town.sky = scene.GetRootGameObjects().Select(g => g.GetComponent<Light2D>()).First(l => l != null && l.lightType == Light2D.LightType.Global);
            DungeonBuilder.SetLayers(town.sky, SortingLayer.layers);
            town.dayColor = MapLook.SunColor * new Color(1.07f, 1.04f, 1.01f); // a little brighter and warmer, to go with the clearing (card 87)
            town.sky.color = town.dayColor;
            var (day, night) = MapLook.Filters();
            town.look = MapLook.Look(scene, day, night);
            MapLook.ThingsForTown(town.look);

            Pictures(Group(root, "Pictures"), town);
            Walls(Group(root, "Walls"));
            var lights = Group(root, "Lights");
            Buildings(Group(root, "Buildings"), lights);
            var (lamp, glass) = Things(Group(root, "Things"), lights);
            var people = Group(root, "People");
            Townspeople(people);
            TownGuards(people);
            Traveling(root);
            ShopDoor(root);
            Portal(Group(root, "Gate"), town, lamp, glass);

            atNight.Add(lights.gameObject);
            foreach (var g in atNight) g.SetActive(false);
            town.nightLights = atNight.ToArray();
            AshfordStoryBuilder.Place(root); // the story scenes, from their own builder
        });
        Minimap();
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Built.");
    }

    internal static void Materials()
    {
        unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        glow = Mat("Assets/_Project/Art/VFX/PlainGlow.mat", "OpenWorld/PlainGlow");
        dim = Mat("Assets/_Project/Art/VFX/GroundDim.mat", "OpenWorld/GroundDim");
    }

    static void Pictures(Transform parent, Town town)
    {
        Baked("Ground_Town", "Default", -100);
        Baked("Canal_Town", "Default", -95);
        town.shadows = Baked("Shadows_Town", "Default", -90);
        Baked("Town_Back", Under, 20);
        Baked("Town_Front", Standing, 100);
        foreach (var (name, layer, order) in new[] { ("Town_Back_Lit", Under, 21), ("Town_Front_Lit", Standing, 101) })
        {
            var r = Baked(name, layer, order);
            r.sharedMaterial = unlit;
            atNight.Add(r.gameObject);
        }

        SpriteRenderer Baked(string name, string layer, int order) => Picture(parent, name, Pic(name), At(0f, 0f), layer, order);
    }

    static void Buildings(Transform parent, Transform lights)
    {
        foreach (var (name, x, y) in Shops)
        {
            var shop = Stand(parent, name, Pic(name), At(x, y), default);
            Lit(shop, name);
        }
        Lamp(lights, "BakeryLight", At(7.62f, 8.7f), 2.9f, 0.7f);
        Lamp(lights, "ArmourLight", At(17.62f, 8.35f), 2.6f, 0.55f);
        Lamp(lights, "EldaLight", At(23.62f, 9.15f), 2.5f, 0.5f);

        // South: the inn and the guild have a Door (ShopDoor).
        foreach (var (name, x, y, lit) in South)
        {
            var thing = Stand(parent, name, Pic(name), At(x, y), default);
            if (lit) Lit(thing, name);
        }
        Lamp(lights, "InnLight", At(14.45f, 23.4f), 2.6f, 0.55f);
        Lamp(lights, "GuildLight", At(22.35f, 23.7f), 3.6f, 0.6f);
        Lamp(lights, "TallLight", At(1.55f, 23.4f), 1.8f, 0.35f);
        Lamp(lights, "BrickLight", At(4.9f, 23.45f), 2f, 0.4f);
    }

    static (Light2D, SpriteRenderer) Things(Transform parent, Transform lights)
    {
        foreach (var (name, solid, feet) in Props)
            for (int i = 0; i < feet.Length; i += 2) Stand(parent, name, Pic(name), At(feet[i], feet[i + 1]), solid);

        var arch = Stand(parent, "Arch", Pic("Arch"), At(Arch), new(-1.05f, -0.3f, -0.64f, 0));
        Box(arch.gameObject, new(0.64f, -0.3f, 1.05f, 0));
        Stand(parent, "WarpStone", Picture(StoneArt), At(Stone), new(-0.9f, -0.7f, 0.9f, 0));

        // The trader stands between the stall and its counter.
        var stall = Stand(parent, "Stall", Pic("Stall"), At(Stall), new(-1.3f, -1.5f, 1.3f, 0));
        var trader = Picture(stall, "Trader", Cells("People/Merchant")[0], stall.position + new Vector3(0f, 0.34f), Standing, 1); // low, so little of the hat is over the awning
        trader.transform.localScale = new Vector3(People, People, 1f);
        Person(trader, "Merchant");
        Picture(stall, "Counter", Pic("Stall_Counter"), stall.position, Standing, 2);
        Lamp(lights, "StallLight", At(Stall.x, Stall.y - 0.1f), 2.4f, 0.7f);

        var crooked = Stand(parent, "Lamp_Crooked", Pic("Lamp_Crooked"), At(Crooked), new(-0.22f, -0.22f, 0.22f, 0));
        Lit(crooked, "Lamp_Crooked");
        Lamp(lights, "CrookedLight", At(Crooked.x, Crooked.y - 0.75f), 4.4f, 1f);

        (Light2D, SpriteRenderer) nearGate = default;
        for (int i = 0; i < Lamps.Length; i++)
        {
            var post = Stand(parent, "Lamp", Pic("Lamp"), At(Lamps[i].x, Lamps[i].y), new(-0.19f, -0.22f, 0.19f, 0));
            var glass = Lit(post, "Lamp");
            var light = Lamp(lights, "LampLight", At(Lamps[i].x, Lamps[i].y - 0.75f), 4.3f, 1f);
            if (i == 0) nearGate = (light, glass);
        }
        return nearGate;
    }

    static void Townspeople(Transform parent)
    {
        foreach (var (name, way) in Routes)
        {
            var body = Citizen(name, way[0].x, way[0].y);
            var one = Person(body, name);
            body.transform.parent.localScale = new Vector3(People, People, 1f); // picture and what is solid of them
            one.way = way.Select(s => new Townsperson.Stop { at = At(s.x, s.y), look = "v<>^".IndexOf(s.look), wait = s.wait }).ToArray();
            var box = body.GetComponentInParent<BoxCollider2D>();
            one.feet = new Rect((box.offset - box.size / 2f) * People, box.size * People);
            one.stride = Gait[name].pixels / 48f * People;
            one.speed = Gait[name].pixels / 48f / (Gait[name].step * 0.006f); // the same pace as before
            var moves = box.gameObject.AddComponent<Rigidbody2D>(); // solid and moving, but pushed by nothing
            moves.bodyType = RigidbodyType2D.Kinematic;
        }

        SpriteRenderer Citizen(string who, float x, float y) =>
            Stand(parent, who, Cells("People/" + who)[0], At(x, y), new(-0.3f, -0.3f, 0.3f, 0)).Find("Sprite").GetComponent<SpriteRenderer>();
    }

    static void TownGuards(Transform parent)
    {
        foreach (var (name, x, y) in Guards)
        {
            // Cut like the hero: the root is at the waist, z makes him count from his feet.
            var cells = Cells("People/" + name);
            var guard = Stand(parent, name, cells[0], At(x, y) + new Vector3(0f, HeroRoot, -HeroRoot) * People, new(-0.2f, -0.2f + HeroRoot, 0.2f, HeroRoot));
            var idle = guard.gameObject.AddComponent<GuardIdle>();
            idle.body = guard.Find("Sprite").GetComponent<SpriteRenderer>();
            idle.stand = cells[0];
            idle.breath = cells[1];
            idle.blink = cells[2];
            var lantern = Lamp(guard, "Lantern", guard.position + new Vector3(-0.09f, -0.24f) * People, 0.9f, 0.5f);
            atNight.Add(lantern.gameObject);
            guard.localScale = new Vector3(People, People, 1f);
        }
    }

    static Townsperson Person(SpriteRenderer body, string who)
    {
        var one = body.gameObject.AddComponent<Townsperson>();
        one.body = body;
        one.cells = Cells("People/" + who);
        return one;
    }

    // The way in and out: zone Village, waypoint Waypoint_ToRoad. The world map, the clearing and old saves know these names.
    static void Traveling(Transform root)
    {
        WaypointBuilder.Place(root, "Waypoint_ToRoad", At(Arrival), "the forest road", "WorldMap", "Waypoint_ToVillage");
        var waypoint = root.Find("Waypoint_ToRoad");
        var w = waypoint.GetComponent<Waypoint>();
        w.plain = true; // the warp stone stands there instead of an altar
        w.spot = Stone == Arrival ? default : (Vector2)(At(Stone) - At(Arrival)) + Vector2.up * 0.45f;
        w.reach = new Vector2(2.1f, 1.4f); // all round the stone, and where he arrives
        waypoint.Find("Altar").GetComponent<SpriteRenderer>().enabled = false;
        var spawn = Group(root, "SpawnPoint");
        spawn.tag = "RespawnPoint";
        spawn.position = At(Arrival);
    }

    /// <summary>The ways into the shops: Elda's (<see cref="EldaShopBuilder"/>), shut until she has told him to come, and the armour shop
    /// (<see cref="ArmourShopBuilder"/>), shut until Elda begins to trade too (<see cref="Trade.IsOpen"/>). And the inn (<see cref="InnBuilder"/>)
    /// and the Adventurers Guild (<see cref="GuildHallBuilder"/>).</summary>
    internal static void ShopDoor(Transform root)
    {
        DoorTo(root, Town.Shop, 23.62f, 8.9f, AshfordScene.Met);
        DoorTo(root, Town.ArmourShop, 17.62f, 7.9f, Trade.OpensWith);
        DoorTo(root, Town.Inn, 14.45f, 23.1f, InnStay.Out); // locked until he looks for a place to stay (InnBuilder)
        DoorTo(root, Town.Guild, 22.35f, 23.4f, RankStory.Earned); // locked until Elda has paid her promise
    }

    // x, y: the foot of the house, in the middle of its door.
    static void DoorTo(Transform root, string zone, float x, float y, string opensWith)
    {
        var old = root.Find("Door_" + zone);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var door = Group(root, "Door_" + zone).gameObject.AddComponent<Door>();
        door.transform.position = At(x, y);
        door.zone = zone;
        door.arriveAt = "Door_Street";
        // His collider reaches three quarters of a tile over his feet: against the wall they are about 0.75 below it.
        Vector2 corner = At(x - 0.4f, y + 1.05f);
        door.step = new Rect(corner, new Vector2(0.8f, 1.05f));
        door.way = Vector2.up;
        door.arriveSpot = At(x, y + 1.2f - HeroRoot * People);
        door.opensWith = opensWith;
    }

    // ------------------------------------------------------------ the gate (closed to the player: it leads nowhere yet)

    static void Portal(Transform parent, Town town, Light2D lamp, SpriteRenderer lampGlass)
    {
        parent.position = At(Gate);
        var a = Aura(parent, town);
        a.lamp = lamp;
        a.lampGlass = lampGlass;
        var moving = a.moving.transform;
        a.joints = new[] { At(3.313f, 12.531f), At(3.313f, 12.609f), At(3.234f, 12.188f) }.Select((at, i) =>
        {
            var j = Picture(moving, "Joints_" + (i + 1), Pic("Gate/Aura_Joints_Ashford_" + (i + 1)), at, Under, 3);
            // Exactly on the painted joints: the picture's corner on a whole pixel.
            Vector2 corner = (Vector2)at - j.sprite.rect.size / 64f;
            j.transform.position = new Vector3(Mathf.Round(corner.x * 32f) / 32f, Mathf.Round(corner.y * 32f) / 32f) + (Vector3)(j.sprite.rect.size / 64f);
            j.sharedMaterial = glow;
            return j;
        }).ToArray();
        a.watchers = new[] { "Guard1_Moustache", "Guard2_Young" }.Select(name =>
        {
            var guard = parent.parent.Find("People/" + name);
            var rim = Picture(guard, "Rim", Pic("Gate/" + name + "_Rim"), guard.position, Standing, 1);
            rim.sharedMaterial = glow;
            return new GateAura.Watcher { body = guard.Find("Sprite").GetComponent<SpriteRenderer>(), rim = rim };
        }).ToArray();

    }

    /// <summary>A white gate standing open at parent's place, without the light in the ground's joints and without watchers: the caller gives both.
    /// Also used by <see cref="RankBuilder"/>.</summary>
    internal static GateAura Aura(Transform parent, Town town)
    {
        var a = parent.gameObject.AddComponent<GateAura>();
        a.town = town;
        a.idle = Cells("Gate/Portal_E").Skip(28).Take(48).ToArray();
        a.portal = Stand(parent, "Portal_E", a.idle[0], parent.position, new(-1.25f, -0.6f, 1.25f, 0)).Find("Sprite").GetComponent<SpriteRenderer>();
        a.portal.sharedMaterial = unlit; // keeps its own colours at night

        a.dim = Picture(parent, "Dim", Pic("Gate/Aura_Dim"), parent.position, Under, 1);
        a.dim.sharedMaterial = dim;
        var moving = Group(parent, "Moving");
        moving.position = parent.position;
        a.moving = moving.gameObject;
        a.lightCells = Cells("Gate/Aura_Light");
        a.lightRings = Picture(moving, "Light", a.lightCells[0], parent.position, Under, 2);
        a.lightRings.sharedMaterial = glow;
        a.mistCells = Cells("Gate/Aura_Mist");
        a.mist = Picture(moving, "Mist", a.mistCells[0], parent.position, Under, 8);
        a.mist.sharedMaterial = unlit;

        a.motes = Enumerable.Range(0, 22).Select(i =>
        {
            var m = Picture(moving, "Mote", Pic("Gate/Aura_Mote"), parent.position, Under, 9);
            m.sharedMaterial = unlit;
            m.color = new Color32(226, 242, 250, 255);
            m.transform.localScale = Vector3.one * (i % 3 == 2 ? 2f : 1f);
            return m;
        }).ToArray();

        var bits = Cells("Gate/Aura_Stones");
        var shadow = Pic("Gate/Aura_StoneShadow");
        // y up here; height above the ground, which stone, when it drifts.
        a.stones = new (float x, float y, float height, int kind, float phase)[]
        {
            (-1.62f, -0.10f, 0.55f, 0, 0f), (-1.95f, 0.30f, 0.95f, 1, 0.35f), (-1.38f, -0.42f, 0.28f, 3, 0.6f), (1.58f, -0.16f, 0.70f, 4, 0.2f),
            (1.98f, 0.22f, 0.38f, 2, 0.75f), (1.42f, 0.55f, 1.25f, 1, 0.5f), (-1.45f, 0.62f, 1.5f, 3, 0.1f),
        }.Select(s =>
        {
            var at = new Vector3(s.x, s.y);
            var dark = Picture(moving, "StoneShadow", shadow, parent.position + at, Under, 7);
            dark.sharedMaterial = unlit;
            dark.color = new Color32(20, 18, 30, 89);
            var body = Picture(moving, "Stone", bits[s.kind], parent.position + at, Standing, 0);
            body.sharedMaterial = unlit;
            return new GateAura.Stone { at = at, height = s.height, phase = s.phase, body = body, shadow = dark };
        }).ToArray();

        // Cold light on whoever comes near. Not on the ground: that has the pictures above.
        a.coldLight = DungeonBuilder.NewLight(moving, "ColdLight", parent.position, a.cold, 0.4f, Light2D.LightType.Point);
        a.coldLight.pointLightInnerRadius = 0f;
        a.coldLight.pointLightOuterRadius = 4f;
        a.coldLight.falloffIntensity = 0.5f;
        DungeonBuilder.SetLayers(a.coldLight, SortingLayer.layers.Where(l => l.name == Standing));
        return a;
    }

    // ------------------------------------------------------------ walls: everything that is not walkable

    static void Walls(Transform parent)
    {
        const float Around = 2f; // solid beyond the edge of the map too
        var body = parent.gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var whole = parent.gameObject.AddComponent<CompositeCollider2D>();
        whole.geometryType = CompositeCollider2D.GeometryType.Polygons; // filled, so a spot inside a wall is never free

        float[] Lines(System.Func<Vector4, float> a, System.Func<Vector4, float> b, float end) =>
            Walk.Concat(ShopWalls).Concat(SouthSolid).SelectMany(v => new[] { a(v), b(v) }).Concat(new[] { -Around, 0f, end, end + Around }).Distinct().OrderBy(v => v).ToArray();
        float[] xs = Lines(v => v.x, v => v.z, W), ys = Lines(v => v.y, v => v.w, Bottom);

        // Runs of solid cells per row, joined with the same run of the row above.
        var open = new List<(int from, int to, int top)>();
        for (int j = 0; j < ys.Length; j++)
        {
            var runs = new List<(int from, int to)>();
            for (int i = 0; j + 1 < ys.Length && i + 1 < xs.Length; i++)
            {
                if (IsOpen((xs[i] + xs[i + 1]) / 2f, (ys[j] + ys[j + 1]) / 2f)) continue;
                int from = i;
                while (i + 2 < xs.Length && !IsOpen((xs[i + 1] + xs[i + 2]) / 2f, (ys[j] + ys[j + 1]) / 2f)) i++;
                runs.Add((from, i + 1));
            }
            foreach (var o in open.Where(o => !runs.Contains((o.from, o.to))).ToArray())
            {
                var box = parent.gameObject.AddComponent<BoxCollider2D>();
                box.compositeOperation = Collider2D.CompositeOperation.Merge;
                Shape(box, new Vector4(xs[o.from], ys[o.top] - H, xs[o.to], ys[j] - H));
                open.Remove(o);
            }
            foreach (var r in runs) if (!open.Any(o => (o.from, o.to) == r)) open.Add((r.from, r.to, j));
        }
        whole.GenerateGeometry();
    }

    static bool IsOpen(float x, float y)
    {
        bool In(Vector4 b) => x > b.x && x < b.z && y > b.y && y < b.w;
        return Walk.Any(In) && !ShopWalls.Any(In) && !SouthSolid.Any(In);
    }

    // ------------------------------------------------------------ minimap: the pictures made small, darker where he can't go

    static void Minimap()
    {
        const int Ppu = 2, Cell = 32 / Ppu, Down = 34, w = (int)W * Ppu, h = Down * Ppu; // Down: Bottom rounded up to whole tiles
        int width = (int)W * 32, height = Down * 32;
        var sum = new Color[width * height];
        void Add(string name, float x, float y, bool corner)
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(Art + name + ".png"));
            var px = t.GetPixels();
            // corner: a picture of the town from its top left
            int left = corner ? 0 : Mathf.RoundToInt(x * 32f - t.width / 2f), low = corner ? height - t.height : Mathf.RoundToInt((Down - y) * 32f);
            for (int v = 0; v < t.height; v++) for (int u = 0; u < t.width; u++)
            {
                int a = left + u, b = low + v;
                if (a < 0 || b < 0 || a >= width || b >= height) continue;
                var c = px[v * t.width + u];
                sum[b * width + a] = Color.Lerp(sum[b * width + a], c, c.a);
            }
            Object.DestroyImmediate(t);
        }
        foreach (var n in new[] { "Ground_Town", "Canal_Town", "Town_Back" }) Add(n, 0f, 0f, true);
        foreach (var (name, x, y) in Shops) Add(name, x, y, false);
        foreach (var (name, _, feet) in Props) for (int i = 0; i < feet.Length; i += 2) Add(name, feet[i], feet[i + 1], false);
        Add("Stall", Stall.x, Stall.y, false);
        foreach (var (name, x, y, _) in South) Add(name, x, y, false);
        Add("Town_Front", 0f, 0f, true);

        const int Rim = 2; // past the edge the minimap repeats the last pixels: make them one quiet colour
        var map = Enumerable.Repeat(new Color32(52, 62, 44, 255), (w + 2 * Rim) * (h + 2 * Rim)).ToArray();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            Color c = Color.black;
            for (int v = 0; v < Cell; v++) for (int u = 0; u < Cell; u++) c += sum[(y * Cell + v) * width + x * Cell + u] / (Cell * Cell);
            c.a = 1f;
            float tx = (x + 0.5f) / Ppu, ty = Down - (y + 0.5f) / Ppu;
            map[(y + Rim) * (w + 2 * Rim) + x + Rim] = IsOpen(tx, ty) ? c * 1.12f : new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, 1f);
        }
        MinimapBaker.Save("Village", map, w + 2 * Rim, h + 2 * Rim, new Vector2Int(-Rim / Ppu, (int)H - Down - Rim / Ppu));
    }

    // ------------------------------------------------------------ pieces

    internal static Transform Group(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    internal static SpriteRenderer Picture(Transform parent, string name, Sprite sprite, Vector3 at, string layer, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.position = at;
        r.sprite = sprite;
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        r.spriteSortPoint = SpriteSortPoint.Pivot;
        return r;
    }

    /// <summary>Sorted with the hero by its foot. solid: from the foot, y down; nothing = its walls are elsewhere.</summary>
    internal static Transform Stand(Transform parent, string name, Sprite sprite, Vector3 at, Vector4 solid)
    {
        var t = Group(parent, name);
        t.position = at;
        t.gameObject.AddComponent<SortingGroup>().sortingLayerName = Standing;
        Picture(t, "Sprite", sprite, at, Standing, 0);
        if (solid != default) Box(t.gameObject, solid);
        return t;
    }

    // The layout was tested with a hero 0.3 deep; his real collider is 0.52. The difference comes off the front of every thing,
    // so he can walk where the layout says (behind the cart to the trader, for one).
    internal static void Box(GameObject go, Vector4 solid)
    {
        solid.w -= Mathf.Clamp(solid.w - solid.y - 0.15f, 0f, 0.22f);
        Shape(go.AddComponent<BoxCollider2D>(), solid);
    }

    static void Shape(BoxCollider2D box, Vector4 b)
    {
        box.size = new Vector2(b.z - b.x, b.w - b.y);
        box.offset = new Vector2((b.x + b.z) / 2f, -(b.y + b.w) / 2f);
    }

    static SpriteRenderer Lit(Transform thing, string name)
    {
        var r = Picture(thing, "Lit", Pic(name + "_Lit"), thing.position, Standing, 1);
        r.sharedMaterial = unlit;
        atNight.Add(r.gameObject);
        return r;
    }

    internal static Light2D Lamp(Transform parent, string name, Vector3 at, float reach, float strength)
    {
        var l = DungeonBuilder.NewLight(parent, name, at, Lamplight, strength * 1.5f, Light2D.LightType.Point);
        l.pointLightInnerRadius = 0f;
        l.pointLightOuterRadius = reach;
        l.falloffIntensity = 0.55f;
        DungeonBuilder.SetLayers(l, SortingLayer.layers);
        return l;
    }

    static Material Mat(string path, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    // ------------------------------------------------------------ art

    static Sprite Picture(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    static Sprite Pic(string name) => Picture(Art + name + ".png");
    internal static Sprite[] Cells(string name) => AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png").OfType<Sprite>().OrderBy(s => s.name).ToArray();

    static void Import()
    {
        var foot = new Vector2(0.5f, 0f);
        foreach (var path in Directory.GetFiles(Art, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            bool whole = name.Contains("_Town") || name.StartsWith("Town_");
            One(name, 32, whole ? SpriteAlignment.TopLeft : SpriteAlignment.BottomCenter, whole ? new Vector2(0f, 1f) : foot);
        }
        foreach (var name in Gait.Keys) Grid("People/" + name, 48, 96, 96, 36, new Vector2(0.5f, 20f / 96f)); // rows down, left, right, up
        foreach (var (name, _, _) in Guards)
        {
            Grid("People/" + name, 48, 96, 96, 12, new Vector2(0.5f, 41f / 96f));
        }
        foreach (var name in new[] { "Guard1_Moustache_Rim", "Guard2_Young_Rim" }) One("Gate/" + name, 48, SpriteAlignment.Custom, new Vector2(0.5f, 41f / 96f));
        Grid("Gate/Portal_E", 24, 144, 112, 90, new Vector2(0.5f, 8f / 112f)); // 24 = twice its old size
        var middle = new Vector2(0.5f, 0.5f);
        foreach (var name in new[] { "Aura_Dim", "Aura_Mote", "Aura_StoneShadow" }) One("Gate/" + name, 24, SpriteAlignment.Center, middle);
        for (int i = 1; i <= 3; i++) One("Gate/Aura_Joints_Ashford_" + i, 32, SpriteAlignment.Center, middle);
        Grid("Gate/Aura_Light", 24, 160, 96, 5, middle);
        Grid("Gate/Aura_Mist", 24, 304, 176, 48, middle);
        // The stones lie in the upper left corner of their cells.
        var sizes = new[] { (6, 5), (4, 4), (5, 4), (4, 3), (6, 4) };
        EldaArtBuilder.Slice(Art + "Gate/Aura_Stones.png", sizes.Select((s, i) => ("Aura_Stones_" + i, new Rect(i * 8, 8 - s.Item2, s.Item1, s.Item2))).ToList(),
            SpriteAlignment.BottomCenter, foot, ppu: 24);
    }

    static void One(string name, int ppu, SpriteAlignment alignment, Vector2 pivot)
    {
        var (w, h) = Size(Art + name + ".png");
        EldaArtBuilder.Slice(Art + name + ".png", new() { (Path.GetFileName(name), new Rect(0, 0, w, h)) }, alignment, pivot, ppu: ppu);
    }

    internal static void Grid(string name, int ppu, int cw, int ch, int count, Vector2 pivot)
    {
        var (w, h) = Size(Art + name + ".png");
        int columns = w / cw;
        EldaArtBuilder.Slice(Art + name + ".png", Enumerable.Range(0, count).Select(i =>
            ($"{Path.GetFileName(name)}_{i:00}", new Rect(i % columns * cw, h - (i / columns + 1) * ch, cw, ch))).ToList(), SpriteAlignment.Custom, pivot, ppu: ppu);
    }

    static (int w, int h) Size(string path)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(path));
        var size = (t.width, t.height);
        Object.DestroyImmediate(t);
        return size;
    }
}
