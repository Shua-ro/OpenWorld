using UnityEngine;

/// <summary>
/// A skill tome: an item in the hotbar whose number does a move. Each one is a small class in this folder, with its words, numbers
/// and move; <see cref="SkillCaster"/> has the keys, the cooldowns and what the moves share. How to add one: ARCHITECTURE.md, "How to add".
/// </summary>
public abstract class Tome
{
    /// <summary>One of each. The hero gets his own (SkillCaster), so nothing that runs outlives him.</summary>
    public static Tome[] Make() => new Tome[] { new ChargedSlash(), new CrescentWave(), new Whirlwind() };

    /// <summary>Only for the words, the cooldown and the colour.</summary>
    public static readonly Tome[] All = Make();

    public static Tome Of(Item item) => item == null || !item.isTome ? null : System.Array.Find(All, t => t.item == item.itemName);

    public string item;   // the item's name: in save files, never rename
    public string label;
    public float damage;  // the number the tooltip is about, in normal sword swings
    public string damageWords = "Damage";
    public float cooldown;
    public Color32 color;

    /// <summary>For the tooltip, one row per line; the second says the damage.</summary>
    public abstract string Words(float power);

    /// <summary>Of the copy he uses (its support tomes): how much its damage and its cooldown are multiplied by.</summary>
    public float Power = 1f, Wait = 1f;

    /// <summary>Set before anything below is called.</summary>
    public SkillCaster hero;

    /// <summary>The key goes down, and he is free to use it. False = it didn't start. Call hero.Used(this) when it really happens.</summary>
    public abstract bool Press();
    /// <summary>It goes on after Press. No other tome starts meanwhile.</summary>
    public virtual bool Running => false;
    /// <summary>He turns round and round.</summary>
    public virtual bool Spins => false;
    /// <summary>Every frame while Running.</summary>
    public virtual void Tick(float dt) { }
    /// <summary>The key is let go while Running.</summary>
    public virtual void Release() { }
    /// <summary>Death, a story scene or another zone: drop it.</summary>
    public virtual void Stop() { }
}
