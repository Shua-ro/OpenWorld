using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class MobDrops : MonoBehaviour
{
    public GameObject itemToDrop;

    public void itemDrop()
    {
        Instantiate(itemToDrop, transform.position, Quaternion.identity);
    }

}
