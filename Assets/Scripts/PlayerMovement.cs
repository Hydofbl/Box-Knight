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

    // Juice: kutunun görseli ayrı bir çocukta esner, çarpıştırıcı etkilenmez
    private Transform boxVisual;
    private float boxBottom;
    private Vector2 squash = Vector2.one;
    private bool aiming;
    private float airSpeed;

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

            float k = (float)i / Mathf.Max(numberOfPoints - 1, 1);
            points[i].transform.localScale *= Mathf.Lerp(1f, 0.35f, k);
            SpriteRenderer dot = points[i].GetComponent<SpriteRenderer>();
            dot.color = new Color(dot.color.r, dot.color.g, dot.color.b, Mathf.Lerp(1f, 0.25f, k));
        }

        CreateBoxVisual();
    }

    void CreateBoxVisual()
    {
        SpriteRenderer src = playerManager.Box.GetComponent<SpriteRenderer>();
        GameObject go = new GameObject("BoxVisual");
        boxVisual = go.transform;
        boxVisual.SetParent(src.transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = src.sprite;
        sr.color = src.color;
        sr.sharedMaterial = src.sharedMaterial;
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = src.sortingOrder;
        src.enabled = false;
        boxBottom = src.sprite.bounds.min.y;
    }

	void Update ()
    {
        if (playerManager.isDead)
            return;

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
            if (pointsParent.activeSelf == onAir)
                pointsParent.SetActive(!onAir);

            if (Input.GetMouseButtonDown(0) && !onAir && movable)
            {
                // Zamanı yavaşlar, yolu göster, hareket etmeyi kapat
                SetTimeScale(timeSlowAmount);
                movable = false;
                aiming = true;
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

            UpdateSquash(launchVelocity);
        }
        else
        {
            if (pointsParent.activeInHierarchy)
                pointsParent.SetActive(false);
        }

        // Fare bırakılınca ya da kutudan çıkınca ağır çekim her durumda biter
        if (Input.GetMouseButtonUp(0) || !playerManager.isBoxModeOn)
        {
            aiming = false;
            SetTimeScale(1f);
        }
    }

    void UpdateSquash(Vector2 launchVelocity)
    {
        Vector2 target = Vector2.one;
        if (onAir)
        {
            float s = 1f + Mathf.Clamp(rb.linearVelocity.magnitude * 0.04f, 0f, 0.25f);
            target = new Vector2(s, 1f / s);
        }
        else if (aiming)
        {
            float p = launchVelocity.magnitude / launchForceLimit;
            target = new Vector2(1f + 0.2f * p, 1f - 0.2f * p);
        }

        squash = Vector2.Lerp(squash, target, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
        boxVisual.localScale = new Vector3(squash.x, squash.y, 1f);
        boxVisual.localPosition = new Vector3(0f, boxBottom * (1f - squash.y), 0f);
    }

    public void Pop()
    {
        squash = new Vector2(0.6f, 1.4f);
    }

    void SetTimeScale(float scale)
    {
        if (Time.timeScale == scale)
            return;
        Time.timeScale = scale;
        Time.fixedDeltaTime = 0.02f * scale;
        MusicPlayer.SetSlowMo(scale < 1f);
    }

    private void FixedUpdate()
    {
        if (playerManager.isDead)
            return;

        if (playerManager.isBoxModeOn)
        {
            bool wasOnAir = onAir;
            onAir = !Physics2D.OverlapBox(groundChecker.transform.position, new Vector2(0.03f, groundCheckDistance), 0, groundLayer);

            if (onAir)
            {
                airSpeed = rb.linearVelocity.magnitude;
                float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }
            else if (wasOnAir)
            {
                Land();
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

    void Land()
    {
        float a = Mathf.Clamp01(airSpeed / 5f);
        squash = new Vector2(1f + 0.4f * a, 1f - 0.4f * a);
        if (a > 0.5f)
            CameraFollow.Shake(0.03f * a, 0.12f);
    }

    void Shooting()
    {
        audioSource.Play();
        rb.linearVelocity = LaunchVelocity();
        squash = new Vector2(0.75f, 1.3f);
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
