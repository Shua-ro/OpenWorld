using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > World Kit: drag-and-drop world building.
///  1. Setup Y-Sorting: things lower on screen draw in front (walk behind trees/houses).
///  2. Make Prop Prefabs: select sprites in the Project window -> prefabs in Prefabs/Props
///     with a collider only at the base, ready to drag into the scene.
///  3. Fix Colliders On Selection: same base collider for objects already placed (or prefabs).
///  4. Add Collision Tilemap: paint the red "Blocker" tile where the player can't walk.
/// </summary>
public static class WorldKit
{
    const string PropsFolder = "Assets/_Project/Prefabs/Props";
    const string KitFolder = "Assets/_Project/Tiles/WorldKit";
    // Base collider: this share of the sprite's width/height, sitting at the bottom.
    const float BaseWidth = 0.7f, BaseHeight = 0.25f;


    // Root objects the clean layout keeps as they are (gameplay, not decoration).
    static readonly string[] Keep = { "Player", "Main Camera", "MinimapCamera", "SpawnPoint", "Npc", "Slimes",
                                      "Dportal", "EventSystem", "Global Light 2D", "World", "WorldProps", "WorldBuildings", "_OldWorld" };

    [MenuItem("Tools/OpenWorld/World Kit/0. Setup Clean World Layout")]
    static void CleanLayout()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WorldMap") { EditorUtility.DisplayDialog("World Kit", "Open the WorldMap scene first (and make it the active scene).", "OK"); return; }
        if (!EditorUtility.DisplayDialog("World Kit", "Move the current trees, buildings and tilemaps into a switched-off \"_OldWorld\" object and create a clean layout?\n\nNothing is deleted: delete _OldWorld yourself once you're happy.", "Do it", "Cancel")) return;

        var oldGrid = Object.FindObjectsByType<Grid>(FindObjectsSortMode.None).FirstOrDefault(g => g.name != "World");
        var collision = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Collision");

        // ---- park the old decoration
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "_OldWorld") ?? new GameObject("_OldWorld");
        Undo.RegisterCreatedObjectUndo(old, "Clean layout");
        foreach (var go in scene.GetRootGameObjects())
            if (!Keep.Contains(go.name)) Undo.SetTransformParent(go.transform, old.transform, "Clean layout");
        old.SetActive(false);

        // ---- World grid with ordered tile layers
        var world = GameObject.Find("World");
        if (world == null)
        {
            world = new GameObject("World", typeof(Grid));
            Undo.RegisterCreatedObjectUndo(world, "Clean layout");
            if (oldGrid != null) world.GetComponent<Grid>().cellSize = oldGrid.cellSize;
        }
        Layer(world, "Ground", -100);       // grass, dirt, water
        Layer(world, "GroundDetail", -90);  // paths, flowers, small stuff you walk over
        if (collision != null) Undo.SetTransformParent(collision.transform, world.transform, "Clean layout");
        Layer(world, "Above", 100);         // roofs / tree tops painted as tiles: always over the player

        // ---- parents for dragged-in prefabs (Y-sorted, base colliders)
        foreach (var n in new[] { "WorldProps", "WorldBuildings" })
            if (GameObject.Find(n) == null) Undo.RegisterCreatedObjectUndo(new GameObject(n), "Clean layout");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("World Kit", "Clean layout ready:\n\nWorld > Ground, GroundDetail, Collision, Above (paint with Tile Palette)\nWorldProps, WorldBuildings (drag prefabs in here)\n\nOld stuff is in _OldWorld (switched off). Save the scene with Ctrl+S.", "OK");
    }

    static void Layer(GameObject grid, string name, int order)
    {
        if (grid.transform.Find(name) != null) return;
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, "Clean layout");
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
    }

    [MenuItem("Tools/OpenWorld/World Kit/Delete Old World")]
    static void DeleteOldWorld()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "_OldWorld");
        if (old == null) { Debug.Log("No _OldWorld in " + scene.name); return; }
        Object.DestroyImmediate(old);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Deleted _OldWorld and saved " + scene.name);
    }

    [MenuItem("Tools/OpenWorld/World Kit/1. Setup Y-Sorting")]
    static void SetupSorting()
    {
        var axis = new Vector3(0, 1, 1); // z: see MapSorting
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = axis;
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Renderer2DData"))
        {
            var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
            var mode = so.FindProperty("m_TransparencySortMode");
            var ax = so.FindProperty("m_TransparencySortAxis");
            if (mode == null || ax == null) continue;
            mode.intValue = (int)TransparencySortMode.CustomAxis;
            ax.vector3Value = axis;
            so.ApplyModifiedProperties();
            n++;
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("World Kit", "Y-sorting on (" + n + " 2D renderer(s) updated).\nObjects lower on screen now draw in front.", "OK");
    }

    [MenuItem("Tools/OpenWorld/World Kit/2. Make Prop Prefabs From Selected Sprites")]
    static void MakeProps()
    {
        var sprites = Selection.objects.SelectMany(o => o is Sprite s ? new[] { s }
            : AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(o)).OfType<Sprite>().ToArray()).Distinct().ToList();
        if (sprites.Count == 0) { EditorUtility.DisplayDialog("World Kit", "Select sprites (or sprite sheets) in the Project window first.", "OK"); return; }
        Folder(PropsFolder);

        foreach (var sprite in sprites)
        {
            var root = new GameObject(sprite.name);
            root.isStatic = true;
            root.AddComponent<SortingGroup>(); // sorts by the root = the prop's feet
            var art = new GameObject("Sprite");
            art.transform.SetParent(root.transform, false);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            // Put the sprite's bottom edge on the root, so the root sits at the "feet".
            art.transform.localPosition = new Vector3(-sprite.bounds.center.x, sprite.bounds.extents.y - sprite.bounds.center.y, 0);
            BaseCollider(root, sprite.bounds.size);
            string path = AssetDatabase.GenerateUniqueAssetPath(PropsFolder + "/" + sprite.name + ".prefab");
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
        EditorUtility.DisplayDialog("World Kit", "Made " + sprites.Count + " prop prefab(s) in " + PropsFolder + ".\nDrag them into the scene.", "OK");
    }

    [MenuItem("Tools/OpenWorld/World Kit/3. Fix Colliders On Selection")]
    static void FixColliders()
    {
        int n = 0;
        foreach (var go in Selection.gameObjects)
        {
            bool isAsset = EditorUtility.IsPersistent(go);
            GameObject target = isAsset ? PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(go)) : go;
            var sr = target.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.sprite == null) { if (isAsset) PrefabUtility.UnloadPrefabContents(target); continue; }
            if (!isAsset) Undo.RegisterFullObjectHierarchyUndo(target, "Fix colliders");
            foreach (var c in target.GetComponents<Collider2D>().Where(c => !c.isTrigger)) Object.DestroyImmediate(c);
            // Bottom of the sprite, measured from the object's own position.
            var b = sr.bounds;
            var col = target.AddComponent<BoxCollider2D>();
            var s = target.transform.lossyScale;
            var size = new Vector2(b.size.x * BaseWidth / s.x, Mathf.Max(0.2f, b.size.y * BaseHeight) / s.y);
            col.size = size;
            col.offset = new Vector2((b.center.x - target.transform.position.x) / s.x, (b.min.y - target.transform.position.y) / s.y + size.y / 2);
            if (isAsset) { PrefabUtility.SaveAsPrefabAsset(target, AssetDatabase.GetAssetPath(go)); PrefabUtility.UnloadPrefabContents(target); }
            else EditorUtility.SetDirty(target);
            n++;
        }
        EditorUtility.DisplayDialog("World Kit", n == 0 ? "Select placed objects or prefabs with a sprite first." : "Fixed " + n + " object(s): collider only at the base now.", "OK");
    }

    static void BaseCollider(GameObject root, Vector3 spriteSize)
    {
        var col = root.AddComponent<BoxCollider2D>();
        col.size = new Vector2(spriteSize.x * BaseWidth, Mathf.Max(0.2f, spriteSize.y * BaseHeight));
        col.offset = new Vector2(0, col.size.y / 2);
    }

    [MenuItem("Tools/OpenWorld/World Kit/4. Add Collision Tilemap")]
    static void AddCollisionTilemap()
    {
        var grid = Object.FindObjectsByType<Grid>(FindObjectsSortMode.None).FirstOrDefault();
        if (grid == null) { EditorUtility.DisplayDialog("World Kit", "Open the WorldMap scene first.", "OK"); return; }
        if (grid.transform.Find("Collision") != null) { Selection.activeObject = grid.transform.Find("Collision").gameObject; return; }

        var go = new GameObject("Collision", typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, "Add Collision Tilemap");
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = 1000;
        go.GetComponent<Tilemap>().color = new Color(1, 1, 1, 0.5f);
        go.AddComponent<HideInPlay>();
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var tc = go.AddComponent<TilemapCollider2D>();
        go.AddComponent<CompositeCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;

        BlockerTile();
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeObject = go;
        EditorUtility.DisplayDialog("World Kit", "Added the Collision tilemap.\nOpen Window > 2D > Tile Palette, drag " + KitFolder + "/Blocker.asset into a palette, set Active Tilemap to Collision and paint walls.\nRed shows in the editor only.", "OK");
    }

    internal static Tile BlockerTile()
    {
        string tilePath = KitFolder + "/Blocker.asset", pngPath = KitFolder + "/Blocker.png";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile != null) return tile;
        Folder(KitFolder);
        var tex = new Texture2D(16, 16);
        var px = Enumerable.Repeat(new Color(1f, 0.2f, 0.2f, 0.6f), 256).ToArray();
        for (int i = 0; i < 16; i++) { px[i] = px[i * 16] = px[240 + i] = px[i * 16 + 15] = new Color(1f, 0f, 0f, 1f); }
        tex.SetPixels(px);
        System.IO.File.WriteAllBytes(pngPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(pngPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, tilePath);
        return tile;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        Folder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
        AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'), System.IO.Path.GetFileName(path));
    }
}
