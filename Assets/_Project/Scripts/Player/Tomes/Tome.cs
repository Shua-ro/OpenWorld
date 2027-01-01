using UnityEngine;

/// <summary>
/// A skill tome: an item in the hotbar whose number does a move. Each one is a small class in this folder, with its words, numbers
/// and move; <see cref="SkillCaster"/> has the keys, the cooldowns and what the moves share. How to add one: ARCHITECTURE.md, "How to add".
/// </summary>
public abstract class Tome
{
    /// <summary>One of each. The hero gets his own (SkillCaster), so nothing that runs outlives him.</summary>
    public static Tome[] Make() => new Tome[] { new ChargedSlash(), new CrescentWave(), new Whirlwind(), new EmberCut(), new BoltStep() };

    /// <summary>Only for the words, the cooldown and the colour.</summary>
    public static readonly Tome[] All = Make();

    public static Tome Of(Item item) => item == null || !item.isTome ? null : System.Array.Find(All, t => t.item == item.itemName);

    public string item;   // the item's name: in save files, never rename
    public string label;
    public float damage;  // the number the tooltip is about, in normal sword swings
    public string damageWords = "Damage";
    public float cooldown;
    public Color32 color;

    /// <summary>Of its hits. Null = the sword's.</summary>
    public Element? element;
    /// <summary>Made for the Basic attack spot.</summary>
    public bool basic;
    /// <summary>False: it can't do anything now, so from the Basic attack spot the sword swings.</summary>
    public virtual bool CanStart => true;
    /// <summary>What he is told when its key is pressed and it can't start.</summary>
    public virtual string CannotStart => "Not now";
    /// <summary>The attack button waits a moment for it.</summary>
    public virtual bool Holds => false;
    /// <summary>Seconds until ready again, with this much more wait from support tomes.</summary>
    public virtual float WaitSeconds(float wait) => cooldown * wait;
    /// <summary>Every frame, running or not.</summary>
    public virtual void Update() { }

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
