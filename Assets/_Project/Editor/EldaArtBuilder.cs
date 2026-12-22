using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Build Elda Art
/// Slices Elda's sheet and portraits, puts them on the Npc prefab and on her dialogue lines.
/// Placeholder art: to replace it, save new PNGs over the old ones and run this again.
/// Elda.png is 3x3 frames of 32x32, Elda_Portraits.png is 3 faces of 256x256 (calm, worried, happy).
/// Safe to run again: sprite names and IDs stay the same.
/// </summary>
public static class EldaArtBuilder
{
    const string Art = "Assets/_Project/Art/Npc/Elda/";
    const string SheetPath = Art + "Elda.png";
    const string PortraitPath = Art + "Elda_Portraits.png";
    const string PrefabPath = "Assets/_Project/Prefabs/Npc.prefab";
    const string Dialogue = "Assets/_Project/Dialogue/";

    [MenuItem("Tools/OpenWorld/Build Elda Art")]
    static void Build()
    {
        foreach (var path in new[] { SheetPath, PortraitPath, PrefabPath })
            if (!File.Exists(path)) { Debug.LogError("Build Elda Art: missing " + path); return; }

        // ---- the sheet: rows from the top are front, side, back
        var rows = new[] { "front", "side", "back" };
        var frames = new List<(string, Rect)>();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                frames.Add(($"Elda_{rows[row]}_{col}", new Rect(col * 32, (2 - row) * 32, 32, 32)));
        Slice(SheetPath, frames, SpriteAlignment.Custom, new Vector2(0.5f, 0.34375f));
        var moods = new[] { "calm", "worried", "happy" };
        Slice(PortraitPath, moods.Select((m, i) => ("Elda_" + m, new Rect(i * 256, 0, 256, 256))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);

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
        foreach (var name in new[] { "Elda_Arrival", "Elda_Hurry", "Elda_AfterFight", "Elda_EquipTip", "Elda_Idle" })
        {
            var d = AssetDatabase.LoadAssetAtPath<DialogueData>(Dialogue + name + ".asset");
            if (d == null) { Debug.LogError("Build Elda Art: missing " + Dialogue + name + ".asset"); continue; }
            SetPortraits(d, name);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Elda art built: 9 frames and 3 portraits, Npc prefab and dialogue portraits updated.");
    }

    /// <summary>Gives every line not spoken by "You" Elda's face for that conversation.</summary>
    public static void SetPortraits(DialogueData data, string name)
    {
        string mood = name == "Elda_Arrival" || name == "Elda_Hurry" ? "worried"
                    : name == "Elda_AfterFight" ? "happy" : "calm";
        var face = AssetDatabase.LoadAllAssetsAtPath(PortraitPath).OfType<Sprite>().FirstOrDefault(s => s.name == "Elda_" + mood);
        if (face == null) return; // art not built yet

        foreach (var line in data.lines)
            if (line.speaker != "You") line.portrait = face;
        EditorUtility.SetDirty(data);
    }

    static void Slice(string path, List<(string name, Rect rect)> frames, SpriteAlignment alignment, Vector2 pivot, bool smooth = false)
    {
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 32;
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
