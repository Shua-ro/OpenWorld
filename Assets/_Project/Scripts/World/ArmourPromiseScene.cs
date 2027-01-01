using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "As in Earned" (Armour_Promise_Script.md): Elda pays her promise. Vest, trousers and cape lie on her counter, he puts them on, asks his question at the
/// door and leaves; she stays with a dream. Talks/AsInEarned/AsInEarned_1. It begins by itself when he comes in, if his bag has room for what he wears now.
/// The items, his new look and the flags come only at the very end, so a game closed halfway starts it again. Placed by Tools > OpenWorld > Ashford > Build Armour Promise.
/// </summary>
public class ArmourPromiseScene : StoryScene
{
    /// <summary>He wears her armour: his look (<see cref="HeroOutfits"/>) and his wide portraits.</summary>
    public const string Dressed = "AsInEarned_Dressed";
    /// <summary>The scene counts for Elda's affinity by itself (<see cref="Affinity.ListenedFlag"/>).</summary>
    public const string Counts = "Promise";

    /// <summary>What she gives him, each with its one fixed line.</summary>
    public static readonly (string item, LineKind line, int value)[] Gifts =
    {
        ("TravellersVest", LineKind.Life, 20), ("TravellersTrousers", LineKind.MoveSpeed, 4), ("TravellersCape", LineKind.Dodge, 2),
    };

    public EldaShopScene shop;
    [Tooltip("The three pieces on the counter.")]
    public SpriteRenderer pieces;
    [Tooltip("The dream: he walks away from her.")]
    public Sprite[] dream;
    [Tooltip("His root before the door, and in it.")]
    public Vector2 atDoor, outside;

    const float DreamStep = 0.2f, DreamFade = 0.5f;

    readonly List<SpriteRenderer> hidden = new();
    bool playing, tip, writes;

    static bool Due => Story.IsDue("AsInEarned_Armour");
    float Pace => 1.6f * shop.people;

    void Awake()
    {
        pieces.enabled = Due;
        if (!Due) return;
        Talks.Prepare("AsInEarned_1");
        StoryFlags.Early.Add(RankStory.Earned); // her wide portraits
        if (Missing() == 0) Running = playing = true; // before the screen fades in
    }

    IEnumerator Start()
    {
        if (!Due) yield break;
        yield return Arrival(() => { if (playing) Waypoint.MovePlayer(shop.street.arriveSpot); });
        if (!playing)
        {
            while (Missing() > 0 || !NothingElse || TradeWindow.IsOpen || InventoryManager.Instance.IsOpen)
            {
                int missing = Missing();
                bool show = missing > 0 && NothingElse && !TradeWindow.IsOpen && !InventoryManager.Instance.IsOpen;
                if (show) TipBox.Show(null, $"Your bag is full. Make room for {missing} piece{(missing == 1 ? "" : "s")} of armour.");
                else if (tip) TipBox.Hide();
                tip = show;
                yield return null;
            }
            if (tip) TipBox.Hide();
            tip = false;
            Running = playing = true;
            Hero.Movement.Lead(Vector2.zero);
            yield return ScreenFade.To(1f, 0.3f);
            Waypoint.MovePlayer(shop.street.arriveSpot);
            yield return ScreenFade.To(0f, 0.3f);
        }
        yield return Skippable(Play(), "AsInEarned_1_Skip", costs: Affinity.Elda, scene: Counts);
        if (!Skipped) yield return ScreenFade.To(1f, 0.8f);
        PutOn();
        StoryFlags.Set(Dressed);
        StoryFlags.Set(RankStory.Earned);
        if (!StoryFlags.Has(Affinity.SkippedFlag(Affinity.Elda, Counts))) StoryFlags.Set(Affinity.ListenedFlag(Affinity.Elda, Counts)); // shown outside
        if (!Zones.Travel(shop.street.zone, shop.street.arriveAt, hidden)) // else control comes back when this zone goes
        {
            Waypoint.Show(hidden);
            Waypoint.MovePlayer(shop.street.arriveSpot);
            ScreenFade.Set(0f);
            GiveBack();
        }
    }

    IEnumerator Play()
    {
        yield return Wait(0.4f);
        yield return WalkHero(shop.heStarts, Pace);
        yield return WalkHero(shop.heTalks, Pace);
        Stand(Vector2.up);
        yield return Wait(0.4f);
        yield return Say("AsInEarned_1_Armour");
        yield return Silence(1.6f); // he looks at it and doesn't touch it
        yield return Say("AsInEarned_1_Well");
        yield return ScreenFade.To(1f, 0.4f);
        Sfx.Play(Sound.Rummage);
        pieces.enabled = false;
        StoryFlags.Early.Add(Dressed);
        yield return Wait(0.9f);
        Sfx.Play(Sound.Lock, 0.6f); // the last buckle
        yield return Wait(0.5f);
        Stand(Vector2.down); // so that we see it
        yield return ScreenFade.To(0f, 0.5f);
        yield return Wait(1.1f);
        Stand(Vector2.up);
        yield return Wait(0.3f);
        yield return Say("AsInEarned_1_Fits");

        yield return Wait(0.4f);
        shop.ledger.sprite = shop.ledgerBlank;
        shop.ledger.enabled = true;
        Sfx.Play(Sound.Page, 0.8f);
        shop.Lean(true);
        writes = true;
        Beside(Writes());
        yield return Wait(0.8f);
        Stand(Vector2.down); // the strap is already tight
        Sfx.Play(Sound.Lock, 0.35f);
        yield return Silence(1.1f);
        Stand(Vector2.up);
        yield return Say("AsInEarned_1_Else");

        yield return Wait(0.3f);
        yield return WalkHero(shop.heStarts, Pace);
        yield return WalkHero(atDoor, Pace);
        Stand(Vector2.down);
        yield return Silence(1f);
        yield return Say("AsInEarned_1_Nice");
        writes = false; // her hand stops
        shop.elda.keepsFace = "sad";
        yield return Silence(2.6f);
        yield return Say("AsInEarned_1_Okay");

        shop.room.DoorIsOpen = true;
        Sfx.Play(Sound.Door, 0.6f);
        Sfx.Play(Sound.ShopBell);
        yield return WalkHero(outside, Pace);
        Hero.Movement.Lead(Vector2.zero);
        foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        yield return Silence(1.5f);
        shop.elda.keepsFace = null;
        yield return Say("AsInEarned_1_Why");
        yield return Dream();
        Sfx.Play(Sound.ShopBell, 0.4f); // the door is still swinging shut
        yield return Wait(0.7f);
        shop.room.DoorIsOpen = false;
        Sfx.Play(Sound.Door);
        yield return Silence(1f);
        yield return Say("AsInEarned_1_Stopped");
        yield return Silence(1f);
    }

    static void Stand(Vector2 way)
    {
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(way);
    }

    // Her arm goes over the page until she stops.
    IEnumerator Writes()
    {
        Vector3 rest = shop.arms.transform.position;
        for (int i = 0; writes; i++)
        {
            bool line = i % 14 < 9; // then she thinks
            shop.arms.transform.position = rest + Vector3.right * (line && i % 2 == 0 ? 2f / 48f : 0f);
            yield return Wait(0.11f);
        }
        shop.arms.transform.position = rest;
    }

    // Under the words, which Film is not. The picture ends with the last step.
    IEnumerator Dream()
    {
        if (dream == null || dream.Length == 0) yield break;
        var canvas = new GameObject("Dream").AddComponent<Canvas>();
        canvas.transform.SetParent(transform, false); // gone with the scene, whatever happens
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var view = new GameObject("View").AddComponent<Image>();
        view.transform.SetParent(canvas.transform, false);
        view.raycastTarget = false;
        var fit = view.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = dream[0].rect.width / dream[0].rect.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        bool said = false;
        float all = dream.Length * DreamStep;
        for (float t = 0f; t < all; t += Time.unscaledDeltaTime)
        {
            view.sprite = dream[Mathf.Min((int)(t / DreamStep), dream.Length - 1)];
            view.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Min(t, all - t) / DreamFade));
            if (!said && t > 0.5f) { said = true; Beside(Say("AsInEarned_1_Dream")); }
            yield return null;
        }
        Destroy(canvas.gameObject);
        while (DialogueSystem.Instance.IsOpen) yield return null;
    }

    // ------------------------------------------------------------ the items

    static EquipmentManager Worn => FindAnyObjectByType<EquipmentManager>(FindObjectsInactive.Include); // its window is mostly closed

    /// <summary>A gift as he gets it.</summary>
    public static Item Make((string item, LineKind line, int value) gift) =>
        ItemLookup.FindItem(gift.item).With(Rarity.Magic, "", new[] { new ItemLine { kind = gift.line, strength = LineStrength.Good, value = gift.value } });

    /// <summary>How many free places his bag lacks for the armour he takes off.</summary>
    static int Missing()
    {
        var worn = Worn;
        var bag = InventoryManager.Instance != null ? InventoryManager.Instance.Slots : null;
        if (worn == null || bag == null) return 0;
        int off = Gifts.Count(g => worn.GetEquipped(ItemLookup.FindItem(g.item).equipSlot) != null), free = Enumerable.Range(0, bag.Count).Count(bag.IsEmpty);
        return Mathf.Max(0, off - free);
    }

    static void PutOn()
    {
        var worn = Worn;
        foreach (var gift in Gifts)
        {
            Item piece = Make(gift), old = worn.GetEquipped(piece.equipSlot);
            worn.Replace(piece.equipSlot, piece);
            if (old != null && !InventoryManager.Instance.AddItem(old)) ItemDropper.DropAtFeet(old, 1); // can't be: there was room
        }
    }

    // ------------------------------------------------------------ the end

    void GiveBack()
    {
        playing = false;
        GiveControl();
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDestroy()
    {
        StoryFlags.Early.Clear(); // the real flags are set by now, or it starts again
        if (tip) TipBox.Hide();
        if (playing) GiveBack();
    }
}
