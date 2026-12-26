using UnityEngine;

/// <summary>
/// The prompt at Ashford's gate, once part 8 of the story is over: F leads into the dungeon (the first step of the quest, <see cref="Entered"/>).
/// Inside, <see cref="DungeonStory"/> goes on.
/// Placed by Tools > OpenWorld > Ashford > Build Story; this object is where the gate stands.
/// </summary>
public class ClosedGate : MonoBehaviour
{
    /// <summary>He has gone in once.</summary>
    public const string Entered = "Ashford_EnteredGate";

    [Tooltip("His feet must be in this oval, seen from the gate's foot.")]
    public Vector2 middle = new Vector2(0f, -0.6f), reach = new Vector2(1.5f, 0.9f);
    public string prompt = "Enter Gate", zone = "DGrade";

    const float Feet = 0.4375f;

    bool showing;

    void Update()
    {
        bool free = Story.IsDone("Ashford_Gate") && !StoryScene.Running && !GamePause.IsPaused && !Zones.Travelling && !RespawnManager.IsDying;
        if (!free || !HeroIsHere())
        {
            if (showing) TipBox.Hide();
            showing = false;
            return;
        }
        showing = true;
        TipBox.Show(new[] { GameInput.InteractKey }, prompt);
        if (GameInput.InteractPressed && PlayerInteractor.KeyTarget == null && DialogueSystem.Instance.ClosedFrame != Time.frameCount) Use();
    }

    void Use()
    {
        if (!Zones.Travel(zone)) return;
        StoryFlags.Set(Entered);
        Sfx.Play(Sound.Travel);
    }

    bool HeroIsHere()
    {
        if (Player.Instance == null) return false;
        Vector2 feet = Player.Instance.transform.position + Vector3.down * (Feet * Player.Instance.transform.localScale.y);
        return ((feet - (Vector2)transform.position - middle) / reach).sqrMagnitude < 1f;
    }

    void OnDisable() { if (showing) TipBox.Hide(); }
}
