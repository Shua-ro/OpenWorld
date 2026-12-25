using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Cuts pictures for items and skills. The items themselves are the prefabs in Resources/Items: copy one to make a new one.</summary>
public static class ItemPictures
{
    const int Size = 48; // 48 pixels to a tile, the same as the hero

    /// <summary>Select pictures first. Frames side by side, each as wide as it is high, so a plain square picture is one frame.</summary>
    [MenuItem("Tools/OpenWorld/Cut Selected Item Pictures")]
    static void CutSelected()
    {
        foreach (var picture in Selection.GetFiltered<Texture2D>(SelectionMode.Assets))
        {
            string path = AssetDatabase.GetAssetPath(picture);
            Debug.Log($"[Items] {path}: {Cut(path, picture.height, picture.height).Length} frame(s).", picture);
        }
    }

    /// <summary>The flying pictures of the tomes. Width and height of one frame as in Tools/Redesign/Tomes/cut.py.</summary>
    [MenuItem("Tools/OpenWorld/Cut Skill Effects")]
    static void CutEffects()
    {
        foreach (var (name, w, h) in new[] { ("Slash", 64, 62), ("Wave", 46, 90), ("Whirl", 56, 58), ("Spark", 52, 68) })
        {
            string sheet = "Assets/_Project/Resources/SkillFx/" + name + ".png";
            AssetDatabase.ImportAsset(sheet);
            EldaArtBuilder.Slice(sheet, Frames(sheet, name + "_", w, h), SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        }
    }

    static List<(string, Rect)> Frames(string path, string prefix, int w, int h) =>
        Enumerable.Range(0, AssetDatabase.LoadAssetAtPath<Texture2D>(path).width / w).Select(i => (prefix + i.ToString("00"), new Rect(i * w, 0, w, h))).ToList();

    static Sprite[] Cut(string path, int w, int h)
    {
        EldaArtBuilder.Slice(path, Frames(path, System.IO.Path.GetFileNameWithoutExtension(path) + "_", w, h), SpriteAlignment.Custom, new Vector2(0.5f, 0.5f), ppu: Size);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
    }
}
