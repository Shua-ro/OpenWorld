using UnityEngine;

/// <summary>
/// The player's "front door". Scripts in other scenes (the UI scene, the dungeon)
/// can't drag-and-drop a reference to the player, so they go through here:
///
///   Player.Instance.Health       // take damage, listen for death
///   Player.Instance.Movement     // facing direction, knockback
///   Player.Instance.Experience   // XP and level
///
/// Inside the player prefab itself, plain Inspector references are still the
/// preferred way to connect components.
/// </summary>
public class Player : MonoBehaviour
{
    public static Player Instance { get; private set; }

    public GameObject playerPrefab;

    public Health Health { get; private set; }
    public PlayerMovement Movement { get; private set; }
    public Experience Experience { get; private set; }
    public PlayerStats Stats { get; private set; }

    void Awake()
    {
        Instance = this;
        Health = GetComponent<Health>();
        Movement = GetComponent<PlayerMovement>();
        Experience = GetComponent<Experience>();
        // Added from code so no scene needs editing.
        if (!TryGetComponent(out PlayerStats stats)) stats = gameObject.AddComponent<PlayerStats>();
        Stats = stats;
        if (!TryGetComponent(out PlayerSkills _)) gameObject.AddComponent<PlayerSkills>();
        if (!TryGetComponent(out SkillCaster _)) gameObject.AddComponent<SkillCaster>();
        if (!TryGetComponent(out HurtEdges _)) gameObject.AddComponent<HurtEdges>();
    }

    [ContextMenu("Test: Die")]
    void TestDie() { if (Application.isPlaying) Health.TakeDamage(99999f); } // armour takes some off

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
