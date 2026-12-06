using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    Rigidbody2D rb; //
    private PlayerManager playerManager;
    
    // Launcher
    private AudioSource audioSource;
    [SerializeField] private float launchForce = 1f;
    [SerializeField] private float launchForceLimit = 5f;
    [SerializeField] private float timeSlowAmount = 0.3f;
    [SerializeField] private float directionFactor = 1f;
    [SerializeField] private GameObject pointsParent;
    [SerializeField] private GameObject point;
    private GameObject[] points;
    [SerializeField] private float gravithFactor = 0.5f;
    [SerializeField] private int numberOfPoints;
    [SerializeField] private float spaceBetweenPoints;

        // Ground Check
    [SerializeField] 
    private GameObject groundChecker;
    [SerializeField] 
    private float groundCheckDistance = 0.05f;
    [SerializeField]
    LayerMask groundLayer; //
    
    // Movement
    [SerializeField] 
    private float movementMultiplier = 10f;
    [SerializeField]
    [Range(0, 1)]
    float fHorizontalDampingBasic = 0.5f;
    [SerializeField]
    [Range(0, 1)]
    float fHorizontalDampingWhenStopping = 0.5f;
    [SerializeField]
    [Range(0, 1)]
    float fHorizontalDampingWhenTurning = 0.5f;

    public bool onAir, movable, facingRight;
    
    
    void Start ()
    {
        audioSource = GetComponent<AudioSource>();
        playerManager = GetComponent<PlayerManager>();
        rb = GetComponent<Rigidbody2D>();
        movable = true;
        onAir = false;
        facingRight = true;
        
        points = new GameObject[numberOfPoints];
        for (int i = 0; i < numberOfPoints; i++)
        {
            points[i] = Instantiate(point, transform.position, Quaternion.identity).gameObject;
            points[i].transform.SetParent(pointsParent.transform);
        }
    }
	
	void Update ()
    {
        if (rb.linearVelocity.x < -0.01f && facingRight)
        {
            FlipFace();
        }
        else if (rb.linearVelocity.x > 0.01f && !facingRight)
        {
            FlipFace();
        }
        
        if (playerManager.isBoxModeOn)
        {
            
            if (!pointsParent.activeInHierarchy)
                pointsParent.SetActive(true);

            if (Input.GetMouseButtonDown(0) && !onAir && movable)
            {
                // Zamanı yavaşlar, yolu göster, hareket etmeyi kapat
                SetTimeScale(timeSlowAmount);
                movable = false;
            }

            if (Input.GetMouseButtonUp(0) && !onAir)
            {
                Shooting();
            }

            if (!onAir)
            {
                transform.rotation = Quaternion.identity;
                movable = true;
            }

            Vector2 launchVelocity = LaunchVelocity();
            for (int i = 0; i < numberOfPoints; i++)
            {
                float t = i * spaceBetweenPoints;
                points[i].transform.position = (Vector2) transform.position + launchVelocity * t + gravithFactor * Physics2D.gravity * (t * t);
            }
        }
        else
        {
            if (pointsParent.activeInHierarchy)
                pointsParent.SetActive(false);
        }

        // Fare bırakılınca ya da kutudan çıkınca ağır çekim her durumda biter
        if (Input.GetMouseButtonUp(0) || !playerManager.isBoxModeOn)
            SetTimeScale(1f);
    }

    void SetTimeScale(float scale)
    {
        if (Time.timeScale == scale)
            return;
        Time.timeScale = scale;
        Time.fixedDeltaTime = 0.02f * scale;
    }

    private void FixedUpdate()
    {
        if (playerManager.isBoxModeOn)
        {
            onAir = !Physics2D.OverlapBox(groundChecker.transform.position, new Vector2(0.03f, groundCheckDistance), 0, groundLayer);
            
            if (onAir)
            {
                float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }
        }
        else
        {
            
            float fHorizontalVelocity = rb.linearVelocity.x;
            fHorizontalVelocity += Input.GetAxisRaw("Horizontal");

            if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) < 0.01f)
                fHorizontalVelocity *= Mathf.Pow(1f - fHorizontalDampingWhenStopping, Time.deltaTime * movementMultiplier);
            else if (Mathf.Sign(Input.GetAxisRaw("Horizontal")) != Mathf.Sign(fHorizontalVelocity))
                fHorizontalVelocity *= Mathf.Pow(1f - fHorizontalDampingWhenTurning, Time.deltaTime * movementMultiplier);
            else
                fHorizontalVelocity *= Mathf.Pow(1f - fHorizontalDampingBasic, Time.deltaTime * movementMultiplier);

            rb.linearVelocity = new Vector2(fHorizontalVelocity, rb.linearVelocity.y);
        }
    }
    
    void Shooting()
    {
        audioSource.Play();
        rb.linearVelocity = LaunchVelocity();
    }

    // Fareye uzaklık arttıkça güç artar (yay germe), launchForceLimit ile sınırlı
    Vector2 LaunchVelocity()
    {
        Vector2 direction = Camera.main.ScreenToWorldPoint(Input.mousePosition) - transform.position;
        float power = Mathf.Min(launchForce * direction.magnitude * directionFactor, launchForceLimit);
        return direction.normalized * power;
    }
    
    public void FlipFace()
    {
        facingRight = !facingRight;
        Vector3 tempLocalScale = transform.localScale;
        tempLocalScale.x *= -1;
        transform.localScale = tempLocalScale;
    }
}
