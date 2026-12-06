using UnityEngine;

public class LadderMovement : MonoBehaviour
{
    private float vertical;
    [SerializeField] private float speed = 8f;
    private bool isLadder;
    private bool isClimbing;
    public bool IsClimbing => isClimbing;
    const float RungInterval = 0.18f;
    private float rungTimer;

    private Rigidbody2D rb;
    private PlayerManager playerManager;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerManager = GetComponent<PlayerManager>();
    }

    void Update()
    {
        vertical = Input.GetAxisRaw("Vertical");

        // Çubukla çapraz yürürken merdivene kendiliğinden tutunmasın: belirgin yukarı-aşağı gerekir
        if (isLadder && !playerManager.isBoxModeOn && Mathf.Abs(vertical) > 0.5f)
        {
            isClimbing = true;
        }

        if (playerManager.isBoxModeOn)
        {
            isClimbing = false;
        }

        // Tırmanırken basamak sesi; hareket başlar başlamaz ilk basamak çalar
        if (isClimbing && !playerManager.Frozen && !PauseMenu.IsPaused && Mathf.Abs(rb.linearVelocity.y) > 0.1f)
        {
            rungTimer += Time.deltaTime;
            if (rungTimer >= RungInterval)
            {
                rungTimer = 0f;
                SfxBank.PlayVariant(SfxBank.I.ladder);
            }
        }
        else
        {
            rungTimer = RungInterval;
        }
    }

    private void FixedUpdate()
    {
        if (isClimbing)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, vertical * speed);
        }
        else
        {
            rb.gravityScale = 1f;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Ladder"))
        {
            isLadder = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Ladder"))
        {
            isLadder = false;
            isClimbing = false;
        }
    }
}
