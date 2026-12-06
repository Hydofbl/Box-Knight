using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    public float walkSpeed;

    private Rigidbody2D rb;
    public Transform groundCheckPos;
    public LayerMask groundLayer;
    public Collider2D bodyCollider;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        bool mustTurn = !Physics2D.OverlapCircle(groundCheckPos.position, 0.01f, groundLayer);
        if (mustTurn || bodyCollider.IsTouchingLayers(groundLayer))
        {
            Flip();
        }

        rb.linearVelocity = new Vector2(walkSpeed, rb.linearVelocity.y);
    }

    void Flip()
    {
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
        walkSpeed *= -1;
    }
}
