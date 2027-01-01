using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes the special slimes of card 79: slices their sheets, writes their data files and prefabs (three colours each).
/// Tools > OpenWorld > Build Slime Types. Running it again changes nothing twice. Art and numbers: Tools/Redesign/Slime_Types.
/// </summary>
public static class SlimeTypesBuilder
{
    const string Art = "Assets/_Project/Art/Enemy/Slime/", Life = Art + "Resources/SlimeLife/", Prefabs = "Assets/_Project/Prefabs/Enemy/";
    static readonly string[] Colours = { "Blue", "Green", "Red" };

    class Kind
    {
        public string name, sheet, note;
        public int columns;
        public float life, touch, speed;
        public int exp;
        public bool dropsNothing;
        public Vector2 solid, box; // 0 = as it is
        public System.Type script;
        public System.Action<SlimeMoves, string> fill;
    }

    static Kind[] Kinds() => new[]
    {
        new Kind { name = "slime_spitter", sheet = "Spitter", columns = 4, life = 80, exp = 30, touch = 15, speed = 1f, script = typeof(SlimeSpit),
            note = "Card 79, script SlimeSpit. Touch Damage: its touch; the spit hits with 1.4 times it, the puddle with a third every 0.5 s.",
            fill = (moves, colour) =>
            {
                var spit = (SlimeSpit)moves;
                spit.spit = Sprites(Art + "Slime_Spit_" + colour + ".png");
                spit.danger = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/DangerZone.mat");
            } },
        new Kind { name = "slime_dasher", sheet = "Dasher", columns = 4, life = 90, exp = 30, touch = 15, speed = 1.2f, script = typeof(SlimeDash),
            note = "Card 79, script SlimeDash. Touch Damage: its touch; the dash hits with twice it.",
            fill = (moves, colour) => ((SlimeDash)moves).danger = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/DangerZone.mat") },
        // The small ones first: the Splitter points at them. Their sheet is the game's own, without a Sheet name here.
        new Kind { name = "slime_split_small", columns = 2, life = 40, exp = 10, touch = 10, speed = 1.4f, dropsNothing = true, script = typeof(SlimeMoves),
            solid = new Vector2(0.5f, 0.45f), box = new Vector2(0.6f, 0.55f), note = "Card 79, out of a Splitter (SlimeSplit). Drops nothing." },
        new Kind { name = "slime_splitter", sheet = "Splitter", columns = 2, life = 250, exp = 30, touch = 20, speed = 0.7f, script = typeof(SlimeSplit),
            solid = new Vector2(1f, 0f), box = new Vector2(1.1f, 0f), note = "Card 79, script SlimeSplit: two slime_split_small come out of it. Touch Damage: its touch.",
            fill = (moves, colour) => ((SlimeSplit)moves).small = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "slime_split_small" + Tail(colour) + ".prefab") },
        new Kind { name = "slime_sticky", sheet = "Sticky", columns = 2, life = 90, exp = 25, touch = 10, speed = 1.6f, script = typeof(SlimeTrail),
            note = "Card 79, script SlimeTrail: its spots slow the hero and never hurt. Touch Damage: its touch.",
            fill = (moves, colour) => ((SlimeTrail)moves).spots = Sprites(Art + "Slime_Trail_" + colour + ".png") },
    };

    [MenuItem("Tools/OpenWorld/Build Slime Types")]
    public static void Build()
    {
        Slices();
        foreach (var kind in Kinds())
        {
            var data = Data(kind);
            foreach (string colour in Colours) Prefab(kind, colour, data);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[SlimeTypes] built.");
    }

    // ------------------------------------------------------------ pictures

    static void Slices()
    {
        foreach (string colour in Colours)
        {
            foreach (var kind in Kinds())
            {
                if (kind.sheet == null) continue;
                Slice(Art + "Slime_" + kind.sheet + "_" + colour + ".png", kind.columns, 3, 32, 32);
                Life_(Life + "Slime_" + kind.sheet + "_" + colour + "_Life.png", colour);
            }
            Slice(Art + "Slime_Spit_" + colour + ".png", 2, 1, 12, 12);
            Slice(Art + "Slime_Trail_" + colour + ".png", 3, 1, 16, 8);
            // Nothing used these yet. Cut into whole cells like their breathing sheets, or walking would sit 2 pixels off.
            Slice(Art + "Slime_Small_" + colour + ".png", 2, 4, 32, 32);
        }
    }

    static void Slice(string path, int columns, int rows, int wide, int high)
    {
        if (!System.IO.File.Exists(path)) return;
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        var cells = new List<(string, Rect)>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
                cells.Add((name + "_" + (r * columns + c), new Rect(c * wide, (rows - 1 - r) * high, wide, high)));
        EldaArtBuilder.Slice(path, cells, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
    }

    // A breathing sheet is imported like the normal slime's; SlimeLife cuts it itself.
    static void Life_(string path, string colour)
    {
        AssetDatabase.ImportAsset(path);
        var from = (TextureImporter)AssetImporter.GetAtPath(Life + "Slime_Medium_Blue_Life.png");
        var to = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        from.ReadTextureSettings(settings);
        to.SetTextureSettings(settings);
        to.textureCompression = from.textureCompression;
        to.SaveAndReimport();
    }

    static Sprite[] Sprites(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
        .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

    // ------------------------------------------------------------ data and prefabs

    static EnemyData Data(Kind kind)
    {
        string path = Prefabs + kind.name + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (data != null) return data; // tuned by hand since: left alone
        AssetDatabase.CopyAsset(Prefabs + "slime_farm.asset", path);
        data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        data.name = kind.name;
        data.notes = kind.note;
        (data.life, data.exp, data.touchDamage, data.walkSpeed, data.dropsNothing) = (kind.life, kind.exp, kind.touch, kind.speed, kind.dropsNothing);
        EditorUtility.SetDirty(data);
        return data;
    }

    static void Prefab(Kind kind, string colour, EnemyData data)
    {
        string tail = Tail(colour);
        string path = Prefabs + kind.name + tail + ".prefab";
        bool made = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        var one = made ? PrefabUtility.LoadPrefabContents(path)
            : (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "slime_farm" + tail + ".prefab"));

        var walk = one.GetComponent<EnemyWalk>();
        if (walk != null) Object.DestroyImmediate(walk);
        one.GetComponent<Animator>().enabled = false;
        var moves = (SlimeMoves)one.GetComponent(kind.script);
        if (moves == null) moves = (SlimeMoves)one.AddComponent(kind.script);
        string sheet = kind.sheet ?? "Small";
        moves.frames = Sprites(Art + "Slime_" + sheet + "_" + colour + ".png").Take(kind.columns * 3).ToArray();
        moves.columns = kind.columns;
        kind.fill?.Invoke(moves, colour);
        one.GetComponent<SpriteRenderer>().sprite = moves.frames[0];
        one.GetComponent<Enemy>().data = data;
        one.GetComponent<HitFeedback>().pauseWhileHit = new Behaviour[] { moves, one.GetComponentInChildren<EnemyTouch>(true) };

        if (kind.solid != Vector2.zero) Size(one.GetComponents<BoxCollider2D>().First(c => !c.isTrigger), kind.solid);
        if (kind.box != Vector2.zero) Size(one.GetComponentInChildren<EnemyTouch>(true).GetComponent<BoxCollider2D>(), kind.box);

        PrefabUtility.SaveAsPrefabAsset(one, path);
        if (made) PrefabUtility.UnloadPrefabContents(one);
        else Object.DestroyImmediate(one);
    }

    static string Tail(string colour) => colour == "Blue" ? "" : "_" + colour.ToLowerInvariant();

    // A side of 0 stays as it is.
    static void Size(BoxCollider2D box, Vector2 size) => box.size = new Vector2(size.x > 0f ? size.x : box.size.x, size.y > 0f ? size.y : box.size.y);
}
