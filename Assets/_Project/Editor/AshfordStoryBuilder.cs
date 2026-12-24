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
/// The words are LOCKED in Ashford_Script.md: change them there first. Faces per line are chosen here.
/// </summary>
public static class AshfordStoryBuilder
{
    const string Talks = "Assets/_Project/Dialogue/", CrowdSound = "Assets/_Project/Resources/Sounds/Crowd.wav", Word = "\u25A0\u25A0\u25A0\u25A0"; // the word that won't come out
    const string PixelFont = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset", BlockFont = "Assets/_Project/Fonts/Pixel/Blocked Word.asset", Letters = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

    const string HerArt = "Assets/_Project/Art/Npc/Elda/", ScreenArt = "Assets/_Project/Art/World/LevelScreen/", GateView = "Assets/_Project/Art/World/EldaShop/Gate_View.png";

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
            Spot("Ashford_SawWell", 13.41f, 11.04f, 14.99f, 11.9f, 1.1f, "Ashford_1_Well", "(The well. There's a coin at the bottom nobody can reach.)", "(...It's there.)"),
            Spot("Ashford_SawBakery", 6.4f, 7.6f, 9.2f, 8.4f, 1.25f, "Ashford_1_Bakery", "(The bakery.)", "(...It smells like bread. It never smelled like anything before.)"),
            Spot("Ashford_SawLamp", 10.1f, 11.3f, 10.5f, 11.5f, 1.1f, "Ashford_1_Lamp", "(The crooked lamp. Still on.)", "(Give it an hour.)"),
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

        // No face: the close-up is on the screen.
        // "shocked" is the nearest there is to a blank shock
        s.leadTalk = Talk("Ashford_1_Wait", ("You", "confused", "(...Wait.)"), ("You", "confused", "(Is this really the game I know?)"));
        s.memoryTalk = Talk("Ashford_1_Memory", ("You", "serious", "(This is exactly how I remember it.)"));
        s.memoryTalk.goesOnAfter = 1.7f;
        s.shockTalk = Talk("Ashford_1_Shock", ("You", "shocked", "(...I've stood here a thousand times.)"), ("You", "shocked", "(No. I haven't.)"), ("You", "shocked", "(...Not like this.)"));
        s.voiceTalk = Talk("Ashford_2_Elda", // her name in the file's name: the box gives "???" her voice
            ("???", "shop_smile", "You must be new here."),
            ("You", "serious", "Something like that."),
            ("???", "shop_smile", "Most people look at the shop windows. You look as though you have seen a ghost."),
            ("You", "serious", "It's a nice town."),
            ("???", "shop_smile", "It was."));
        s.nameTalk = Talk("Ashford_2_Name", ("You", "shocked", "....Elda...?"), ("You", "confused", "(Elda. She welcomes every beginner. Always smiling.)"));
        s.coldTalk = Talk("Ashford_2_Cold", // there is no smile with cold eyes
            ("Elda", "suspicious", "...Where did you hear that name?"),
            ("You", "confused", "(She's not supposed to react like that.)"));
        s.wordTalk = Talk("Ashford_3_Word",
            ("You", "serious", "From a " + Word + "."),
            ("Elda", "doubtful", "From a what?"),
            ("You", "confused", "(...The word won't come out.)"),
            ("Elda", "suspicious", "Do you take me for a fool?"),
            ("You", "serious", "No."),
            ("Elda", "suspicious", "Then who sent you?"));
        s.guardTalk = Talk("Ashford_3_Guard", // AshfordScene turns them with the lines
            ("Guard", "", "Everything all right, miss?"),
            ("Elda", "shop_smile", "Perfectly. He is lost."),
            ("You", "frozen_smile", "...Very."));
        s.questionTalk = Talk("Ashford_3_Question",
            ("Elda", "suspicious", "I asked you a question."),
            ("You", "serious", "Nobody sent me. I just got here."));
        s.stoneTalk = Talk("Ashford_4_Stone",
            ("Elda", "suspicious", "I know. I saw."),
            ("Elda", "doubtful", "That stone has been dead for years. And yet you walked out of it."),
            ("You", "serious", "(...So that's why she came over.)"),
            ("Elda", "suspicious", "My shop. Now. Before you say that name again."));
        foreach (var old in new[] { "Ashford_1_Square", "Ashford_2_Scared", "Ashford_3_Anger", "Ashford_3_Wait" }) AssetDatabase.DeleteAsset(Talks + old + ".asset");

        PlaceAtGate(town, root, s.crowd);
    }

    /// <summary>The end of part 8: the square, the gate, the quest.</summary>
    static void PlaceAtGate(Transform town, Transform story, CrowdNoise crowd)
    {
        var root = TownBuilder.Group(story, "Gate");
        var s = root.gameObject.AddComponent<GateScene>();
        s.crowd = crowd;
        // Left of the crooked lamp, over the big tree, then down in front of the gate. Her feet.
        s.way = new Vector2[] { TownBuilder.At(11.9f, 12.5f), TownBuilder.At(8.9f, 12.5f), TownBuilder.At(5.6f, 12.5f), TownBuilder.At(2f, 13.3f) };
        s.heStands = Feet(3.4f, 13.3f);
        s.pair = Pair(root, s.way[0]);

        s.withSword = Sword()[4];
        var elda = TownBuilder.Stand(root, "Elda", s.withSword, s.way[^1], new Vector4(-0.25f, -0.25f, 0.25f, 0f));
        EldaShopBuilder.Shadow(elda, "Shadow_Elda", Vector2.zero, 2);
        s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
        elda.gameObject.SetActive(false);

        s.town = town.GetComponent<Town>();
        s.onThem = DungeonBuilder.NewLight(root, "OnThem", s.way[0], new Color(0.8f, 0.9f, 1f), 0f, Light2D.LightType.Point);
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
            "Reward:\t???", "\tAffinity with Elda increases", "Failure:\t???",
        };

        s.gateTalk = Talk("Ashford_8_Gate",
            ("You", "serious", "Are you sure you want us to go in there?"),
            ("You", "serious", "If I'm right, that boss takes four D ranks. There are two of us."),
            ("Elda", "suspicious", "I do not need to defeat it. I need to see it."),
            ("Elda", "suspicious", "And if it is an E, I will strike you again."),
            ("You", "serious", "And if it's a D?"),
            ("Elda", "worried", "..."));
        s.aloneTalk = Talk("Ashford_8_Alone",
            ("You", "serious", "(True grade, D. ...I was right.)"),
            ("You", "shocked", "(...Alone?)"),
            ("You", "confused", "(That takes four people.)"),
            ("Elda", "doubtful", "What are you staring at?"),
            ("You", "frozen_smile", "...Nothing."));

        var prompt = TownBuilder.Group(root, "ClosedGate");
        prompt.position = TownBuilder.At(TownBuilder.Gate.x, TownBuilder.Gate.y);
        prompt.gameObject.AddComponent<ClosedGate>();
    }

    static Sprite Named(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(s => s.name == name);

    static Sprite[] Sword() => EldaShopBuilder.Grid(HerArt + "Elda_Sword.png", 6, 1, new Vector2(0.5f, 20f / 96f));

    // Her with the hero by his hood, a shadow under each.
    static DragPair Pair(Transform parent, Vector2 at)
    {
        var root = TownBuilder.Group(parent, "Drag");
        root.position = at;
        root.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName = "Players";
        var pair = root.gameObject.AddComponent<DragPair>();
        pair.cells = EldaShopBuilder.Grid(HerArt + "Pair_Drag.png", 7, 1, new Vector2(34f / 96f, 20f / 96f));
        pair.picture = TownBuilder.Picture(root, "Sprite", pair.cells[0], root.position, "Players", 0);
        EldaShopBuilder.Shadow(root, "Shadow_Elda", Vector2.zero, 2);
        EldaShopBuilder.Shadow(root, "Shadow_Hero", new Vector2(30f / 48f, -2f / 48f), 4);
        root.gameObject.SetActive(false);
        return pair;
    }

    // What quests in town point at: the tip of the arrow, over the thing's picture.
    static void QuestTargets(Transform story)
    {
        foreach (var (id, at) in new[] { ("Well", new Vector2(14.2f, 12.35f)), ("Bakery", new Vector2(7.62f, 15.25f)), ("CrookedLamp", new Vector2(10.4f, 12.8f)) })
        {
            var t = TownBuilder.Group(story, "Quest_" + id);
            t.position = at;
            t.gameObject.AddComponent<QuestTarget>().id = id;
        }
    }

    static void QuestTargetOnElda(GameObject elda)
    {
        var t = elda.AddComponent<QuestTarget>();
        t.id = "Elda";
        t.offset = new Vector2(0f, 1.5f); // over her head; she is 1.5 times as big in here
    }

    /// <summary>Parts 5 to 8: Elda, her poses and the words, in the finished room. counter = the group of its pieces.</summary>
    internal static void PlaceInShop(Transform shop, ShopRoom room, Transform counter)
    {
        BlockedLetter();
        faces = EldaArtBuilder.AllFaces();
        var feet = new Vector2(0.5f, 20f / 96f);
        Sprite[] walk = EldaShopBuilder.Grid(HerArt + "Elda_Walk.png", 9, 4, feet), slam = EldaShopBuilder.Grid(HerArt + "Elda_Slam.png", 7, 2, feet);
        Sprite[] Row(int row, int from, int count) => walk.Skip(row * 9 + from).Take(count).ToArray(); // down, left, right, up

        var s = TownBuilder.Group(shop, "Story").gameObject.AddComponent<EldaShopScene>();
        const float Size = EldaShopBuilder.People; // whoever is scaled gets it when all their parts are in place
        Vector2 HisFeet(float x, float y) => (Vector2)EldaShopBuilder.At(x, y) + Vector2.up * (TownBuilder.HeroRoot * Size);
        s.room = room;
        s.people = Size;
        s.lockSpot = EldaShopBuilder.At(10.375f - 10f / 48f * Size, 8.75f); // her hand, 10 pixels beside her, over the handle
        s.punchSpot = EldaShopBuilder.At(11.5f, 6.719f);
        s.counterSpot = EldaShopBuilder.At(13.188f, Behind);
        s.toCounter = new Vector2[] { EldaShopBuilder.At(BesideCounter, 5.938f), EldaShopBuilder.At(BesideCounter, Behind) };

        var elda = TownBuilder.Group(s.transform, "Elda");
        elda.position = s.counterSpot;
        QuestTargetOnElda(elda.gameObject);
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
        s.door = EldaShopBuilder.Grid(HerArt + "Elda_Door.png", 5, 1, feet);
        s.smile = EldaShopBuilder.Grid(HerArt + "Elda_Smile.png", 5, 1, feet);
        s.slamBody = slam.Take(7).ToArray();
        s.slamArms = slam.Skip(7).ToArray();
        s.arms = TownBuilder.Picture(counter, "HerArms", s.slamArms[3], s.counterSpot, "Players", 5); // above everything on the counter
        s.arms.transform.localScale = new Vector3(Size, Size, 1f);
        s.arms.enabled = false;

        // Cell 0 is exactly the two game sprites side by side: hers 14 pixels left of the middle of the cell, his 27 to the right of
        // her and 2 lower than somebody whose feet stand as high as hers.
        var both = TownBuilder.Group(s.transform, "Both");
        both.position = s.punchSpot;
        both.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName = "Players";
        s.both = both.gameObject;
        s.pairCells = EldaShopBuilder.Grid(HerArt + "Pair_Collar.png", 13, 1, new Vector2(34f / 96f, 20f / 96f));
        s.pair = TownBuilder.Picture(both, "Sprite", s.pairCells[0], both.position, "Players", 0);
        EldaShopBuilder.Shadow(both, "Shadow_Elda", Vector2.zero, 2);
        s.hisShadow = EldaShopBuilder.Shadow(both, "Shadow_Hero", new Vector2(27f / 48f, -2f / 48f), 4);
        both.localScale = new Vector3(Size, Size, 1f);
        both.gameObject.SetActive(false);
        s.hePunched = s.punchSpot + new Vector2(27f, 19f) / 48f * Size;
        s.heStarts = HisFeet(10.9f, 7.7f);
        s.heTalks = HisFeet(13.188f, 6.281f);

        // 7b. The night
        var stone = TownBuilder.Picture(counter, "Stone", AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/World/EldaShop/Stone.png").OfType<Sprite>().First(),
            EldaShopBuilder.At(12.7f, 4.35f), "Players", 4); // beside her hand
        s.stone = stone.transform;
        room.onCounter = room.onCounter.Append(s.stone).ToArray();
        s.atLamps = new Vector2[] { EldaShopBuilder.At(14.5f, Behind), EldaShopBuilder.At(14.19f, Behind), EldaShopBuilder.At(12.19f, Behind), EldaShopBuilder.At(BesideCounter, Behind) };
        s.toChair = new Vector2[] { EldaShopBuilder.At(BesideCounter, 6.5f), EldaShopBuilder.At(9.1f, 6.5f) };
        s.toBed = new[] { HisFeet(10.2f, 6.2f), HisFeet(8.9f, 5.2f), HisFeet(6.69f, 4.3f) };
        s.sleeperFrames = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/World/Clearing/Hero_WakeUp.png").OfType<Sprite>().OrderBy(x => x.name).ToArray();
        SpriteRenderer Lying(string name, Sprite sprite, int order)
        {
            var r = TownBuilder.Picture(s.transform, name, sprite, s.toBed[^1], "Players", order);
            r.transform.localScale = new Vector3(Size, Size, 1f);
            r.enabled = false;
            return r;
        }
        Sprite Wool(string name) => EldaShopBuilder.Grid("Assets/_Project/Art/World/EldaShop/" + name + ".png", 1, 1, new Vector2(0.5f, 0.427f))[0];
        s.sleeper = Lying("Sleeper", s.sleeperFrames[0], 0);
        s.blanket = Lying("Blanket", Wool("Blanket"), 1);
        s.heap = Lying("Blanket_Heap", Wool("Blanket_Heap"), 1);

        // Part 8
        s.sword = Sword();
        s.drag = Pair(s.transform, s.heTalks - DragPair.HisPlace * Size);
        s.drag.transform.localScale = new Vector3(Size, Size, 1f);
        s.toHim = new Vector2[] { EldaShopBuilder.At(BesideCounter, Behind), EldaShopBuilder.At(BesideCounter, 5.5f), s.heTalks - DragPair.HisPlace * Size };
        var place = TownBuilder.Group(s.transform, "HerPlace");
        place.position = s.counterSpot;
        TownBuilder.Box(place.gameObject, new Vector4(-0.4f, -0.4f, 0.4f, 0f));
        s.herPlace = place.GetComponent<Collider2D>();
        s.herPlace.enabled = false;

        s.shopTalk = Talk("Ashford_5_Shop",
            ("Elda", "suspicious", "No one in this town knows that name."),
            ("Elda", "suspicious", "So how is it that you do?"),
            ("You", "confused", "I told you. It's from a " + Word + ". Ngh...!"));
        s.grabTalk = Talk("Ashford_5_Grab",
            ("Elda", "suspicious", "There is no one here to hear you now. Choose your next words with care."),
            ("You", "afraid", "The stone."),
            ("You", "afraid", "...It showed me a name. Yours."));
        s.looseTalk = Talk("Ashford_5_Loose", ("Elda", "doubtful", "...The stone did?"), ("You", "confused", "(...She bought it?)"));
        s.punchTalk = Talk("Ashford_5_Punch", ("You", "shocked", "Khh...!"), ("Elda", "suspicious", "I know a liar when I see one. Try again."));
        s.truthTalk = Talk("Ashford_5_Truth",
            ("You", "resolute", "...Fine. There was no name on the stone."),
            ("You", "serious", "I know you. You've never met me."),
            ("You", "serious", "Don't ask me how I got here. I'd like to know too."));
        s.proveTalk = Talk("Ashford_5b_Prove",
            ("Elda", "suspicious", "Anyone can say that. Prove it."),
            ("You", "serious", "...The crooked lamp outside."),
            ("Elda", "doubtful", "What of it?"),
            ("You", "resolute", "It flickers twice. Then it goes out."),
            ("Elda", "suspicious", "It has burned every night since I came h--"));
        s.whatTalk = Talk("Ashford_5b_What",
            ("Elda", "shocked", "...What are you?"),
            ("You", "serious", "You're overthinking it."));
        s.caseTalk = Talk("Ashford_5b_Case",
            ("Elda", "suspicious", "...In any case. That name does not leave this room."),
            ("You", "serious", "Then what do I call you?"),
            ("Elda", "suspicious", "You do not."));
        s.gateTalk = Talk("Ashford_6_Gate",
            ("Elda", "suspicious", "That gate. Tell me what you know of it."),
            ("You", "serious", "It's a way into a dungeon. Monsters inside, and a master at the end."),
            ("You", "serious", "The colour is the grade. F is the weakest, then E, then D. All the way up to S."));
        EldaArtBuilder.Slice(GateView, new() { ("Gate_View", new Rect(0, 0, 960, 540)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: 48);
        s.gateView = AssetDatabase.LoadAssetAtPath<Sprite>(GateView); // the real square, a picture from the game
        s.slamTalk = Talk("Ashford_6_Slam", // EldaShopScene has a pose for each line
            ("Elda", "furious", "I DID NOT ASK FOR A LESSON! Every child knows that!"),
            ("You", "shocked", "(...She's insane.)"),
            ("Elda", "furious", "What is INSIDE that one?!"),
            ("You", "confused", "(...What got her so worked up?)"));
        s.quietTalk = Talk("Ashford_6_Quiet",
            ("Elda", "doubtful", "Every gate has its own master. No one knows what waits in that one."),
            ("Elda", "worried", "Eight people went in. No one returned."),
            ("You", "serious", "...How long ago?"),
            ("Elda", "worried", "Long enough."),
            ("Elda", "worried", "One of the guards bought a mana stone from me that morning, for his lantern. He said he would pay when he came back."),
            ("You", "serious", "(...So that's it.)"),
            ("Elda", "worried", "I must assume they are dead."));
        s.slimesTalk = Talk("Ashford_7_Slimes",
            ("You", "serious", "(The first gate in Ashford. I've cleared it a hundred times.)"),
            ("You", "serious", "Six slimes. And a fat one that swallows people whole."),
            ("Elda", "doubtful", "...Slimes."),
            ("You", "serious", "Slimes."),
            ("Elda", "suspicious", "Farmers kill slimes. With SHOVELS."),
            ("Elda", "furious", "It is an E gate. We sent guards, and adventurers besides. And you expect me to believe they fell to SLIMES?"),
            ("You", "serious", "Who did you send?"),
            ("Elda", "suspicious", "Four E ranks, as the rule demands. Two F ranks, to learn. And two guards."),
            ("Elda", "doubtful", "For an E gate, that is more than enough. It was supposed to be training."),
            ("You", "serious", "...That's not an E."),
            ("You", "resolute", "The slimes are nothing. The fat one is a D."),
            ("Elda", "shocked", "...A D?"),
            ("Elda", "doubtful", "That takes four D ranks."),
            ("Elda", "worried", "...And we sent them in."));
        s.colourTalk = Talk("Ashford_7b_Colour",
            ("Elda", "doubtful", "I saw the colour of that gate myself. It was an E."),
            ("You", "serious", "The colour's wrong."),
            ("Elda", "suspicious", "Colours are never wrong."),
            ("You", "resolute", "This one is."));
        s.eightTalk = Talk("Ashford_7b_Eight",
            ("Elda", "worried", "If you are right, eight people walked in there because we told them it was safe."),
            ("You", "serious", "..."),
            ("Elda", "worried", "You have nothing to say to that?"),
            ("You", "serious", "Nothing that helps."));
        s.stayTalk = Talk("Ashford_7b_Stay", // she looks at him again with "I shall go in"
            ("Elda", "doubtful", "No. I do not believe you."),
            ("You", "serious", "Then forget I said it."),
            ("Elda", "worried", "...I cannot."),
            ("Elda", "suspicious", "I shall go in and see it for myself. At first light."),
            ("You", "shocked", "(She's going in...?)"),
            ("You", "serious", "(She's a D rank adventurer. But it takes four D ranks to bring down one D rank boss.)"),
            ("You", "serious", "(...And she'd be alone.)"),
            ("Elda", "suspicious", "Until then, you stay here. Where I can see you."),
            ("You", "serious", "And if I'd rather leave?"),
            ("Elda", "doubtful", "In those socks?"),
            ("You", "confused", "(...Fair.)"));
        s.darkTalks = new[]
        {
            Talk("Ashford_7b_Asleep",
                ("Elda", "doubtful", "...Are you asleep?"),
                ("You", "serious", "Yes."),
                ("Elda", "worried", "...I must apologise. For the punch."),
                ("Elda", "worried", "I took you for an assassin."),
                ("You", "confused", "In socks?"),
                ("Elda", "worried", "...I thought it a clever disguise."),
                ("You", "serious", "And if I hadn't talked?")),
            Talk("Ashford_7b_Cellar",
                ("Elda", "worried", "...I would have tortured you."),
                ("You", "shocked", "..."),
                ("Elda", "worried", "In the cellar. I had already chosen the pliers."),
                ("You", "afraid", "(...I'm locked in with her.)"),
                ("Elda", "furious", "I SAID I was sorry!")),
            Talk("Ashford_7b_Looking",
                ("Elda", "doubtful", "Will anyone be looking for you?"),
                ("You", "confused", "...Why are you asking?"),
                ("Elda", "furious", "Not for THAT reason!"),
                ("You", "serious", "...I don't think so.")),
            Talk("Ashford_7b_Sleep", ("Elda", "doubtful", "Sleep. You are of no use to me tired.")),
        };
        foreach (var d in s.darkTalks) d.inTheDark = true;
        s.wokeTalk = Talk("Ashford_7b_Morning",
            ("You", "confused", "...Did you--"),
            ("Elda", "doubtful", "You were shivering. It was loud."));
        foreach (var old in new[] { "Ashford_6_NotLying", "Ashford_6_Grades", "Ashford_7b_Tools", "Ashford_8_Doubt", "Ashford_8_Affinity" }) AssetDatabase.DeleteAsset(Talks + old + ".asset");
        s.swordTalk = Talk("Ashford_8_Sword",
            ("You", "shocked", "(...She's really going.)"),
            ("You", "frozen_smile", "Good luck."));
        s.hoodTalk = Talk("Ashford_8_Hood", // the picture changes with the second line
            ("Elda", "suspicious", "You are coming with me."),
            ("You", "serious", "...Of course I am."));
    }

    // A place in the layout (feet, y down) as the root of somebody cut like the hero.
    static Vector2 Feet(float x, float y) => (Vector2)TownBuilder.At(x, y) + Vector2.up * TownBuilder.HeroRoot;

    // left, top, right, bottom on the layout; near = how close his feet must come.
    static AshfordScene.Spot Spot(string flag, float left, float top, float right, float bottom, float near, string talk, params string[] thoughts) => new AshfordScene.Spot
    {
        flag = flag,
        at = new Rect(TownBuilder.At(left, bottom), new Vector2(right - left, bottom - top)),
        near = near,
        thought = Talk(talk, thoughts.Select(t => ("You", "serious", t)).ToArray()),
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
