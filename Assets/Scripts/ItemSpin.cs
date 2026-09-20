using UnityEngine;

public class ItemSpin : MonoBehaviour
{
    public float bobHeight = 0.1f;
    public float bobSpeed = 2f;

    Vector3 startPos;
    float offset;

    void Start()
    {
        startPos = transform.localPosition;
        offset = Random.Range(0f, 10f);
    }

    void Update()
    {
        float y = Mathf.Sin((Time.time + offset) * bobSpeed) * bobHeight;

        transform.localPosition = startPos + new Vector3(0, y, 0);
    }
}
