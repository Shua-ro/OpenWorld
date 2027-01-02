using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// A chest: stand next to it and press F. Gives its item once and stays open,
/// also after leaving the zone and loading a save.
/// </summary>
public class Chest : MonoBehaviour, IClickable
{
    [Tooltip("Any unique name. Needed: it is how the game remembers this chest was opened.")]
    public string onceId;
    [Tooltip("Its ItemPickup holds the item.")]
    public GameObject itemPrefab;
    public int amount = 1;
    [Tooltip("How close the player must stand (an oval, a little below the middle).")]
    public Vector2 reach = new Vector2(1.3f, 1.2f);

    [Header("Set by the builder")]
    public SpriteRenderer body;
    public Sprite closed, open;
    public SpriteRenderer loot;      // the item's icon, rising out of the chest
    public GameObject label;
    public TMP_Text labelText;
    public SpriteRenderer labelPlate;

    const float LabelY = 1.5f, NameY = 2.8f, LootFrom = 0.9f, LootTo = 1.9f, LootTime = 0.4f;

    static int nearFrame = -9; // when the hero last stood at a closed one
    /// <summary>F belongs to a chest now.</summary>
    public static bool HeroIsAtOne => Time.frameCount - nearFrame <= 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => nearFrame = -9;

    string OpenedFlag => "Chest_" + onceId + GuildGates.Mark(gameObject.scene.name);

    Item item;
    bool opened;
    string refusal;  // why it stayed closed
    float refusalUntil;
    string words;    // what the plate is sized for

    void Start()
    {
        if (string.IsNullOrEmpty(onceId)) Debug.LogError("[Chest] onceId is empty: give this chest a unique name.", this);
        var pickup = itemPrefab != null ? itemPrefab.GetComponent<ItemPickup>() : null;
        if (pickup == null) Debug.LogError("[Chest] itemPrefab has no ItemPickup.", this);
        else item = pickup.item.IsGear ? pickup.item.Copy() : pickup.item;

        opened = StoryFlags.Has(OpenedFlag);
        Show(opened ? open : closed);
        loot.enabled = false;
        label.SetActive(false);
    }

    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    bool IClickable.CanClick => !opened && item != null;
    bool IClickable.IsUnder(Vector2 point) => body.bounds.Contains(new Vector3(point.x, point.y, body.bounds.center.z));
    Vector2 IClickable.Spot => transform.position;
    bool IClickable.InReach => PlayerIsNear();
    void IClickable.Use() => Open();

    void Update()
    {
        if (opened) return;
        if (RespawnManager.IsDying) { label.SetActive(false); return; }
        if (item == null) return;

        bool near = PlayerIsNear();
        if (near) nearFrame = Time.frameCount;
        bool refused = Time.time < refusalUntil;
        bool show = (near || refused) && !GamePause.IsPaused;
        label.SetActive(show);
        if (show)
        {
            SetText(refused ? refusal : GameInput.InteractKey + "  Open");
            SetLabelY(LabelY);
        }

        if (!near || GamePause.IsPaused || !GameInput.InteractPressed) return;
        var dialogue = DialogueSystem.Instance;
        if (dialogue != null && dialogue.ClosedFrame == Time.frameCount) return; // the F that closed it
        Open();
    }

    bool PlayerIsNear()
    {
        if (Player.Instance == null) return false;
        Vector2 d = Player.Instance.transform.position - (transform.position + Vector3.down * 0.2f);
        d /= reach;
        return d.sqrMagnitude < 1f;
    }

    void Open()
    {
        if (HotbarManager.Instance == null) return;
        if (HotbarManager.Instance.TooManyPotions(item, amount))
        {
            Refuse("You can carry " + HotbarManager.MaxPotions + " potions");
            return;
        }
        if (!HotbarManager.Instance.AddItem(item, amount))
        {
            Refuse("Your bag is full");
            return;
        }

        opened = true;
        Sfx.Play(Sound.Chest);
        // Story/tutorial hooks, as for items picked up off the ground.
        if (item.equipSlot != EquipSlot.None) StoryFlags.Set("Picked_" + item.equipSlot);
        StoryFlags.Set(OpenedFlag);
        Show(open);
        StartCoroutine(ShowLoot());
    }

    // Says why above the chest for a moment.
    void Refuse(string why)
    {
        Sfx.Play(Sound.Refused);
        refusal = why;
        refusalUntil = Time.time + 1.5f;
    }

    IEnumerator ShowLoot()
    {
        label.SetActive(true);
        SetText(amount > 1 ? item.Label + " x" + amount : item.Label);
        SetLabelY(NameY);
        loot.sprite = item.icon;
        loot.enabled = true;

        for (float age = 0f; age < LootTime; age += Time.deltaTime)
        {
            float left = 1f - age / LootTime;
            SetLootY(Mathf.Lerp(LootFrom, LootTo, 1f - left * left));
            yield return null;
        }
        SetLootY(LootTo);
        yield return new WaitForSeconds(1.8f - LootTime);

        loot.enabled = false;
        label.SetActive(false);
    }

    // The open chest is taller: both stand on the same spot.
    void Show(Sprite sprite)
    {
        body.sprite = sprite;
        body.transform.localPosition = new Vector3(-sprite.bounds.center.x, -sprite.bounds.min.y);
    }

    // The plate behind the words is as wide as they are.
    void SetText(string text)
    {
        if (text == words) return;
        labelText.text = words = text;
        labelText.ForceMeshUpdate();
        labelPlate.size = new Vector2(Mathf.Ceil(labelText.preferredWidth * 32f + 14f) / 32f, labelPlate.size.y);
    }

    void SetLabelY(float y)
    {
        Vector3 p = label.transform.localPosition;
        label.transform.localPosition = new Vector3(p.x, y, p.z);
    }

    void SetLootY(float y)
    {
        Vector3 p = loot.transform.localPosition;
        loot.transform.localPosition = new Vector3(p.x, y, p.z);
    }
}
