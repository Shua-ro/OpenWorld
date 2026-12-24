using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The first boss: slices its art, makes the GiantSlime prefab and puts the fight in the dungeon's boss room.
/// DungeonBuilder calls this; there is no menu item of its own.
/// The boss's sheet (Art/Enemy/Boss/OldGulper.png) is 6x6 frames of 144x120: the first 18 with the sword inside, then the same without.
/// Numbers changed by hand on the prefab are lost when the dungeon is built again: change the defaults in GiantSlime instead.
/// </summary>
public static class BossBuilder
{
    const string Art = "Assets/_Project/Art/Enemy/Boss/";
    const string PrefabPath = "Assets/_Project/Prefabs/Enemy/GiantSlime.prefab";
    const string Items = "Assets/_Project/Prefabs/Items/";
    const int Poses = 18;
    const float Life = 1400f;

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f);

    /// <summary>floor = the room, in world units; door = the middle of the doorway's upper edge, width = its tiles.</summary>
    internal static void Place(Transform parent, Rect floor, Vector2 door, float width)
    {
        GiantSlime prefab = BuildPrefab();

        var go = new GameObject("Boss room");
        go.transform.SetParent(parent, false);
        var room = go.AddComponent<BossRoom>();
        room.bossPrefab = prefab;
        room.floor = floor;
        room.bossSpot = new Vector2(floor.center.x, floor.yMin + 5.4f);
        room.firstLoot = new[] { Load(Items + "Weapons/sword_lvl3.prefab"), Load(Items + "HealthPotion.prefab") };

        var slime = new GameObject("Slime door");
        slime.transform.SetParent(go.transform, false);
        slime.transform.position = door + Vector2.down * 0.7f;
        room.doorFrames = Strip("door", 5, 72, 44, Bottom);
        room.door = slime.AddComponent<SpriteRenderer>();
        room.door.sprite = room.doorFrames.Last();
        room.door.sortingLayerName = "Players";
        // The picture is made for 2 tiles: a wider doorway gets it side by side.
        room.door.drawMode = SpriteDrawMode.Tiled;
        room.door.size = new Vector2(room.door.sprite.bounds.size.x * Mathf.Round(width / 2f), room.door.sprite.bounds.size.y);
        room.door.enabled = false;
        var block = slime.AddComponent<BoxCollider2D>();
        block.size = new Vector2(width, 0.9f);
        block.offset = new Vector2(0f, 0.25f);
        block.enabled = false;
        room.doorBlock = block;
    }

    static GiantSlime BuildPrefab()
    {
        const int w = 144, h = 120;
        var frames = Enumerable.Range(0, Poses * 2).Select(i => ("OldGulper_" + i.ToString("00"), new Rect(i % 6 * w, (5 - i / 6) * h, w, h))).ToList();
        Sprite[] body = Slice("OldGulper", frames, new Vector2(0.5f, 8f / h)); // its feet are 8 pixels up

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

        root.AddComponent<Health>().maxHealth = Life;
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
        slime.jumpRing = Strip("ring_jump", 12, 148, 98, Middle);
        slime.spitRing = Strip("ring_spit", 8, 60, 40, Middle);
        slime.lane = Strip("lane", 1, 48, 56, Middle)[0];
        slime.laneFull = Strip("lane_full", 1, 48, 56, Middle)[0];
        slime.bigShadow = Strip("shadow_big", 1, 116, 30, Middle)[0];
        slime.smallShadow = Strip("shadow_small", 1, 64, 30, Middle)[0];
        slime.blob = Strip("blob", 1, 17, 17, Middle)[0];
        slime.unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        slime.smallSlime = Load("Assets/_Project/Prefabs/Enemy/slime.prefab");

        var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return saved.GetComponent<GiantSlime>();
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

    static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) Debug.LogError("[Boss] Not found: " + path);
        return prefab;
    }
}
