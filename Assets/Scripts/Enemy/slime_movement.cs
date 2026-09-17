using UnityEngine;

public class slime_movement : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform playerTransform;
    private float moveSpeed = 1f;
    private Animator anim;



    void Start()
    {
        anim = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {


        transform.position = Vector3.MoveTowards(
        transform.position,
        playerTransform.position,
        moveSpeed * Time.deltaTime
    );


        Vector3 direction = (playerTransform.position - transform.position).normalized;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            anim.SetFloat("x", direction.x);
            anim.SetFloat("y", direction.y);
        }
    }

    public Enemy enemy;
    public slime_data data;
}
