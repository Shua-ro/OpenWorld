using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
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
            Place(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform);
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
        s.herShop = Feet(21.6f, 9.7f);
        s.heardFrom = Feet(16.8f, 9.7f);
        s.besideHim = Feet(13.75f, 9.7f);

        var elda = TownBuilder.Stand(root, "Elda", EldaArtBuilder.Row("front")[0], (Vector3)s.herShop + new Vector3(0f, 0f, -TownBuilder.HeroRoot), default);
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
        s.scaredTalk = Talk("Ashford_2_Scared", ("Elda", "suspicious", "How do you know that name?"));
        s.wordTalk = Talk("Ashford_3_Word",
            ("You", "confused", "(Should I tell her...?)"),
            ("You", "serious", "(She'll think I'm crazy.)"),
            ("You", "serious", "...I know you from a " + Word + "."),
            ("Elda", "doubtful", "From a... what?"),
            ("You", "serious", "A " + Word + "."),
            ("You", "confused", "(...The word won't come out.)"));
        s.angerTalk = Talk("Ashford_3_Anger",
            ("Elda", "suspicious", "Are you messing with me?"),
            ("Elda", "furious", "You know who I am, and you still dare?"),
            ("Elda", "suspicious", "Who sent you?"),
            ("Elda", "furious", "You've got some explaining to do. Guards--"));
        s.waitTalk = Talk("Ashford_3_Wait", ("You", "resolute", "Wait. I can explain."), ("You", "serious", "...Just not here."));
        s.stoneTalk = Talk("Ashford_4_Stone",
            ("Elda", "doubtful", "...That stone hasn't worked in years."),
            ("Elda", "suspicious", "And you just walked out of it."),
            ("You", "serious", "(...So that's why she came over.)"),
            ("Elda", "suspicious", "My shop. Now. You have one minute."));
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
