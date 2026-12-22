using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The world-space art of one death: the dark pool, the fallen hero, dust, motes and
/// the beam. Made and removed by RespawnManager; drawn above the whole world.
/// </summary>
public class DeathStage
{
    const float Px = 1f / 32f; // one art pixel
    const int BaseOrder = 30000;
    const float Freeze = 0.12f, HopTime = 0.15f, DustTime = 0.15f, PoolFull = 0.6f, MotesAt = 0.6f;
    const float MoteLife = 1.4f, MoteRise = 36f;

    static readonly Color FlashColor = new Color32(255, 90, 80, 255);
    static readonly Color Grey = new Color32(200, 198, 205, 255);
    static readonly Color PoolColor = new Color32(14, 18, 32, 255);
    static readonly Color Dust = new Color32(190, 170, 140, 255);
    static readonly Color MoteDim = new Color32(108, 207, 227, 255);
    static readonly Color MoteBright = new Color32(214, 250, 255, 255);

    readonly GameObject root = new GameObject("DeathStage");
    readonly Material unlit;
    readonly Sprite[] beamFrames;
    readonly SpriteRenderer beam, body, pool;
    readonly List<SpriteRenderer> surround = new List<SpriteRenderer>();
    readonly SpriteRenderer[] dust = new SpriteRenderer[6];
    readonly SpriteRenderer[] motes = new SpriteRenderer[6];
    readonly Vector3 home;
    readonly Vector2 recoil;
    readonly float edgeAlpha;
    Sprite dot, corpse;

    /// <summary>Beam only, on the standing hero (arriving).</summary>
    public DeathStage(SpriteRenderer hero, Sprite[] beamFrames, Material unlit)
    {
        this.unlit = unlit;
        this.beamFrames = beamFrames;
        home = hero.transform.position;
        beam = Make("Beam", null, 40);
        beam.transform.position = home;
    }

    /// <summary>The whole death scene, around the hero where they stand.</summary>
    public DeathStage(SpriteRenderer hero, Vector2 away, Sprite poolSprite, float poolEdgeAlpha,
                      Sprite[] beamFrames, Material unlit, Material silhouette) : this(hero, beamFrames, unlit)
    {
        edgeAlpha = poolEdgeAlpha;
        recoil = new Vector2(Mathf.Round(away.x * 2f), Mathf.Round(away.y * 2f)) * Px;

        var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        dot = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 32f); // 1 art pixel

        pool = Make("Pool", poolSprite, 0);
        pool.transform.position = home;
        // Solid darkness around the pool, so it covers the view wherever the camera sits.
        Vector2 half = poolSprite != null ? (Vector2)poolSprite.bounds.extents : Vector2.zero;
        const float Far = 100f;
        Surround(new Vector2(-half.x - Far / 2f, 0f), new Vector2(Far, half.y * 2f));
        Surround(new Vector2(half.x + Far / 2f, 0f), new Vector2(Far, half.y * 2f));
        Surround(new Vector2(0f, half.y + Far / 2f), new Vector2(half.x * 2f + Far * 2f, Far));
        Surround(new Vector2(0f, -half.y - Far / 2f), new Vector2(half.x * 2f + Far * 2f, Far));

        corpse = WithoutShadow(hero.sprite);
        body = Make("Body", corpse, 20);
        body.flipX = hero.flipX;
        body.transform.localScale = hero.transform.lossyScale;
        body.sharedMaterial = silhouette;

        for (int i = 0; i < dust.Length; i++) { dust[i] = Make("Dust", dot, 10); dust[i].transform.localScale = new Vector3(2f, 2f, 1f); }
        for (int i = 0; i < motes.Length; i++) { motes[i] = Make("Mote", dot, 30); motes[i].transform.localScale = new Vector3(i % 3 == 0 ? 2f : 1f, i % 3 == 0 ? 2f : 1f, 1f); }
        Animate(0f);
    }

    /// <summary>Pose everything for this many seconds after the killing hit.</summary>
    public void Animate(float t)
    {
        bool falling = t >= Freeze;
        Vector3 lie = new Vector3(-6f, -4f) * Px;
        float hop = Mathf.Clamp01((t - Freeze) / HopTime);
        float lift = falling ? Mathf.Round(3f * Mathf.Sin(hop * Mathf.PI)) * Px : 0f;

        body.transform.position = home + (Vector3)recoil + (falling ? lie + Vector3.up * lift : Vector3.zero);
        body.transform.rotation = Quaternion.Euler(0f, 0f, falling ? -90f : 0f); // no in-between angles
        if (falling) body.sharedMaterial = unlit; // the flash is over
        body.color = falling ? Grey : FlashColor;

        float fade = Mathf.Clamp01((t - Freeze) / (PoolFull - Freeze));
        pool.color = new Color(1f, 1f, 1f, fade);
        Color dark = PoolColor;
        dark.a = edgeAlpha * fade;
        foreach (var r in surround) r.color = dark;

        // Dust kicks out from under the body as it lands.
        float d = (t - Freeze - HopTime) / DustTime;
        Vector3 ground = home + (Vector3)recoil + lie + Vector3.down * (body.sprite != null ? body.sprite.bounds.extents.x * body.transform.localScale.x : 0f);
        for (int i = 0; i < dust.Length; i++)
        {
            dust[i].enabled = d >= 0f && d < 1f;
            float side = i - 2.5f;
            dust[i].transform.position = ground + new Vector3(side * (5f + 4f * d), (i % 2) * 2f + 3f * d) * Px;
            Color c = Dust;
            c.a = 1f - d;
            dust[i].color = c;
        }

        // Motes rise from the body and fade out well below the text.
        for (int i = 0; i < motes.Length; i++)
        {
            float age = t - MotesAt - i * MoteLife / motes.Length;
            motes[i].enabled = age >= 0f;
            if (age < 0f) continue;
            float p = age % MoteLife / MoteLife;
            float x = (i * 11 % 6 - 2.5f) * 6f;
            motes[i].transform.position = home + lie + new Vector3(Mathf.Round(x), Mathf.Round(MoteRise * p)) * Px;
            Color c = i % 2 == 0 ? MoteDim : MoteBright;
            c.a = 1f - p * p;
            motes[i].color = c;
        }
    }

    /// <summary>Show one beam frame: 0 thin, 1 full, 2 medium, 3 end.</summary>
    public void Beam(int frame)
    {
        if (beamFrames != null && frame < beamFrames.Length) beam.sprite = beamFrames[frame];
    }

    public void HideBody() { if (body != null) body.enabled = false; }

    public void HideExtras()
    {
        foreach (var r in dust) if (r != null) r.enabled = false;
        foreach (var r in motes) if (r != null) r.enabled = false;
    }

    public void Destroy()
    {
        if (root != null) Object.Destroy(root);
        if (dot != null) { Object.Destroy(dot.texture); Object.Destroy(dot); dot = null; }
        if (corpse != null) { Object.Destroy(corpse.texture); Object.Destroy(corpse); corpse = null; }
    }

    SpriteRenderer Make(string name, Sprite sprite, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(root.transform, false);
        r.sprite = sprite;
        if (unlit != null) r.sharedMaterial = unlit;
        r.sortingLayerName = "2ndLayer"; // the top sorting layer
        r.sortingOrder = BaseOrder + order;
        return r;
    }

    void Surround(Vector2 offset, Vector2 size)
    {
        var r = Make("Dark", dot, 0);
        r.transform.position = home + (Vector3)offset;
        r.transform.localScale = new Vector3(size.x / Px, size.y / Px, 1f);
        surround.Add(r);
    }

    /// <summary>A copy of the hero's frame minus its see-through ground shadow (it would stand on its side).</summary>
    static Sprite WithoutShadow(Sprite source)
    {
        if (source == null) return null;
        Rect rect = source.rect;
        var sheet = source.texture;
        var rt = RenderTexture.GetTemporary(sheet.width, sheet.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(sheet, rt); // works without Read/Write on the sheet
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.ReadPixels(rect, 0, 0);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        var pixels = tex.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
            if (pixels[i].a < 200) pixels[i] = default;
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(source.pivot.x / rect.width, source.pivot.y / rect.height),
                             source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }
}
