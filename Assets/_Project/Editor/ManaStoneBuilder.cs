using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the seven mana stones, F to S, from Art/Items/ManaStones: slices the pictures, makes or updates the prefabs
/// and lists them in the hotbar's Item Database. Safe to run again.
/// Each picture is a strip of 48x48 frames. On the ground each stone has a shadow (ManaStone_Shadows, one per grade);
/// S stands in a ring of light instead (ManaStone_S_Beam).
/// </summary>
public static class ManaStoneBuilder
{
    const string Art = "Assets/_Project/Art/Items/ManaStones/ManaStone_";
    const string Prefabs = "Assets/_Project/Prefabs/Items/ManaStones/";
    const string OldF = "Assets/_Project/Prefabs/Enemy/ManaStoneFGrade.prefab"; // slimes and the boss drop this one
    const string Grades = "FEDCBAS";
    const int Size = 48; // 48 pixels to a tile, the same as the hero

    static string Name(char grade) => "ManaStone" + grade + "Grade"; // in save files
    static string PathOf(char grade) => grade == 'F' ? OldF : Prefabs + Name(grade) + ".prefab";

    [MenuItem("Tools/OpenWorld/Build Mana Stones")]
    static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Mana stones] Stop Play first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Prefabs.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Items", "ManaStones");

        foreach (char grade in Grades) BuildStone(grade);
        AssetDatabase.SaveAssets();
        AddToItemDatabase();
        Debug.Log("[Mana stones] Built F to S.");
    }

    static void BuildStone(char grade)
    {
        string path = PathOf(grade);
        Sprite[] frames = Slice(grade.ToString(), Size, Size, new Vector2(0.5f, 0.5f));
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        var go = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(Name(grade));
        go.tag = "Item";

        var picture = Get<SpriteRenderer>(go);
        picture.sprite = frames[0];
        picture.sortingLayerName = "Players";
        if (grade == 'A' || grade == 'S') picture.sharedMaterial = unlit; // their light is their own, also in the dark
        if (frames.Length > 1) Get<SpriteLoop>(go).frames = frames;

        var box = Get<BoxCollider2D>(go);
        box.isTrigger = true;
        box.size = new Vector2(0.5f, 0.6f);
        Get<ItemSpin>(go);

        foreach (string old in new[] { "Beam", "Ground" })
        {
            var child = go.transform.Find(old);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
        var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
        ground.transform.SetParent(go.transform, false);
        ground.sortingLayerName = "Players";
        ground.sortingOrder = -1;
        var loop = ground.gameObject.AddComponent<SpriteLoop>();
        loop.holdStill = true;
        if (grade == 'S')
        {
            ground.sharedMaterial = unlit;
            ground.transform.localPosition = new Vector3(0f, -23f / Size);
            loop.frames = Slice("S_Beam", 48, 100, new Vector2(0.5f, 8f / 100f));
        }
        else loop.frames = new[] { Slice("Shadows", 48, 56, new Vector2(0.5f, 32f / 56f))[Grades.IndexOf(grade)] };
        ground.sprite = loop.frames[0];

        Get<ItemPickup>(go).item = new Item
        {
            itemName = Name(grade),
            displayName = "Mana Stone (" + grade + ")",
            icon = frames[0],
            iconFrames = frames.Length > 1 ? frames : new Sprite[0],
            itemType = "Currency",
        };

        PrefabUtility.SaveAsPrefabAsset(go, path);
        if (exists) PrefabUtility.UnloadPrefabContents(go); else Object.DestroyImmediate(go);

        // The item points at its own prefab, like the others.
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        saved.GetComponent<ItemPickup>().item.worldPrefab = saved;
        EditorUtility.SetDirty(saved);
    }

    static T Get<T>(GameObject go) where T : Component => go.TryGetComponent(out T found) ? found : go.AddComponent<T>();

    static Sprite[] Slice(string name, int w, int h, Vector2 pivot)
    {
        string path = Art + name + ".png";
        AssetDatabase.ImportAsset(path);
        int count = AssetDatabase.LoadAssetAtPath<Texture2D>(path).width / w;
        var frames = Enumerable.Range(0, count).Select(i => ("ManaStone_" + name + "_" + i.ToString("00"), new Rect(i * w, 0, w, h))).ToList();
        EldaArtBuilder.Slice(path, frames, SpriteAlignment.Custom, pivot, ppu: Size);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
    }

    /// <summary>Without its row in the hotbar's Item Database an item can't be dropped or saved.</summary>
    static void AddToItemDatabase()
    {
        const string path = "Assets/_Project/Scenes/UI.unity";
        var ui = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool wasOpen = ui.isLoaded;
        if (!wasOpen) ui = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var hotbar = ui.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HotbarManager>(true)).First();
        var missing = Grades.Where(g => hotbar.itemDatabase.All(e => e.itemName != Name(g))).ToList();
        if (missing.Count > 0)
        {
            hotbar.itemDatabase = hotbar.itemDatabase.Concat(missing.Select(g => new HotbarManager.ItemPrefabEntry
                { itemName = Name(g), itemType = "Currency", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(g)) })).ToArray();
            EditorUtility.SetDirty(hotbar);
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
        }
        if (!wasOpen) EditorSceneManager.CloseScene(ui, true);
    }

    /// <summary>To look at them in the game: puts all seven in a row above the player.</summary>
    [MenuItem("Tools/OpenWorld/Show All Mana Stones (in Play)")]
    static void ShowAll()
    {
        if (!Application.isPlaying || Player.Instance == null) { Debug.LogWarning("[Mana stones] Start the game first."); return; }
        for (int i = 0; i < Grades.Length; i++)
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(Grades[i])),
                Player.Instance.transform.position + new Vector3((i - 3) * 1.3f, 1.8f), Quaternion.identity);
    }
}
