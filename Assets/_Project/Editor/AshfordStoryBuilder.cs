using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Parts 5 to 8 (EldaShopScene) are placed by <see cref="PlaceInShop"/>, which Build Elda Shop calls.
/// Tools > OpenWorld > Ashford > Build Story: Elda, the crowd's noise and the conversations of AshfordScene (parts 1 to 4) and GateScene (the end of part 8),
/// all under "Ashford/Story". Build Town calls it too, so a rebuilt town keeps its story. Run Build Elda Art first if her pictures changed.
/// The words are LOCKED in Ashford_Script.md: change them there first. Faces per line are chosen here (Tools/Redesign/Elda_Portrait_Handoff.md).
/// </summary>
public static class AshfordStoryBuilder
{
    const string Talks = "Assets/_Project/Dialogue/", CrowdSound = "Assets/_Project/Resources/Sounds/Crowd.wav", Word = "\u25A0\u25A0\u25A0\u25A0"; // the word that won't come out
    const string PixelFont = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset", BlockFont = "Assets/_Project/Fonts/Pixel/Blocked Word.asset", Letters = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

    const string HerArt = "Assets/_Project/Art/Npc/Elda/", ScreenArt = "Assets/_Project/Art/World/LevelScreen/", ShopArt = "Assets/_Project/Art/World/EldaShop/", GateView = ShopArt + "Gate_View.png";

    // Part 8: where the townspeople stand aside, in the order of TownBuilder's Routes: which stop of their own way, and where they look.
    static readonly (string name, int stop, char look)[] Aside =
    {
        ("Lady", 2, 'v'), ("Old_Woman", 2, '^'), ("Worker", 0, 'v'), ("Market_Woman", 1, '^'), ("Gentleman", 0, '^'),
        ("Gentleman", 3, '<'), ("Market_Woman", 1, '<'), ("Lady", 0, '<'), ("Worker", 1, '<'), ("Old_Woman", 1, '<'),
    };

    // Elda's way round the counter in her shop, tiles from the top left: her feet behind it, and beside its left end.
    const float Behind = 4.25f, BesideCounter = 10.5f;

    static Dictionary<string, Sprite> faces;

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

    /// <summary>Parts 9 and 10. Of its own in the scene, so building the dungeon again keeps it; if the rooms move, change the places here.</summary>
    [MenuItem("Tools/OpenWorld/Ashford/Build Dungeon Story")]
    static void BuildInDungeon()
    {
        faces = EldaArtBuilder.AllFaces();
        MapSorting.InScene("Assets/_Project/Scenes/DungeonScene/DGrade.unity", scene =>
        {
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == "AshfordStory")) Object.DestroyImmediate(old);
            var root = new GameObject("AshfordStory").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, scene); // not the open one
            var s = root.gameObject.AddComponent<DungeonStory>();
            s.room = Object.FindAnyObjectByType<BossRoom>();
            s.atEntrance = new Vector2(2.7f, 3.3f);
            s.atDoor = new Vector2(34.9f, 28.2f);
            s.insideRoom = new Vector2(s.room.floor.center.x, s.room.floor.yMin + 2.2f);
            s.withSword = Sword()[4];
            var elda = TownBuilder.Stand(root, "Elda", s.withSword, s.atEntrance, new Vector4(-0.25f, -0.25f, 0.25f, 0f));
            elda.Find("Sprite").tag = "Item"; // only the picture: MinimapBaker leaves items out, or she is baked in as a wall. "Npc" would give her a dot that shows the way
            EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
            s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
            s.doorTalk = Talk("Ashford_9_Door",
                ("Elda", "determined", "This must be the boss room."),
                ("Elda", "sad", "Eight people came in here, and we have not found one of them."),
                ("You", "serious", "One look. Then you leave."),
                ("Elda", "unimpressed", "And you?"),
                ("You", "uneasy", "..."),
                ("Elda", "anxious", "...Are you planning to die?"));
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Dungeon story built.");
    }

    /// <summary>Replaces "Story" under the town. The town's people must stand already.</summary>
    internal static void Place(Transform town)
    {
        BlockedLetter();
        faces = EldaArtBuilder.AllFaces();
        var before = town.Find("Story");
        if (before != null) Object.DestroyImmediate(before.gameObject);
        var root = TownBuilder.Group(town, "Story");
        var s = root.gameObject.AddComponent<AshfordScene>();

        s.start = TownBuilder.At(TownBuilder.Arrival.x, TownBuilder.Arrival.y);
        s.spots = new[]
        {
            Spot("Ashford_SawWell", 13.41f, 11.04f, 14.99f, 11.9f, 1.1f, "Ashford_1_Well", "wonder", "(The well. There's a coin at the bottom nobody can reach.)", "(...It's there.)"),
            Spot("Ashford_SawBakery", 6.4f, 7.6f, 9.2f, 8.4f, 1.25f, "Ashford_1_Bakery", "wonder", "(The bakery.)", "(It smells like bread. It never smelled like anything before.)"),
            Spot("Ashford_SawLamp", 10.1f, 11.3f, 10.5f, 11.5f, 1.1f, "Ashford_1_Lamp", "serious", "(The crooked lamp. Still on.)", "(Give it an hour.)"),
        };
        QuestTargets(root);
        s.inTheWay = new[] { town.Find("Things"), town.Find("Buildings") };

        // Only her walking sheet, so she never changes size or place between standing and walking.
        Sprite[] walk = EldaShopBuilder.Grid(HerArt + "Elda_Walk.png", 9, 4, new Vector2(0.5f, 20f / 96f));
        Sprite[] Row(int row, int from, int count) => walk.Skip(row * 9 + from).Take(count).ToArray(); // down, left, right, up
        var elda = TownBuilder.Stand(root, "Elda", walk[0], s.start, default);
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

        // One of the two at the arch. Their sheets: front, left, right, back, three cells each.
        s.guard = town.Find("People/Guard3_Old").GetComponent<GuardIdle>();
        s.guardLeft = TownBuilder.Cells("People/Guard3_Old").Skip(3).Take(3).ToArray();
        s.guardRight = TownBuilder.Cells("People/Guard3_Old").Skip(6).Take(3).ToArray();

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

        s.memoryTalk = Talk("Ashford_1_Memory", ("You", "wonder", "(This is exactly how I remember it.)"));
        s.memoryTalk.goesOnAfter = 1.7f;
        s.shockTalk = Talk("Ashford_1_Shock", ("You", "stunned", "(...I've stood here a thousand times.)"));
        s.voiceTalk = Talk("Ashford_2_Elda", // her name in the file's name: the box gives "???" her voice
            ("???", "polite_smile", "You must be new here."),
            ("You", "serious", "Something like that."),
            ("???", "polite_smile", "Most people look at the shop windows. You were staring at a lamp."));
        s.nameTalk = Talk("Ashford_2_Name", ("You", "stunned", "Elda...?"), ("You", "serious", "(Elda. She says that to every beginner.)"));
        s.coldTalk = Talk("Ashford_2_Cold",
            ("Elda", "cold", "Where did you hear that name?"),
            ("You", "uneasy", "(That's not her line.)"));
        s.wordTalk = Talk("Ashford_3_Word",
            ("You", "serious", "From a " + Word + "."),
            ("Elda", "unimpressed", "From a what?"),
            ("You", "puzzled", "(The word won't come out.)"),
            ("Elda", "cold", "Who sent you?"));
        s.guardTalk = Talk("Ashford_3_Guard", // AshfordScene turns them with the lines
            ("Guard", "", "Everything all right, miss?"),
            ("Elda", "polite_smile", "Perfectly. He is lost."),
            ("You", "deadpan", "Very."));
        s.questionTalk = Talk("Ashford_3_Question",
            ("Elda", "cold", "I asked you a question."),
            ("You", "serious", "Nobody. I just got here."));
        s.stoneTalk = Talk("Ashford_4_Stone",
            ("Elda", "cold", "I know. I saw."),
            ("Elda", "unimpressed", "That stone has been dead for years. You walked out of it in your socks."),
            ("Elda", "commanding", "My shop. Now. Before you say that name again."));
        AssetDatabase.DeleteAsset(Talks + "Ashford_1_Wait.asset");

        PlaceAtGate(town, root, s.crowd);
    }

    /// <summary>The end of part 8: the square, the gate, the quest.</summary>
    static void PlaceAtGate(Transform town, Transform story, CrowdNoise crowd)
    {
        var root = TownBuilder.Group(story, "Gate");
        var s = root.gameObject.AddComponent<GateScene>();
        s.crowd = crowd;
        s.heStands = Feet(3.4f, 13.3f);
        s.withSword = Sword()[4];
        var elda = TownBuilder.Stand(root, "Elda", s.withSword, TownBuilder.At(2f, 13.3f), new Vector4(-0.25f, -0.25f, 0.25f, 0f));
        EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
        s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
        QuestTargetOn(elda.gameObject, "EldaAtGate", 1.15f);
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
        s.screenBox = root.gameObject.AddComponent<ScreenBox>();
        s.screenBox.box = AssetDatabase.LoadAssetAtPath<Sprite>(ScreenArt + "Screen_Box.png");
        s.screenBox.divider = AssetDatabase.LoadAssetAtPath<Sprite>(ScreenArt + "Screen_Divider.png");
        s.screenBox.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFont);
        s.screenBox.plateSize = new Vector2(320f, 96f); // it grows with its lines
        s.questTitle = "SUB QUEST ISSUED";
        s.questLines = new[] // the marks are explained in ScreenBox
        {
            "#THE ONE THAT SWALLOWS", "Eight entered this gate. None returned.", "",
            "Objective:\tDefeat Old Gulper *ALONE*", "Location:\tAshford Gate", "True grade:\tD", "Time limit:\t3 hours", "", // the time is story only
            "Reward:\t???", "Failure:\t???",
        };

        s.gateTalk = Talk("Ashford_8_Gate",
            ("You", "uneasy", "Are you sure you want us to go in there?"),
            ("Elda", "determined", "I do not need to defeat it. I need to see it."),
            ("Elda", "teasing", "And if it is an E, I will make you another cup."),
            ("You", "serious", "And if it's a D?"),
            ("Elda", "anxious", "..."));
        s.aloneTalk = Talk("Ashford_8_Alone",
            ("You", "uneasy", "(Alone. It never said that before.)"),
            ("Elda", "unimpressed", "What are you staring at?"),
            ("You", "serious", "Nothing."));

        var prompt = TownBuilder.Group(root, "ClosedGate");
        prompt.position = TownBuilder.At(TownBuilder.Gate.x, TownBuilder.Gate.y);
        prompt.gameObject.AddComponent<ClosedGate>();
    }

    static Sprite Named(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s => s.name == name);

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

    /// <summary>Parts 5 to 8: Elda, her poses, the tea and the words, in the finished room. counter = the group of its pieces.</summary>
    internal static void PlaceInShop(Transform shop, ShopRoom room, Transform counter)
    {
        BlockedLetter();
        faces = EldaArtBuilder.AllFaces();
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

        // 7b. The night
        s.stone = TownBuilder.Picture(counter, "Stone", Thing("Stone"), At(12.55f, 4.35f), "Players", 4).transform; // beside her hand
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

        // ---- the words. No name = the narrator, or something written.
        s.teaTalk = Talk("Ashford_5_Tea",
            ("Elda", "polite_smile", "You look cold. Drink."),
            ("You", "serious", "(In the game, her tea restores your health.)"));
        s.poisonTalk = Talk("Ashford_5_Poison",
            ("Elda", "polite_smile", "How is it?"),
            ("You", "disgust", "Bitter."),
            ("Elda", "sweet_smile", "That would be the poison."),
            ("You", "deadpan", "(She's insane.)"),
            ("Elda", "cold", "You have until morning, and I have the antidote. Where did you hear that name?"),
            ("You", "awkward", "The stone outside. It showed me."),
            ("Elda", "unimpressed", "I sell stones. They do not talk."),
            ("You", "serious", "Fine. I know you. You've never met me. I'd tell you how, but the word won't come out."),
            ("Elda", "unimpressed", "You are dying, and that is your answer?"),
            ("You", "serious", "It's the true one."));
        s.proveTalk = Talk("Ashford_5b_Prove",
            ("Elda", "cold", "Anyone can learn a name. Prove it. Tell me something a stranger could not know."),
            ("You", "serious", "The crooked lamp outside. Two flickers, then it dies. Should be about now."));
        s.burnsTalk = Talk("Ashford_5b_Burns", ("Elda", "unimpressed", "That lamp has burned every night since I came h--"));
        s.whatTalk = Talk("Ashford_5b_What",
            ("Elda", "stunned", "...What are you?"),
            ("You", "half_smile", "You're overthinking it."),
            ("You", "awkward", "(That sounded cooler in my head.)"));
        s.caseTalk = Talk("Ashford_5b_Case",
            ("Elda", "commanding", "In any case. That name does not leave this room."),
            ("You", "serious", "What do I call you, then?"),
            ("Elda", "unimpressed", "\"Miss\". Like everyone else."),
            ("", "", "She looks him over, from the hoodie down to the socks, the way one looks at a beggar who has wandered in."));
        s.touchTalk = Talk("Ashford_5b_Touch", ("Elda", "commanding", "Do not touch anything."));
        s.lockedTalk = Talk("Ashford_5b_Locked",
            ("Elda", "unimpressed", "It is locked."),
            ("You", "deadpan", "(Of course it is.)"));
        s.noticeText = Talk("Ashford_6_Notice", ("", "", "GATE OPEN. GRADE E.\nBeginners welcome. Party of eight leaves at dawn."));
        s.whenTalk = Talk("Ashford_6_When",
            ("You", "puzzled", "When was this?"),
            ("Elda", "sad", "Nine days ago. Leave it."));
        s.gateTalk = Talk("Ashford_6_Gate",
            ("Elda", "cold", "You knew about the lamp. What do you know about that gate?"),
            ("You", "serious", "It's a way into a dungeon. Monsters inside, and a master at the end."),
            ("You", "serious", "The colour is the grade. F is the weakest, then E, then D. All the way up to S."),
            ("Elda", "unimpressed", "I did not ask for a lesson. Every child knows that."),
            ("Elda", "commanding", "I asked what is inside that one."));
        s.breadTalk = Talk("Ashford_6_Bread", ("Elda", "sad", "The bakery still puts out bread for them. Eight loaves, every morning."));
        s.slimesTalk = Talk("Ashford_7_Slimes",
            ("You", "serious", "Slimes. And a fat one that swallows people whole."),
            ("Elda", "unimpressed", "Farmers kill slimes. With shovels."),
            ("You", "focus", "Not the fat one. It's a D."),
            ("Elda", "commanding", "The gate is an E. I saw the colour myself. I wrote that notice."),
            ("You", "uneasy", "Then where are they?"));
        s.safeTalk = Talk("Ashford_7_Safe",
            ("Elda", "sad", "One of them asked me if it was safe."),
            ("Elda", "sad", "I said yes."),
            ("You", "serious", "You went by the colour. Anyone would."),
            ("Elda", "sad", "They went by me."));
        s.leaveTalk = Talk("Ashford_7_Leave", // he looks at her again with the second line
            ("Elda", "determined", "I am going in at first light."),
            ("You", "uneasy", "That boss takes four D ranks. You're one."),
            ("Elda", "commanding", "I can count. You will stay here tonight, where I can see you."),
            ("You", "deadpan", "And if I'd rather leave?"),
            ("Elda", "sweet_smile", "Without the antidote?"));
        s.hourTalk = Talk("Ashford_7b_Hour", ("", "", "An hour passes."));
        s.darkTalks = new[]
        {
            Talk("Ashford_7b_Asleep",
                ("Elda", "unimpressed", "Are you asleep?"),
                ("You", "serious", "I'm waiting to die."),
                ("Elda", "embarrassed", "...There was no poison."),
                ("You", "serious", "It was bitter."),
                ("Elda", "embarrassed", "I am told I make terrible tea.")),
            Talk("Ashford_7b_Assassin",
                ("Elda", "sad", "I took you for an assassin."),
                ("You", "deadpan", "In socks?"),
                ("Elda", "unimpressed", "You are far too weak to fight me. So I thought you would use poison."),
                ("You", "deadpan", "So you poisoned me first."),
                ("Elda", "teasing", "I pretended to. It is less to clean up.")),
            Talk("Ashford_7b_Sleep",
                ("Elda", "unimpressed", "Good night, then."),
                ("You", "serious", "(Answers wait at the end.)"),
                ("You", "sorrow", "(I never did see the end.)")),
        };
        foreach (var d in s.darkTalks.Append(s.hourTalk)) d.inTheDark = true;
        s.wokeTalk = Talk("Ashford_7b_Morning",
            ("You", "puzzled", "Did you--"),
            ("Elda", "embarrassed", "You were shivering. It was loud."));
        s.swordTalk = Talk("Ashford_8_Sword",
            ("You", "uneasy", "(She's really going.)"),
            ("You", "awkward", "Good luck."),
            ("Elda", "teasing", "You could come along."),
            ("You", "puzzled", "To fight?"),
            ("Elda", "teasing", "To cheer for me. Or stay. There is more tea."));
        foreach (var old in new[] { "5_Shop", "5_Grab", "5_Loose", "5_Punch", "5_Truth", "6_Slam", "6_Quiet", "7_Page", "7b_Colour", "7b_Eight", "7b_Stay", "7b_Cellar", "7b_Looking", "8_Hood" })
            AssetDatabase.DeleteAsset(Talks + "Ashford_" + old + ".asset");
    }

    // A place in the layout (feet, y down) as the root of somebody cut like the hero.
    static Vector2 Feet(float x, float y) => (Vector2)TownBuilder.At(x, y) + Vector2.up * TownBuilder.HeroRoot;

    // left, top, right, bottom on the layout; near = how close his feet must come.
    static AshfordScene.Spot Spot(string flag, float left, float top, float right, float bottom, float near, string talk, string face, params string[] thoughts) => new AshfordScene.Spot
    {
        flag = flag,
        at = new Rect(TownBuilder.At(left, bottom), new Vector2(right - left, bottom - top)),
        near = near,
        thought = Talk(talk, thoughts.Select(t => ("You", face, t)).ToArray()),
    };

    static DialogueData Talk(string name, params (string who, string face, string text)[] lines)
    {
        string path = Talks + name + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
        if (d == null) { d = ScriptableObject.CreateInstance<DialogueData>(); AssetDatabase.CreateAsset(d, path); }
        d.mustFinish = true;
        d.lines = lines.Select(l => new DialogueLine
        {
            speaker = l.who,
            text = l.text.StartsWith("(") ? "<i>" + l.text + "</i>" : l.text, // thoughts
            portrait = l.face == "" ? null : faces[(l.who == "You" ? "Swordsman_" : "Elda_") + l.face],
        }).ToArray();
        EditorUtility.SetDirty(d);
        return d;
    }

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
