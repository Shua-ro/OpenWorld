using UnityEngine;

/// <summary>
/// The prompt at Ashford's gate, once part 8 of the story is over. STAND-IN: the dungeon is not open yet, so F only says that.
/// Part 9 replaces <see cref="Use"/>. Placed by Tools > OpenWorld > Ashford > Build Story; this object is where the gate stands.
/// </summary>
public class ClosedGate : MonoBehaviour
{
    [Tooltip("His feet must be in this oval, seen from the gate's foot.")]
    public Vector2 middle = new Vector2(0f, -0.6f), reach = new Vector2(1.5f, 0.9f);
    public string prompt = "Enter Gate", notice = "This gate is not open yet";

    const float Feet = 0.4375f, NoticeTime = 2f;

    bool showing;
    float noticeUntil;

    void Update()
    {
        bool free = StoryFlags.Has(GateScene.Over) && !StoryScene.Running && !GamePause.IsPaused && !Zones.Travelling && !RespawnManager.IsDying;
        if (!free || !HeroIsHere())
        {
            if (showing) TipBox.Hide();
            showing = false;
            noticeUntil = 0f;
            return;
        }
        showing = true;
        if (Time.time < noticeUntil) { TipBox.Show(null, notice); return; }
        TipBox.Show(new[] { GameInput.InteractKey }, prompt);
        if (GameInput.InteractPressed && PlayerInteractor.KeyTarget == null && DialogueSystem.Instance.ClosedFrame != Time.frameCount) Use();
    }

    void Use()
    {
        Sfx.Play(Sound.Refused);
        noticeUntil = Time.time + NoticeTime;
    }

    bool HeroIsHere()
    {
        if (Player.Instance == null) return false;
        Vector2 feet = Player.Instance.transform.position + Vector3.down * Feet;
        return ((feet - (Vector2)transform.position - middle) / reach).sqrMagnitude < 1f;
    }

    void OnDisable() { if (showing) TipBox.Hide(); }
}
