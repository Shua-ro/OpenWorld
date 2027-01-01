using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The area around the player that picks up items and lets you talk to NPCs (F).
/// Most things are picked up by walking over them; plain gear that was dropped waits for F, and so does what he just put down.
/// (This used to be "InteractablePlayerAreaCollider".)
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    /// <summary>What F would pick up now, or null.</summary>
    public static ItemPickup KeyTarget { get; private set; }

    static PlayerInteractor instance;
    /// <summary>He is close enough to use this item or talk to this person.</summary>
    public static bool Reaches(Collider2D thing) => instance != null && thing != null && instance.area.IsTouching(thing);
    /// <summary>He was sent to it with the mouse.</summary>
    public static void Take(ItemPickup pickup) { if (instance != null && !pickup.IsTaken && HotbarManager.Instance != null) instance.PickUp(pickup); }

    /// <summary>The others of a loot name's line, after its first: all but those behind a wall, until one is refused.</summary>
    public static void TakeLine(List<ItemPickup> line)
    {
        if (instance == null || line == null || HotbarManager.Instance == null) return;
        foreach (var pickup in line)
        {
            if (pickup == null || pickup.IsTaken || !pickup.Landed || ItemDropper.IsBlocked(instance.transform.position, pickup.Home)) continue;
            if (!instance.PickUp(pickup, silent: true)) return;
        }
    }

    Collider2D area;
    Collider2D nearbyNpc;
    readonly List<ItemPickup> waiting = new(); // in reach, but they need F, or a scene plays

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { KeyTarget = null; instance = null; }

    void Awake()
    {
        instance = this;
        area = GetComponent<Collider2D>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Npc")) { nearbyNpc = other; return; }
        if (!other.CompareTag("Item")) return;

        ItemPickup pickup = other.GetComponent<ItemPickup>();
        if (pickup == null || pickup.IsTaken || HotbarManager.Instance == null) return;
        if (!pickup.NeedsKey && !StoryScene.Running) PickUp(pickup); // in a scene he only walks past it
        else if (!waiting.Contains(pickup)) waiting.Add(pickup);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other == nearbyNpc) nearbyNpc = null;
        else if (other.TryGetComponent(out ItemPickup pickup)) { waiting.Remove(pickup); pickup.PutDown = false; }
    }

    // As many as fit; the rest stays on the ground. True if all of it went.
    public bool PickUp(ItemPickup pickup, bool silent = false)
    {
        var hotbar = HotbarManager.Instance;
        string refused = null;
        int before = pickup.count;
        // A basic attack tome goes straight into its spot if that is empty.
        if (pickup.count > 0 && Tome.Of(pickup.item) is { basic: true } && BasicAttack.Instance != null && BasicAttack.Item == null)
        {
            BasicAttack.Instance.Slots.Set(0, pickup.item, 1);
            pickup.count--;
        }
        while (pickup.count > 0 && refused == null)
        {
            if (hotbar.TooManyPotions(pickup.item)) refused = "You can carry " + HotbarManager.MaxPotions + " potions";
            else if (!hotbar.AddItem(pickup.item)) refused = "Your bag is full";
            else pickup.count--;
        }

        // Story/tutorial hooks, e.g. "Picked_Weapon" starts the equip tip.
        if (pickup.count < before && pickup.item.equipSlot != EquipSlot.None) StoryFlags.Set("Picked_" + pickup.item.equipSlot);
        if (pickup.count == 0)
        {
            pickup.Taken();
            waiting.Remove(pickup);
            Destroy(pickup.gameObject);
            if (!silent) Sfx.Play(Sound.Pickup);
            return true;
        }
        Refuse(refused);
        return false;
    }

    // It stays on the ground.
    void Refuse(string why)
    {
        Vector3 at = Player.Instance != null ? Player.Instance.transform.position : transform.position;
        FloatingText.Show(at + new Vector3(0f, 1.1f), why, new Color32(220, 220, 225, 255));
        Sfx.Play(Sound.Refused);
    }

    // Input is read in Update (not the physics step) so one F press does one thing, exactly once.
    void Update()
    {
        KeyTarget = null;
        var dialogue = DialogueSystem.Instance;
        if (dialogue != null && (dialogue.IsOpen || dialogue.ClosedFrame == Time.frameCount)) return; // the F that closed it
        if (GamePause.IsPaused || RespawnManager.IsDying || StoryScene.HandsOff) return; // the bag or skill tree is open
        if (nearbyNpc != null)
        {
            if (dialogue != null && GameInput.InteractPressed) dialogue.EnterDialogue(nearbyNpc);
            return;
        }
        if (waiting.Count == 0 || HotbarManager.Instance == null || Chest.HeroIsAtOne || Waypoint.HeroIsOnOne) return; // F is theirs

        waiting.RemoveAll(p => p == null || p.IsTaken);
        if (waiting.Find(p => !p.NeedsKey) is { } passed) { waiting.Remove(passed); PickUp(passed); } // he still stands on it after a scene
        float nearest = float.MaxValue;
        foreach (var pickup in waiting)
        {
            float far = (pickup.Home - transform.position).sqrMagnitude;
            if (far < nearest) { nearest = far; KeyTarget = pickup; }
        }
        if (KeyTarget == null || !GameInput.InteractPressed) return;
        var line = LootNames.LineOf(KeyTarget);
        if (!PickUp(KeyTarget)) return;
        line.RemoveAll(p => p == null || !Reaches(p.GetComponent<Collider2D>()));
        TakeLine(line);
    }
}
