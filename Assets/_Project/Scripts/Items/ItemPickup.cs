using UnityEngine;

/// <summary>
/// Put on an item lying in the world (tag "Item"). PlayerInteractor picks it up
/// and adds <see cref="item"/> to the bag, potions to the potion slots first. How it looks on the ground is GroundLook (shadow, light) and LootNames.
/// </summary>
public class ItemPickup : MonoBehaviour, IClickable
{
    public Item item;
    [Min(1), Tooltip("How many lie here. Gear is always 1.")]
    public int count = 1;
    [Tooltip("For something there is only one of: any unique name. Once picked up it never comes back, also after leaving the zone. Empty = it returns with its zone.")]
    public string onceId;

    const float HopTime = 0.4f, HopHeight = 1.1f, FarAway = 2f;

    string TakenFlag => "Taken_" + onceId + GuildGates.Mark(gameObject.scene.name);

    /// <summary>Where it lies; the picture itself bobs up and down.</summary>
    public Vector3 Home { get; private set; }
    /// <summary>Put there while playing (dropped by an enemy or the hero), not placed in the scene.</summary>
    public bool Dropped { get; set; }
    /// <summary>False while it still flies out of an enemy. It can't be picked up then.</summary>
    public bool Landed => hopAge < 0f;
    /// <summary>He put it at his own feet: until he has walked away from it he only takes it with F, or it would be back in the bag at once.</summary>
    public bool PutDown { get; set; }
    /// <summary>Plain gear that was dropped is only taken with F, so it never fills the bag by itself.</summary>
    public bool NeedsKey => PutDown || Dropped && item.IsGear && item.Rarity == Rarity.Common;
    /// <summary>Picked up already: the object itself only goes at the end of the frame.</summary>
    public bool IsTaken { get; private set; }

    GroundLook look;
    Vector3 hopFrom;
    float hopAge = -1f;

    void Awake()
    {
        Home = transform.position;
        if (string.IsNullOrEmpty(onceId) || !StoryFlags.Has(TakenFlag)) return;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    bool IClickable.CanClick => Landed && !IsTaken && item != null;
    bool IClickable.IsUnder(Vector2 point) => Vector2.Distance(point, Home) < 0.55f; // its name: Clickables.At asks LootNames
    Vector2 IClickable.Spot => Home;
    bool IClickable.InReach => PlayerInteractor.Reaches(GetComponent<Collider2D>());
    void IClickable.Use() => PlayerInteractor.Take(this);

    void Start()
    {
        if (item != null) look = GroundLook.For(this);
    }

    void OnDestroy()
    {
        if (look != null) Destroy(look.gameObject);
    }

    /// <summary>Called when the player picks it up.</summary>
    public void Taken()
    {
        IsTaken = true;
        if (!string.IsNullOrEmpty(onceId)) StoryFlags.Set(TakenFlag);
    }

    /// <summary>Fly from there to where it lies. A Rare or Unique then has its moment.</summary>
    public void HopFrom(Vector2 from)
    {
        hopFrom = new Vector3(from.x, from.y, Home.z);
        hopAge = 0f;
        transform.position = hopFrom;
        CanTouch(false);
    }

    void Update()
    {
        if (PutDown && Player.Instance != null && Vector2.Distance(Player.Instance.transform.position, Home) > FarAway) PutDown = false;
        if (Landed) return;
        hopAge += Time.deltaTime;
        float t = hopAge / HopTime;
        if (t < 1f)
        {
            transform.position = Vector3.Lerp(hopFrom, Home, t) + Vector3.up * (HopHeight * 4f * t * (1f - t));
            return;
        }
        hopAge = -1f;
        transform.position = Home;
        CanTouch(true);
        if (item.Rarity < Rarity.Rare) return;
        Sfx.Play(item.Rarity == Rarity.Unique ? Sound.DropUnique : Sound.DropRare);
        if (look != null) look.Reveal();
    }

    // In the air it isn't there for the hero, and ItemSpin must not pull it back.
    void CanTouch(bool on)
    {
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = on;
        if (TryGetComponent(out ItemSpin bob)) bob.enabled = on;
    }
}
