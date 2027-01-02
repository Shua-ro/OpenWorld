using UnityEngine;

/// <summary>The clerk in the Guild hall, once he has his card: F at her window, or a click in Mouse mode, opens the map with the gates
/// (<see cref="GuildMapScreen"/>). Placed by Tools > OpenWorld > Ashford > Build Guild Hall.</summary>
public class GuildClerk : MonoBehaviour, IClickable
{
    [Tooltip("Where his feet must be, in the world.")]
    public Rect reach;
    [Tooltip("Where a click sends him: his feet.")]
    public Vector2 stand;
    [Tooltip("Her window and the desk under it.")]
    public Rect window;

    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    static bool Serves => GuildGates.AtWork && Player.Instance != null && GuildMapScreen.Instance != null && !StoryScene.Running && !Zones.Travelling;
    bool InReach => reach.Contains(Player.Instance.transform.position + Vector3.down * (0.4375f * Player.Instance.transform.localScale.y));

    bool IClickable.CanClick => Serves;
    bool IClickable.IsUnder(Vector2 point) => window.Contains(point);
    Vector2 IClickable.Spot => Clickables.OverFeet(stand);
    bool IClickable.InReach => InReach;
    void IClickable.Use() => Open();

    void Update()
    {
        if (!Serves || GamePause.IsPaused || GamePause.JustEnded || !GameInput.InteractPressed || PlayerInteractor.KeyTarget != null || !InReach) return;
        Open();
    }

    static void Open()
    {
        Player.Instance.Movement.Face(Vector2.up);
        GuildMapScreen.Instance.Show();
    }
}
