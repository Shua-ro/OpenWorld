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
    // In the sheet's order: four on top, four below.
    static readonly string[] HeroFaces = { "serious", "shocked", "confused", "awkward_laugh", "frozen_smile", "resolute", "soft_smile", "afraid" };
    // The 12 of the calm Elda and his (Tools/Redesign/rig/faces_12.py), six and six; the names go by the tables in Elda_Portrait_Handoff.md.
    const string Elda12 = Art + "Elda_Expressions.png", Hero12 = "Assets/_Project/Art/Character/Portraits/Swordsman_Expressions.png";
    static readonly string[] EldaFaces12 = { "polite_smile", "sweet_smile", "cold", "stunned", "unimpressed", "commanding", "sad", "determined", "embarrassed", "teasing", "anxious", "upset" };
    static readonly string[] HeroFaces12 = { "tired", "puzzled", "deadpan", "stunned", "disgust", "half_smile", "awkward", "sorrow", "wonder", "focus", "uneasy", "smile" };
    const string PrefabPath = "Assets/_Project/Prefabs/Npc.prefab";
    const string Dialogue = "Assets/_Project/Dialogue/";

    // The old conversations (her dropped story, not used). One face per line, in order: the Swordsman's for lines by "You", otherwise Elda's.
    static readonly Dictionary<string, string[]> Faces = new Dictionary<string, string[]>
    {
        ["Elda_Arrival"] = new[] { "shocked", "shocked", "confused", "worried", "confused", "worried" },
        ["Elda_Hurry"] = new[] { "worried" },
        ["Elda_EquipTip"] = new[] { "shop_smile", "shop_smile" },
        ["Elda_AfterFight"] = new[]
        {
            "shocked", "serious", "shop_smile", "awkward_laugh", "frozen_smile", "worried", "resolute", "reluctant_smile",
            "shop_smile", "shop_smile", "shop_smile", "serious", "worried", "shop_smile", "serious", "shop_smile",
        },
        ["Elda_Idle"] = new[] { "shop_smile" },
    };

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

        // ---- the portraits on her conversations
        foreach (var name in Faces.Keys)
        {
            var d = AssetDatabase.LoadAssetAtPath<DialogueData>(Dialogue + name + ".asset");
            if (d == null) { Debug.LogError("Build Elda Art: missing " + Dialogue + name + ".asset"); continue; }
            SetPortraits(d, name);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Elda art built: 10 frames, her faces and the hero's, Npc prefab and old conversations updated.");
    }

    /// <summary>Her three pictures of one side ("front", "side", "back"): idle, breathe, blink.</summary>
    internal static Sprite[] Row(string name)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
        return Enumerable.Range(0, 3).Select(i => sprites[$"Elda_{name}_{i}"]).ToArray();
    }

    /// <summary>Every face for the conversation box: "Elda_scared", "Swordsman_shocked".</summary>
    internal static Dictionary<string, Sprite> AllFaces() =>
        new[] { PortraitPath, HeroPath, Elda12, Hero12 }.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().ToDictionary(s => s.name);

    [MenuItem("Tools/OpenWorld/Build Story Faces")]
    static void BuildStoryFaces()
    {
        Slice(Elda12, EldaFaces12.Select((f, i) => ("Elda_" + f, new Rect(i % 6 * 500 + FaceCut.x, (i < 6 ? 500 : 0) + FaceCut.y, FaceCut.width, FaceCut.height))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);
        Slice(Hero12, HeroFaces12.Select((f, i) => ("Swordsman_" + f, new Rect(i % 6 * 448, i < 6 ? 448 : 0, 448, 448))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);
        Debug.Log("[Faces] The 12 faces of Elda and of the hero are cut.");
    }

    [MenuItem("Tools/OpenWorld/Build Hero Faces")]
    static void BuildHeroFaces()
    {
        File.Copy(HeroSource, HeroPath, true);
        Slice(HeroPath, HeroFaces.Select((f, i) => ("Swordsman_" + f, new Rect(i % 4 * 400, i < 4 ? 400 : 0, 400, 400))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true, maxSize: 2048);
        Debug.Log("[Faces] Hero faces installed.");
    }

    /// <summary>Puts the faces from the list above on the lines of a conversation.</summary>
    public static void SetPortraits(DialogueData data, string name)
    {
        string[] faces = Faces[name];
        if (faces.Length != data.lines.Length) { Debug.LogError($"{name} has {data.lines.Length} lines but {faces.Length} faces in EldaArtBuilder.Faces."); return; }
        var sprites = AllFaces();
        for (int i = 0; i < faces.Length; i++)
        {
            string face = (data.lines[i].speaker == "You" ? "Swordsman_" : "Elda_") + faces[i];
            if (sprites.TryGetValue(face, out var sprite)) data.lines[i].portrait = sprite;
            else Debug.LogWarning($"{name}: no picture {face} yet. Run Build Elda Art.");
        }
        EditorUtility.SetDirty(data);
    }

    internal static void Slice(string path, List<(string name, Rect rect)> frames, SpriteAlignment alignment, Vector2 pivot, bool smooth = false, int ppu = 32, int maxSize = 4096)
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
                name = f.name, rect = f.rect, alignment = alignment, pivot = pivot,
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
