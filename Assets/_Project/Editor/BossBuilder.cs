using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The first boss: slices its art, makes the GiantSlime prefab and puts the fight in the dungeon's boss room.
/// DungeonBuilder calls this; there is no menu item of its own.
/// The boss's sheet (Art/Enemy/Boss/OldGulper.png) is 6x6 frames of 192x144, all facing right: the first 18 with the sword in the lip, then the same without.
/// Numbers changed by hand on the prefab are lost when the dungeon is built again: change the defaults in GiantSlime instead. His life and loot are in GiantSlime.asset beside it, which stays.
/// </summary>
public static class BossBuilder
{
    const string Art = "Assets/_Project/Art/Enemy/Boss/";
    const string PrefabPath = "Assets/_Project/Prefabs/Enemy/GiantSlime.prefab";
    const string SmallSlimePath = "Assets/_Project/Prefabs/Enemy/slime_gulper.prefab";
    const string Items = "Assets/_Project/Resources/Items/";
    const int Poses = 18;

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f);

    /// <summary>floor = the room, in world units; door = the middle of the doorway's upper edge, width = its tiles.
    /// The caller gives the room the pictures of its door.</summary>
    internal static BossRoom Place(Transform parent, Rect floor, Vector2 door, float width)
    {
        GiantSlime prefab = BuildPrefab();
        BossRoom room = Room(parent, floor, door, width);
        room.bossPrefab = prefab;
        room.bossSpot = new Vector2(floor.center.x, floor.yMin + 5.4f);
        room.firstLoot = new[] { Load(Items + "Weapons/sword_lvl3.prefab"), Load(Items + "HealthPotion.prefab"), Load(Items + "Tomes/TomeChargedSlash.prefab") };
        return room;
    }

    /// <summary>A boss room without its boss, rewards and door pictures, for every boss.</summary>
    internal static BossRoom Room(Transform parent, Rect floor, Vector2 door, float width)
    {
        var go = new GameObject("Boss room");
        go.transform.SetParent(parent, false);
        var room = go.AddComponent<BossRoom>();
        room.floor = floor;

        var shut = new GameObject("Door block");
        shut.transform.SetParent(go.transform, false);
        shut.transform.position = door + Vector2.down * 0.7f;
        var block = shut.AddComponent<BoxCollider2D>();
        block.size = new Vector2(width, 0.9f);
        block.offset = new Vector2(0f, 0.25f);
        block.enabled = false;
        room.doorBlock = block;
        return room;
    }

    static GiantSlime BuildPrefab()
    {
        const int w = 192, h = 144;
        var frames = Enumerable.Range(0, Poses * 2).Select(i => ("OldGulper_" + i.ToString("00"), new Rect(i % 6 * w, (5 - i / 6) * h, w, h))).ToList();
        Sprite[] body = Slice("OldGulper", frames, new Vector2(0.5f, 10f / h)); // its feet are 10 pixels up

        var root = new GameObject("GiantSlime") { tag = "Enemy", layer = LayerMask.NameToLayer("Enemy") };
        root.AddComponent<SortingGroup>().sortingLayerName = "Players";
        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var solid = root.AddComponent<CapsuleCollider2D>();
        solid.direction = CapsuleDirection2D.Horizontal;
        solid.size = new Vector2(3f, 1.5f);
        solid.offset = new Vector2(0f, 0.75f);

        var picture = new GameObject("Body").AddComponent<SpriteRenderer>();
        picture.transform.SetParent(root.transform, false);
        picture.sprite = body[4]; // asleep
        picture.sortingLayerName = "Players";

        root.AddComponent<Health>();
        root.AddComponent<Enemy>().data = Data(PrefabPath); // his life and loot
        var hit = root.AddComponent<HitFeedback>(); // colour only: a boss isn't pushed around
        hit.flashColor = new Color(1f, 0.6f, 0.65f);
        hit.flashTime = 0.08f;
        hit.pushDistance = hit.hopHeight = 0f;
        hit.pauseWhileHit = new Behaviour[0];

        var slime = root.AddComponent<GiantSlime>();
        slime.body = picture;
        slime.solid = solid;
        slime.withSword = body.Take(Poses).ToArray();
        slime.withoutSword = body.Skip(Poses).ToArray();
        slime.bigShadow = Strip("shadow_big", 1, 116, 30, Middle)[0];
        slime.blob = Strip("blob", 4, 27, 27, Middle);
        slime.geyser = Strip("geyser", 6, 76, 133, new Vector2(0.5f, 12f / 133f)); // the middle of the puddle, both
        slime.acidSplash = Strip("acid_splash", 6, 76, 43, new Vector2(0.5f, 14f / 43f));
        slime.unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        slime.glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/SpriteGlow.mat");
        slime.danger = Danger();
        slime.smallSlime = SmallSlime();

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return saved.GetComponent<GiantSlime>();
    }

    // Colours changed by hand on the material stay.
    static Material Danger()
    {
        const string path = "Assets/_Project/Art/VFX/DangerZone.mat";
        var look = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (look != null) return look;
        look = new Material(Shader.Find("OpenWorld/DangerZone"));
        AssetDatabase.CreateAsset(look, path);
        return look;
    }

    // The usual slime in his colours. A prefab of its own, because HitFeedback remembers the colour it is made with.
    static GameObject SmallSlime()
    {
        var small = (GameObject)PrefabUtility.InstantiatePrefab(Load("Assets/_Project/Prefabs/Enemy/slime.prefab"));
        foreach (var r in small.GetComponentsInChildren<SpriteRenderer>(true))
            if (r.name != "Shadow") r.color = new Color(0.75f, 0.78f, 0.52f); // bright blue turns to dark teal
        small.GetComponent<Enemy>().data = Data(SmallSlimePath);
        var saved = PrefabUtility.SaveAsPrefabAsset(small, SmallSlimePath);
        Object.DestroyImmediate(small);
        return saved;
    }

    // Frames side by side.
    static Sprite[] Strip(string name, int count, int w, int h, Vector2 pivot) =>
        Slice(name, Enumerable.Range(0, count).Select(i => (name + "_" + i.ToString("00"), new Rect(i * w, 0, w, h))).ToList(), pivot);

    static Sprite[] Slice(string name, List<(string name, Rect rect)> frames, Vector2 pivot)
    {
        string path = Art + name + ".png";
        EldaArtBuilder.Slice(path, frames, SpriteAlignment.Custom, pivot);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
        if (sprites.Length != frames.Count) Debug.LogError($"[Boss] {path}: {sprites.Length} sprites instead of {frames.Count}.");
        return sprites;
    }

    // The data file beside a prefab.
    static EnemyData Data(string prefabPath)
    {
        string path = prefabPath.Replace(".prefab", ".asset");
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (data == null) Debug.LogError("[Boss] Not found: " + path);
        return data;
    }

    static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) Debug.LogError("[Boss] Not found: " + path);
        return prefab;
    }
}
