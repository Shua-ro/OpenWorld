using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Build Hero Outfits: imports the sheets of what he can wear and writes Resources/HeroOutfits.asset (HeroOutfits).
/// Another outfit: copies of the sheets in <see cref="Sheets"/>, drawn over, and one line in <see cref="Outfits"/>. Safe to run again.
/// </summary>
public static class HeroOutfitBuilder
{
    const string Folder = "Assets/_Project/Art/Character/Hero/", Asset = "Assets/_Project/Resources/HeroOutfits.asset";

    /// <summary>His plain sheets that can be seen once he has other clothes. The first word is the file's name in an outfit's folder.</summary>
    public static readonly (string name, string plain)[] Sheets =
    {
        ("Body", Folder + "Body.png"),
        ("Drink", "Assets/_Project/Art/Character/Swordsman_Drink_Right.png"),
    };

    // Name, since which flag, where its sheets are drawn. For the boots: version B, C is the one with a shaft (Preview.png there).
    static readonly (string name, string flag, string source)[] Outfits =
    {
        ("Boots", BootsScene.BootsOn, "Tools/Redesign/Hero_Boots/B/"),
        ("Armour", ArmourPromiseScene.Dressed, "Tools/Redesign/Hero_Cape/armour/"), // Elda's, with the cape
    };

    [MenuItem("Tools/OpenWorld/Build Hero Outfits")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Hero] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var list = AssetDatabase.LoadAssetAtPath<HeroOutfits>(Asset);
        if (list == null) AssetDatabase.CreateAsset(list = ScriptableObject.CreateInstance<HeroOutfits>(), Asset);
        var plain = Sheets.Select(s => Cut(s.plain)).ToArray();
        list.plain = plain.SelectMany(s => s).ToArray();
        list.outfits = Outfits.Select(o => new HeroOutfits.Outfit
        {
            name = o.name,
            sinceFlag = o.flag,
            pictures = Sheets.SelectMany((s, i) => Import(o.source, $"{s.name}_{o.name}", plain[i])).ToArray(),
        }).ToArray();
        EditorUtility.SetDirty(list);
        HeroArtBuilder.PlaceInventoryPicture();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Hero] Outfits built: {list.plain.Length} pictures, {list.outfits.Length} outfits.");
    }

    /// <summary>The cells of a sheet, always in the same order.</summary>
    public static Sprite[] Cut(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, Comparer<string>.Create(EditorUtility.NaturalCompare)).ToArray();

    // Cut exactly like the plain sheet: Body_12 becomes Body_Boots_12 (HeldSword reads the number).
    static Sprite[] Import(string source, string sheet, Sprite[] plain)
    {
        string path = Folder + sheet + ".png";
        File.Copy(source + sheet + ".png", path, true);
        string Name(Sprite s) => sheet + s.name.Substring(s.name.LastIndexOf('_'));
        var first = plain[0];
        EldaArtBuilder.Slice(path, plain.Select(s => (Name(s), s.rect)).ToList(), SpriteAlignment.Custom,
                             first.pivot / first.rect.size, ppu: Mathf.RoundToInt(first.pixelsPerUnit));
        var cut = Cut(path).ToDictionary(s => s.name);
        return plain.Select(s => cut[Name(s)]).ToArray();
    }
}
