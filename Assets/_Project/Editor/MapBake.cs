using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Map > 6. Paint Ground
/// Paints the ground of WorldMap as one big picture, from the tiles already in the game. The tilemaps stay the truth about
/// what is path, water and forest (and where the hero can walk); this only draws them without stair steps: outlines are
/// rounded off, their edges broken up on whole pixels, and every tone is a flat colour. Water is left see-through, so the
/// moving water shows. Run it again after changing paths, water or trees of WorldMap, or the change can't be seen.
/// </summary>
public static class MapBake
{
    public const int X0 = -14, Y0 = -126, CellsX = 68, CellsY = 176, P = 32, W = CellsX * P, H = CellsY * P;
    const string Sheet = "Assets/_Project/Art/Tiles/LittleWilds/Ground tiles sample.png";

    static readonly Color32 Grass = new(132, 152, 75, 255), GrassDark = new(118, 140, 70, 255), GrassLight = new(145, 161, 80, 255),
        Floor = new(101, 119, 60, 255), FloorDeep = new(70, 85, 50, 255),
        BankGrass = new(100, 112, 58, 255), BankEarth = new(120, 92, 65, 255), BankDark = new(66, 54, 52, 255), WaterRim = new(96, 128, 152, 255);

    const string Folder = "Assets/_Project/Art/World/Map/Ground/", Holder = "GroundPicture";
    const int Piece = 1024;

    [MenuItem("Tools/OpenWorld/Map/6. Paint Ground")]
    static void Run()
    {
        MapSorting.InScene("Assets/_Project/Scenes/WorldMap.unity", scene => Place(scene, Paint(scene)));
        AssetDatabase.SaveAssets();
        Debug.Log("[Map] Ground painted.");
    }

    static void Place(Scene scene, Color32[] img)
    {
        var ground = MapWater.Map(scene, "Ground").GetComponent<TilemapRenderer>();
        var world = ground.transform.parent;
        var old = world.Find(Holder);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject(Holder).transform;
        holder.SetParent(world, false);
        // Completely hidden under the picture. Still there for the minimap and for the next painting.
        foreach (var hidden in new[] { "Ground", "GroundPatches" }) MapWater.Map(scene, hidden).GetComponent<TilemapRenderer>().enabled = false;
        Directory.CreateDirectory(Folder);
        for (int y = 0; y < H; y += Piece) for (int x = 0; x < W; x += Piece)
        {
            int w = Math.Min(Piece, W - x), h = Math.Min(Piece, H - y);
            var part = new Color32[w * h];
            for (int row = 0; row < h; row++) Array.Copy(img, (y + row) * W + x, part, row * w, w);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(part);
            string name = $"Ground_{x / Piece}_{y / Piece}", path = Folder + name + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            EldaArtBuilder.Slice(path, new List<(string, Rect)> { (name, new Rect(0, 0, w, h)) }, SpriteAlignment.BottomLeft, Vector2.zero);

            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(holder, false);
            r.transform.position = new Vector3(X0 + x / (float)P, Y0 + y / (float)P);
            r.sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
            r.sharedMaterial = ground.sharedMaterial;
            r.sortingLayerID = ground.sortingLayerID;
            r.sortingOrder = -88; // over the path and the water, under the flowers
        }
    }

    // ------------------------------------------------------------ small maths

    static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000;
        }
    }

    // Soft hills about `size` pixels wide, -1 to 1.
    static float Noise(int px, int py, float size, int salt)
    {
        float x = px / size, y = py / size;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(ix, iy, salt), b = Hash(ix + 1, iy, salt), c = Hash(ix, iy + 1, salt), d = Hash(ix + 1, iy + 1, salt);
        return (a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fy) * 2 - 1;
    }

    static float[] Fill(Func<int, int, float> f)
    {
        var a = new float[W * H];
        Parallel.For(0, H, y => { for (int x = 0; x < W; x++) a[y * W + x] = f(x, y); });
        return a;
    }

    // Three box blurs, close to a round one.
    static float[] Blur(float[] src, int r)
    {
        var a = (float[])src.Clone(); var b = new float[a.Length];
        float n = 1f / (2 * r + 1);
        for (int pass = 0; pass < 3; pass++)
        {
            Parallel.For(0, H, y =>
            {
                float s = 0; int o = y * W;
                for (int i = -r; i <= r; i++) s += a[o + Math.Clamp(i, 0, W - 1)];
                for (int x = 0; x < W; x++) { b[o + x] = s * n; s += a[o + Math.Min(x + r + 1, W - 1)] - a[o + Math.Max(x - r, 0)]; }
            });
            Parallel.For(0, W, x =>
            {
                float s = 0;
                for (int i = -r; i <= r; i++) s += b[Math.Clamp(i, 0, H - 1) * W + x];
                for (int y = 0; y < H; y++) { a[y * W + x] = s * n; s += b[Math.Min(y + r + 1, H - 1) * W + x] - b[Math.Max(y - r, 0) * W + x]; }
            });
        }
        return a;
    }

    // How far to the nearest pixel that is (or isn't) in the mask, up to about 40.
    static float[] Distance(bool[] mask, bool toOutside)
    {
        var d = new float[mask.Length];
        for (int i = 0; i < d.Length; i++) d[i] = mask[i] == toOutside ? 99f : 0f;
        const float S = 1f, G = 1.4142f;
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            int i = y * W + x; float v = d[i]; if (v == 0f) continue;
            if (x > 0) v = Math.Min(v, d[i - 1] + S);
            if (y > 0) { v = Math.Min(v, d[i - W] + S); if (x > 0) v = Math.Min(v, d[i - W - 1] + G); if (x < W - 1) v = Math.Min(v, d[i - W + 1] + G); }
            d[i] = v;
        }
        for (int y = H - 1; y >= 0; y--) for (int x = W - 1; x >= 0; x--)
        {
            int i = y * W + x; float v = d[i]; if (v == 0f) continue;
            if (x < W - 1) v = Math.Min(v, d[i + 1] + S);
            if (y < H - 1) { v = Math.Min(v, d[i + W] + S); if (x < W - 1) v = Math.Min(v, d[i + W + 1] + G); if (x > 0) v = Math.Min(v, d[i + W - 1] + G); }
            d[i] = v;
        }
        return d;
    }

    static Color32 Add(Color32 c, int r, int g, int b) => new((byte)Math.Clamp(c.r + r, 0, 255), (byte)Math.Clamp(c.g + g, 0, 255), (byte)Math.Clamp(c.b + b, 0, 255), 255);

    // ------------------------------------------------------------ painting

    public static Color32[] Paint(Scene scene)
    {
        var detail = MapWater.Map(scene, "GroundDetail");
        float[] dirtCell = new float[W * H], waterCell = new float[W * H];
        for (int cy = 0; cy < CellsY; cy++) for (int cx = 0; cx < CellsX; cx++)
        {
            var t = detail.GetTile(new Vector3Int(cx + X0, cy + Y0));
            if (t == null) continue;
            var a = t is EdgeTile || t.name.StartsWith("Water") ? waterCell : dirtCell;
            for (int y = 0; y < P; y++) for (int x = 0; x < P; x++) a[(cy * P + y) * W + cx * P + x] = 1f;
        }
        var trees = MapSorting.All(scene).Where(t => t.name == "Tree" || t.name == "Spawn_Tree").Select(t => new Vector2((t.position.x - X0) * P, (t.position.y + t.position.z - Y0) * P)).ToList();

        var tile = new Texture2D(2, 2); tile.LoadImage(File.ReadAllBytes(Sheet));
        var px = tile.GetPixels32(); int tw = tile.width, th = tile.height;
        UnityEngine.Object.DestroyImmediate(tile);
        int[] centres = { 10, 11, 19, 20 };
        Color32 Dirt(int x, int y)
        {
            int n = centres[(int)(Hash(x / P, y / P, 9) * 4)];
            return px[(th - 1 - (n / 9 * P + (P - 1 - y % P))) * tw + n % 9 * P + x % P];
        }

        var rag = Fill((x, y) => Noise(x, y, 4, 1) * 0.55f + Noise(x, y, 10, 2) * 0.75f);
        var bend = Fill((x, y) => Noise(x, y, 46, 3));
        var sway = Fill((x, y) => Noise(x, y, 120, 4));
        float[] path = Blur(dirtCell, 10), water = Blur(waterCell, 15);
        var dirt = new bool[W * H]; var wet = new bool[W * H];
        for (int i = 0; i < dirt.Length; i++)
        {
            wet[i] = waterCell[i] > 0 && water[i] + bend[i] * 0.15f + rag[i] * 0.03f > 0.74f;
            dirt[i] = waterCell[i] == 0 && path[i] + sway[i] * 0.10f + bend[i] * 0.14f + rag[i] * 0.12f > 0.50f;
        }

        // The floor under the trees.
        var under = new float[W * H];
        foreach (var t in trees)
            for (int y = Math.Max(0, (int)t.y - 30); y < Math.Min(H, (int)t.y + 46); y++) for (int x = Math.Max(0, (int)t.x - 54); x < Math.Min(W, (int)t.x + 54); x++)
            {
                float dx = (x - t.x) / 54, dy = (y - t.y - 8) / 38;
                if (dx * dx + dy * dy < 1) under[y * W + x] = 1f;
            }
        float[] wood = Blur(under, 9), deep = Blur(under, 24);

        // Bent, so that no patch gets the straight sides of the squares the noise is made of.
        var big = Fill((x, y) =>
        {
            int bx = x + (int)(Noise(x, y, 64, 7) * 46 + Noise(x, y, 23, 8) * 14), by = y + (int)(Noise(x, y, 64, 17) * 46 + Noise(x, y, 23, 18) * 14);
            return Noise(bx, by, 150, 5) * 0.65f + Noise(bx, by, 58, 6) * 0.45f;
        });
        float[] dIn = Distance(dirt, true), dOut = Distance(dirt, false), wIn = Distance(wet, true), wOut = Distance(wet, false);
        var img = new Color32[W * H];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x; float r = rag[i];
                if (wet[i]) { img[i] = wIn[i] < 2.5f ? WaterRim : new Color32(0, 0, 0, 0); continue; }
                Color32 c = big[i] + r * 0.09f > 0.30f ? GrassLight : big[i] + r * 0.09f < -0.24f ? GrassDark : Grass;
                if (wood[i] + r * 0.16f + bend[i] * 0.30f > 0.5f) c = Floor;
                if (deep[i] + r * 0.10f > 0.84f) c = FloorDeep;
                if (dirt[i])
                {
                    c = Dirt(x, y);
                    if (dIn[i] > 15 + bend[i] * 8 + r * 5) c = Add(c, 8, 8, 6);
                    else if (dIn[i] < 6 + r * 5) c = Add(c, -17, -14, -10);
                    if (dIn[i] < 2.2f) c = Add(c, -24, -20, -14);
                }
                else if (dOut[i] < 3 + r * 4) c = Add(c, -30, -21, -10);
                else if (dOut[i] < 7 + r * 7) c = Add(c, -17, -12, -5);
                // Banks: the earth shows on the far side, where we look at it.
                if (wOut[i] < 9 + r * 4)
                {
                    c = BankGrass;
                    bool far = y >= 9 && Enumerable.Range(1, 9).Any(k => wet[i - k * W]);
                    if (far && wOut[i] < 8.5f) c = BankEarth;
                    if (wOut[i] < 1.8f) c = BankDark;
                }
                img[i] = c;
            }
        });

        // Tufts: small clusters one step darker, gathered in the darker grass.
        var spots = new (int x, int y)[] { (0, 2), (1, 1), (1, 0), (3, 2), (3, 1), (2, 0), (5, 1), (4, 0), (6, 3), (5, 2) };
        for (int k = 0; k < 9000; k++)
        {
            int x = (int)(Hash(k, 1, 60) * (W - 10)), y = (int)(Hash(k, 2, 60) * (H - 8)), i = y * W + x;
            if (dirt[i] || wet[i] || wOut[i] < 14 || dOut[i] < 8 || big[i] + Hash(k, 3, 60) * 0.7f > 0.4f) continue;
            for (int s = 0; s < spots.Length; s++)
                if (Hash(k, s, 61) < 0.75f) { int j = (y + spots[s].y) * W + x + spots[s].x; if (!dirt[j]) img[j] = Add(img[i], -15, -12, -5); }
        }
        return img;
    }
}
