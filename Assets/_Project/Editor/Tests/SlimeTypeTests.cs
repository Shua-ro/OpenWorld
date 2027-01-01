using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>The special slimes of card 79: their prefabs and where they stand.</summary>
public class SlimeTypeTests
{
    static readonly string[] Kinds = { "slime_spitter", "slime_dasher", "slime_splitter", "slime_sticky", "slime_split_small" };
    static readonly string[] Tails = { "", "_green", "_red" };

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemy/{name}.prefab");

    [Test]
    public void EveryPrefabIsWhole([ValueSource(nameof(Kinds))] string kind)
    {
        foreach (string tail in Tails)
        {
            string name = kind + tail;
            var prefab = Load(name);
            Assert.NotNull(prefab, name);
            var enemy = prefab.GetComponent<Enemy>();
            Assert.AreEqual(kind, enemy.data.name, name);
            Assert.AreEqual(kind == "slime_split_small", enemy.data.dropsNothing, name);
            Assert.IsNull(prefab.GetComponent<EnemyWalk>(), name);
            Assert.IsFalse(prefab.GetComponent<Animator>().enabled, name);

            var farm = Load("slime_farm" + tail).GetComponent<Enemy>();
            Assert.AreEqual(farm.TouchElement, enemy.TouchElement, name);
            foreach (var element in new[] { Element.Fire, Element.Ice, Element.Wind, Element.Lightning })
                Assert.AreEqual(farm.Takes(element), enemy.Takes(element), 0.001f, name + " " + element);

            var moves = prefab.GetComponent<SlimeMoves>();
            Assert.AreEqual(moves.columns * 3, moves.frames.Length, name);
            CollectionAssert.AllItemsAreNotNull(moves.frames, name);
            CollectionAssert.AllItemsAreNotNull(prefab.GetComponent<HitFeedback>().pauseWhileHit, name);
            CollectionAssert.Contains(prefab.GetComponent<HitFeedback>().pauseWhileHit, moves, name);

            if (moves is SlimeSpit spit) { Assert.AreEqual(2, spit.spit.Length, name); Assert.NotNull(spit.danger, name); }
            if (moves is SlimeDash dash) Assert.NotNull(dash.danger, name);
            if (moves is SlimeSplit split) Assert.AreEqual(Load("slime_split_small" + tail), split.small, name);
            if (moves is SlimeTrail trail) Assert.AreEqual(3, trail.spots.Length, name);
        }
    }

    static string KindOf(Component enemy)
    {
        var source = PrefabUtility.GetCorrespondingObjectFromSource(enemy.gameObject);
        return source == null ? "" : Kinds.FirstOrDefault(k => source.name == k || source.name == k + "_green" || source.name == k + "_red") ?? "";
    }

    static void InScene(string path, System.Action<GameObject[]> check)
    {
        var scene = SceneManager.GetSceneByPath(path);
        bool open = scene.isLoaded;
        if (!open) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try { check(scene.GetRootGameObjects()); }
        finally { if (!open) EditorSceneManager.CloseScene(scene, true); }
    }

    static T[] All<T>(GameObject[] roots) => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    [Test]
    public void EveryClearingPackHasASpitterAndOneOther() => InScene("Assets/_Project/Scenes/WorldMap.unity", roots =>
    {
        var farm = All<FarmPacks>(roots).Single().transform;
        Assert.AreEqual(10, farm.childCount);
        foreach (Transform pack in farm)
        {
            var kinds = pack.GetComponentsInChildren<Enemy>(true).Select(KindOf).Where(k => k != "").ToArray();
            Assert.AreEqual(2, kinds.Length, pack.name);
            Assert.AreEqual(1, kinds.Count(k => k == "slime_spitter"), pack.name);
        }
        Assert.AreEqual(20, All<Enemy>(roots).Count(e => KindOf(e) != ""), "none outside the packs");
    });

    [Test]
    public void TheDungeonHasThemInItsPacksOfFive() => InScene("Assets/_Project/Scenes/DungeonScene/DGrade.unity", roots =>
    {
        var monsters = All<FarAsleep>(roots).Single().monsters;
        Assert.AreEqual(256, monsters.Length);
        CollectionAssert.AllItemsAreNotNull(monsters);
        int Of(string kind) => monsters.Count(m => KindOf(m) == kind);
        Assert.AreEqual(47, Of("slime_spitter"));
        Assert.AreEqual(16, Of("slime_dasher"));
        Assert.AreEqual(16, Of("slime_splitter"));
        Assert.AreEqual(15, Of("slime_sticky"));
    });
}
