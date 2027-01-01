using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The necromancer of the E Rank dungeon (card 72): slices his art, makes his prefab and puts the fight into the boss room. RankDungeonBuilder calls this.
/// His sheet (Art/Enemy/Boss/Necromancer.png) is 8x2 pictures of 128x128, facing left; BoneHands.png is 5 of 56x56. Made in Tools/Redesign/Necromancer.
/// Numbers changed by hand on the prefab are lost when the dungeon is built again: change the defaults in Necromancer. Life and loot are in necromancer.asset, which stays.
/// </summary>
public static class NecromancerBuilder
{
    const string Art = "Assets/_Project/Art/Enemy/", Prefabs = "Assets/_Project/Prefabs/Enemy/", Vfx = "Assets/_Project/Art/VFX/";
    const int Cell = 128, FeetUp = 12;

    /// <summary>floor = the room, in world units; doorway = the way into it, below.</summary>
    internal static BossRoom Place(Transform parent, Rect floor, RectInt doorway, SpriteRenderer door)
    {
        BossRoom room = BossBuilder.Room(parent, floor, new Vector2(doorway.center.x, floor.yMin), doorway.width);
        room.bossName = "Necromancer";
        room.bossPrefab = Prefab();
        room.bossSpot = new Vector2(floor.center.x, floor.yMin + 6.5f);
        room.beatenFlag = "Boss_Necromancer";
        room.foundFlag = ""; // no quest asks for his door
        (room.gift, room.laterGift) = (Ring(), 15f);
        room.firstLoot = new[] { Load<GameObject>("Assets/_Project/Resources/Items/HealthPotion.prefab") };
        room.deathSendsHome = true; // the user, 2026-12-31: no save point here
        room.lore = new string[0]; // only shown for a try again
        room.door = door;
        room.doorOpen = DungeonBuilder.Picture("boss_door_open");
        room.doorShut = DungeonBuilder.Picture("boss_door_closed");
        room.doorOpening = Enumerable.Range(1, 4).Select(i => DungeonBuilder.Picture("boss_door_opening_" + i)).ToArray();
        return room;
    }

    static Necromancer Prefab()
    {
        var like = Load<GameObject>(Prefabs + "skeleton_giant.prefab");
        var its = like.GetComponent<SpriteRenderer>();
        var root = new GameObject("Necromancer") { tag = "Enemy", layer = LayerMask.NameToLayer("Enemy") };
        var picture = root.AddComponent<SpriteRenderer>();
        (picture.sharedMaterial, picture.sortingLayerID, picture.sortingOrder) = (its.sharedMaterial, its.sortingLayerID, its.sortingOrder);
        var group = root.AddComponent<SortingGroup>();
        (group.sortingLayerID, group.sortingOrder) = (like.GetComponent<SortingGroup>().sortingLayerID, like.GetComponent<SortingGroup>().sortingOrder);

        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var solid = root.AddComponent<CapsuleCollider2D>();
        solid.size = new Vector2(1.35f, 2.25f);
        solid.offset = new Vector2(0f, 1.125f);

        root.AddComponent<Health>();
        root.AddComponent<Enemy>().data = Data();
        var hit = root.AddComponent<HitFeedback>(); // colour only
        hit.pushDistance = hit.hopHeight = 0f;
        hit.pauseWhileHit = new Behaviour[0];

        var he = root.AddComponent<Necromancer>();
        he.body = picture;
        he.solid = solid;
        he.frames = Cut("Boss/Necromancer", 8, 2, Cell, new Vector2(0.5f, FeetUp / (float)Cell), 32);
        he.hands = Cut("Boss/BoneHands", 5, 1, 56, new Vector2(0.5f, 0.25f), 32);
        he.fire = Sprites("Skeleton/Skeleton_Burst"); // the mage's
        he.warrior = Load<GameObject>(Prefabs + "skeleton_warrior.prefab");
        he.archer = Load<GameObject>(Prefabs + "skeleton_archer.prefab");
        he.giant = like;
        he.danger = Load<Material>(Vfx + "DangerZone.mat");
        he.glow = Load<Material>(Vfx + "SpriteGlow.mat");
        he.unlit = Load<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        picture.sprite = he.frames[0];

        var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "necromancer.prefab");
        Object.DestroyImmediate(root);
        return saved.GetComponent<Necromancer>();
    }

    /// <summary>The Amethyst Ring, only his. Its lines: LootRules.RingLines.</summary>
    static GameObject Ring()
    {
        const string path = "Assets/_Project/Resources/Items/Rings/AmethystRing.prefab", art = "Assets/_Project/Art/Items/Rings/AmethystRing.png";
        var had = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (had != null) return had;
        EldaArtBuilder.Slice(art, new List<(string, Rect)> { ("AmethystRing", new Rect(0, 0, 32, 32)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: 56);
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources/Items/Rings")) AssetDatabase.CreateFolder("Assets/_Project/Resources/Items", "Rings");
        var ring = PrefabUtility.LoadPrefabContents("Assets/_Project/Resources/Items/Armour/WornLeatherCap.prefab");
        ring.name = "AmethystRing";
        Item item = ring.GetComponent<ItemPickup>().item;
        (item.itemName, item.displayName, item.itemType, item.equipSlot, item.grade, item.lessDamage) = ("AmethystRing", "Amethyst Ring", "Ring", EquipSlot.Ring, Grade.E, 0f);
        item.icon = ring.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAllAssetsAtPath(art).OfType<Sprite>().First();
        var saved = PrefabUtility.SaveAsPrefabAsset(ring, path);
        PrefabUtility.UnloadPrefabContents(ring);
        return saved;
    }

    static EnemyData Data()
    {
        const string path = Prefabs + "necromancer.asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (data != null) return data;
        data = ScriptableObject.CreateInstance<EnemyData>();
        data.notes = "18000: about 15 seconds of steady hits at level 10, half as long as Old Gulper. The skeletons he raises are frail and give no EXP and no loot. EXP: his rank (ExpRules).";
        (data.life, data.isBoss, data.level, data.rank) = (18000f, true, 10, Grade.E);
        (data.touchElement, data.resists, data.weakTo) = (Element.Physical, Element.Fire, Element.Ice); // his Grave Fire is set in Necromancer
        data.loot.items = new[] { Drop("ManaStoneFGrade", 100f, 2), Drop("ManaStoneEGrade", 100f, 1), Drop("SupportHeavy", 10f, 1) };
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static LootTable.Drop Drop(string item, float chance, int count) => new() { item = item, chance = chance, count = count };

    static Sprite[] Cut(string file, int columns, int rows, int size, Vector2 pivot, int ppu)
    {
        string name = file.Substring(file.LastIndexOf('/') + 1);
        List<(string, Rect)> frames = Enumerable.Range(0, columns * rows)
            .Select(i => (name + "_" + i.ToString("00"), new Rect(i % columns * size, (rows - 1 - i / columns) * size, size, size))).ToList();
        EldaArtBuilder.Slice(Art + file + ".png", frames, SpriteAlignment.Custom, pivot, ppu: ppu);
        Sprite[] sprites = Sprites(file);
        if (sprites.Length != frames.Count) Debug.LogError($"[Necromancer] {file}: {sprites.Length} sprites instead of {frames.Count}.");
        return sprites;
    }

    static Sprite[] Sprites(string file) => AssetDatabase.LoadAllAssetsAtPath(Art + file + ".png").OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Debug.LogError("[Necromancer] Not found: " + path);
        return asset;
    }
}
