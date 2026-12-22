using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Saves the running game by itself and puts a saved one back. Zones adds this component.
/// It saves shortly after a story event, a level up or arriving somewhere, every 15 seconds, and when quitting; never while
/// travelling, dying or talking (a talk that was cut off simply plays again).
///
/// Something new to remember? Add a field to SaveData, fill it in Capture, put it back in Restore.
/// One-time story things don't need that: set a flag in StoryFlags.
/// </summary>
public class SaveGame : MonoBehaviour
{
    public static SaveGame Instance { get; private set; }

    const float Every = 15f, After = 0.5f;

    /// <summary>The slot being played, or -1: nothing is saved (title screen, or playing a scene from the editor).</summary>
    public int Slot { get; private set; } = -1;
    /// <summary>False if the last try didn't reach the disk.</summary>
    public bool LastSaveWorked { get; private set; } = true;

    float seconds, nextSave;
    Vector2 safeSpot; // where the hero last stood without having been hit for a while
    List<SaveData.Stack> unknown = new();

    void Awake() => Instance = this;

    void OnDestroy() => Stop();

    /// <summary>From now on this game is saved in <paramref name="slot"/>.</summary>
    public void Begin(int slot, float secondsPlayed)
    {
        Stop();
        Slot = slot;
        seconds = secondsPlayed;
        LastSaveWorked = true;
        nextSave = Time.unscaledTime + After;
        StoryFlags.Changed += OnFlag;
        Player.Instance.Experience.LeveledUp += OnLevel;
    }

    /// <summary>Stop saving (without saving).</summary>
    public void Stop()
    {
        if (Slot < 0) return;
        Slot = -1;
        StoryFlags.Changed -= OnFlag;
        if (Player.Instance != null) Player.Instance.Experience.LeveledUp -= OnLevel;
    }

    void OnFlag(string flag) => Soon();
    void OnLevel(int level) => Soon();

    /// <summary>Something worth keeping happened. Waits a moment, so a burst of changes is one save.</summary>
    public void Soon() => nextSave = Mathf.Min(nextSave, Time.unscaledTime + After);

    /// <summary>The hero was put somewhere (a new zone, a respawn).</summary>
    public void Arrived(Vector2 at) { safeSpot = at; Soon(); }

    static bool Talking => DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen;

    bool CanSave => Slot >= 0 && Zones.Current != null && !Zones.Travelling && Player.Instance != null && !Talking;

    void Update()
    {
        if (Slot < 0) return;
        seconds += Mathf.Min(Time.unscaledDeltaTime, 1f);
        if (!CanSave || RespawnManager.IsDying) return;
        if (!GamePause.IsPaused && PlayerSkills.Instance.CanReset) safeSpot = Player.Instance.transform.position;
        if (Time.unscaledTime >= nextSave) Save();
    }

    void OnApplicationQuit() => Save();

    /// <summary>Saves now, if this is a moment that can be saved. False = the last autosave stands.</summary>
    public bool Save()
    {
        if (!CanSave) return false;
        nextSave = Time.unscaledTime + Every;
        LastSaveWorked = SaveFiles.Write(Slot, Capture());
        return LastSaveWorked;
    }

    // ------------------------------------------------------------ game -> data

    SaveData Capture()
    {
        var player = Player.Instance;
        var bag = InventoryManager.Instance;
        var hotbar = HotbarManager.Instance;
        var data = new SaveData
        {
            savedAt = DateTime.UtcNow.ToString("s"),
            seconds = seconds,
            zone = Zones.Current,
            position = safeSpot,
            level = player.Experience.currentLevel,
            exp = player.Experience.currentExp,
            life = player.Health.CurrentHealth,
            strength = player.Stats.Get(Stat.Strength),
            dexterity = player.Stats.Get(Stat.Dexterity),
            intellect = player.Stats.Get(Stat.Intellect),
            skills = PlayerSkills.Instance.TakenIds(),
            unknown = unknown,
            flags = StoryFlags.All(),
            drops = Zones.AllDrops(),
        };
        if (RespawnManager.IsDying) // quit on the death screen: you had already come back
        {
            GameObject spawn = GameObject.FindWithTag("RespawnPoint");
            if (spawn != null) data.position = spawn.transform.position;
            data.life = player.Health.maxHealth;
        }

        Copy(bag.Slots, data.bag);
        Copy(hotbar.Slots, data.hotbar);
        var craft = FindAnyObjectByType<CraftingManager>(FindObjectsInactive.Include);
        if (craft != null && craft.Slots != null) Copy(craft.Slots, data.craft);
        if (!bag.Hand.IsEmpty) data.bag.Add(new SaveData.Stack { slot = -1, item = bag.Hand.Item.itemName, count = bag.Hand.Count });

        var equipment = FindAnyObjectByType<EquipmentManager>(FindObjectsInactive.Include);
        foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
        {
            Item item = slot != EquipSlot.None && equipment != null ? equipment.GetEquipped(slot) : null;
            if (item != null) data.worn.Add(new SaveData.Stack { slot = (int)slot, item = item.itemName, count = 1 });
        }
        return data;
    }

    static void Copy(ItemSlots from, List<SaveData.Stack> to)
    {
        for (int i = 0; i < from.Count; i++)
            if (!from.IsEmpty(i)) to.Add(new SaveData.Stack { slot = i, item = from.GetItem(i).itemName, count = from.GetCount(i) });
    }

    // ------------------------------------------------------------ data -> game

    /// <summary>Puts a saved game back. The UI scene must be up; the zone is loaded afterwards.</summary>
    public void Restore(SaveData data)
    {
        unknown = new List<SaveData.Stack>();
        StoryFlags.Load(data.flags);
        Zones.LoadDrops(data.drops);

        var player = Player.Instance;
        player.Experience.Restore(data.level, data.exp);
        player.Stats.Restore(player.Experience.currentLevel, data.strength, data.dexterity, data.intellect);
        PlayerSkills.Instance.Restore(player.Experience.currentLevel, data.skills);
        player.Health.Restore(data.life); // last: the lines above set the maximum

        var equipment = FindAnyObjectByType<EquipmentManager>(FindObjectsInactive.Include);
        foreach (var worn in data.worn)
        {
            Item item = ItemLookup.FindItem(worn.item);
            if (item == null) Unknown(worn);
            else if (equipment == null || !equipment.AddEquipment(item)) Give(item, 1, data);
        }
        Put(data.hotbar, HotbarManager.Instance.Slots, data);
        Put(data.bag, InventoryManager.Instance.Slots, data);
        var craft = FindAnyObjectByType<CraftingManager>(FindObjectsInactive.Include);
        Put(data.craft, craft != null ? craft.Slots : null, data);
        Put(data.unknown, null, data); // maybe they exist again
    }

    void Put(List<SaveData.Stack> stacks, ItemSlots slots, SaveData data)
    {
        foreach (var stack in stacks.OrderBy(s => s.slot < 0)) // what was on the cursor goes last
        {
            Item item = ItemLookup.FindItem(stack.item);
            if (item == null) Unknown(stack);
            else if (slots != null && stack.slot >= 0 && stack.slot < slots.Count && slots.IsEmpty(stack.slot) && stack.count <= slots.MaxStack)
                slots.Set(stack.slot, item, stack.count);
            else Give(item, stack.count, data);
        }
    }

    // Its place is gone or taken: anywhere else, or at the hero's feet. Never lost.
    static void Give(Item item, int count, SaveData data)
    {
        for (; count > 0; count--)
            if (!HotbarManager.Instance.AddItem(item))
                Zones.AddDrop(data.zone, item.itemName, data.position);
    }

    void Unknown(SaveData.Stack stack)
    {
        unknown.Add(stack);
        Debug.LogWarning($"[Save] '{stack.item}' x{stack.count} isn't in the hotbar's Item Database. Kept in the save file.");
    }
}
