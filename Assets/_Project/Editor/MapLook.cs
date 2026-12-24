using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Map > 7. Light and Filters: warm sun by day, a pool of moonlight in the clearing, a pale line around the
/// carved words, and the camera filters (Rendering/Look_Day and Look_Night: strong by day, soft at night, as the user chose).
/// Tools > OpenWorld > Map > 8. Moving Things: cloud shadows and leaves by day, fireflies and mist at night.
/// Both are safe to run again. Run them again after Build Clearing. Another zone can use the same profiles with a DayNightLook.
/// </summary>
public static class MapLook
{
    const string Profiles = "Assets/_Project/Rendering/", Vfx = "Assets/_Project/Art/VFX/Look/", Clearing = "Assets/_Project/Art/World/Clearing/";
    const string Map = "Assets/_Project/Scenes/WorldMap.unity", LookName = "DayNightLook";

    static readonly Color Sun = new(1f, 0.985f, 0.95f), Moon = new(0.62f, 0.74f, 1f);

    // ------------------------------------------------------------ light and filters

    [MenuItem("Tools/OpenWorld/Map/7. Light and Filters")]
    static void Light()
    {
        VolumeProfile day = Day(), night = Night();
        var edge = WordsEdge();
        MapSorting.InScene(Map, scene =>
        {
            var c = MapSorting.All(scene).Select(t => t.GetComponent<ClearingScene>()).First(x => x != null);
            c.dayColor = Sun;
            c.look = Look(scene, day, night);

            var lights = c.nightLights.transform;
            Remove(lights, "MoonPool");
            var pool = UnityEngine.Object.Instantiate(c.wordsLight, lights);
            pool.name = "MoonPool";
            pool.enabled = true;
            pool.transform.position = c.spawn.position;
            pool.intensity = 0.22f; // with the circle and the words it must not bleach his face
            pool.pointLightInnerRadius = 2f;
            pool.pointLightOuterRadius = 11f;
            pool.color = Moon;

            Remove(lights, "WordsEdge");
            var words = c.groundText;
            var line = new GameObject("WordsEdge").AddComponent<SpriteRenderer>();
            line.transform.SetParent(lights, false);
            line.transform.SetPositionAndRotation(words.transform.position, words.transform.rotation);
            line.transform.localScale = words.transform.lossyScale;
            line.sprite = edge;
            line.sharedMaterial = c.unlit;
            line.sortingLayerID = words.sortingLayerID;
            line.sortingOrder = words.sortingOrder;
            c.wordsEdge = line;
            EditorUtility.SetDirty(c);
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Map] Light and filters done.");
    }

    /// <summary>The object with the filters; makes it if the scene has none.</summary>
    public static DayNightLook Look(Scene scene, VolumeProfile day, VolumeProfile night)
    {
        var look = MapSorting.All(scene).Select(t => t.GetComponent<DayNightLook>()).FirstOrDefault(x => x != null);
        if (look == null)
        {
            var go = new GameObject(LookName, typeof(Volume), typeof(DayNightLook));
            SceneManager.MoveGameObjectToScene(go, scene);
            look = go.GetComponent<DayNightLook>();
        }
        look.day = day;
        look.night = night;
        look.GetComponent<Volume>().isGlobal = true;
        EditorUtility.SetDirty(look);
        return look;
    }

    static VolumeProfile Day() => Profile("Look_Day", contrast: 16f, saturation: 4.8f, filter: new Color(1f, 0.995f, 0.985f), exposure: 0.04f,
        bloomFrom: 0.95f, bloom: 0.4f, corners: 0.27f, cornerColour: new Color(0.10f, 0.09f, 0.16f), warmth: 2.4f,
        shadows: new Vector4(0.93f, 0.98f, 1.12f, 0f), highlights: new Vector4(1.03f, 1.01f, 0.97f, 0f));

    static VolumeProfile Night() => Profile("Look_Night", contrast: 14f, saturation: -14f, filter: new Color(0.95f, 0.97f, 1.05f), exposure: 0.12f,
        bloomFrom: 0.62f, bloom: 0.9f, corners: 0.30f, cornerColour: new Color(0.02f, 0.03f, 0.09f), warmth: -5f,
        shadows: new Vector4(0.88f, 0.95f, 1.12f, 0f), highlights: new Vector4(0.95f, 1f, 1.1f, 0f));

    static VolumeProfile Profile(string name, float contrast, float saturation, Color filter, float exposure, float bloomFrom, float bloom,
        float corners, Color cornerColour, float warmth, Vector4 shadows, Vector4 highlights)
    {
        string path = Profiles + name + ".asset";
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
        T Part<T>() where T : VolumeComponent
        {
            if (p.TryGet(out T part)) return part;
            part = p.Add<T>();
            part.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(part, p);
            return part;
        }
        var colours = Part<ColorAdjustments>();
        colours.contrast.Override(contrast);
        colours.saturation.Override(saturation);
        colours.colorFilter.Override(filter);
        colours.postExposure.Override(exposure);
        var glow = Part<Bloom>();
        glow.threshold.Override(bloomFrom);
        glow.intensity.Override(bloom);
        glow.scatter.Override(0.6f);
        glow.downscale.Override(BloomDownscaleMode.Quarter); // half the work, looks the same
        glow.maxIterations.Override(5);
        var dark = Part<Vignette>();
        dark.intensity.Override(corners);
        dark.smoothness.Override(0.45f);
        dark.color.Override(cornerColour);
        Part<WhiteBalance>().temperature.Override(warmth);
        var tones = Part<ShadowsMidtonesHighlights>();
        tones.shadows.Override(shadows);
        tones.highlights.Override(highlights);
        foreach (var part in p.components) EditorUtility.SetDirty(part);
        EditorUtility.SetDirty(p);
        return p;
    }

    // One pale pixel all around the letters.
    static Sprite WordsEdge()
    {
        var words = Read(Clearing + "Ground_Text.png");
        int w = words.width, h = words.height;
        var from = words.GetPixels32();
        var to = new Color32[from.Length];
        bool Ink(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && from[y * w + x].a > 100;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            if (!Ink(x, y) && (Ink(x - 1, y) || Ink(x + 1, y) || Ink(x, y - 1) || Ink(x, y + 1))) to[y * w + x] = new Color32(150, 172, 232, 130);
        UnityEngine.Object.DestroyImmediate(words);
        const string path = Clearing + "Ground_Text_Edge.png";
        Save(path, w, h, to);
        var like = (TextureImporter)AssetImporter.GetAtPath(Clearing + "Ground_Text.png");
        EldaArtBuilder.Slice(path, new() { ("Ground_Text_Edge", new Rect(0, 0, w, h)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: Mathf.RoundToInt(like.spritePixelsPerUnit));
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }

    // ------------------------------------------------------------ moving things

    [MenuItem("Tools/OpenWorld/Map/8. Moving Things")]
    static void Things()
    {
        Directory.CreateDirectory(Vfx);
        // Shares of the picture that are covered, and how strongly.
        var clouds = Drift("Clouds", Cloth(1024, 1024, 6, 9, 21), (0.24f, 0.29f), (0.33f, 0.16f));
        clouds.SetColor("_Color", new Color(0.02f, 0.03f, 0.10f, 1f));
        clouds.SetVector("_Size", new Vector4(32f, 32f));
        clouds.SetVector("_Wind", new Vector4(0.55f, -0.22f));
        var mist = Drift("Mist", Cloth(1024, 512, 6, 10, 43), (0.10f, 0.07f), (0.28f, 0.045f), (0.48f, 0.02f));
        mist.SetColor("_Color", new Color(0.62f, 0.70f, 0.84f, 1f));
        mist.SetVector("_Size", new Vector4(32f, 16f));
        mist.SetVector("_Wind", new Vector4(0.28f, 0.03f));
        mist.SetVector("_Clear", new Vector4(5f, 10f));
        Material leaf = Bits("Leaves", LeafPicture()), fly = Bits("Fireflies", FlyPicture());

        MapSorting.InScene(Map, scene =>
        {
            var look = MapSorting.All(scene).Select(t => t.GetComponent<DayNightLook>()).First(x => x != null);
            Remove(look.transform, "Day");
            Remove(look.transform, "Night");
            var day = Child(look.transform, "Day");
            var night = Child(look.transform, "Night");
            look.dayThings = day.gameObject;
            look.nightThings = night.gameObject;
            Quad(day, "CloudShadows", clouds, 900);
            Quad(night, "Mist", mist, 940);
            LeavesIn(day, leaf);
            FliesIn(night, fly);
            // A little moonlight goes with him, so he is never lost in the dark.
            var his = UnityEngine.Object.Instantiate(MapSorting.All(scene).First(t => t.name == "WordsLight").GetComponent<Light2D>(), night);
            his.name = "HeroLight";
            his.enabled = true;
            his.transform.localPosition = Vector3.zero;
            his.intensity = 0.16f; // the clearing has its own light
            his.pointLightInnerRadius = 0.5f;
            his.pointLightOuterRadius = 3.5f;
            his.color = Moon;
            night.gameObject.SetActive(false);
            EditorUtility.SetDirty(look);
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Map] Moving things done.");
    }

    /// <summary>Cloud shadows and leaves by day and a little light on the hero at night, as on the map. For another zone; run 8 first.</summary>
    internal static void ThingsForTown(DayNightLook look)
    {
        Remove(look.transform, "Day");
        Remove(look.transform, "Night");
        var day = Child(look.transform, "Day");
        var night = Child(look.transform, "Night");
        look.dayThings = day.gameObject;
        look.nightThings = night.gameObject;
        Quad(day, "CloudShadows", AssetDatabase.LoadAssetAtPath<Material>(Vfx + "Clouds.mat"), 900);
        LeavesIn(day, AssetDatabase.LoadAssetAtPath<Material>(Vfx + "Leaves.mat"));
        var his = DungeonBuilder.NewLight(night, "HeroLight", Vector2.zero, Moon, 0.16f, Light2D.LightType.Point);
        his.pointLightInnerRadius = 0.5f;
        his.pointLightOuterRadius = 3.5f;
        his.falloffIntensity = 0.6f;
        DungeonBuilder.SetLayers(his, SortingLayer.layers);
        night.gameObject.SetActive(false);
        EditorUtility.SetDirty(look);
    }

    internal static (VolumeProfile day, VolumeProfile night) Filters() =>
        (AssetDatabase.LoadAssetAtPath<VolumeProfile>(Profiles + "Look_Day.asset"), AssetDatabase.LoadAssetAtPath<VolumeProfile>(Profiles + "Look_Night.asset"));

    internal static Color SunColor => Sun;

    static void LeavesIn(Transform parent, Material look)
    {
        var p = Particles(parent, "Leaves", look, 950, 8f, 1.1f, 0.25f);
        var main = p.main;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.64f, 0.22f), new Color(0.66f, 0.68f, 0.24f));
        var move = p.velocityOverLifetime;
        move.enabled = true;
        move.space = ParticleSystemSimulationSpace.World;
        move.x = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        move.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.25f);
        move.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        Wobble(p, 0.35f, 0.5f);
        var turn = p.textureSheetAnimation;
        turn.enabled = true;
        turn.numTilesX = 4;
        turn.numTilesY = 1;
        turn.cycleCount = 5;
        turn.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
        Fade(p, (0f, 0f), (0.1f, 1f), (0.85f, 1f), (1f, 0f));
    }

    static void FliesIn(Transform parent, Material look)
    {
        var p = Particles(parent, "Fireflies", look, 950, 6f, 1.8f, 0.75f);
        Wobble(p, 0.45f, 0.35f);
        Fade(p, (0f, 0f), (0.15f, 0.9f), (0.35f, 0.25f), (0.55f, 0.95f), (0.75f, 0.3f), (0.88f, 0.7f), (1f, 0f));
    }

    static ParticleSystem Particles(Transform parent, string name, Material look, int order, float seconds, float each, float size)
    {
        var p = Child(parent, name).gameObject.AddComponent<ParticleSystem>();
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.duration = seconds;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(seconds * 0.7f, seconds);
        main.startSpeed = 0f;
        main.startSize = size;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = p.emission;
        emission.rateOverTime = each;
        var shape = p.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 14f, 0f);
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = look;
        r.sortingLayerName = "Players";
        r.sortingOrder = order;
        r.maxParticleSize = 2f;
        return p;
    }

    static void Wobble(ParticleSystem p, float strength, float often)
    {
        var n = p.noise;
        n.enabled = true;
        n.separateAxes = true;
        n.strengthX = n.strengthY = strength;
        n.strengthZ = 0f;
        n.frequency = often;
        n.scrollSpeed = 0.2f;
    }

    static void Fade(ParticleSystem p, params (float at, float alpha)[] keys)
    {
        var c = p.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, keys.Select(k => new GradientAlphaKey(k.alpha, k.at)).ToArray());
        c.color = g;
    }

    static void Quad(Transform parent, string name, Material look, int order)
    {
        var r = Child(parent, name).gameObject.AddComponent<SpriteRenderer>();
        r.sprite = Dot();
        r.transform.localScale = new Vector3(30f, 20f, 1f); // more than the screen
        r.sharedMaterial = look;
        r.sortingLayerName = "Players";
        r.sortingOrder = order;
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Remove(Transform parent, string name)
    {
        var old = parent.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    }

    // ------------------------------------------------------------ pictures and materials

    static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000;
        }
    }

    // Soft hills that fit together at the edges; u and v from 0 to 1.
    static float Hills(float u, float v, int across, int down, int salt)
    {
        float x = u * across, y = v * down;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = Mathf.SmoothStep(0f, 1f, x - ix), fy = Mathf.SmoothStep(0f, 1f, y - iy);
        float At(int a, int b) => Hash((a % across + across) % across, (b % down + down) % down, salt);
        return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), fx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), fx), fy);
    }

    // Billowy cloth without straight sides: the hills are bent by other hills.
    static (float[] height, int w, int h) Cloth(int w, int h, int across, int down, int salt)
    {
        var a = new float[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float u = x / (float)w, v = y / (float)h;
            float bu = u + (Hills(u, v, across * 2, down * 2, salt + 1) - 0.5f) * 0.9f / across, bv = v + (Hills(u, v, across * 2, down * 2, salt + 2) - 0.5f) * 0.9f / down;
            a[y * w + x] = Hills(bu, bv, across, down, salt) * 0.66f + Hills(bu, bv, across * 3, down * 3, salt + 3) * 0.24f + Hills(u, v, across * 8, down * 8, salt + 4) * 0.10f;
        }
        return (a, w, h);
    }

    static Material Drift(string name, (float[] height, int w, int h) cloth, params (float covered, float alpha)[] steps)
    {
        var sorted = (float[])cloth.height.Clone();
        Array.Sort(sorted);
        var limits = steps.Select(s => sorted[(int)((1f - s.covered) * (sorted.Length - 1))]).ToArray();
        var px = cloth.height.Select(n =>
        {
            int i = Array.FindIndex(limits, l => n > l);
            return new Color32(255, 255, 255, (byte)(i < 0 ? 0 : Mathf.RoundToInt(steps[i].alpha * 255f)));
        }).ToArray();
        return With(name, "OpenWorld/Drift", "_Shape", Picture(name, cloth.w, cloth.h, px, TextureWrapMode.Repeat));
    }

    static Material Bits(string name, (Color32[] px, int w, int h) p) => With(name, "OpenWorld/Bit", "_MainTex", Picture(name, p.w, p.h, p.px, TextureWrapMode.Clamp));

    static Material With(string name, string shader, string slot, Texture picture)
    {
        string path = Vfx + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture(slot, picture);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Four pictures of a turning leaf, 8 x 8.
    static (Color32[], int, int) LeafPicture()
    {
        string[] rows = { "........ ........ ........ ........", "........ ........ ...a.... ........", "..aa.... ........ ...ab... ....aa..", "..abb... .aabbb.. ...ab... ...bba..", "...bb... ..bbbb.. ...bb... ...bb...", "....b... ........ ...b.... ...b....", "........ ........ ........ ........", "........ ........ ........ ........" };
        var px = new Color32[32 * 8];
        for (int y = 0; y < 8; y++)
        {
            string row = rows[y].Replace(" ", "");
            for (int x = 0; x < 32; x++) px[(7 - y) * 32 + x] = row[x] == 'a' ? new Color32(255, 255, 255, 255) : row[x] == 'b' ? new Color32(205, 200, 205, 255) : new Color32(255, 255, 255, 0);
        }
        return (px, 32, 8);
    }

    // A bright point with two faint rings, 24 x 24.
    static (Color32[], int, int) FlyPicture()
    {
        var px = new Color32[24 * 24];
        for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(11.5f, 11.5f));
            px[y * 24 + x] = new Color(0.75f, 1f, 0.45f, d < 1.6f ? 1f : d < 4f ? 0.30f : d < 7.5f ? 0.13f : d < 11f ? 0.05f : 0f);
        }
        return (px, 24, 24);
    }

    static Sprite Dot()
    {
        const string path = Vfx + "Dot.png";
        if (!File.Exists(path)) Save(path, 4, 4, Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
        EldaArtBuilder.Slice(path, new() { ("Dot", new Rect(0, 0, 4, 4)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: 4);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }

    static Texture2D Picture(string name, int w, int h, Color32[] px, TextureWrapMode wrap)
    {
        string path = Vfx + name + ".png";
        Save(path, w, h, px);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.filterMode = FilterMode.Point;
        ti.wrapMode = wrap;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D Read(string path)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(path));
        return t;
    }

    static void Save(string path, int w, int h, Color32[] px)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels32(px);
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
    }
}
