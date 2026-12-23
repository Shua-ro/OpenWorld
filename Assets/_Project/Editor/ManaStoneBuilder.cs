using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the seven mana stones, F to S, and the crafting materials: slices the pictures in Art/Items, makes or updates
/// the prefabs and lists them in the hotbar's Item Database. Safe to run again.
/// Stones are strips of 32x32 frames, S of 48x48 (with its own 32x32 bag icon). On the ground each has a shadow
/// (the Shadows strips, one per item); S stands in a ring of light instead (ManaStone_S_Beam).
/// </summary>
public static class ManaStoneBuilder
{
    const string Art = "Assets/_Project/Art/Items/ManaStones/ManaStone_";
    const string MaterialArt = "Assets/_Project/Art/Items/Materials/";
    const string MaterialPrefabs = "Assets/_Project/Prefabs/Items/Materials/";
    const string Prefabs = "Assets/_Project/Prefabs/Items/ManaStones/";
    const string OldF = "Assets/_Project/Prefabs/Enemy/ManaStoneFGrade.prefab"; // slimes and the boss drop this one
    const string Grades = "FEDCBAS";
    const int Size = 48; // 48 pixels to a tile, the same as the hero

    // In the order of the Shadows strip. The names are in save files.
    static readonly (string name, string label)[] Materials =
        { ("SlimeGel", "Slime Gel"), ("SlimeCore", "Slime Core"), ("HealingMoss", "Healing Moss"), ("SwallowedIron", "Swallowed Iron") };

    static string Name(char grade) => "ManaStone" + grade + "Grade"; // in save files
    static string PathOf(char grade) => grade == 'F' ? OldF : Prefabs + Name(grade) + ".prefab";

    [MenuItem("Tools/OpenWorld/Build Stones and Materials")]
    static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Mana stones] Stop Play first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Prefabs.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Items", "ManaStones");
        if (!AssetDatabase.IsValidFolder(MaterialPrefabs.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Items", "Materials");

        foreach (char grade in Grades) BuildStone(grade);
        var shadows = Slice(MaterialArt, "Shadows", 48, 56, ShadowPivot);
        for (int i = 0; i < Materials.Length; i++)
        {
            var (name, label) = Materials[i];
            var picture = Slice(MaterialArt, name, 32, 32, Middle);
            BuildItem(MaterialPrefabs + name + ".prefab", name, label, "Material", picture, picture, new[] { shadows[i] }, Vector3.zero, false, false);
        }
        AssetDatabase.SaveAssets();
        AddToItemDatabase();
        Debug.Log("[Mana stones] Built the stones and the materials.");
    }

    static readonly Vector2 Middle = new(0.5f, 0.5f), ShadowPivot = new(0.5f, 32f / 56f);

    static void BuildStone(char grade)
    {
        bool top = grade == 'S';
        int size = top ? 48 : 32;
        var frames = Slice(Art, grade.ToString(), size, size, Middle);
        var icons = top ? Slice(Art, "S_Icon", 32, 32, Middle) : frames;
        var ground = top ? Slice(Art, "S_Beam", 48, 100, new Vector2(0.5f, 8f / 100f))
                         : new[] { Slice(Art, "Shadows", 48, 56, ShadowPivot)[Grades.IndexOf(grade)] };
        BuildItem(PathOf(grade), Name(grade), "Mana Stone (" + grade + ")", "Currency", frames, icons, ground,
            top ? new Vector3(0f, -23f / Size) : Vector3.zero, grade == 'A' || top, top);
    }

    /// <summary>Glowing items and grounds are drawn with their own light, also in the dark.</summary>
    static void BuildItem(string path, string itemName, string label, string type, Sprite[] frames, Sprite[] icons,
        Sprite[] groundFrames, Vector3 groundAt, bool glows, bool groundGlows)
    {
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        var go = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(itemName);
        go.tag = "Item";

        var picture = Get<SpriteRenderer>(go);
        picture.sprite = frames[0];
        picture.sortingLayerName = "Players";
        if (glows) picture.sharedMaterial = unlit;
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
        if (groundGlows) ground.sharedMaterial = unlit;
        ground.transform.localPosition = groundAt;
        loop.frames = groundFrames;
        ground.sprite = loop.frames[0];

        Get<ItemPickup>(go).item = new Item
        {
            itemName = itemName,
            displayName = label,
            icon = icons[0],
            iconFrames = icons.Length > 1 ? icons : new Sprite[0],
            itemType = type,
        };

        PrefabUtility.SaveAsPrefabAsset(go, path);
        if (exists) PrefabUtility.UnloadPrefabContents(go); else Object.DestroyImmediate(go);

        // The item points at its own prefab, like the others.
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        saved.GetComponent<ItemPickup>().item.worldPrefab = saved;
        EditorUtility.SetDirty(saved);
    }

    static T Get<T>(GameObject go) where T : Component => go.TryGetComponent(out T found) ? found : go.AddComponent<T>();

    internal static Sprite[] Slice(string art, string name, int w, int h, Vector2 pivot)
    {
        string path = art + name + ".png";
        AssetDatabase.ImportAsset(path);
        int count = AssetDatabase.LoadAssetAtPath<Texture2D>(path).width / w;
        string prefix = System.IO.Path.GetFileNameWithoutExtension(path) + "_";
        var frames = Enumerable.Range(0, count).Select(i => (prefix + i.ToString("00"), new Rect(i * w, 0, w, h))).ToList();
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
        var missing = Grades.Select(g => (name: Name(g), type: "Currency", path: PathOf(g)))
            .Concat(Materials.Select(m => (name: m.name, type: "Material", path: MaterialPrefabs + m.name + ".prefab")))
            .Where(i => hotbar.itemDatabase.All(e => e.itemName != i.name)).ToList();
        if (missing.Count > 0)
        {
            hotbar.itemDatabase = hotbar.itemDatabase.Concat(missing.Select(i => new HotbarManager.ItemPrefabEntry
                { itemName = i.name, itemType = i.type, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(i.path) })).ToArray();
            EditorUtility.SetDirty(hotbar);
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
        }
        if (!wasOpen) EditorSceneManager.CloseScene(ui, true);
    }

    /// <summary>To look at them in the game: the stones in a row above the player, the materials below.</summary>
    [MenuItem("Tools/OpenWorld/Show Stones and Materials (in Play)")]
    static void ShowAll()
    {
        if (!Application.isPlaying || Player.Instance == null) { Debug.LogWarning("[Mana stones] Start the game first."); return; }
        for (int i = 0; i < Grades.Length; i++) Show(PathOf(Grades[i]), (i - 3) * 1.3f, 1.8f);
        for (int i = 0; i < Materials.Length; i++) Show(MaterialPrefabs + Materials[i].name + ".prefab", (i - 1.5f) * 1.3f, -1.8f);
    }

    static void Show(string path, float x, float y) =>
        Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), Player.Instance.transform.position + new Vector3(x, y), Quaternion.identity);
}
