using System.Collections;
using UnityEngine;

/// <summary>
/// Somebody in Ashford who trades: Elda behind her counter (<see cref="EldaShopScene"/> adds it to her) and Bertram in
/// the armour shop (ArmourShopBuilder). F within reach, or a click in Mouse mode. Opens <see cref="TradeWindow"/>,
/// but only once <see cref="Trade.IsOpen"/>: before the boots nothing happens.
/// </summary>
public class TownMerchant : MonoBehaviour, IClickable
{
    [Tooltip("The name in Trade.All.")]
    public string merchant = "Elda";
    [Tooltip("Where his feet must be, in the world.")]
    public Rect reach;
    [Tooltip("Where a click sends him, and the feet of the merchant.")]
    public Vector2 stand, feet;
    public float size = 1f;

    [Header("Said once, before the window opens for the first time")]
    [Tooltip("Empty: the window opens directly.")]
    public string talkId;
    [Tooltip("Story flag: it has been said.")]
    public string greeted;

    bool talking;

    public void Set(Rect reach, Vector2 stand, Vector2 feet, float size)
    {
        this.reach = reach;
        this.stand = stand;
        this.feet = feet;
        this.size = size;
    }

    bool InReach => Player.Instance != null && reach.Contains(Player.Instance.transform.position + Vector3.down * (0.4375f * Player.Instance.transform.localScale.y));
    bool Greets => !string.IsNullOrEmpty(talkId) && !StoryFlags.Has(greeted);

    void OnEnable() => Clickables.Add(this);
    void OnDisable()
    {
        Clickables.Remove(this);
        talking = false; // the greeting went with it
    }

    bool IClickable.CanClick => Trade.IsOpen && Player.Instance != null && !StoryScene.Running && !talking;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, feet, 0.5f * size, 1.7f * size);
    Vector2 IClickable.Spot => Clickables.OverFeet(stand);
    bool IClickable.InReach => InReach;
    void IClickable.Use() => Serve();

    void Update()
    {
        if (!Trade.IsOpen || talking || GamePause.IsPaused || GamePause.JustEnded || StoryScene.Running || !GameInput.InteractPressed || PlayerInteractor.KeyTarget != null || !InReach) return;
        Serve();
    }

    void Serve()
    {
        if (talking) return;
        if (Greets && DialogueSystem.Instance != null) StartCoroutine(Greet(Talks.Pick(talkId), greeted));
        else if (DialogueSystem.Instance != null && Affinity.TalkOfTheDay(merchant) is { } today) StartCoroutine(Greet(today, Affinity.DayFlag(merchant, DayClock.Today.Index)));
        else OpenTradeWindow();
    }

    // said: the flag for having heard it. The one of the day gives affinity.
    IEnumerator Greet(Talk talk, string said)
    {
        talking = true;
        Vector2 there = feet - (Vector2)Player.Instance.transform.position;
        Player.Instance.Movement.Face(Mathf.Abs(there.x) > Mathf.Abs(there.y) ? new Vector2(Mathf.Sign(there.x), 0f) : new Vector2(0f, Mathf.Sign(there.y)));
        DialogueSystem.Instance.StartDialogue(talk, transform);
        while (DialogueSystem.Instance.IsOpen) yield return null;
        talking = false;
        StoryFlags.Set(said);
        SaveGame.Instance.Soon();
        yield return null; // the press that closed the talk
        OpenTradeWindow();
    }

    void OpenTradeWindow()
    {
        if (TradeWindow.Instance != null) TradeWindow.Instance.Open(Trade.Find(merchant));
        else Debug.LogError("[Trade] No trade window: run Tools > OpenWorld > Build Trade Window.", this);
    }
}
