using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The skeletons of the E Rank dungeon (card 70): slices their sheets, makes the four prefabs and puts the packs into the dungeon.
/// RankDungeonBuilder calls this. The art comes from Tools/Redesign/Skeletons. A data file that exists already is left as it is.
/// </summary>
public static class SkeletonBuilder
{
    const string Art = "Assets/_Project/Art/Enemy/Skeleton/", Prefabs = "Assets/_Project/Prefabs/Enemy/";
    const float Waist = 21f; // pixels from the feet to the root, like the hero

    static GameObject warrior, archer, mage, giant;

    static void Build()
    {
        Sprite[] arrow = Cut("Skeleton_Arrow", 1, 1, 22, 7, new Vector2(0.5f, 0.5f), 32), fire = Cut("Skeleton_Burst", 5, 1, 56, 56, new Vector2(0.5f, 0.25f), 32);
        warrior = Make("Warrior", 96, 20f, new Vector2(0.75f, 0.9f), 300f, 15, 22f, 1.2f, 3f, 1.5f, 50f, f =>
            (f.way, f.reach, f.windUp, f.strike) = (SkeletonFight.Way.Swing, 1f, 0.45f, 0.35f));
        archer = Make("Archer", 96, 20f, new Vector2(0.75f, 0.9f), 200f, 22, 40f, 1.6f, 2f, 1.3f, 50f, f =>
            (f.way, f.reach, f.keepAway, f.windUp, f.strike, f.shot) = (SkeletonFight.Way.Arrow, 6.5f, 2.5f, 0.9f, 0.4f, arrow));
        mage = Make("Mage", 96, 20f, new Vector2(0.75f, 0.9f), 180f, 30, 60f, 2.2f, 2f, 1f, 60f, f =>
            (f.way, f.reach, f.keepAway, f.windUp, f.strike, f.shot, f.area) = (SkeletonFight.Way.Fire, 7f, 3f, 1.1f, 0.5f, fire, new Vector2(0.7f, 0.45f)));
        // Every ordinary enemy gives nothing in 20% of its kills (LootRules.Nothing), so its stone can't be certain.
        giant = Make("Giant", 144, 24f, new Vector2(1.35f, 1.125f), 900f, 60, 70f, 1.5f, 11f, 0.8f, 75f, f =>
            (f.way, f.reach, f.windUp, f.strike, f.area, f.stepTime) = (SkeletonFight.Way.Slam, 1.5f, 0.95f, 0.6f, new Vector2(1.1f, 0.75f), 0.22f));
    }

    static GameObject Make(string kind, int cell, float feet, Vector2 body, float life, int exp, float damage, float every, float push, float speed, float stone, System.Action<SkeletonFight> fight)
    {
        string path = Prefabs + "skeleton_" + kind.ToLowerInvariant();
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path + ".asset");
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            data.notes = "Touch Damage is its attack, Touch Every the pause after one (SkeletonFight).";
            (data.life, data.exp, data.touchDamage, data.touchEvery, data.knockback, data.walkSpeed) = (life, exp, damage, every, push, speed);
            data.level = 8;
            (data.bodySize, data.bodyMiddle) = kind switch // for the elite look
            {
                "Warrior" => (new Vector2(1.09f, 1.28f), -0.02f),
                "Archer" => (new Vector2(1f, 1.22f), -0.05f),
                "Mage" => (new Vector2(1.06f, 1.38f), 0.03f),
                _ => (new Vector2(1.72f, 2.47f), 0.58f),
            };
            if (kind == "Mage") (data.touchElement, data.resists, data.weakTo) = (Element.Fire, Element.Fire, Element.Ice);
            data.loot.stone = stone;
            AssetDatabase.CreateAsset(data, path + ".asset");
        }

        var like = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "slime.prefab");
        var go = new GameObject("Skeleton " + kind) { tag = like.tag, layer = like.layer }; // its name is what the death screen shows
        var picture = go.AddComponent<SpriteRenderer>();
        var its = like.GetComponent<SpriteRenderer>();
        (picture.sharedMaterial, picture.sortingLayerID, picture.sortingOrder) = (its.sharedMaterial, its.sortingLayerID, its.sortingOrder);
        var group = go.AddComponent<SortingGroup>();
        (group.sortingLayerID, group.sortingOrder) = (like.GetComponent<SortingGroup>().sortingLayerID, like.GetComponent<SortingGroup>().sortingOrder);

        var rb = go.AddComponent<Rigidbody2D>();
        EditorUtility.CopySerialized(like.GetComponent<Rigidbody2D>(), rb);
        var box = go.AddComponent<BoxCollider2D>();
        box.size = body;
        box.offset = new Vector2(0f, body.y / 2f - Waist / 32f);

        go.AddComponent<Health>();
        go.AddComponent<Enemy>().data = data;
        go.AddComponent<SortAtFeet>().feet = Waist / 32f;
        var way = go.AddComponent<SkeletonFight>();
        way.frames = Cut("Skeleton_" + kind, 8, 4, cell, cell, new Vector2(0.5f, (feet + Waist) / cell), 32);
        way.danger = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/DangerZone.mat");
        fight(way);
        picture.sprite = way.frames[0];
        var hit = go.AddComponent<HitFeedback>();
        hit.pauseWhileHit = new Behaviour[] { way };
        if (kind == "Giant") (hit.pushDistance, hit.hopHeight, hit.pauseWhileHit) = (0f, 0f, new Behaviour[0]); // too heavy: only the flash

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // The cells of a sheet from the top left, in reading order. The last row of a skeleton has only three.
    static Sprite[] Cut(string file, int columns, int rows, int w, int h, Vector2 pivot, int ppu)
    {
        var frames = Enumerable.Range(0, columns * rows).Where(i => rows < 4 || i < columns * 3 + 3)
            .Select(i => (file + "_" + i.ToString("00"), new Rect(i % columns * w, (rows - 1 - i / columns) * h, w, h))).ToList();
        EldaArtBuilder.Slice(Art + file + ".png", frames, SpriteAlignment.Custom, pivot, ppu: ppu);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Art + file + ".png").OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
        if (sprites.Length != frames.Count) Debug.LogError($"[Skeletons] {file}: {sprites.Length} sprites instead of {frames.Count}.");
        return sprites;
    }

    /// <summary>Packs in every room but the entrance, the safe room and the boss room, some on the ways, all asleep while he is far away.</summary>
    internal static void Place(Transform parent, DungeonPlan plan)
    {
        Build();
        var all = new List<Enemy>();
        int turn = 0;
        GameObject Shooter() => turn++ % 2 == 0 ? archer : mage;

        foreach (var s in plan.spots.Where(s => s.kind == "side"))
        {
            bool big = turn % 6 == 5;
            Pack(s.area.center, big ? new[] { giant, warrior, warrior, Shooter() } : new[] { warrior, warrior, warrior, Shooter() });
        }
        int room = 0;
        foreach (var s in plan.spots.Where(s => s.kind == "room" && s.name is not ("Entrance" or "Safe" or "BOSS")))
        {
            RectInt r = s.area;
            bool big = room++ % 3 == 2;
            Pack(new Vector2(r.x + r.width * 0.28f, r.y + r.height * 0.6f), big ? new[] { giant, warrior, warrior, Shooter() } : new[] { warrior, warrior, warrior, Shooter() });
            Pack(new Vector2(r.x + r.width * 0.72f, r.y + r.height * 0.4f), new[] { warrior, warrior, Shooter() });
        }
        // Two warriors on every fourth of the longer ways.
        foreach (var s in plan.spots.Where(s => s.kind == "way" && !s.name.StartsWith("Entrance") && !s.name.StartsWith("Safe") && s.area.width * s.area.height >= 12)
            .GroupBy(s => s.name).Where((_, i) => i % 4 == 0).Select(g => g.OrderByDescending(s => s.area.width * s.area.height).First()))
            Pack(s.area.center, new[] { warrior, warrior });

        var asleep = new GameObject("FarAsleep").AddComponent<FarAsleep>();
        asleep.transform.SetParent(parent, false);
        asleep.monsters = all.ToArray();
        Debug.Log($"[Dungeon] {all.Count} skeletons: {string.Join(", ", all.GroupBy(e => e.name).Select(g => g.Count() + " " + g.Key))}; {all.Sum(e => e.data.exp)} EXP.");

        // In a tight spiral round the middle; a place too near a wall or a thing is passed over for the next one out.
        void Pack(Vector2 middle, GameObject[] kinds)
        {
            int put = 0;
            var here = new List<Vector2>();
            for (int i = 0; put < kinds.Length && i < 40; i++)
            {
                float angle = i * 2.39996f, radius = 0.62f * Mathf.Sqrt(i), margin = kinds[put] == giant ? 0.7f : 0.45f;
                var at = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (!OnFloor(at, margin) || here.Any(h => (h - at).magnitude < (put == 1 && kinds[0] == giant ? 1.1f : 0.75f)) || plan.taken.Any(t => (t + Vector2.up * 0.2f - at).magnitude < margin + 0.5f)) continue;
                var one = (GameObject)PrefabUtility.InstantiatePrefab(kinds[put++], parent);
                one.transform.position = at;
                here.Add(at);
                all.Add(one.GetComponent<Enemy>());
            }
            if (put < kinds.Length) Debug.LogWarning($"[Dungeon] The pack at {middle} got {put} of {kinds.Length} skeletons.");
        }

        bool OnFloor(Vector2 at, float margin) => Enumerable.Range(0, 4).All(i =>
            plan.IsFloor(Vector2Int.FloorToInt(at + new Vector2(i % 2 == 0 ? -margin : margin, i < 2 ? -margin : margin))));
    }
}
