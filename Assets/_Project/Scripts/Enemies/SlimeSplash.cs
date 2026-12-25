using UnityEngine;

/// <summary>Drops of slime that fly out from a spot, fall and disappear.</summary>
public class SlimeSplash : MonoBehaviour
{
    const float Life = 0.55f;
    static readonly Color32[] Blues = { new(0, 149, 233, 255), new(44, 232, 245, 255), new(0, 149, 233, 255), new(18, 78, 137, 255) };
    /// <summary>Old Gulper's colours.</summary>
    public static readonly Color32[] Gulper = { new(47, 140, 120, 255), new(92, 188, 148, 255), new(47, 140, 120, 255), new(31, 100, 100, 255) };
    static Sprite pixel;

    Transform[] drops;
    SpriteRenderer puddle;
    Sprite[] puddleFrames;
    Vector2[] ends;
    float[] heights;
    float age;

    /// <summary>size = how wide and high the oval is that the drops land on. Blue without colours. puddle = frames that play once on the floor.</summary>
    public static void Show(Vector2 at, Vector2 size, int count, Color32[] colors = null, Sprite[] puddle = null)
    {
        colors ??= Blues;
        if (pixel == null)
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one / 2f, 128f); // 1 game pixel

        var splash = new GameObject("SlimeSplash").AddComponent<SlimeSplash>();
        splash.transform.position = at;
        if (puddle != null && puddle.Length > 0)
        {
            splash.puddleFrames = puddle;
            splash.puddle = new GameObject("Puddle").AddComponent<SpriteRenderer>();
            splash.puddle.transform.SetParent(splash.transform, false);
            splash.puddle.sprite = puddle[0];
            splash.puddle.sortingOrder = -48; // on the floor, over the warnings
        }
        splash.drops = new Transform[count];
        splash.ends = new Vector2[count];
        splash.heights = new float[count];
        for (int i = 0; i < count; i++)
        {
            var drop = new GameObject("Drop").AddComponent<SpriteRenderer>();
            drop.transform.SetParent(splash.transform, false);
            drop.transform.localScale = Vector3.one * Random.Range(2, 5);
            drop.sprite = pixel;
            drop.color = colors[Random.Range(0, colors.Length)];
            drop.sortingLayerName = "Players";
            drop.sortingOrder = 120;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            splash.drops[i] = drop.transform;
            splash.ends[i] = Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), size / 2f) * Random.Range(0.55f, 1.1f);
            splash.heights[i] = Random.Range(0.3f, 1f);
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / Life;
        if (t >= 1f) { Destroy(gameObject); return; }
        if (puddle != null) puddle.sprite = puddleFrames[(int)(t * puddleFrames.Length)];
        for (int i = 0; i < drops.Length; i++)
        {
            drops[i].localPosition = ends[i] * Mathf.Sqrt(t) + Vector2.up * (heights[i] * 4f * t * (1f - t));
            if (t > 0.6f + 0.4f * heights[i]) drops[i].gameObject.SetActive(false);
        }
    }
}
