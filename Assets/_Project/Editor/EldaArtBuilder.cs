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
/// Elda.png is 3x3 frames of 48x48 at 48 pixels per unit, so she is as tall as the player.
/// Elda_Portraits.png is 3x2 pictures of 768x768, waist up:
/// calm, worried, happy on top, then sad, surprised (sad is not used yet, and a guilty one is still missing).
/// The hero's faces are the user's original pictures, 8 cells of 400x400 (HeroFaces below), copied as they are from
/// Tools/Redesign/Swordsman_Game/Portraits_Original.png (Build Hero Faces does only these): replace that file and run this again to swap them.
/// Which face each line of a conversation gets is in Faces below.
/// Safe to run again: sprite names and IDs stay the same.
/// </summary>
public static class EldaArtBuilder
{
    const string Art = "Assets/_Project/Art/Npc/Elda/";
    const string SheetPath = Art + "Elda.png";
    const string PortraitPath = Art + "Elda_Portraits.png";
    const string HeroSource = "Tools/Redesign/Swordsman_Game/Portraits_Original.png";
    const string HeroPath = "Assets/_Project/Art/Character/Portraits/Swordsman_Faces.png";
    // In the sheet's order: four on top, four below.
    static readonly string[] HeroFaces = { "serious", "shocked", "confused", "awkward_laugh", "frozen_smile", "resolute", "soft_smile", "afraid" };
    const string PrefabPath = "Assets/_Project/Prefabs/Npc.prefab";
    const string Dialogue = "Assets/_Project/Dialogue/";

    // One face per line, in order: the Swordsman's for lines by "You", otherwise Elda's.
    static readonly Dictionary<string, string[]> Faces = new Dictionary<string, string[]>
    {
        ["Elda_Arrival"] = new[] { "surprised", "shocked", "confused", "worried", "confused", "worried" },
        ["Elda_Hurry"] = new[] { "worried" },
        ["Elda_EquipTip"] = new[] { "calm", "calm" },
        ["Elda_AfterFight"] = new[]
        {
            "surprised", "serious", "calm", "awkward_laugh", "frozen_smile", "worried", "resolute", "happy",
            "calm", "calm", "calm", "serious", "worried" /* guilty, once she has that picture */, "calm", "serious", "calm",
        },
        ["Elda_Idle"] = new[] { "calm" },
    };

    [MenuItem("Tools/OpenWorld/Build Elda Art")]
    static void Build()
    {
        foreach (var path in new[] { SheetPath, PortraitPath, HeroSource, PrefabPath })
            if (!File.Exists(path)) { Debug.LogError("Build Elda Art: missing " + path); return; }

        // ---- the sheet: rows from the top are front, side, back
        var rows = new[] { "front", "side", "back" };
        var frames = new List<(string, Rect)>();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                frames.Add(($"Elda_{rows[row]}_{col}", new Rect(col * 48, (2 - row) * 48, 48, 48)));
        Slice(SheetPath, frames, SpriteAlignment.Custom, new Vector2(0.5f, 17.5f / 48), ppu: 48);
        SlicePortraits(PortraitPath, "Elda_", "calm", "worried", "happy", "sad", "surprised");
        BuildHeroFaces();

        // ---- the prefab
        var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
        Sprite[] Row(string name) => Enumerable.Range(0, 3).Select(i => sprites[$"Elda_{name}_{i}"]).ToArray();
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var body = root.GetComponent<SpriteRenderer>();
        body.sprite = sprites["Elda_front_0"];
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
        Debug.Log("Elda art built: 9 frames and 13 portraits, Npc prefab and dialogue portraits updated.");
    }

    [MenuItem("Tools/OpenWorld/Build Hero Faces")]
    static void BuildHeroFaces()
    {
        File.Copy(HeroSource, HeroPath, true);
        Slice(HeroPath, HeroFaces.Select((f, i) => ("Swordsman_" + f, new Rect(i % 4 * 400, i < 4 ? 400 : 0, 400, 400))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true, maxSize: 2048);
        Debug.Log("[Faces] Hero faces installed.");
    }

    static void SlicePortraits(string path, string prefix, params string[] moods) =>
        Slice(path, moods.Select((m, i) => (prefix + m, new Rect(i % 3 * 768, i < 3 ? 768 : 0, 768, 768))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);

    /// <summary>Puts the faces from the list above on the lines of a conversation.</summary>
    public static void SetPortraits(DialogueData data, string name)
    {
        string[] faces = Faces[name];
        if (faces.Length != data.lines.Length) { Debug.LogError($"{name} has {data.lines.Length} lines but {faces.Length} faces in EldaArtBuilder.Faces."); return; }
        var sprites = new[] { PortraitPath, HeroPath }
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().ToDictionary(s => s.name);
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
