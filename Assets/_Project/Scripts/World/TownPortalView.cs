using UnityEngine;

/// <summary>The picture of a town portal, standing on its foot. <see cref="TownPortal"/> decides everything. It goes with its zone.</summary>
public class TownPortalView : MonoBehaviour
{
    const int Width = 36, Height = 48, Foot = 7, Growing = 6, Loop = 8; // the sheet of Tools/Town_Portal/portal.py
    const float PixelsPerTile = 16f, LoopSpeed = 9f, CloseSpeed = 16f;

    static Sprite[] frames;
    SpriteRenderer body;
    float age, closing = -1f;
    bool open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => frames = null;

    public static TownPortalView At(Vector2 foot, bool open)
    {
        var view = new GameObject("TownPortal").AddComponent<TownPortalView>();
        view.transform.position = foot;
        view.open = open;
        view.body = view.gameObject.AddComponent<SpriteRenderer>();
        view.body.sharedMaterial = SkillShow.Look; // unlit: as bright in the dungeon and at night
        view.body.sortingLayerName = "Players";
        view.body.spriteSortPoint = SpriteSortPoint.Pivot;
        view.Show(open ? Growing : 0);
        return view;
    }

    /// <summary>0 to 1, while he stands still.</summary>
    public void Opening(float share) => Show(Mathf.Min((int)(share * Growing), Growing - 1));

    public void Open() => open = true;

    /// <summary>Closes and is gone.</summary>
    public void Close()
    {
        closing = open ? Growing - 1 : System.Array.IndexOf(frames, body.sprite);
        open = false;
    }

    void Update()
    {
        if (closing >= 0f)
        {
            closing -= Time.deltaTime * CloseSpeed;
            if (closing < 0f) Destroy(gameObject); else Show((int)closing);
        }
        else if (open) Show(Growing + (int)((age += Time.deltaTime) * LoopSpeed) % Loop);
    }

    void Show(int frame)
    {
        if (frames == null || frames[0] == null)
        {
            var sheet = Resources.Load<Texture2D>("TownPortal/TownPortal");
            frames = new Sprite[Growing + Loop];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(sheet, new Rect(i * Width, 0, Width, Height), new Vector2(0.5f, (float)Foot / Height), PixelsPerTile, 0, SpriteMeshType.FullRect);
        }
        body.sprite = frames[frame];
    }
}
