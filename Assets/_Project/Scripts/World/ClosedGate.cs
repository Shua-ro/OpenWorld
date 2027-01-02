using UnityEngine;

/// <summary>
/// The prompt at a magic gate; this object is where the gate stands. Ashford's gate: once part 8 of the story is over, F leads into the dungeon
/// (the first step of the quest, <see cref="Entered"/>), and inside <see cref="DungeonStory"/> goes on. Placed by Build Story.
/// Also that gate from inside (DungeonBuilder), locked while the purple cap lies in there, and the E Rank gate from both sides (RankDungeonBuilder).
/// </summary>
public class ClosedGate : MonoBehaviour, IClickable
{
    /// <summary>He has gone in once.</summary>
    public const string Entered = "Ashford_EnteredGate";

    [Tooltip("His feet must be in this oval, seen from the gate's foot.")]
    public Vector2 middle = new Vector2(0f, -0.6f), reach = new Vector2(1.5f, 0.9f);
    public string prompt = "Enter Gate", zone = "DGrade";

    [Tooltip("Story flag. Empty = Ashford's gate, open after part 8.")]
    public string opensWith;
    [Tooltip("Set when he goes through. Empty = none.")]
    public string sets = Entered;

    [Tooltip("Where he comes out in the zone behind it (his root). Zero = its SpawnPoint.")]
    public Vector2 arriveSpot;

    const float Feet = 0.4375f;

    bool showing;
    float refusedUntil;

    // Once the Guild sends him, a gate only stands there if he has chosen one that is still open (GuildGates).
    static bool GuildGone => Zones.Current == RankStory.GateZone && GuildGates.AtWork && !GuildGates.CanEnter(GuildGates.Chosen);

    bool Free => !GuildGone && (string.IsNullOrEmpty(opensWith) ? Story.IsDone("Ashford_Gate") : StoryFlags.Has(opensWith)) && !StoryScene.Running && !GamePause.IsPaused && !Zones.Travelling && !RespawnManager.IsDying;

    void OnEnable() => Clickables.Add(this);

    bool IClickable.CanClick => Free;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, transform.position, 1.5f, 3f);
    Vector2 IClickable.Spot => Clickables.OverFeet((Vector2)transform.position + middle);
    bool IClickable.InReach => HeroIsHere();
    void IClickable.Use() => Use();

    void Update()
    {
        if (!Free || !HeroIsHere())
        {
            if (showing) TipBox.Hide();
            showing = false;
            return;
        }
        showing = true;
        if (Time.unscaledTime < refusedUntil) TipBox.Show(null, GuardCap.SearchFirst);
        else TipBox.Show(new[] { GameInput.InteractKey }, prompt);
        if (GameInput.InteractPressed && PlayerInteractor.KeyTarget == null && DialogueSystem.Instance.ClosedFrame != Time.frameCount) Use();
    }

    void Use()
    {
        if (GuardCap.Keeps(Zones.Current)) // the purple cap still lies in there
        {
            refusedUntil = Time.unscaledTime + 2f;
            Sfx.Play(Sound.Refused);
            return;
        }
        string guild = GuildGates.LeadsTo(Zones.Current);
        if (guild != null)
        {
            GuildGates.GoThrough(Zones.Current);
            if (Zones.Travel(guild)) Sfx.Play(Sound.Travel);
            return;
        }
        if (!Zones.Travel(zone, at: arriveSpot == Vector2.zero ? (Vector2?)null : arriveSpot)) return;
        if (!string.IsNullOrEmpty(sets)) StoryFlags.Set(sets);
        Sfx.Play(Sound.Travel);
    }

    bool HeroIsHere()
    {
        if (Player.Instance == null) return false;
        Vector2 feet = Player.Instance.transform.position + Vector3.down * (Feet * Player.Instance.transform.localScale.y);
        return ((feet - (Vector2)transform.position - middle) / reach).sqrMagnitude < 1f;
    }

    void OnDisable() { Clickables.Remove(this); if (showing) TipBox.Hide(); }
}
