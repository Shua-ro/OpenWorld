using UnityEngine;

/// <summary>
/// Elda as a merchant: behind her counter for good once Old Gulper is gone (<see cref="EldaShopScene"/> adds it to her).
/// F within reach, or a click in Mouse mode. Opens <see cref="TradeWindow"/>.
/// </summary>
public class EldaMerchant : MonoBehaviour, IClickable
{
    Rect reach;          // where his feet must be
    Vector2 stand, feet; // where a click sends him, and hers
    float size = 1f;

    public void Set(Rect reach, Vector2 stand, Vector2 feet, float size)
    {
        this.reach = reach;
        this.stand = stand;
        this.feet = feet;
        this.size = size;
    }

    bool InReach => Player.Instance != null && reach.Contains(Player.Instance.transform.position + Vector3.down * (0.4375f * Player.Instance.transform.localScale.y));

    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    bool IClickable.CanClick => Player.Instance != null && !StoryScene.Running;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, feet, 0.5f * size, 1.7f * size);
    Vector2 IClickable.Spot => Clickables.OverFeet(stand);
    bool IClickable.InReach => InReach;
    void IClickable.Use() => OpenTradeWindow();

    void Update()
    {
        if (GamePause.IsPaused || GamePause.JustEnded || StoryScene.Running || !GameInput.InteractPressed || PlayerInteractor.KeyTarget != null || !InReach) return;
        OpenTradeWindow();
    }

    void OpenTradeWindow()
    {
        if (TradeWindow.Instance != null) TradeWindow.Instance.Open();
        else Debug.LogError("[Trade] No trade window: run Tools > OpenWorld > Build Trade Window.", this);
    }
}
