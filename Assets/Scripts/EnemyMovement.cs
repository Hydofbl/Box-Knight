using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    public float walkSpeed;

    private Rigidbody2D rb;
    public Transform groundCheckPos;
    public LayerMask groundLayer;
    public Collider2D bodyCollider;
    [SerializeField] private bool swampy; // ses seti: Chort (iblis) ya da Swampy (bataklık yaratığı)

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        gameObject.AddComponent<EnemyAudio>().Init(swampy);
    }

    void Update()
    {
        // Önünde zemin yoksa ya da diken varsa döner (yer kontrolü ayak hizasında; diken bir karo yukarıda)
        bool mustTurn = !Physics2D.OverlapCircle(groundCheckPos.position, 0.01f, groundLayer)
                        || Spikes.At((Vector2)groundCheckPos.position + Vector2.up * 0.08f);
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
