using UnityEngine;

/// <summary>
/// One shape on the floor: a red warning that fills up, the wave of a landing, an acid pool or cracks. The look is all in
/// Art/VFX/DangerZone.shader, drawn in whole game pixels. Where it hurts is the caller's business, with the same sizes.
/// </summary>
public class DangerZone : MonoBehaviour
{
    /// <summary>Same order as in the shader.</summary>
    public enum Shape { Oval, Pull, Lane, Room, Wave, Pool, Crack }

    static readonly int ShapeId = Shader.PropertyToID("_Shape"), FillId = Shader.PropertyToID("_Fill"), AgeId = Shader.PropertyToID("_Age"),
        SeedId = Shader.PropertyToID("_Seed"), BandId = Shader.PropertyToID("_Band"), PlaceId = Shader.PropertyToID("_Place"),
        WayId = Shader.PropertyToID("_Way"), FloorId = Shader.PropertyToID("_Floor");
    static readonly int[] SafeIds = { Shader.PropertyToID("_Safe1"), Shader.PropertyToID("_Safe2"), Shader.PropertyToID("_Safe3") };
    static Sprite square;
    static MaterialPropertyBlock block;

    /// <summary>The middle (a lane: its start) and half the size (a lane: length, half its width), in tiles.</summary>
    public Vector2 at, size;
    public Vector2 way = Vector2.right;
    /// <summary>0 = just warned, 1 = now. A pool: how far it has spread. A crack: how old.</summary>
    public float fill;
    public float alpha = 1f;
    public float band;
    /// <summary>The room: nothing is drawn outside it.</summary>
    public Rect floor;
    /// <summary>Up to three places that are safe: middle and half size.</summary>
    public Vector4[] safe;

    SpriteRenderer picture;
    Shape shape;
    float age, seed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { square = null; block = null; }

    public static DangerZone Make(Transform parent, Material look, Shape shape, Vector2 at, Vector2 size, int order)
    {
        if (square == null) square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one / 2f, 4f, 0, SpriteMeshType.FullRect);
        var zone = new GameObject("Zone " + shape).AddComponent<DangerZone>();
        zone.transform.SetParent(parent, false);
        zone.shape = shape;
        zone.at = at;
        zone.size = size;
        zone.seed = Random.Range(0f, 10f);
        zone.picture = zone.gameObject.AddComponent<SpriteRenderer>();
        zone.picture.sprite = square;
        zone.picture.sharedMaterial = look;
        zone.picture.sortingOrder = order;
        zone.Draw();
        return zone;
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        Draw();
    }

    void Draw()
    {
        block ??= new MaterialPropertyBlock();
        Vector2 middle = at, whole = size * 2f;
        if (shape == Shape.Lane)
        {
            middle = at + way * (size.x / 2f);
            whole = new Vector2(Mathf.Abs(way.x) * size.x + Mathf.Abs(way.y) * size.y * 2f, Mathf.Abs(way.y) * size.x + Mathf.Abs(way.x) * size.y * 2f);
        }
        transform.position = middle;
        transform.localScale = new Vector3(whole.x + 1f, whole.y + 1f, 1f); // room for the glow
        picture.color = new Color(1f, 1f, 1f, alpha);

        picture.GetPropertyBlock(block);
        block.SetFloat(ShapeId, (int)shape);
        block.SetFloat(FillId, fill);
        block.SetFloat(AgeId, age);
        block.SetFloat(SeedId, seed);
        block.SetFloat(BandId, band);
        block.SetVector(PlaceId, new Vector4(at.x, at.y, Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y)));
        block.SetVector(WayId, way);
        block.SetVector(FloorId, new Vector4(floor.center.x, floor.center.y, floor.width / 2f, floor.height / 2f));
        for (int i = 0; i < SafeIds.Length; i++) block.SetVector(SafeIds[i], safe != null && i < safe.Length ? safe[i] : Vector4.zero);
        picture.SetPropertyBlock(block);
    }
}
