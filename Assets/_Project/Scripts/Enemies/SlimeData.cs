/// <summary>
/// Slime stats, shown inside the slime's components in the Inspector.
/// (Phase 2 idea: turn this into a ScriptableObject so all slimes share one asset.)
/// </summary>
[System.Serializable]
public class SlimeData
{
    public float health = 100;
    public float attackMelee = 5;
}
