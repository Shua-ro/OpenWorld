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
    /// <summary>The class being played.</summary>
    public Hero Hero { get; private set; }
    /// <summary>False if the last try didn't reach the disk.</summary>
    public bool LastSaveWorked { get; private set; } = true;

    /// <summary>Wins against Old Gulper since his Unique last dropped: see LootRules.</summary>
    public int WinsWithoutTooth { get; set; }

    float seconds, nextSave;
    Vector2 safeSpot; // where the hero last stood without having been hit for a while
    List<SaveData.Stack> unknown = new();
    readonly List<(Item item, int count)> homeless = new(); // from a loaded save, with no free slot: put at the hero's feet on arrival

    void Awake() => Instance = this;

    void OnDestroy() => Stop();

    /// <summary>From now on this game is saved in <paramref name="slot"/>.</summary>
    public void Begin(int slot, float secondsPlayed, Hero hero)
    {
        Stop();
        Slot = slot;
        seconds = secondsPlayed;
        Hero = hero;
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
    public void Arrived(Vector2 at)
    {
        safeSpot = at;
        foreach (var (item, count) in homeless) ItemDropper.Spawn(item, at, count);
        homeless.Clear();
        Soon();
    }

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
            heroName = HeroName.Value,
            hero = (int)Hero,
            zone = Zones.Current,
            position = safeSpot,
            portal = TownPortal.Trip ?? new PortalTrip(),
            level = player.Experience.currentLevel,
            exp = player.Experience.currentExp,
            life = player.Health.CurrentHealth,
            strength = player.Stats.Get(Stat.Strength),
            dexterity = player.Stats.Get(Stat.Dexterity),
            intellect = player.Stats.Get(Stat.Intellect),
            skills = PlayerSkills.Instance.TakenIds(),
            unknown = unknown,
            winsWithoutTooth = WinsWithoutTooth,
            bossFell = BossRoom.Fell,
            guild = GuildGates.Book,
            gold = Money.Amount,
            day = DayClock.Today.Index,
            minute = DayClock.Minute,
            flags = StoryFlags.All(),
            followed = Quests.FollowedId,
            drops = Zones.AllDrops(),
        };
        if (RespawnManager.IsDying) // quit on the death screen: you had already come back
        {
            GameObject spawn = GameObject.FindWithTag("RespawnPoint");
            if (BossRoom.Fight != null) data.position = BossRoom.Fight.Entry;
            else if (spawn != null) data.position = spawn.transform.position;
            data.life = player.Health.maxHealth;
            if (RespawnManager.SendsHome) // that is in Ashford, and the visit is over
            {
                data.zone = TownPortal.Town;
                data.position = TownPortal.BesideStone;
                data.drops.RemoveAll(d => d.zone == Zones.Current);
                data.flags.Remove(BossRoom.FirstBoss + BossRoom.StillBeaten);
                data.guild = GuildGates.AsIfHome();
            }
        }

        Copy(bag.Slots, data.bag);
        Copy(hotbar.Slots, data.hotbar);
        Copy(hotbar.PotionSlots, data.potions);
        if (BasicAttack.Instance != null) Copy(BasicAttack.Instance.Slots, data.basic);
        if (!bag.Hand.IsEmpty) data.bag.Add(StackOf(-1, bag.Hand.Item, bag.Hand.Count));

        var equipment = FindAnyObjectByType<EquipmentManager>(FindObjectsInactive.Include);
        foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
        {
            Item item = slot != EquipSlot.None && equipment != null ? equipment.GetEquipped(slot) : null;
            if (item != null) data.worn.Add(StackOf((int)slot, item, 1));
        }
        return data;
    }

    static void Copy(ItemSlots from, List<SaveData.Stack> to)
    {
        for (int i = 0; i < from.Count; i++)
            if (!from.IsEmpty(i)) to.Add(StackOf(i, from.GetItem(i), from.GetCount(i)));
    }

    static SaveData.Stack StackOf(int slot, Item item, int count) =>
        new SaveData.Stack { slot = slot, item = item.itemName, count = count, roll = SaveData.Roll.Of(item) };

    // ------------------------------------------------------------ data -> game

    /// <summary>Puts a saved game back. The UI scene must be up; the zone is loaded afterwards.</summary>
    public void Restore(SaveData data)
    {
        unknown = new List<SaveData.Stack>();
        StoryFlags.Load(data.flags);
        Quests.LoadFollowed(data.followed);
        HeroName.Set(data.heroName);
        Zones.LoadDrops(data.drops);
        TownPortal.Load(data.portal);
        WinsWithoutTooth = data.winsWithoutTooth;
        BossRoom.Fell = data.bossFell;
        Money.Set(data.gold);
        GuildGates.Load(data.guild);
        DayClock.Set(new GameDate(data.day), data.minute);

        var player = Player.Instance;
        player.Experience.Restore(data.level, data.exp);
        player.Stats.Restore(player.Experience.currentLevel, data.strength, data.dexterity, data.intellect);
        PlayerSkills.Instance.Restore(player.Experience.currentLevel, data.skills);

        var equipment = FindAnyObjectByType<EquipmentManager>(FindObjectsInactive.Include);
        // First everything into its own slot, then what found no place.
        var left = new List<(Item item, int count)>();
        foreach (var worn in data.worn)
        {
            Item item = ItemLookup.Make(worn.item, worn.roll);
            if (item == null) Unknown(worn);
            else if (equipment == null || !equipment.AddEquipment(item)) left.Add((item, 1));
        }
        player.Health.Restore(data.life); // after everything that sets the maximum: stats, skills, gear
        Put(data.hotbar, HotbarManager.Instance.Slots, left);
        Put(data.potions, HotbarManager.Instance.PotionSlots, left);
        Put(data.basic, BasicAttack.Instance != null ? BasicAttack.Instance.Slots : null, left);
        Put(data.bag, InventoryManager.Instance.Slots, left);
        Put(data.craft, null, left); // older saves had a grid of nine slots: now the bag or at the hero's feet
        Put(data.unknown, null, left); // maybe they exist again

        homeless.Clear();
        foreach (var (item, count) in left)
        {
            int over = 0;
            for (int i = 0; i < count; i++)
            {
                Item one = item.IsGear ? item.Copy() : item;
                if (HotbarManager.Instance.AddItem(one)) continue;
                if (one.IsGear) homeless.Add((one, 1)); // never lost
                else over++;
            }
            if (over > 0) homeless.Add((item, over));
        }
    }

    void Put(List<SaveData.Stack> stacks, ItemSlots slots, List<(Item, int)> left)
    {
        foreach (var stack in stacks)
        {
            Item item = ItemLookup.Make(stack.item, stack.roll);
            if (item == null) { Unknown(stack); continue; }

            int placed = 0;
            if (slots != null && slots.Takes(item) && stack.slot >= 0 && stack.slot < slots.Count && slots.IsEmpty(stack.slot))
            {
                placed = Mathf.Min(stack.count, slots.StackLimit(item)); // swords from a version 1 save may be in stacks
                slots.Set(stack.slot, item, placed);
            }
            if (stack.count > placed) left.Add((item, stack.count - placed));
        }
    }

    void Unknown(SaveData.Stack stack)
    {
        unknown.Add(stack);
        Debug.LogWarning($"[Save] '{stack.item}' x{stack.count} isn't in Resources/Items. Kept in the save file.");
    }
}
