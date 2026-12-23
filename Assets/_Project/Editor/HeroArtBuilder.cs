using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Hero Art: imports the hero and sword sheets (96x96 cells, 17 columns,
/// rows Down, Left, Right, Up; idle 0-2, walk 3-8, swing 9-16) and puts them into the animations, the
/// Player, the weapon prefabs and the menu and inventory pictures. Safe to run again.
/// </summary>
public static class HeroArtBuilder
{
    const string Source = "Tools/Redesign/Swordsman_Game/";
    const string Folder = "Assets/_Project/Art/Character/Hero/";
    const string Clips = "Assets/_Project/Animations/Player/";
    const string Controller = "Assets/_Project/Art/Character/walk shadow/Player.controller";
    const string Weapons = "Assets/_Project/Prefabs/Items/Weapons/";
    const string Bootstrap = "Assets/_Project/Scenes/Bootstrap.unity";
    const string UI = "Assets/_Project/Scenes/UI.unity";
    const int Cell = 96, Columns = 17, Count = Columns * 4;

    static readonly string[] Sheets = { "Body", "Sword1", "Sword2", "Sword3", "GulpersTooth" };
    static readonly (string prefab, string sheet)[] Hands =
        { ("sword_lvl1", "Sword1"), ("sword_lvl2", "Sword2"), ("sword_lvl3", "Sword3"), ("GulpersTooth", "GulpersTooth") };
    static readonly string[] Directions = { "Down", "Left", "Right", "Up" }; // the sheet's rows

    /// <summary>All 68 cells of a sheet, in order.</summary>
    public static Sprite[] Frames(string sheet)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(Folder + sheet + ".png").OfType<Sprite>().ToDictionary(s => s.name);
        return Enumerable.Range(0, Count).Select(i => all.TryGetValue($"{sheet}_{i}", out var s) ? s : null).ToArray();
    }

    /// <summary>The hero standing, cut close: for the inventory.</summary>
    public static Sprite Picture() =>
        AssetDatabase.LoadAllAssetsAtPath(Folder + "Body.png").OfType<Sprite>().FirstOrDefault(s => s.name == "Body_picture");

    /// <summary>Stand, breathe, blink: 4 seconds at the title screen's 8 frames a second.</summary>
    public static Sprite[] MenuFrames()
    {
        var body = Frames("Body");
        return new[] { (0, 8), (1, 5), (0, 8), (1, 5), (0, 5), (2, 1) }
            .SelectMany(p => Enumerable.Repeat(body[p.Item1], p.Item2)).ToArray();
    }

    [MenuItem("Tools/OpenWorld/Build Hero Art")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Hero] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Import();
        Animate();
        foreach (var (prefab, sheet) in Hands) Arm(prefab, sheet);
        PlacePlayer();
        PlaceInventoryPicture();
        AssetDatabase.SaveAssets();
        Debug.Log("[Hero] Built.");
    }

    static void Import()
    {
        Directory.CreateDirectory(Folder);
        foreach (var sheet in Sheets)
        {
            File.Copy(Source + sheet + ".png", Folder + sheet + ".png", true);
            var rects = Enumerable.Range(0, Count)
                .Select(i => ($"{sheet}_{i}", new Rect(i % Columns * Cell, (3 - i / Columns) * Cell, Cell, Cell))).ToList();
            if (sheet == "Body") rects.Add(("Body_picture", new Rect(36, 3 * Cell + 20, 24, 40)));
            // The pivot puts his feet where the old 64x64 hero's were.
            EldaArtBuilder.Slice(Folder + sheet + ".png", rects, SpriteAlignment.Custom, new Vector2(0.5f, 0.427f), ppu: 48);
        }
    }

    static void Animate()
    {
        var body = Frames("Body");
        for (int row = 0; row < 4; row++)
        {
            int first = row * Columns;
            foreach (var suffix in new[] { "", "_No_Sword" }) // the same body: the sword is its own sprite
            {
                // Each last key only holds the pose until the loop's end.
                SetClip("Idle_" + Directions[row] + suffix, 100, new[] { (0f, 0), (1f, 1), (1.6f, 0), (2.6f, 1), (3.2f, 0), (3.7f, 2), (3.83f, 0), (3.99f, 0) }
                    .Select(k => (k.Item1, body[first + k.Item2])));
                SetClip("Player_Walk_" + Directions[row] + suffix, 100, Enumerable.Range(0, 6)
                    .Select(i => (i * 0.07f, body[first + 3 + i])).Append((0.41f, body[first + 8])));
            }

            // Swing: keep the key times, so its length and hitbox events stay as they were.
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips + "Sword_Swing_" + Directions[row] + ".anim");
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, Binding);
            if (keys.Length != 8) { Debug.LogError($"[Hero] {clip.name} has {keys.Length} frames, not 8."); continue; }
            for (int i = 0; i < 8; i++) keys[i].value = body[first + 9 + i];
            AnimationUtility.SetObjectReferenceCurve(clip, Binding, keys);
        }

        // The clips now carry the real walk speed (70 ms a frame).
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        foreach (var child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name.StartsWith("Player_Walk_")) { child.state.speed = 1f; EditorUtility.SetDirty(child.state); }
            // PlayerMovement ends the swing itself. The old exits blended into standing at once, so its second half never showed.
            if (child.state.name.StartsWith("Sword_Swing_"))
                foreach (var exit in child.state.transitions) child.state.RemoveTransition(exit);
        }
    }

    static EditorCurveBinding Binding => EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");

    static void SetClip(string name, float rate, IEnumerable<(float time, Sprite sprite)> frames)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips + name + ".anim");
        clip.frameRate = rate;
        AnimationUtility.SetObjectReferenceCurve(clip, Binding,
            frames.Select(f => new ObjectReferenceKeyframe { time = f.time, value = f.sprite }).ToArray());
        EditorUtility.SetDirty(clip);
    }

    static void Arm(string prefab, string sheet)
    {
        string path = Weapons + prefab + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        root.GetComponentInChildren<Weapon>(true).weapon.handSprites = Frames(sheet);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static Scene Open(string path, out bool opened)
    {
        var scene = SceneManager.GetSceneByPath(path);
        opened = !scene.isLoaded;
        return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
    }

    static T[] All<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    static void Close(Scene scene, bool opened)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
    }

    static void PlacePlayer()
    {
        var scene = Open(Bootstrap, out bool opened);
        var player = All<PlayerMovement>(scene).Single();
        var body = player.GetComponent<SpriteRenderer>();
        body.sprite = Frames("Body")[0];

        var held = player.GetComponentInChildren<HeldSword>(true);
        if (held == null)
        {
            var go = new GameObject("HeldSword", typeof(SpriteRenderer)) { layer = player.gameObject.layer };
            go.transform.SetParent(player.transform, false);
            held = go.AddComponent<HeldSword>();
        }
        held.body = body;
        held.defaultSprites = Frames("Sword2");
        var sword = held.GetComponent<SpriteRenderer>();
        sword.sharedMaterial = body.sharedMaterial;
        sword.sortingLayerID = body.sortingLayerID;
        sword.sortingOrder = body.sortingOrder + 1;
        sword.enabled = false;

        foreach (var menu in All<GameMenu>(scene))
        {
            menu.heroFrames = MenuFrames();
            menu.hero.rectTransform.sizeDelta = new Vector2(64f, 64f);
            menu.hero.rectTransform.anchoredPosition = menu.heroCell;
            EditorUtility.SetDirty(menu);
        }
        Close(scene, opened);
    }

    // Only the picture is changed: rebuilding the inventory would replace the whole window.
    static void PlaceInventoryPicture()
    {
        var scene = Open(UI, out bool opened);
        var images = All<Image>(scene).Where(i => i.name == "Portrait" && i.transform.parent.name == "EquipmentPanel").ToArray();
        if (images.Length == 0) Debug.LogError("[Hero] No inventory portrait found.");
        foreach (var image in images) FitPicture(image);
        Close(scene, opened);
    }

    /// <summary>Two interface units for each art pixel.</summary>
    public static void FitPicture(Image image)
    {
        image.sprite = Picture();
        image.enabled = image.sprite != null;
        var r = image.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(64f, -58f);
        r.sizeDelta = new Vector2(48f, 80f);
    }
}
