using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parts 5 to 7 (EldaShopScene) are placed by <see cref="PlaceInShop"/>, which Build Elda Shop calls.
/// Tools > OpenWorld > Ashford > Build Story: Elda, the crowd's noise and the conversations of AshfordScene (parts 1 to 4),
/// all under "Ashford/Story". Build Town calls it too, so a rebuilt town keeps its story. Run Build Elda Art first if her pictures changed.
/// The words are LOCKED in Ashford_Script.md: change them there first. Faces per line are chosen here.
/// </summary>
public static class AshfordStoryBuilder
{
    const string Talks = "Assets/_Project/Dialogue/", CrowdSound = "Assets/_Project/Resources/Sounds/Crowd.wav", Word = "\u25A0\u25A0\u25A0\u25A0"; // the word that won't come out
    const string PixelFont = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset", BlockFont = "Assets/_Project/Fonts/Pixel/Blocked Word.asset", Letters = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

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

        // From the stone through the middle of the arch to the first view of the square.
        s.way = new[] { (Vector2)TownBuilder.At(TownBuilder.Arrival.x, TownBuilder.Arrival.y), Feet(12.6f, 6.3f), Feet(12.6f, 9.6f) };
        s.heardFrom = Feet(16.2f, 9.7f);
        s.besideHim = Feet(13.75f, 9.7f);

        var elda = TownBuilder.Stand(root, "Elda", EldaArtBuilder.Row("front")[0], (Vector3)s.heardFrom + new Vector3(0f, 0f, -TownBuilder.HeroRoot), default);
        s.elda = elda.Find("Sprite").gameObject.AddComponent<NpcSprite>();
        s.elda.front = EldaArtBuilder.Row("front");
        s.elda.side = EldaArtBuilder.Row("side");
        s.elda.back = EldaArtBuilder.Row("back");
        s.handRaised = EldaArtBuilder.HandRaised;
        elda.gameObject.SetActive(false);

        // The two at the arch, one on each side of him.
        s.guards = new[] { Guard(town, "Guard3_Old", 6, Feet(11.75f, 8.85f), Feet(11.8f, 8.98f)), Guard(town, "Guard4_Woman", 3, Feet(13.5f, 8.7f), Feet(13.42f, 8.82f)) };

        var noise = TownBuilder.Group(root, "Crowd").gameObject.AddComponent<AudioSource>();
        noise.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(CrowdSound);
        noise.loop = true;
        noise.playOnAwake = true;
        noise.spatialBlend = 0f;
        noise.volume = 0f;
        s.crowd = noise.gameObject.AddComponent<CrowdNoise>();

        s.squareTalk = Talk("Ashford_1_Square", ("You", "serious", "(The well. The bakery. The crooked lamp.)"), ("You", "confused", "(...I've stood here a thousand times.)"));
        s.shockTalk = Talk("Ashford_1_Shock", ("You", "shocked", "(...No way.)"));
        s.voiceTalk = Talk("Ashford_2_Elda", ("???", "shop_smile", "You must be new here.")); // her name in the file's name: the box gives "???" her voice
        s.nameTalk = Talk("Ashford_2_Name", ("You", "shocked", "....Elda...?"));
        s.scaredTalk = Talk("Ashford_2_Scared", ("Elda", "suspicious", "Where did you hear that name?"));
        s.wordTalk = Talk("Ashford_3_Word",
            ("You", "confused", "(Should I tell her...?)"),
            ("You", "serious", "(She'll think I'm crazy.)"),
            ("You", "serious", "...I know you from a " + Word + "."),
            ("Elda", "doubtful", "From a... what?"),
            ("You", "serious", "A " + Word + "."),
            ("You", "confused", "(...The word won't come out.)"));
        s.angerTalk = Talk("Ashford_3_Anger",
            ("Elda", "suspicious", "Do you take me for a fool?"),
            ("Elda", "furious", "Who do you think you are speaking to?"),
            ("Elda", "suspicious", "Who sent you?"),
            ("Elda", "furious", "You will explain yourself. Guards--"));
        s.waitTalk = Talk("Ashford_3_Wait", ("You", "shocked", "Wait. I can explain."), ("You", "frozen_smile", "...Just not here."));
        s.stoneTalk = Talk("Ashford_4_Stone",
            ("Elda", "doubtful", "...That stone has been dead for years."),
            ("Elda", "suspicious", "And yet you walked out of it."),
            ("You", "serious", "(...So that's why she came over.)"),
            ("Elda", "suspicious", "My shop. Now. You have one minute."));
    }

    /// <summary>Parts 5 to 7: Elda, her poses and the words, in the finished room. counter = the group of its pieces.</summary>
    internal static void PlaceInShop(Transform shop, ShopRoom room, Transform counter)
    {
        BlockedLetter();
        faces = EldaArtBuilder.AllFaces();
        const string Her = "Assets/_Project/Art/Npc/Elda/";
        var feet = new Vector2(0.5f, 20f / 96f);
        Sprite[] walk = EldaShopBuilder.Grid(Her + "Elda_Walk.png", 9, 4, feet), slam = EldaShopBuilder.Grid(Her + "Elda_Slam.png", 7, 2, feet);
        Sprite[] Row(int row, int from, int count) => walk.Skip(row * 9 + from).Take(count).ToArray(); // down, left, right, up

        var s = TownBuilder.Group(shop, "Story").gameObject.AddComponent<EldaShopScene>();
        s.room = room;
        s.lockSpot = EldaShopBuilder.At(10.188f, 8.75f);
        s.punchSpot = EldaShopBuilder.At(11.5f, 6.719f);
        s.counterSpot = EldaShopBuilder.At(13.188f, 4.094f);
        s.toCounter = new Vector2[] { EldaShopBuilder.At(10.625f, 5.938f), EldaShopBuilder.At(10.625f, 4.094f) };

        var elda = TownBuilder.Group(s.transform, "Elda");
        elda.position = s.counterSpot;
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
        s.door = EldaShopBuilder.Grid(Her + "Elda_Door.png", 5, 1, feet);
        s.slamBody = slam.Take(7).ToArray();
        s.slamArms = slam.Skip(7).ToArray();
        s.arms = TownBuilder.Picture(counter, "HerArms", s.slamArms[3], s.counterSpot, "Players", 5); // above everything on the counter
        s.arms.enabled = false;

        // Cell 0 is exactly the two game sprites side by side: hers 14 pixels left of the middle of the cell, his 27 to the right of
        // her and 2 lower than somebody whose feet stand as high as hers.
        var both = TownBuilder.Group(s.transform, "Both");
        both.position = s.punchSpot;
        both.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName = "Players";
        s.both = both.gameObject;
        s.pairCells = EldaShopBuilder.Grid(Her + "Pair_Collar.png", 12, 1, new Vector2(34f / 96f, 20f / 96f));
        s.pair = TownBuilder.Picture(both, "Sprite", s.pairCells[0], both.position, "Players", 0);
        EldaShopBuilder.Shadow(both, "Shadow_Elda", Vector2.zero, 2);
        s.hisShadow = EldaShopBuilder.Shadow(both, "Shadow_Hero", new Vector2(27f / 48f, -2f / 48f), 4);
        both.gameObject.SetActive(false);
        s.hePunched = s.punchSpot + new Vector2(27f, 19f) / 48f;
        s.heStarts = (Vector2)EldaShopBuilder.At(10.9f, 7.7f) + Vector2.up * TownBuilder.HeroRoot;
        s.heTalks = (Vector2)EldaShopBuilder.At(13.188f, 6.156f) + Vector2.up * TownBuilder.HeroRoot;

        s.shopTalk = Talk("Ashford_5_Shop",
            ("Elda", "suspicious", "No one in this town knows that name."),
            ("Elda", "suspicious", "So how is it that you do?"),
            ("You", "confused", "It's from a " + Word + ". Ngh...!"));
        s.grabTalk = Talk("Ashford_5_Grab",
            ("Elda", "furious", "I told you not to toy with me!"),
            ("You", "afraid", "The stone."),
            ("You", "afraid", "...It showed me a name. Yours."));
        s.looseTalk = Talk("Ashford_5_Loose", ("Elda", "doubtful", "...The stone did?"), ("You", "confused", "(...She bought it?)"));
        s.punchTalk = Talk("Ashford_5_Punch", ("You", "shocked", "Khh...!"), ("Elda", "furious", "I know a liar when I see one. Try again."));
        s.truthTalk = Talk("Ashford_5_Truth",
            ("You", "resolute", "...Fine. I know you. I know this town. I know this whole world."),
            ("You", "serious", "What I don't know is how I got here. Damn it."));
        s.notLyingTalk = Talk("Ashford_6_NotLying", ("Elda", "doubtful", "...You are not lying."));
        s.gateTalk = Talk("Ashford_6_Gate", ("Elda", "suspicious", "Then tell me what you know of that gate."));
        s.gradesTalk = Talk("Ashford_6_Grades", ("You", "serious", "Gates pop up at random. They're graded F to S. The higher the grade, the harder it--"));
        s.slamTalk = Talk("Ashford_6_Slam", // EldaShopScene has a pose for each line
            ("Elda", "furious", "I DID NOT ASK FOR A LESSON! Every child knows that!"),
            ("You", "shocked", "(...She's insane.)"),
            ("Elda", "furious", "What is INSIDE it?!"),
            ("Elda", "suspicious", "Every gate has its own master. No one knows what waits in that one."),
            ("Elda", "worried", "A group went in. No one returned."),
            ("Elda", "worried", "...I must assume they are dead."));
        s.slimesTalk = Talk("Ashford_7_Slimes",
            ("You", "serious", "(The first gate in Ashford. I've cleared it a hundred times.)"),
            ("You", "serious", "Six slimes. And a fat one that swallows people whole."),
            ("Elda", "doubtful", "...Slimes."),
            ("You", "serious", "Slimes."),
            ("Elda", "suspicious", "Farmers kill slimes. With SHOVELS."),
            ("Elda", "furious", "It is an E gate. We sent soldiers, and adventurers besides. And you expect me to believe they fell to SLIMES?"),
            ("You", "serious", "What grade were the adventurers?"),
            ("Elda", "suspicious", "E. A few F. For an E gate, that is more than enough."),
            ("You", "serious", "...That's not an E."),
            ("You", "resolute", "The slimes are nothing. The fat one is a D."),
            ("Elda", "shocked", "...A D? We sent them into a D?"));
    }

    // A place in the layout (feet, y down) as the root of somebody cut like the hero.
    static Vector2 Feet(float x, float y) => (Vector2)TownBuilder.At(x, y) + Vector2.up * TownBuilder.HeroRoot;

    // Their sheets: front, left, right, back, three cells each.
    static AshfordScene.Guard Guard(Transform town, string name, int cell, Vector2 first, Vector2 second) => new AshfordScene.Guard
    {
        who = town.Find("People/" + name).GetComponent<GuardIdle>(),
        turned = TownBuilder.Cells("People/" + name).Skip(cell).Take(3).ToArray(),
        firstStep = first,
        secondStep = second,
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
            portrait = faces[(l.who == "You" ? "Swordsman_" : "Elda_") + l.face],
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
