using UnityEngine;

/// <summary>
/// The "Basic attack" spot in the bag, beside the weapon, and THE ONE PLACE that says what the basic attack is. The attack button (left click in WASD
/// mode, right click in Mouse mode) does the tome that lies in the spot. Empty, or that tome still on cooldown: the sword.
/// It sits on the spot itself; built by InventoryUIBuilder.
/// </summary>
public class BasicAttack : MonoBehaviour
{
    public static BasicAttack Instance { get; private set; }

    /// <summary>The one slot.</summary>
    public ItemSlots Slots { get; private set; }

    [Tooltip("Parent of the one slot.")] public Transform slotRow;
    public InventoryManager inventoryManager;

    SlotGridView view;

    /// <summary>What lies in the spot: this copy, with its support tome.</summary>
    public static Item Item => Instance != null && Instance.Slots != null ? Instance.Slots.GetItem(0) : null;

    /// <summary>The tome in the spot, ready or not. Null = the sword.</summary>
    public static Tome Tome => Tome.Of(Item);

    /// <summary>What the attack button does now: this tome, or null for a swing of the sword.</summary>
    public static Tome ReadyTome
    {
        get
        {
            var caster = SkillCaster.Instance;
            if (Tome == null || caster == null || !caster.Movement.HasWeapon) return null;
            var own = caster.Own(Item);
            return own.Holds || caster.SecondsLeft(own) <= 0f && own.CanStart ? own : null;
        }
    }

    /// <summary>The window is closed when the game starts, so InventoryManager calls this.</summary>
    public void Begin()
    {
        Instance = this;
        Slots = new ItemSlots(1, 1);
        view = new SlotGridView(SlotGridView.ChildrenOf(slotRow), _ => Clicked(), hand: inventoryManager.Hand);
        Slots.SlotChanged += i => view.Refresh(Slots, i);
        view.RightClicked = _ => inventoryManager.TakeSupportOut(Slots, 0);
        view.RefreshAll(Slots);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Clicked()
    {
        if (GameInput.MoveStackModifier) { Slots.MoveStackTo(0, inventoryManager.AddItem); return; }
        var hand = inventoryManager.Hand;
        bool page = Support.Of(hand.Item) != null && Tome.Of(Slots.GetItem(0)) != null;
        if (!hand.IsEmpty && Tome.Of(hand.Item) == null && !page) { Sfx.Play(Sound.Refused); return; }
        if (!Slots.ClickWithHand(0, hand)) Sfx.Play(Sound.Refused);
    }

    // The empty spot says what it is for.
    bool told;
    void Update()
    {
        bool tell = Slots != null && Slots.IsEmpty(0) && !StoryScene.HandsOff && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)slotRow, GameInput.PointerPosition, null);
        if (tell) TipBox.Show(new[] { GameInput.AttackKey }, "Basic attack: sword. Drag a skill tome here to use it instead");
        else if (told) TipBox.Hide();
        told = tell;
    }

    void OnDisable() { if (told) TipBox.Hide(); told = false; }
}
