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
/// calm, worried, happy on top, then sad, surprised (sad is not used in a conversation yet).
/// Swordsman_Portraits.png has the same layout: serious, shocked, confused on top, then determined, happy.
/// Safe to run again: sprite names and IDs stay the same.
/// </summary>
public static class EldaArtBuilder
{
    const string Art = "Assets/_Project/Art/Npc/Elda/";
    const string SheetPath = Art + "Elda.png";
    const string PortraitPath = Art + "Elda_Portraits.png";
    const string HeroPath = "Assets/_Project/Art/Character/Portraits/Swordsman_Portraits.png";
    const string PrefabPath = "Assets/_Project/Prefabs/Npc.prefab";
    const string Dialogue = "Assets/_Project/Dialogue/";

    [MenuItem("Tools/OpenWorld/Build Elda Art")]
    static void Build()
    {
        foreach (var path in new[] { SheetPath, PortraitPath, HeroPath, PrefabPath })
            if (!File.Exists(path)) { Debug.LogError("Build Elda Art: missing " + path); return; }

        // ---- the sheet: rows from the top are front, side, back
        var rows = new[] { "front", "side", "back" };
        var frames = new List<(string, Rect)>();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                frames.Add(($"Elda_{rows[row]}_{col}", new Rect(col * 48, (2 - row) * 48, 48, 48)));
        Slice(SheetPath, frames, SpriteAlignment.Custom, new Vector2(0.5f, 17.5f / 48), ppu: 48);
        SlicePortraits(PortraitPath, "Elda_", "calm", "worried", "happy", "sad", "surprised");
        SlicePortraits(HeroPath, "Swordsman_", "serious", "shocked", "confused", "determined", "happy");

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
        Debug.Log("Elda art built: 9 frames and 10 portraits, Npc prefab and dialogue portraits updated.");
    }

    static void SlicePortraits(string path, string prefix, params string[] moods) =>
        Slice(path, moods.Select((m, i) => (prefix + m, new Rect(i % 3 * 768, i < 3 ? 768 : 0, 768, 768))).ToList(),
              SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true);

    /// <summary>Gives Elda's lines her face for that conversation, and lines by "You" the Swordsman's.</summary>
    public static void SetPortraits(DialogueData data, string name)
    {
        string mood = name == "Elda_Arrival" || name == "Elda_Hurry" ? "worried"
                    : name == "Elda_AfterFight" ? "happy" : "calm";
        var faces = new[] { PortraitPath, HeroPath }.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().ToDictionary(s => s.name);
        if (!faces.ContainsKey("Elda_" + mood)) return; // art not built yet

        for (int i = 0; i < data.lines.Length; i++)
        {
            if (data.lines[i].speaker == "You")
            {
                // Waking up in another world is a shock; his other thoughts are puzzled.
                string hero = name == "Elda_Arrival" && i == 1 ? "Swordsman_shocked" : "Swordsman_confused";
                if (faces.ContainsKey(hero)) data.lines[i].portrait = faces[hero];
                continue;
            }
            // "Wait... it worked?" is surprise; the worry starts after it.
            bool surprised = name == "Elda_Arrival" && i == 0 && faces.ContainsKey("Elda_surprised");
            data.lines[i].portrait = faces[surprised ? "Elda_surprised" : "Elda_" + mood];
        }
        EditorUtility.SetDirty(data);
    }

    internal static void Slice(string path, List<(string name, Rect rect)> frames, SpriteAlignment alignment, Vector2 pivot, bool smooth = false, int ppu = 32)
    {
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = ppu;
        ti.maxTextureSize = 4096; // the portrait sheet is wider than the default 2048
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
