using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Build Clearing
/// The first scene of a new game (ClearingScene.cs plays it): imports the art from Tools/Redesign/Clearing, writes the
/// conversations (the locked words are in Clearing_Script.md) and places the magic circle, pillars, carved words, sword in
/// the rock, slimes and warp stone in WorldMap, all under "Clearing". Things you moved by hand stay where you
/// put them.
/// </summary>
public static class ClearingBuilder
{
    const string Source = "Tools/Redesign/Clearing/", Art = "Assets/_Project/Art/World/Clearing/";
    const string ScreenSource = "Tools/Redesign/Level_Screen/", ScreenArt = "Assets/_Project/Art/World/LevelScreen/";

    static Dictionary<string, Vector3> kept;

    [MenuItem("Tools/OpenWorld/Build Clearing")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Clearing] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Import();

        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/WorldMap.unity", OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
        var ground = all.FirstOrDefault(t => t.name == "Ground" && t.parent != null && t.parent.name == "World")?.GetComponent<Tilemap>();
        var spawn = all.FirstOrDefault(t => t.name == "SpawnPoint");
        var sky = all.Select(t => t.GetComponent<Light2D>()).FirstOrDefault(l => l != null && l.lightType == Light2D.LightType.Global);
        if (ground == null || spawn == null || sky == null) { Debug.LogError("[Clearing] WorldMap has no World/Ground, SpawnPoint or global light."); return; }

        // ---- remember where things are, then clear the previous build and what was here before it
        kept = new Dictionary<string, Vector3>();
        var old = all.FirstOrDefault(t => t.name == "Clearing" && t.parent == null);
        if (old != null) foreach (var t in old.GetComponentsInChildren<Transform>(true)) kept[t.name] = t.position;
        foreach (var t in all.Where(t => t != null && (t == old || t.name is "Elda" or "ArrivalSlimes" or "RoadGate" or "ArrivalSword" or "Spawn_Npc")).ToList())
            if (t != null) Object.DestroyImmediate(t.gameObject);
        if (spawn.TryGetComponent(out SpriteRenderer stoneCircle)) stoneCircle.enabled = false; // the old stone circle

        var root = new GameObject("Clearing").transform;
        var s = root.gameObject.AddComponent<ClearingScene>();
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        Vector3 home = spawn.position;
        s.sky = sky;
        s.spawn = spawn;
        s.unlit = unlit;
        const string SmokePath = "Assets/_Project/Art/VFX/SolidSmoke.mat";
        s.smoke = AssetDatabase.LoadAssetAtPath<Material>(SmokePath);
        if (s.smoke == null) { s.smoke = new Material(Shader.Find("OpenWorld/Solid Smoke")); AssetDatabase.CreateAsset(s.smoke, SmokePath); }

        // ---- magic circle (glows by itself, so the night doesn't touch it) and carved words, flat on the ground
        var circle = Flat(root, "MagicCircle", Picture("MagicCircle"), home + new Vector3(-0.15f, -0.31f), 1);
        circle.sharedMaterial = unlit;
        s.circle = circle;
        s.groundText = Flat(root, "GroundText", Picture("Ground_Text"), home + new Vector3(0f, 3.3f), 1);

        // ---- four pillars around it
        var pillar = RouteBuilder.FindSprite("TX Props_28");
        foreach (var (name, x, y) in new[] { ("Pillar_1", -3.5f, 0.9f), ("Pillar_2", 3.5f, 0.9f), ("Pillar_3", -3.5f, -2.5f), ("Pillar_4", 3.5f, -2.5f) })
            Standing(root, name, pillar, home + new Vector3(x, y), new Vector2(0.95f, 0.45f));

        // ---- the hero waking up
        var waker = Standing(root, "WakingHero", null, home, Vector2.zero);
        s.waker = waker;
        s.wakeFrames = AssetDatabase.LoadAllAssetsAtPath(Art + "Hero_WakeUp.png").OfType<Sprite>().OrderBy(x => x.name).ToArray();

        // ---- the sword in the rock
        s.rock = Standing(root, "SwordRock", Picture("Rock_Sword"), home + new Vector3(8f, -0.4f), new Vector2(1.1f, 0.5f));
        s.rockEmpty = Picture("Rock_Empty");
        var sword = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/Items/Weapons/sword_lvl1.prefab"), s.rock.transform.parent);
        sword.name = "RockSwordItem";
        sword.transform.localPosition = new Vector3(0f, 0.35f);
        foreach (var r in sword.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false; // the rock's picture has it
        foreach (var bob in sword.GetComponentsInChildren<ItemSpin>(true)) bob.enabled = false;
        foreach (var item in sword.GetComponentsInChildren<ItemPickup>(true)) item.onceId = ClearingScene.SwordId;
        sword.GetComponentInChildren<BoxCollider2D>(true).size = new Vector2(1.9f, 1.5f); // around the solid rock
        new GameObject("Ground").transform.SetParent(sword.transform, false); // tells GroundLook: no shadow

        // ---- one slime, then two more
        s.firstGroup = Slimes(root, "FirstSlime", ClearingScene.FirstSlime, ("Slime_First", home + new Vector3(0f, -6.6f)));
        s.restGroup = Slimes(root, "MoreSlimes", ClearingScene.Slimes, ("Slime_Left", home + new Vector3(-1.4f, -12.2f)), ("Slime_Right", home + new Vector3(0.9f, -13f)));

        // ---- ordinary slimes down the road for after the tutorial, singly or in pairs. No group: they return like the others.
        // Switched off here; ClearingScene switches them on.
        var later = Slimes(root, "LaterSlimes", null,
            ("Slime_Road1", new Vector3(15.5f, -4f)), ("Slime_Road2", new Vector3(19f, -22.5f)),
            ("Slime_Road3", new Vector3(18f, -53.5f)), ("Slime_Road4", new Vector3(19f, -83f)),
            ("Slime_West1", new Vector3(8f, -96f)), ("Slime_West2", new Vector3(10.5f, -97.5f)),
            ("Slime_East1", new Vector3(31f, -96f)), ("Slime_East2", new Vector3(33.5f, -97.5f))).gameObject;
        Object.DestroyImmediate(later.GetComponent<EnemyGroup>());
        later.SetActive(false);
        s.laterSlimes = later;

        // ---- the blue screen at level 2. The words are locked (Clearing_Script.md, 5b)
        s.levelScreen = root.gameObject.AddComponent<LevelScreen>();
        s.levelScreen.screen = Grid("Screen_World", 6);
        s.levelScreen.shockBody = Grid("Shock_Body", 9);
        s.levelScreen.shockSword = Grid("Shock_Sword1", 9);
        s.levelScreen.rustyInHand = sword.GetComponentInChildren<Weapon>(true).weapon.handSprites;
        s.levelScreen.unlit = unlit;
        s.screenBox = root.gameObject.AddComponent<ScreenBox>();
        s.screenBox.box = Bordered("Screen_Box", new Vector4(24, 24, 24, 24));
        s.screenBox.divider = Bordered("Screen_Divider", new Vector4(8, 0, 8, 0));
        s.screenBox.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/Fonts/Pixel/monogram (Pixel).asset");
        s.screenTitle = "LEVEL UP";
        s.screenLines = new[] { "You are now level 2.", "Spend your skill point." };

        // ---- the warp stone at the far end of the road, the bottom of the whole map. The altar that was there stays as an
        // invisible Waypoint at its foot: arriving from Ashford, the world map and older saves all use it.
        s.stoneAltarHere = Altar(all, "Waypoint_ToVillage");
        if (s.stoneAltarHere == null) { Debug.LogError("[Clearing] No Waypoint_ToVillage: run Build Route first."); return; }
        s.stoneAltarHere.plain = true;
        var plate = s.stoneAltarHere.transform.Find("Altar").GetComponent<SpriteRenderer>();
        plate.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(plate);
        PrefabUtility.RecordPrefabInstancePropertyModifications(s.stoneAltarHere);
        var stone = Standing(root, "AshfordWarpStone", Picture("WarpStone"), new Vector3(20.5f, -99.9f), new Vector2(1.6f, 0.4f));
        // He arrives beside the stone; it is used, and labelled, at the stone itself.
        Vector3 foot = stone.transform.parent.position;
        s.stoneAltarHere.transform.position = foot + new Vector3(1.4f, -0.45f);
        s.stoneAltarHere.spot = new Vector2(-1.4f, 0.65f);
        s.stoneAltarHere.reach = new Vector2(2.1f, 1.4f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(s.stoneAltarHere.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(s.stoneAltarHere);
        s.stone = stone.transform.parent;
        s.stoneGlow = Object.Instantiate(stone, stone.transform.parent);
        s.stoneGlow.name = "Glow";
        s.stoneGlow.sprite = Picture("WarpStone_Glow");
        s.stoneGlow.sharedMaterial = unlit;
        s.stoneGlow.sortingOrder = 1;
        s.stoneGlow.color = Color.clear;
        s.moonRims = new[] { Rim(s.rock, "Rock_Empty_Rim", 48, 0.11f), Rim(stone, "WarpStone_Rim", 32, 0.095f) };
        s.stoneLight = Light(s.stone, "StoneLight", s.stone.position + Vector3.up * 1.3f, new Color(0.45f, 0.95f, 1f), 0f, 4.5f);

        // ---- light at night
        s.nightLights = new GameObject("NightLights");
        s.nightLights.transform.SetParent(root, false);
        var lights = s.nightLights.transform;
        s.circleLight = Light(lights, "CircleLight", circle.transform.position, new Color(0.72f, 0.68f, 1f), 0.6f, 5f);
        s.wordsLight = Light(lights, "WordsLight", s.groundText.transform.position, new Color(0.7f, 0.76f, 1f), 0.6f, 5.5f);
        Light(lights, "RockLight", s.rock.transform.position + Vector3.up * 0.5f, new Color(0.8f, 0.82f, 1f), 0.6f, 3.2f);

        // ---- conversations

        MapSorting.Sort(scene);
        MapShadows.Props(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Clearing] Built.");
    }

    // ------------------------------------------------------------ art

    static void Import()
    {
        Directory.CreateDirectory(Art);
        void One(string name, int width, int height, int ppu, float pivotY) =>
            Cut(name, ppu, pivotY, new List<(string, Rect)> { (name, new Rect(0, 0, width, height)) });
        One("MagicCircle", 170, 128, 48, 0.5f);
        One("WarpStone", 60, 84, 32, 0.095f);
        One("WarpStone_Glow", 60, 84, 32, 0.095f);
        One("Rock_Sword", 72, 72, 48, 0.11f);
        One("Rock_Empty", 72, 72, 48, 0.11f);
        One("Ground_Text", 284, 76, 48, 0.5f);
        Cut("Hero_WakeUp", 48, 0.427f, Enumerable.Range(0, 9).Select(i => ("Hero_WakeUp_" + i, new Rect(i * 96, 0, 96, 96))).ToList());
    }

    static void Cut(string name, int ppu, float pivotY, List<(string, Rect)> frames)
    {
        File.Copy(Source + name + ".png", Art + name + ".png", true);
        EldaArtBuilder.Slice(Art + name + ".png", frames, SpriteAlignment.Custom, new Vector2(0.5f, pivotY), ppu: ppu);
    }

    // A sheet of 96x96 cells like the hero's own, row by row from the top.
    static Sprite[] Grid(string name, int columns)
    {
        Directory.CreateDirectory(ScreenArt);
        File.Copy(ScreenSource + name + ".png", ScreenArt + name + ".png", true);
        var cells = Enumerable.Range(0, columns * 4).Select(i => (name + "_" + i, new Rect(i % columns * 96, (3 - i / columns) * 96, 96, 96))).ToList();
        EldaArtBuilder.Slice(ScreenArt + name + ".png", cells, SpriteAlignment.Custom, new Vector2(0.5f, 0.427f), ppu: 48);
        var made = AssetDatabase.LoadAllAssetsAtPath(ScreenArt + name + ".png").OfType<Sprite>().ToDictionary(x => x.name);
        return cells.Select(c => made[c.Item1]).ToArray();
    }

    // A picture for the UI with edges that keep their size. Border: left, bottom, right, top.
    static Sprite Bordered(string name, Vector4 border)
    {
        string path = ScreenArt + name + ".png";
        File.Copy(ScreenSource + name + ".png", path, true);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.spriteBorder = border;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite Picture(string name) => AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png").OfType<Sprite>().First();

    // ------------------------------------------------------------ placing

    static Vector3 Place(string name, Vector3 usual) => kept.TryGetValue(name, out var at) ? at : usual;

    static Waypoint Altar(List<Transform> all, string name) => all.FirstOrDefault(t => t != null && t.name == name)?.GetComponent<Waypoint>();

    static SpriteRenderer Flat(Transform parent, string name, Sprite sprite, Vector3 at, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.position = Place(name, at);
        r.sprite = sprite;
        r.sortingLayerName = "FrontObjects"; // over the ground, under everything that stands
        r.sortingOrder = order;
        return r;
    }

    // Sorted with the hero by where its foot is. A size = solid there.
    static SpriteRenderer Standing(Transform parent, string name, Sprite sprite, Vector3 at, Vector2 solid)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = Place(name, at);
        root.AddComponent<SortingGroup>().sortingLayerName = "Players";
        var r = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        r.transform.SetParent(root.transform, false);
        // Our own art has its foot at the pivot; the bought props have it at the bottom edge.
        if (sprite != null && sprite.name.StartsWith("TX ")) r.transform.localPosition = new Vector3(-sprite.bounds.center.x, -sprite.bounds.min.y);
        r.sprite = sprite;
        r.sortingLayerName = "Players";
        if (solid != Vector2.zero)
        {
            var box = root.AddComponent<BoxCollider2D>();
            box.size = solid;
            box.offset = new Vector2(0f, solid.y / 2f);
        }
        return r;
    }

    // Moonlight on the upper left edge, from make_map_art.py. Unlit, or the night would swallow it.
    static GameObject Rim(SpriteRenderer thing, string picture, int ppu, float pivotY)
    {
        string path = "Assets/_Project/Art/World/Map/" + picture + ".png";
        AssetDatabase.ImportAsset(path);
        var size = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        EldaArtBuilder.Slice(path, new List<(string, Rect)> { (picture, new Rect(0, 0, size.width, size.height)) }, SpriteAlignment.Custom, new Vector2(0.5f, pivotY), ppu: ppu);
        var r = new GameObject("MoonRim").AddComponent<SpriteRenderer>();
        r.transform.SetParent(thing.transform.parent, false);
        r.transform.position = thing.transform.position;
        r.sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        r.sortingLayerName = "Players";
        r.sortingOrder = 1;
        return r.gameObject;
    }

    static EnemyGroup Slimes(Transform parent, string name, string flag, params (string name, Vector3 at)[] slimes)
    {
        var group = new GameObject(name).AddComponent<EnemyGroup>();
        group.transform.SetParent(parent, false);
        group.flagWhenCleared = flag;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemy/slime.prefab");
        foreach (var (slime, at) in slimes)
        {
            var one = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
            one.name = slime;
            one.transform.position = Place(slime, at);
        }
        return group;
    }

    static Light2D Light(Transform parent, string name, Vector3 at, Color color, float intensity, float radius)
    {
        var light = DungeonBuilder.NewLight(parent, name, at, color, intensity, Light2D.LightType.Point);
        light.pointLightInnerRadius = 0.5f;
        light.pointLightOuterRadius = radius;
        light.falloffIntensity = 0.6f;
        DungeonBuilder.SetLayers(light, SortingLayer.layers);
        return light;
    }
}
