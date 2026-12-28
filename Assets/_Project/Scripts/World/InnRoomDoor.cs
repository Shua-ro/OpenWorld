using UnityEngine;

/// <summary>The door of his room at the inn: it stands open while he is at it, and shut behind him.</summary>
public class InnRoomDoor : MonoBehaviour
{
    public GameObject open, closed;
    [Tooltip("Where his feet are while it stands open, in the world.")]
    public Rect near;

    void Update()
    {
        var hero = Player.Instance;
        if (hero == null) return;
        bool at = near.Contains(hero.transform.position + Vector3.down * (0.4375f * hero.transform.localScale.y));
        if (at == open.activeSelf) return;
        open.SetActive(at);
        closed.SetActive(!at);
        if (at && !Zones.Travelling) Sfx.Play(Sound.Door);
    }
}
