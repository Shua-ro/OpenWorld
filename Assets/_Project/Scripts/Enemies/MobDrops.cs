using UnityEngine;

/// <summary>
/// Drops an item when this enemy dies. Listens to the Health on the same object,
/// so Health doesn't need to know drops exist.
/// </summary>
[RequireComponent(typeof(Health))]
public class MobDrops : MonoBehaviour
{
    public GameObject itemToDrop;

    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    void OnDied(Health _) => itemDrop();

    public void itemDrop()
    {
        if (itemToDrop != null)
            Instantiate(itemToDrop, transform.position, Quaternion.identity);
    }
}
