using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Build Elda Art
/// Slices Elda's sheet and the big dialogue pictures (hers and the Swordsman's),
/// puts them on the Npc prefab and on the lines of her conversations.
/// To replace the art, save new PNGs over the old ones and run this again.
/// Elda.png is 3x3 frames of 48x48 at 48 pixels per unit (a copy of Tools/Redesign/Elda_Chibi_Sheet.png), cut like the hero:
/// the pivot is at the waist. Elda_Raise.png is one more, with a hand up (Tools/Redesign/Elda_Game/make_raise.py).
/// Elda_Portraits.png is 4x2 cells of 500x500, the locked faces of Tools/Redesign/Elda_Game (never retouch them). FaceCut is the
/// part of a cell that shows in the frame, chosen so her face is as big as the hero's.
/// The hero's faces are the user's original pictures, 8 cells of 400x400 (HeroFaces below), copied as they are from
/// Tools/Redesign/Swordsman_Game/Portraits_Original.png (Build Hero Faces does only these): replace that file and run this again to swap them.
/// His scared and proud faces are one picture each, with the stars beside the proud one (Tools/Redesign/Hero_Faces), installed by Build Hero Faces too.
/// Which face each line of a conversation gets is in Faces below.
/// Safe to run again: sprite names and IDs stay the same.
/// </summary>
public static class EldaArtBuilder
{
    const string Art = "Assets/_Project/Art/Npc/Elda/";
    const string SheetPath = Art + "Elda.png";
    const string PortraitPath = Art + "Elda_Portraits.png", RaisePath = Art + "Elda_Raise.png";
    const float Pivot = 22f / 48f; // her shadow ends as far below it as the hero's
    static readonly string[] EldaFaces = { "shop_smile", "scared", "furious", "suspicious", "shocked", "doubtful", "worried", "reluctant_smile" };
    static readonly Rect FaceCut = new Rect(40, 60, 420, 420); // from the lower left of a cell: hat whole, the lowest part of the coat hidden
    const string HeroSource = "Tools/Redesign/Swordsman_Game/Portraits_Original.png";
    const string HeroPath = "Assets/_Project/Art/Character/Portraits/Swordsman_Faces.png";
    // Scared (the strong, comic one, not "afraid") and proud, one picture each, and the proud one's stars.
    const string HeroOneSource = "Tools/Redesign/Hero_Faces/final/", HeroArt = "Assets/_Project/Art/Character/Portraits/";
    static readonly string[] HeroOnes = { "scared", "proud" };
    const string StarsPath = HeroArt + "Resources/Proud_Stars.png";
    static string HeroOne(string face) => HeroArt + "Swordsman_" + face + ".png";
    // The close-up pixel faces (card 90): 4x4 cells of 96 in this order. The new set; the ones above and Hero12 are the classic one.
    const string CloseSource = "Tools/Redesign/Hero_Portraits/final_B/Swordsman_Close_Faces.png", ClosePath = HeroArt + "Swordsman_Close_Faces.png";
    static readonly string[] CloseFaces = { "serious", "deadpan", "half_smile", "resolute", "puzzled", "wonder", "uneasy", "sorrow",
                                            "shocked", "awkward", "tired", "stunned", "confused", "scared", "proud", "frozen_smile" };
    // Hers (card 93), the same cells in this order, the last one empty. For the talks only: never in AllFaces,
    // the shop window and the Bonds page are built from that.
    const string EldaCloseSource = "Tools/Redesign/Elda_Portraits/final/Elda_Close_Faces.png", EldaClosePath = Art + "Elda_Close_Faces.png";
    static readonly string[] EldaCloseFaces = { "polite_smile", "unimpressed", "commanding", "determined", "sad", "cold", "anxious", "sweet_smile",
                                                "hidden_shadow", "hidden_tears", "hidden_back", "armour_quiet", "armour_dry", "armour_smile", "armour_glare" };
    // The wide ones (card 102) in the orders above, with the new portraits only: his with the cape from the armour scene on, hers from the start.
    const string WideSource = "Tools/Redesign/Hero_Cape/armour/";
    static readonly (string person, string path, string since)[] Wide =
        { ("Swordsman", HeroArt + "Swordsman_Wide_Faces.png", ArmourPromiseScene.Dressed), ("Elda", Art + "Elda_Wide_Faces.png", "") };
    // The town's (card 97), the same cells. A name AllFaces lacks is a new face, drawn only as a close-up.
    const string TownCloseSource = "Tools/Redesign/Town_Portraits/final/", TownClose = "Assets/_Project/Art/Npc/Close/";
    static readonly (string person, string[] faces)[] TownCloseFaces =
    {
        ("Bertram", new[] { "calm", "appraising", "approving" }),
        ("Bram", new[] { "calm", "firm", "puzzled", "fond" }),
        ("Tilly", new[] { "calm", "surprised", "proud", "flat", "happy" }),
        ("Innkeeper", new[] { "calm", "curious", "smile" }),
    };
    static string TownSheet(string folder, string person) => folder + person + "_Close_Faces.png";
    // The same faces wide, shown from the start.
    const string TownWideSource = "Tools/Redesign/Wide_Portraits/final/";
    // And him in his hoodie, until then.
    const string HoodiePath = HeroArt + "Swordsman_Hoodie_Wide_Faces.png";
    static string TownWide(string folder, string person) => folder + person + "_Wide_Faces.png";
    // In the sheet's order: four on top, four below.
    static readonly string[] HeroFaces = { "serious", "shocked", "confused", "awkward_laugh", "frozen_smile", "resolute", "soft_smile", "afraid" };
    // The 12 of the calm Elda and his (Tools/Redesign/rig/faces_12.py), six and six; the names go by the tables in Elda_Portrait_Handoff.md.
    const string Elda12 = Art + "Elda_Expressions.png", Hero12 = "Assets/_Project/Art/Character/Portraits/Swordsman_Expressions.png";
    static readonly string[] EldaFaces12 = { "polite_smile", "sweet_smile", "cold", "stunned", "unimpressed", "commanding", "sad", "determined", "embarrassed", "teasing", "anxious", "upset" };
    static readonly string[] HeroFaces12 = { "tired", "puzzled", "deadpan", "stunned", "disgust", "half_smile", "awkward", "sorrow", "wonder", "focus", "uneasy", "smile" };
    // Four where her eyes can't be seen, in one row (Tools/Redesign/rig/faces_hidden.py), for after the boss.
    const string EldaHidden = Art + "Elda_Hidden.png";
    static readonly string[] EldaFacesHidden = { "hidden_turned", "hidden_shadow", "hidden_tears", "hidden_back" };
    const string PrefabPath = "Assets/_Project/Prefabs/Npc.prefab";
    const string TalkFacesFolder = "Assets/_Project/Dialogue/Resources/Talks/Faces/";

    [MenuItem("Tools/OpenWorld/Build Elda Art")]
    static void Build()
    {
        foreach (var path in new[] { SheetPath, PortraitPath, RaisePath, HeroSource, PrefabPath })
            if (!File.Exists(path)) { Debug.LogError("Build Elda Art: missing " + path); return; }

        // ---- the sheet: rows from the top are front, side, back
        var rows = new[] { "front", "side", "back" };
        var frames = new List<(string, Rect)>();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                frames.Add(($"Elda_{rows[row]}_{col}", new Rect(col * 48, (2 - row) * 48, 48, 48)));
        Slice(SheetPath, frames, SpriteAlignment.Custom, new Vector2(0.5f, Pivot), ppu: 48);
        Slice(RaisePath, new() { ("Elda_raise", new Rect(0, 0, 48, 48)) }, SpriteAlignment.Custom, new Vector2(0.5f, Pivot), ppu: 48);
        Slice(PortraitPath, EldaFaces.Select((f, i) => ("Elda_" + f, new Rect(i % 4 * 500 + FaceCut.x, (i < 4 ? 500 : 0) + FaceCut.y, FaceCut.width, FaceCut.height))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);
        BuildHeroFaces();

        // ---- the prefab
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var body = root.GetComponent<SpriteRenderer>();
        body.sprite = Row("front")[0];
        var npc = root.GetComponent<NpcSprite>();
        if (npc == null) npc = root.AddComponent<NpcSprite>();
        npc.front = Row("front");
        npc.side = Row("side");
        npc.back = Row("back");
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);

        RefreshTalkFaces();
        AssetDatabase.SaveAssets();
        Debug.Log("Elda art built: 10 frames, her faces and the hero's, Npc prefab updated.");
    }

    /// <summary>Her three pictures of one side ("front", "side", "back"): idle, breathe, blink.</summary>
    internal static Sprite[] Row(string name)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
        return Enumerable.Range(0, 3).Select(i => sprites[$"Elda_{name}_{i}"]).ToArray();
    }

    /// <summary>Every face for the conversation box: "Elda_scared", "Swordsman_shocked".</summary>
    internal static Dictionary<string, Sprite> AllFaces() =>
        new[] { PortraitPath, ClosePath, Elda12, EldaHidden, ArmourShopBuilder.Face }.Concat(InnBuilder.Faces).Concat(RankBuilder.Faces).Concat(GuildHallBuilder.Faces).SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().ToDictionary(s => s.name);

    // Her small faces (Tools/Redesign/Elda_Chibi_Faces): the sheet is 3x3 blocks of 144x96, upper row front, lower row side.
    static readonly string[] Small = { "smile", "happy", "cold", "shocked", "sad", "shy", "upset", "shadow", "tears" };
    const string SmallSource = "Tools/Redesign/Elda_Chibi_Faces/Elda_Faces.png";
    const string SmallFolder = Art + "Resources/SmallFaces/", SmallPath = SmallFolder + "Elda_Faces.png", SmallLeft = SmallFolder + "Elda_Faces_Left.png";
    // Her walk with the eyes in shadow, cut like Elda_Walk.png (part 11).
    const string ShadowWalkSource = "Tools/Redesign/Elda_Chibi_Faces/Elda_Walk_Shadow.png", ShadowWalk = SmallFolder + "Elda_Walk_Shadow.png";
    // The standing cells of Elda_Walk.png are Elda.png pasted 24 from the left and 16 from below into 96x96 with its pivot
    // at the feet (48, 20), so a face takes this pivot to stand exactly where they stood.
    static readonly Vector2 WalkPivot = new Vector2(24f / 48f, 4f / 48f);

    /// <summary>For <see cref="SmallFaces"/>: the sheet cut twice, for the two pivots she stands with, and a left side made from it,
    /// because her left walk pictures are no mirror image (the hat).</summary>
    [MenuItem("Tools/OpenWorld/Build Elda Small Faces")]
    static void BuildSmallFaces()
    {
        Directory.CreateDirectory(SmallFolder);
        File.Copy(SmallSource, SmallPath, true);
        Texture2D Read(string path) { var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(path)); return t; }
        Texture2D faces = Read(SmallPath), sheet = Read(SheetPath), walk = Read(Art + "Elda_Walk.png");

        // Left: her left walk picture, with every pixel the face changes on the right side put in mirrored. y is from below.
        var left = new Texture2D(faces.width, 3 * 48, TextureFormat.RGBA32, false);
        for (int f = 0; f < Small.Length; f++)
            for (int i = 0; i < 3; i++)
            {
                var cell = walk.GetPixels(i * 96 + 24, walk.height - 2 * 96 + 16, 48, 48);
                var usual = sheet.GetPixels(i * 48, 48, 48, 48);
                var face = faces.GetPixels(f % 3 * 144 + i * 48, (2 - f / 3) * 96, 48, 48);
                for (int y = 0; y < 48; y++)
                    for (int x = 0; x < 48; x++)
                        if (face[y * 48 + x] != usual[y * 48 + x]) cell[y * 48 + 47 - x] = face[y * 48 + x];
                left.SetPixels(f % 3 * 144 + i * 48, (2 - f / 3) * 48, 48, 48, cell);
            }
        File.WriteAllBytes(SmallLeft, left.EncodeToPNG());
        foreach (var t in new[] { faces, sheet, walk, left }) Object.DestroyImmediate(t);

        var frames = new List<(string, Rect)>();
        var walkFrames = new List<(string, Rect)>();
        var leftFrames = new List<(string, Rect)>();
        for (int f = 0; f < Small.Length; f++)
            for (int i = 0; i < 3; i++)
            {
                float x = f % 3 * 144 + i * 48, y = (2 - f / 3) * 96;
                frames.Add(($"Elda_{Small[f]}_front_{i}", new Rect(x, y + 48, 48, 48)));
                frames.Add(($"Elda_{Small[f]}_side_{i}", new Rect(x, y, 48, 48)));
                walkFrames.Add(($"Elda_{Small[f]}_walkfront_{i}", new Rect(x, y + 48, 48, 48)));
                walkFrames.Add(($"Elda_{Small[f]}_walkside_{i}", new Rect(x, y, 48, 48)));
                leftFrames.Add(($"Elda_{Small[f]}_walkleft_{i}", new Rect(x, (2 - f / 3) * 48, 48, 48)));
            }
        // One cut, then each sprite its own pivot: Slice gives all of a picture the same.
        Slice(SmallPath, frames.Concat(walkFrames).ToList(), SpriteAlignment.Custom, new Vector2(0.5f, Pivot), ppu: 48,
              other: n => n.Contains("_walk") ? WalkPivot : (Vector2?)null);
        Slice(SmallLeft, leftFrames, SpriteAlignment.Custom, WalkPivot, ppu: 48);
        File.Copy(ShadowWalkSource, ShadowWalk, true);
        EldaShopBuilder.Grid(ShadowWalk, 9, 4, new Vector2(0.5f, 20f / 96f));
        Debug.Log("[Faces] Elda's small faces are cut.");
    }

    [MenuItem("Tools/OpenWorld/Build Story Faces")]
    static void BuildStoryFaces()
    {
        Slice(Elda12, EldaFaces12.Select((f, i) => ("Elda_" + f, new Rect(i % 6 * 500 + FaceCut.x, (i < 6 ? 500 : 0) + FaceCut.y, FaceCut.width, FaceCut.height))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);
        Slice(EldaHidden, EldaFacesHidden.Select((f, i) => ("Elda_" + f, new Rect(i * 500 + FaceCut.x, FaceCut.y, FaceCut.width, FaceCut.height))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);
        Slice(Hero12, HeroFaces12.Select((f, i) => ("Swordsman_" + f, new Rect(i % 6 * 448, i < 6 ? 448 : 0, 448, 448))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);
        RefreshTalkFaces();
        Debug.Log("[Faces] The 12 faces of Elda and of the hero and her 4 hidden ones are cut.");
    }

    [MenuItem("Tools/OpenWorld/Build Hero Faces")]
    static void BuildHeroFaces()
    {
        File.Copy(HeroSource, HeroPath, true);
        Slice(HeroPath, HeroFaces.Select((f, i) => ("Swordsman_" + f, new Rect(i % 4 * 400, i < 4 ? 400 : 0, 400, 400))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true, maxSize: 2048);
        foreach (var face in HeroOnes)
        {
            File.Copy(HeroOneSource + "Hero_" + char.ToUpper(face[0]) + face.Substring(1) + "_A.png", HeroOne(face), true);
            Slice(HeroOne(face), new() { ("Swordsman_" + face, new Rect(0, 0, 400, 400)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true, maxSize: 2048);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(StarsPath));
        File.Copy(HeroOneSource + "Proud_Stars.png", StarsPath, true);
        Slice(StarsPath, Enumerable.Range(0, 5).Select(i => ("Proud_Stars_" + i, new Rect(i * 17, 0, 17, 17))).ToList(), SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        File.Copy(CloseSource, ClosePath, true);
        Slice(ClosePath, CloseFaces.Select((f, i) => ("Swordsman_" + f, new Rect(i % 4 * 96, (3 - i / 4) * 96, 96, 96))).ToList(), SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        RefreshTalkFaces();
        Debug.Log("[Faces] Hero faces installed.");
    }

    [MenuItem("Tools/OpenWorld/Build Close Faces")]
    static void BuildCloseFaces()
    {
        CutClose(EldaCloseSource, EldaClosePath, "Elda", EldaCloseFaces);
        Directory.CreateDirectory(TownClose);
        foreach (var (person, faces) in TownCloseFaces)
            CutClose(TownSheet(TownCloseSource, person), TownSheet(TownClose, person), person, faces);
        RefreshTalkFaces();
        Debug.Log("[Faces] The close-up faces of Elda and the town are installed.");
    }

    /// <summary>The wide portraits of him, Elda and the town people.</summary>
    internal static void BuildWideFaces()
    {
        foreach (var (person, path, _) in Wide) CutClose(WideSource + Path.GetFileName(path), path, person, person == "Elda" ? EldaCloseFaces : CloseFaces);
        foreach (var (person, faces) in TownCloseFaces) CutClose(TownWide(TownWideSource, person), TownWide(TownClose, person), person, faces);
        CutClose(TownWideSource + Path.GetFileName(HoodiePath), HoodiePath, "Swordsman", CloseFaces);
        RefreshTalkFaces();
    }

    // A sheet of 96 cells, four across, as many rows as the faces need.
    static void CutClose(string source, string path, string person, string[] faces)
    {
        File.Copy(source, path, true);
        int height = (faces.Length + 3) / 4 * 96;
        Slice(path, faces.Select((f, i) => (person + "_" + f, new Rect(i % 4 * 96, height - 96 - i / 4 * 96, 96, 96))).ToList(), SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
    }

    /// <summary>One asset per person with all their faces, for the talks. New faces: cut them, add their picture to AllFaces, run this.
    /// Close-ups of Elda and the town are the exception: they take the place of the old faces of the same name here only, and the old ones become the classic set.
    /// A close-up with no old face is added, and shows in Classic too.</summary>
    [MenuItem("Tools/OpenWorld/Refresh Talk Faces")]
    public static void RefreshTalkFaces()
    {
        Directory.CreateDirectory(TalkFacesFolder);
        AssetDatabase.Refresh();
        var classic = new[] { HeroPath, Hero12 }.Concat(HeroOnes.Select(HeroOne)).SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().ToArray();
        var close = TownCloseFaces.Select(t => TownSheet(TownClose, t.person)).Prepend(EldaClosePath)
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().ToDictionary(s => s.name); // empty until they are cut
        foreach (var person in AllFaces().Values.GroupBy(f => f.name.Split('_')[0]))
        {
            string path = TalkFacesFolder + person.Key + ".asset";
            var file = AssetDatabase.LoadAssetAtPath<TalkFaces>(path);
            if (file == null) { file = ScriptableObject.CreateInstance<TalkFaces>(); AssetDatabase.CreateAsset(file, path); }
            var added = close.Values.Where(c => c.name.Split('_')[0] == person.Key && person.All(f => f.name != c.name));
            file.faces = person.Select(f => close.TryGetValue(f.name, out var c) ? c : f).Concat(added).OrderBy(f => f.name, System.StringComparer.Ordinal).ToArray();
            file.classic = classic.Where(f => f.name.Split('_')[0] == person.Key).Concat(person.Where(f => close.ContainsKey(f.name))).OrderBy(f => f.name, System.StringComparer.Ordinal).ToArray();
            foreach (var (_, wide, since) in Wide.Concat(TownCloseFaces.Select(t => (t.person, TownWide(TownClose, t.person), ""))).Where(w => w.person == person.Key))
                (file.wide, file.wideSince) = (AssetDatabase.LoadAllAssetsAtPath(wide).OfType<Sprite>().OrderBy(f => f.name, System.StringComparer.Ordinal).ToArray(), since);
            if (person.Key == "Swordsman") file.wideBefore = AssetDatabase.LoadAllAssetsAtPath(HoodiePath).OfType<Sprite>().OrderBy(f => f.name, System.StringComparer.Ordinal).ToArray();
            EditorUtility.SetDirty(file);
        }
        AssetDatabase.SaveAssets();
        Talks.Forget();
    }

    internal static void Slice(string path, List<(string name, Rect rect)> frames, SpriteAlignment alignment, Vector2 pivot, bool smooth = false, int ppu = 32, int maxSize = 4096,
                               System.Func<string, Vector2?> other = null)
    {
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = ppu;
        ti.maxTextureSize = maxSize; // the portrait sheet is wider than the default 2048
        ti.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point; // portraits are painted, not pixel art
        ti.mipmapEnabled = smooth;
        ti.alphaIsTransparency = true;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(ti);
        data.InitSpriteEditorDataProvider();

        // Reuse the ID of a sprite with the same name, so references survive a rerun.
        var old = data.GetSpriteRects();
        var rects = frames.Select(f =>
        {
            var before = old.FirstOrDefault(r => r.name == f.name);
            return new SpriteRect
            {
                name = f.name, rect = f.rect, alignment = alignment, pivot = other?.Invoke(f.name) ?? pivot,
                spriteID = before != null ? before.spriteID : GUID.Generate()
            };
        }).ToArray();
        data.SetSpriteRects(rects);
        data.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        data.Apply();
        ti.SaveAndReimport();
    }
}
