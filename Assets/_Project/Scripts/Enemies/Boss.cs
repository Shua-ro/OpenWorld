using System.Collections;
using UnityEngine;

/// <summary>
/// What <see cref="BossRoom"/> asks of a boss: it makes him, wakes him and cleans up after him. His moves are his own:
/// <see cref="GiantSlime"/>, <see cref="Necromancer"/>. Whatever a boss makes for the fight goes under "things".
/// </summary>
[RequireComponent(typeof(Health))]
public abstract class Boss : MonoBehaviour
{
    /// <summary>Called right after he is made. firstTime: never beaten yet. life = the share he has left; then he is already in the phase that belongs to it.</summary>
    public abstract void Setup(BossRoom owner, Transform things, bool firstTime, float life = 1f);

    public abstract void Wake();

    /// <summary>The shares of his life where he changes: a line each on his life bar.</summary>
    public abstract float[] Marks { get; }

    /// <summary>A copy of his body for <see cref="End"/>, since the boss himself is removed when he dies.</summary>
    public abstract SpriteRenderer Leftover(Transform parent);

    /// <summary>What happens to that copy; then the loot flies out. The room runs it: the boss is gone by then.</summary>
    public abstract IEnumerator End(SpriteRenderer body);

    /// <summary>The hero was put where he may stand: don't push him.</summary>
    public virtual void LetHimPass() { }
}
