using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Parts 3 to 8 (EldaShopScene) are placed by <see cref="PlaceInShop"/>, which Build Elda Shop calls.
/// Tools > OpenWorld > Ashford > Build Story: Elda, the crowd's noise and the conversations of AshfordScene (parts 1 and 2) and GateScene (the end of part 8),
/// all under "Ashford/Story". Build Town calls it too, so a rebuilt town keeps its story. Run Build Elda Art first if her pictures changed.
/// The words are LOCKED in Ashford_Script.md: change them there first. Faces per line are chosen here (Tools/Redesign/Elda_Portrait_Handoff.md).
/// </summary>
public static class AshfordStoryBuilder
{
    const string CrowdSound = "Assets/_Project/Resources/Sounds/Crowd.wav", Word = "\u25A0\u25A0\u25A0\u25A0"; // the word that won't come out
    const string PixelFont = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset", BlockFont = "Assets/_Project/Fonts/Pixel/Blocked Word.asset", Letters = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

    const string HerArt = "Assets/_Project/Art/Npc/Elda/", ScreenArt = "Assets/_Project/Art/World/LevelScreen/", ShopArt = "Assets/_Project/Art/World/EldaShop/", GateView = ShopArt + "Gate_View.png", LedgerCloseup = ShopArt + "Ledger_Closeup";

    // Part 8: where the townspeople stand aside, in the order of TownBuilder's Routes: which stop of their own way, and where they look.
    static readonly (string name, int stop, char look)[] Aside =
    {
        ("Lady", 2, 'v'), ("Old_Woman", 2, '^'), ("Worker", 0, 'v'), ("Market_Woman", 1, '^'), ("Gentleman", 0, '^'),
        ("Gentleman", 3, '<'), ("Market_Woman", 1, '<'), ("Lady", 0, '<'), ("Worker", 1, '<'), ("Old_Woman", 1, '<'),
    };

    // Elda's way round the counter in her shop, tiles from the top left: her feet behind it, and beside its left end.
    const float Behind = 4.25f, BesideCounter = 10.5f;


    [MenuItem("Tools/OpenWorld/Ashford/Build Story")]
    static void Build()
    {
        MapSorting.InScene("Assets/_Project/Scenes/Village.unity", scene =>
        {
            foreach (var old in MapSorting.All(scene).Where(t => t.name == "Elda" && t.parent != null && t.parent.name != "Story").ToArray()) Object.DestroyImmediate(old.gameObject);
            var town = scene.GetRootGameObjects().First(g => g.name == "Ashford").transform;
            Place(town);
            TownBuilder.ShopDoor(town);
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Story built.");
    }

    /// <summary>Parts 9 to 11. Of its own in the scene, so building the dungeon again keeps it; if the rooms move, change the places here.</summary>
    [MenuItem("Tools/OpenWorld/Ashford/Build Dungeon Story")]
    static void BuildInDungeon()
    {
        MapSorting.InScene("Assets/_Project/Scenes/DungeonScene/DGrade.unity", scene =>
        {
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == "AshfordStory")) Object.DestroyImmediate(old);
            var root = new GameObject("AshfordStory").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, scene); // not the open one
            var s = root.gameObject.AddComponent<DungeonStory>();
            s.room = Object.FindAnyObjectByType<BossRoom>();
            s.atEntrance = new Vector2(2.4f, 2.6f); // beside the gate
            s.atDoor = new Vector2(s.room.floor.center.x - 1.1f, s.room.floor.yMin - 3.8f);
            s.insideRoom = new Vector2(s.room.floor.center.x, s.room.floor.yMin + 2.2f);
            Sprite[] idle = SwordIdle();
            var elda = TownBuilder.Stand(root, "Elda", idle[0], s.atEntrance, new Vector4(-0.25f, -0.25f, 0.25f, 0f));
            elda.Find("Sprite").tag = "Item"; // only the picture: MinimapBaker leaves items out, or she is baked in as a wall. "Npc" would give her a dot that shows the way
            EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
            s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
            s.elda.front = idle;
            PlaceAfterBoss(root, s.room);
            NineDaysBuilder.InDungeon(root, s.room);
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Dungeon story built.");
    }

    /// <summary>Part 11: she stands in the open door of the boss room.</summary>
    static void PlaceAfterBoss(Transform story, BossRoom room)
    {
        var root = TownBuilder.Group(story, "AfterBoss");
        var s = root.gameObject.AddComponent<AfterBossScene>();
        s.room = room;
        float x = room.door.transform.position.x, floor = room.floor.yMin;
        s.inDoor = new Vector2(x, floor - 2.3f); // under the arch, or it hides her
        s.stopsAt = new Vector2(x, floor - 2.8f);
        s.goneAt = new Vector2(x, floor - 8.5f);
        s.heStands = new Vector2(x, floor + 1f);
        s.heStarts = room.floor.center;

        Sprite[] walk = EldaShopBuilder.Grid(HerArt + "Elda_Walk.png", 9, 4, new Vector2(0.5f, 20f / 96f)); // her shadow is in it
        Sprite[] Row(int row, int from, int count) => walk.Skip(row * 9 + from).Take(count).ToArray(); // down, left, right, up
        var elda = TownBuilder.Stand(root, "Elda", walk[27], s.inDoor, default);
        elda.Find("Sprite").tag = "Item"; // as above, for the minimap
        s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
        s.elda.front = Row(0, 0, 3);
        s.elda.left = Row(1, 0, 3);
        s.elda.side = Row(2, 0, 3);
        s.elda.back = Row(3, 0, 3);
        s.steps = Row(0, 3, 6);
        elda.gameObject.SetActive(false);

        s.screenBox = BlueBox(root);
        s.screenBox.closesAfter = 3.5f;
        s.screenBox.lift = 105f; // over his head: he and she stay in sight
        s.questTitle = "SUB QUEST COMPLETE";
        s.questLines = new[] { "#THE ONE THAT SWALLOWS", "Old Gulper has been defeated.", "", "Reward:\t???" };
    }

    static ScreenBox BlueBox(Transform on)
    {
        var box = on.gameObject.AddComponent<ScreenBox>();
        box.box = AssetDatabase.LoadAssetAtPath<Sprite>(ScreenArt + "Screen_Box.png");
        box.divider = AssetDatabase.LoadAssetAtPath<Sprite>(ScreenArt + "Screen_Divider.png");
        box.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFont);
        box.plateSize = new Vector2(320f, 96f); // it grows with its lines
        return box;
    }

    /// <summary>Replaces "Story" under the town. The town's people must stand already.</summary>
    internal static void Place(Transform town)
    {
        BlockedLetter();
        var before = town.Find("Story");
        if (before != null) Object.DestroyImmediate(before.gameObject);
        var root = TownBuilder.Group(town, "Story");
        var s = root.gameObject.AddComponent<AshfordScene>();

        s.start = TownBuilder.At(TownBuilder.Arrival.x, TownBuilder.Arrival.y);
        s.spots = new[]
        {
            Spot("Ashford_SawWell", 13.41f, 11.04f, 14.99f, 11.9f, 1.1f, "Ashford_1_Well"),
            Spot("Ashford_SawBakery", 6.4f, 7.6f, 9.2f, 8.4f, 1.25f, "Ashford_1_Bakery"),
            Spot("Ashford_SawLamp", 10.1f, 11.3f, 10.5f, 11.5f, 1.1f, "Ashford_1_Lamp"),
        };
        QuestTargets(root);
        s.inTheWay = new[] { town.Find("Things"), town.Find("Buildings") };

        // Only her walking sheet, so she never changes size or place between standing and walking.
        Sprite[] walk = EldaShopBuilder.Grid(HerArt + "Elda_Walk.png", 9, 4, new Vector2(0.5f, 20f / 96f));
        Sprite[] Row(int row, int from, int count) => walk.Skip(row * 9 + from).Take(count).ToArray(); // down, left, right, up
        var elda = TownBuilder.Stand(root, "Elda", walk[0], s.start, default);
        Grow(elda);
        EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
        s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
        s.elda.front = Row(0, 0, 3);
        s.elda.left = Row(1, 0, 3);
        s.elda.side = Row(2, 0, 3);
        s.elda.back = Row(3, 0, 3);
        s.steps = Enumerable.Range(0, 4).SelectMany(row => Row(row, 3, 6)).ToArray();
        elda.gameObject.SetActive(false);
        s.waitsAt = TownBuilder.At(22.7f, 9.45f); // left of her door, clear of the way in
        s.laneY = TownBuilder.At(0f, 9.75f).y;

        // The crooked lamp has a switch of its own.
        var crooked = town.Find("Things/Lamp_Crooked").gameObject;
        if (!crooked.TryGetComponent(out CrookedLamp lamp)) lamp = crooked.AddComponent<CrookedLamp>();
        lamp.glass = crooked.transform.Find("Lit").GetComponent<SpriteRenderer>();
        lamp.glow = town.Find("Lights/CrookedLight").GetComponent<Light2D>();

        var noise = TownBuilder.Group(root, "Crowd").gameObject.AddComponent<AudioSource>();
        noise.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(CrowdSound);
        noise.loop = true;
        noise.playOnAwake = true;
        noise.spatialBlend = 0f;
        noise.volume = 0f;
        s.crowd = noise.gameObject.AddComponent<CrowdNoise>();
        s.town = Object.FindAnyObjectByType<Town>();


        PlaceAtGate(town, root, s.crowd);
        NineDaysBuilder.InTown(town, root, s.crowd);
        RankBuilder.InTown(town);
    }

    /// <summary>The end of part 8: the square, the gate, the quest.</summary>
    static void PlaceAtGate(Transform town, Transform story, CrowdNoise crowd)
    {
        var root = TownBuilder.Group(story, "Gate");
        var s = root.gameObject.AddComponent<GateScene>();
        s.crowd = crowd;
        s.heStands = Feet(3.4f, 13.3f);
        Sprite[] idle = SwordIdle();
        var elda = TownBuilder.Stand(root, "Elda", idle[0], TownBuilder.At(2f, 13.3f), new Vector4(-0.25f, -0.25f, 0.25f, 0f));
        Grow(elda);
        EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
        s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
        s.elda.front = idle;
        QuestTargetOn(elda.gameObject, "EldaAtGate", 1.15f * EldaShopBuilder.People);
        elda.gameObject.SetActive(false);

        s.town = town.GetComponent<Town>();
        s.onThem = DungeonBuilder.NewLight(root, "OnThem", s.heStands, new Color(0.8f, 0.9f, 1f), 0f, Light2D.LightType.Point);
        s.onThem.pointLightInnerRadius = 0.8f;
        s.onThem.pointLightOuterRadius = 2.6f;
        DungeonBuilder.SetLayers(s.onThem, SortingLayer.layers.Where(l => l.name == "Players")); // people, not the ground
        s.onThem.enabled = false;

        // In a row over their way, the gate's own two next to it.
        s.guards = new[] { ("Guard1_Moustache", 5.3f), ("Guard2_Young", 6.2f), ("Guard3_Old", 7.1f), ("Guard4_Woman", 8f) }
            .Select(g => new GateScene.Guard { who = town.Find("People/" + g.Item1), at = Feet(g.Item2, 11.3f) }).ToArray();

        var people = town.Find("People").GetComponentsInChildren<Townsperson>(true);
        if (!people.Select(p => p.transform.parent.name).SequenceEqual(Aside.Select(a => a.name))) Debug.LogError("[Ashford] Aside does not fit the townspeople in TownBuilder.Routes.");
        s.watchers = people.Zip(Aside, (p, a) => new GateScene.Watcher { who = p, stop = a.stop, look = "v<>^".IndexOf(a.look) }).ToArray();

        // The blue screen's art is made by Build Clearing.
        s.levelScreen = root.gameObject.AddComponent<LevelScreen>();
        s.levelScreen.screen = Enumerable.Range(0, 24).Select(i => Named(ScreenArt + "Screen_World.png", "Screen_World_" + i)).ToArray();
        s.levelScreen.unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        s.screenBox = BlueBox(root);
        s.questTitle = "SUB QUEST ISSUED";
        s.questLines = new[] // the marks are explained in ScreenBox
        {
            "#THE ONE THAT SWALLOWS", "Eight entered this gate. None returned.", "",
            "Objective:\tDefeat Old Gulper *ALONE*", "Location:\tAshford Gate", "True rank:\tD Rank", "Time limit:\t3 hours", "", // the time is story only
            "Reward:\t???", "Failure:\t???",
        };


        var prompt = TownBuilder.Group(root, "ClosedGate");
        prompt.position = TownBuilder.At(TownBuilder.Gate.x, TownBuilder.Gate.y);
        prompt.gameObject.AddComponent<ClosedGate>();
    }

    // In town she is as big as in her shop.
    static void Grow(Transform her) => her.localScale = new Vector3(EldaShopBuilder.People, EldaShopBuilder.People, 1f);

    static Sprite Named(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s => s.name == name);

    /// <summary>Standing with the sword: idle, breathe, blink.</summary>
    static Sprite[] SwordIdle() => EldaShopBuilder.Grid(HerArt + "Elda_Sword_Idle.png", 3, 1, new Vector2(0.5f, 20f / 96f));

    static Sprite[] Sword() => EldaShopBuilder.Grid(HerArt + "Elda_Sword.png", 6, 1, new Vector2(0.5f, 20f / 96f));

    // What quests in town point at: the tip of the arrow, over the thing's picture.
    static void QuestTargets(Transform story)
    {
        foreach (var (id, at) in new[] { ("Well", new Vector2(14.2f, 12.35f)), ("Bakery", new Vector2(7.62f, 15.25f)), ("CrookedLamp", new Vector2(10.4f, 12.8f)),
            ("Gate", (Vector2)TownBuilder.At(TownBuilder.Gate.x, TownBuilder.Gate.y - 2.6f)) })
        {
            var t = TownBuilder.Group(story, "Quest_" + id);
            t.position = at;
            t.gameObject.AddComponent<QuestTarget>().id = id;
        }
    }

    static void QuestTargetOn(GameObject thing, string id, float over)
    {
        var t = thing.AddComponent<QuestTarget>();
        t.id = id;
        t.offset = new Vector2(0f, over);
    }

    /// <summary>Parts 3 to 8: Elda, her poses, the tea and the words, in the finished room. counter = the group of its pieces.</summary>
    internal static void PlaceInShop(Transform shop, ShopRoom room, Transform counter)
    {
        BlockedLetter();
        var feet = new Vector2(0.5f, 20f / 96f);
        Sprite[] walk = EldaShopBuilder.Grid(HerArt + "Elda_Walk.png", 9, 4, feet), slam = EldaShopBuilder.Grid(HerArt + "Elda_Slam.png", 7, 2, feet);
        Sprite[] Row(int row, int from, int count) => walk.Skip(row * 9 + from).Take(count).ToArray(); // down, left, right, up

        var s = TownBuilder.Group(shop, "Story").gameObject.AddComponent<EldaShopScene>();
        const float Size = EldaShopBuilder.People; // whoever is scaled gets it when all their parts are in place
        Vector2 At(float x, float y) => EldaShopBuilder.At(x, y);
        Vector2 HisFeet(float x, float y) => At(x, y) + Vector2.up * (TownBuilder.HeroRoot * Size);
        s.room = room;
        s.street = shop.Find("Door_Street").GetComponent<Door>();
        s.people = Size;
        s.lockSpot = At(10.375f - 10f / 48f * Size, 8.75f); // her hand, 10 pixels beside her, over the handle
        s.counterSpot = At(13.188f, Behind);
        s.windowSpot = At(6.67f, 4.15f);
        s.toTable = new[] { At(10f, 7.75f), At(7.75f, 7.75f) };
        s.tableToCounter = new[] { At(BesideCounter, 7.75f), At(BesideCounter, Behind), s.counterSpot };
        s.counterToWindow = new[] { At(BesideCounter, Behind), s.windowSpot };
        s.counterToDoor = new[] { At(BesideCounter, Behind), At(10.3f, 8.4f), At(10f, 9.6f) };

        var elda = TownBuilder.Group(s.transform, "Elda");
        elda.position = s.counterSpot;
        QuestTargetOn(elda.gameObject, "Elda", 1.5f); // she is 1.5 times as big in here
        elda.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName = "Players";
        var body = elda.gameObject.AddComponent<SpriteRenderer>();
        body.sortingLayerName = "Players";
        body.sprite = walk[0];
        s.elda = elda.gameObject.AddComponent<NpcSprite>();
        s.elda.faceRadius = 7f; // the whole room in front of her
        s.elda.front = Row(0, 0, 3);
        s.elda.left = Row(1, 0, 3);
        s.elda.side = Row(2, 0, 3);
        s.elda.back = Row(3, 0, 3);
        s.steps = Enumerable.Range(0, 4).SelectMany(row => Row(row, 3, 6)).ToArray();
        s.herShadow = EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
        s.herShadow.gameObject.SetActive(false);
        elda.localScale = new Vector3(Size, Size, 1f);
        s.smile = EldaShopBuilder.Grid(HerArt + "Elda_Smile.png", 5, 1, feet).Take(4).ToArray();
        s.leanBody = slam[6];
        s.leanArm = slam[13];
        s.arms = TownBuilder.Picture(counter, "HerArms", s.leanArm, s.counterSpot, "Players", 8); // above everything on the counter
        s.arms.transform.localScale = new Vector3(Size, Size, 1f);
        s.arms.enabled = false;
        s.sword = Sword();
        s.swordSteps = EldaShopBuilder.Grid(HerArt + "Elda_Walk_Sword.png", 6, 1, feet);
        var place = TownBuilder.Group(s.transform, "HerPlace");
        place.position = s.windowSpot;
        TownBuilder.Box(place.gameObject, new Vector4(-0.4f, -0.4f, 0.4f, 0f));
        s.herPlace = place.GetComponent<Collider2D>();
        s.herPlace.enabled = false;
        s.heStarts = HisFeet(10.9f, 7.7f);
        s.heTalks = HisFeet(13.188f, 6.281f);

        // The tea. It stands on the small table until she brings it over.
        Sprite Thing(string name) => AssetDatabase.LoadAllAssetsAtPath(ShopArt + name + ".png").OfType<Sprite>().First();
        SpriteRenderer On(Transform parent, string name, string picture, Vector2 at, int order)
        {
            var r = TownBuilder.Picture(parent, name, Thing(picture), at, "Players", order);
            r.enabled = false;
            return r;
        }
        s.table = shop.Find("Things/Table/Sprite").GetComponent<SpriteRenderer>();
        s.tableEmpty = Thing("Table_Empty");
        s.potPlace = At(13.5f, 4.42f);
        s.cupPlace = At(13f, 4.28f);
        s.cupForHim = At(13.22f, 4.53f);
        s.herCup = On(counter, "Cup_Hers", "Cup_Empty", s.cupPlace, 5);
        s.stream = On(counter, "Tea_Stream", "Tea_Stream", s.cupPlace, 6);
        s.hisCup = On(counter, "Cup_His", "Cup_Empty", s.cupPlace, 6);
        s.pot = On(counter, "Teapot", "Teapot", s.potPlace, 7);
        s.potPours = Thing("Teapot_Pour");
        s.cupFull = Thing("Cup");
        s.cupEmpty = Thing("Cup_Empty");
        s.saucer = Thing("Saucer");
        s.carried = On(elda, "Carried_Pot", "Teapot", elda.position, 1);
        s.carried.transform.localScale = new Vector3(1f / Size, 1f / Size, 1f); // a thing of the room, not of hers
        s.cupInHand = On(s.transform, "Cup_InHand", "Cup_Hand", s.heTalks, 50);
        // Him drinking with his own arm: cells like Body.png. Take these lines out and the cup alone is shown again.
        const string Drink = "Assets/_Project/Art/Character/Swordsman_Drink_Right.png";
        EldaArtBuilder.Slice(Drink, Enumerable.Range(0, 3).Select(i => ("Swordsman_Drink_" + i, new Rect(i * 96, 0, 96, 96))).ToList(),
                             SpriteAlignment.Custom, new Vector2(0.5f, 0.427f), ppu: 48);
        s.drink = AssetDatabase.LoadAllAssetsAtPath(Drink).OfType<Sprite>().OrderBy(x => x.name).ToArray();
        s.floorCup = On(s.transform, "Cup_Floor", "Cup", At(8.05f, 4.5f), 0);

        // Part 3: she writes in her ledger. The close shot of the page is a picture of its own; while there is none, only the writing is seen.
        s.ledger = On(counter, "Ledger", "Ledger", At(12.45f, 4.55f), 5);
        s.ledgerBlank = Thing("Ledger");
        s.ledgerWritten = Thing("Ledger_Names");
        s.ledgerFrames = LedgerFrames();

        // The notice hangs between the two lamps, over the counter: he reads it over the counter, from its end or from behind it.
        s.notice = TownBuilder.Picture(s.transform, "Notice", Thing("Notice"), At(13.188f, 2.55f), "FrontObjects", 1);
        QuestTargetOn(s.notice.gameObject, "Notice", 0.75f);
        s.noticeReach = Rect.MinMaxRect(9.9f, At(0f, 7.1f).y, 16.9f, At(0f, 3.2f).y);
        s.underNotice = At(12.8f, 3.62f); // her raised hand is at the paper
        s.reach = EldaShopBuilder.Grid(HerArt + "Elda_Reach.png", 1, 1, feet)[0];
        s.noticeHeld = Thing("Notice_Held");
        s.noticeFolded = Thing("Notice_Folded");
        s.inHerHands = On(elda, "Notice_InHand", "Notice_Held", elda.position, 1);
        s.inHerHands.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        s.inHerHands.transform.localScale = new Vector3(1f / Size, 1f / Size, 1f);

        // 6. The night
        TownBuilder.Picture(counter, "Stone", Thing("Stone"), At(12.55f, 4.35f), "Players", 4); // beside her hand
        s.atLamps = new[] { At(14.5f, Behind), At(14.19f, Behind), At(12.19f, Behind), At(BesideCounter, Behind) };
        s.toChair = new[] { At(BesideCounter, 6.85f), At(7.94f, 6.85f) };
        s.sitting = EldaShopBuilder.Grid(HerArt + "Elda_Sit.png", 1, 1, feet)[0];
        s.toBed = new[] { HisFeet(10.2f, 6.2f), HisFeet(8.9f, 5.2f), HisFeet(6.69f, 4.3f) };
        s.sleeperFrames = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/World/Clearing/Hero_WakeUp.png").OfType<Sprite>().OrderBy(x => x.name).ToArray();
        SpriteRenderer Lying(string name, Sprite sprite, int order)
        {
            var r = TownBuilder.Picture(s.transform, name, sprite, s.toBed[^1], "Players", order);
            r.transform.localScale = new Vector3(Size, Size, 1f);
            r.enabled = false;
            return r;
        }
        Sprite Wool(string name) => EldaShopBuilder.Grid(ShopArt + name + ".png", 1, 1, new Vector2(0.5f, 0.427f))[0];
        s.sleeper = Lying("Sleeper", s.sleeperFrames[0], 0);
        s.blanket = Lying("Blanket", Wool("Blanket"), 1);
        s.heap = Lying("Blanket_Heap", Wool("Blanket_Heap"), 1);
        EldaArtBuilder.Slice(GateView, new() { ("Gate_View", new Rect(0, 0, 960, 540)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: 48);
        s.gateView = AssetDatabase.LoadAssetAtPath<Sprite>(GateView); // the real square, a picture from the game
        NineDaysBuilder.InShop(s, counter);

        RankBuilder.InShop(shop);
        ArmourPromiseBuilder.InShop(shop);
    }

    // The 16 frames "Ledger_00_before.png" and on, in the folder LedgerCloseup. None there yet: an empty slot, and the scene leaves it out.
    static Sprite[] LedgerFrames()
    {
        if (!System.IO.Directory.Exists(LedgerCloseup)) return new Sprite[0];
        return System.IO.Directory.GetFiles(LedgerCloseup, "Ledger_*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p, System.StringComparer.Ordinal).Select(path =>
        {
            EldaArtBuilder.Slice(path, new() { (System.IO.Path.GetFileNameWithoutExtension(path), new Rect(0, 0, 960, 540)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: 48);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }).ToArray();
    }

    // A place in the layout (feet, y down) as the root of somebody cut like the hero.
    static Vector2 Feet(float x, float y) => (Vector2)TownBuilder.At(x, y) + Vector2.up * (TownBuilder.HeroRoot * EldaShopBuilder.People);

    // left, top, right, bottom on the layout; near = how close his feet must come.
    static AshfordScene.Spot Spot(string flag, float left, float top, float right, float bottom, float near, string talk) => new AshfordScene.Spot
    {
        flag = flag,
        at = new Rect(TownBuilder.At(left, bottom), new Vector2(right - left, bottom - top)),
        near = near,
        talkId = talk,
    };

    // The pixel font has no block. One small font with only that letter helps it out.
    static void BlockedLetter()
    {
        var pixel = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFont);
        var block = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BlockFont);
        if (block == null)
        {
            block = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Letters), 64, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 128, 128);
            block.name = "Blocked Word";
            AssetDatabase.CreateAsset(block, BlockFont);
            block.atlasTexture.name = "Blocked Word Atlas";
            AssetDatabase.AddObjectToAsset(block.atlasTexture, block);
            block.material.name = "Blocked Word Material";
            AssetDatabase.AddObjectToAsset(block.material, block);
            if (!block.TryAddCharacters("\u25A0")) Debug.LogError("[Ashford] LiberationSans has no block letter.");
            block.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(block);
        }
        // Its own tall line would push the text down.
        var so = new SerializedObject(block);
        so.FindProperty("m_FaceInfo.m_AscentLine").floatValue = so.FindProperty("m_FaceInfo.m_LineHeight").floatValue = 20f;
        so.FindProperty("m_FaceInfo.m_DescentLine").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        pixel.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
        if (pixel.fallbackFontAssetTable.Contains(block)) return;
        pixel.fallbackFontAssetTable.Add(block);
        EditorUtility.SetDirty(pixel);
    }
}
