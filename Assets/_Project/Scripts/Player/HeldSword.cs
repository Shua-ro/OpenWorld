using UnityEngine;

/// <summary>
/// The sword in the hero's hand: a second sprite over the body. It shows the cell with the same
/// number as the body's current sprite, from the sheet of the equipped weapon. No weapon, no sword.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(-10)] // before the afterimage trail copies it
public class HeldSword : MonoBehaviour
{
    public SpriteRenderer body;
    [Tooltip("For a weapon without its own in-hand sprites")] public Sprite[] defaultSprites;

    public SpriteRenderer Renderer { get; private set; }
    /// <summary>While the body shows special cells: the sheet that belongs to them (empty = no sword). Null = the weapon's own.</summary>
    public Sprite[] Instead { get; set; }
    Sprite bodySprite;
    int cell = -1;

    void Awake() => Renderer = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        var weapon = PlayerCombatStats.Instance != null ? PlayerCombatStats.Instance.CurrentWeapon : null;
        if (body.sprite != bodySprite)
        {
            bodySprite = body.sprite;
            // Body sprites are named Body_0 to Body_67.
            if (bodySprite == null || !int.TryParse(bodySprite.name.Substring(bodySprite.name.LastIndexOf('_') + 1), out cell)) cell = -1;
        }

        var sheet = Instead != null ? Instead : weapon == null ? null : weapon.handSprites != null && weapon.handSprites.Length > 0 ? weapon.handSprites : defaultSprites;
        // Follows the body, so hiding the hero (altar, death) hides the sword too.
        bool shown = sheet != null && body.enabled && cell >= 0 && cell < sheet.Length;
        Renderer.enabled = shown;
        if (shown) Renderer.sprite = sheet[cell];
    }
}
