using UnityEngine;

/// <summary>The inside of a house in Ashford: its door, and as light or dark as the town outside. <see cref="ShopRoom"/> is Elda's, <see cref="ArmourShop"/> Bertram's, <see cref="InnRoom"/> the inn.</summary>
public abstract class TownRoom : MonoBehaviour
{
    public GameObject doorOpen, doorClosed;

    Camera seenBy;
    Color behind;

    public bool DoorIsOpen
    {
        get => doorOpen.activeSelf;
        set { doorOpen.SetActive(value); doorClosed.SetActive(!value); }
    }

    /// <summary>0 = day, 1 = evening.</summary>
    public float Dark { get; private set; }

    /// <summary>Sets the lights for <see cref="Dark"/>.</summary>
    protected abstract void Shine();

    void Light()
    {
        Dark = Story.Night ? 1f : DayClock.Dark;
        Shine();
    }

    protected virtual void Awake() => Light();

    void Update()
    {
        Light();
        if (seenBy != null || Camera.main == null) return;
        seenBy = Camera.main; // the room fills the view; in other window shapes there is darkness around it
        behind = seenBy.backgroundColor;
        seenBy.backgroundColor = Color.black;
    }

    void OnDestroy() { if (seenBy != null) seenBy.backgroundColor = behind; }
}
