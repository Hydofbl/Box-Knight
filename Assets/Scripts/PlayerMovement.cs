using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    Rigidbody2D rb; //
    private PlayerManager playerManager;

    // Launcher
    private AudioSource audioSource;
    private float jumpVolume;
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
    private Vector2 groundCheckOffset; // dik duruştaki konumu; dönüşten bağımsız
    private float stuckTime;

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

    // Son fizik adımından önceki hız; çarpışma hızı kesmeden önceki değer
    public Vector2 LastVelocity { get; private set; }
    public void SetVelocity(Vector2 velocity) => rb.linearVelocity = velocity;

    // Juice: kutunun görseli ayrı bir çocukta esner, çarpıştırıcı etkilenmez
    private Transform boxVisual;
    private float boxBottom;
    private Vector2 boxBase; // BoxMod'un ölçeğini geri alır; sprite gerçek piksel boyutunda çizilir
    private Vector2 squash = Vector2.one;
    private bool aiming;
    private bool aimWithPad; // nişan gamepad'le başladıysa sol çubuk yönü ve gücü verir
    private float airSpeed;

    // Şövalye animasyonu: dururken idle, yürürken koşu
    static readonly int IdleState = Animator.StringToHash("KnightIdle");
    static readonly int RunState = Animator.StringToHash("KnightRun");
    private Animator bodyAnimator;
    private Transform body;
    private SpriteRenderer bodyRenderer, boxRenderer;
    private Vector3 bodyBasePos;
    private float bodyBottom;
    private float bodyPopTime = 1f;
    const float BodyPopDuration = 0.18f;
    const int PlayerSortingOrder = 6; // merdiven (2) ve ipucu yazılarının (5) önünde

    // Şövalye sesleri: koşu animasyonunun 1. ve 3. karesinde adım; düşüp yere değince hafif iniş
    private LadderMovement ladder;
    private int stepPhase = -1;
    private bool bodyGrounded = true;
    private float bodyFallSpeed;

    void Start ()
    {
        audioSource = GetComponent<AudioSource>();
        jumpVolume = audioSource.volume;
        playerManager = GetComponent<PlayerManager>();
        ladder = GetComponent<LadderMovement>();
        rb = GetComponent<Rigidbody2D>();
        groundCheckOffset = groundChecker.transform.position - transform.position;
        movable = true;
        onAir = false;
        facingRight = true;

        points = new GameObject[numberOfPoints];
        for (int i = 0; i < numberOfPoints; i++)
        {
            points[i] = Instantiate(point, transform.position, Quaternion.identity).gameObject;

            // Piksel kare noktalar: 3 pikselden 1 piksele küçülür
            float k = (float)i / Mathf.Max(numberOfPoints - 1, 1);
            points[i].transform.localScale = Vector3.one * Mathf.Round(Mathf.Lerp(3f, 1f, k));
            points[i].transform.SetParent(pointsParent.transform, true);
            SpriteRenderer dot = points[i].GetComponent<SpriteRenderer>();
            dot.sprite = Dust.PixelSprite;
            dot.sortingOrder = PlayerSortingOrder;
            dot.color = new Color(dot.color.r, dot.color.g, dot.color.b, Mathf.Lerp(1f, 0.35f, k));
        }

        CreateBoxVisual();

        body = playerManager.Body.transform;
        bodyAnimator = body.GetComponent<Animator>();
        bodyRenderer = body.GetComponent<SpriteRenderer>();
        bodyRenderer.sortingOrder = PlayerSortingOrder;
        bodyBasePos = body.localPosition;
        bodyBottom = bodyRenderer.sprite.bounds.min.y;
    }

    void CreateBoxVisual()
    {
        SpriteRenderer src = playerManager.Box.GetComponent<SpriteRenderer>();
        GameObject go = new GameObject("BoxVisual");
        boxVisual = go.transform;
        boxVisual.SetParent(src.transform, false);
        SpriteRenderer sr = boxRenderer = go.AddComponent<SpriteRenderer>();
        sr.sprite = src.sprite;
        sr.color = src.color;
        sr.sharedMaterial = src.sharedMaterial;
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = PlayerSortingOrder;
        src.enabled = false;
        boxBottom = src.sprite.bounds.min.y;
        boxBase = new Vector2(1f / src.transform.localScale.x, 1f / src.transform.localScale.y);
    }

	void Update ()
    {
        if (playerManager.Frozen)
            return;

        if (PauseMenu.IsPaused)
        {
            aiming = false; // duraklatınca nişan iptal; devamda tık fırlatmaz
            return;
        }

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
            // Gamepad'de yol yalnız A basılıyken görünür; çubuk boştayken noktalar kutunun altına düşmesin
            bool showDots = !onAir && (aiming ? !aimWithPad || GameInput.Stick.sqrMagnitude > 0.04f : !GameInput.UsingPad);
            if (pointsParent.activeSelf != showDots)
                pointsParent.SetActive(showDots);

            bool mouseDown = Input.GetMouseButtonDown(0), padDown = Input.GetKeyDown(GameInput.PadA);
            if ((mouseDown || padDown) && !onAir && movable)
            {
                // Zamanı yavaşlar, yolu göster, hareket etmeyi kapat
                SetTimeScale(timeSlowAmount);
                movable = false;
                aiming = true;
                aimWithPad = padDown && !mouseDown;
            }

            if (aiming && !onAir && (aimWithPad ? Input.GetKeyUp(GameInput.PadA) : Input.GetMouseButtonUp(0)))
            {
                // Çubuk bırakılmışsa fırlatma iptal: kutu yerinde kalır
                if (!aimWithPad || GameInput.Stick.sqrMagnitude > 0.04f)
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

            UpdateBody();
        }

        // Fare ya da A bırakılınca, kutudan çıkınca ağır çekim her durumda biter
        if (Input.GetMouseButtonUp(0) || Input.GetKeyUp(GameInput.PadA) || !playerManager.isBoxModeOn)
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
        boxVisual.localScale = new Vector3(squash.x * boxBase.x, squash.y * boxBase.y, 1f);
        boxVisual.localPosition = new Vector3(0f, boxBottom * boxBase.y * (1f - squash.y), 0f);
    }

    void UpdateBody()
    {
        int want = Mathf.Abs(rb.linearVelocity.x) > 0.1f ? RunState : IdleState;
        if (bodyAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash != want)
            bodyAnimator.Play(want);
        BodySounds(want == RunState);

        // Kutudan çıkınca kısa bir uzayıp yerine oturma; ayak hizası korunur
        bodyPopTime += Time.deltaTime / BodyPopDuration;
        float p = 1f - Mathf.Clamp01(bodyPopTime);
        float sy = 1f + 0.25f * p * p;
        body.localScale = new Vector3(1f / sy, sy, 1f);
        body.localPosition = bodyBasePos + Vector3.up * (bodyBottom * (1f - sy));
    }

    void BodySounds(bool running)
    {
        bool climbing = ladder && ladder.IsClimbing;
        bool grounded = !climbing && rb.IsTouchingLayers(groundLayer) && Mathf.Abs(rb.linearVelocity.y) < 0.1f;
        AnimatorStateInfo state = bodyAnimator.GetCurrentAnimatorStateInfo(0);
        int phase = Mathf.FloorToInt(state.normalizedTime * 2f);

        if (!grounded)
        {
            bodyFallSpeed = climbing ? 0f : Mathf.Max(bodyFallSpeed, -rb.linearVelocity.y);
        }
        else if (!bodyGrounded && bodyFallSpeed > 1.5f)
        {
            SfxBank.PlayVariant(SfxBank.I.land, 0.35f, 1.25f);
            stepPhase = phase; // iniş sesinin üstüne hemen adım çalmasın
        }
        if (grounded)
            bodyFallSpeed = 0f;
        bodyGrounded = grounded;

        if (!running || !grounded || state.shortNameHash != RunState)
        {
            stepPhase = -1;
            return;
        }
        if (phase != stepPhase)
        {
            stepPhase = phase;
            SfxBank.PlayVariant(SfxBank.I.steps, 0.9f);
        }
    }

    public void Pop()
    {
        squash = new Vector2(0.6f, 1.4f);
    }

    public void PopBody()
    {
        bodyPopTime = 0f;
    }

    // Görünen sprite: kutu ya da şövalye
    public Bounds VisibleBounds => (playerManager.isBoxModeOn ? boxRenderer : bodyRenderer).bounds;

    // Görünen sprite'ın tabanından toz çıkar
    public void Puff(int count, float speed)
    {
        Bounds b = VisibleBounds;
        Dust.Burst(new Vector2(b.center.x, b.min.y), count, speed);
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
        if (playerManager.Frozen)
            return;

        LastVelocity = rb.linearVelocity;

        if (playerManager.isBoxModeOn)
        {
            bool wasOnAir = onAir;
            // Kontrol noktası kutuyla dönmez; eğik duran kutu da yeri görür
            onAir = !Physics2D.OverlapBox((Vector2)transform.position + groundCheckOffset, new Vector2(0.03f, groundCheckDistance), 0, groundLayer);

            // Köşeye ya da kenara sıkışıp duran kutu: zemine değiyor ve hareketsizse yerde sayılır
            if (onAir && rb.linearVelocity.sqrMagnitude < 0.01f && rb.IsTouchingLayers(groundLayer))
            {
                stuckTime += Time.fixedDeltaTime;
                onAir = stuckTime < 0.1f;
            }
            else
            {
                stuckTime = 0f;
            }

            if (onAir)
            {
                airSpeed = rb.linearVelocity.magnitude;
                // Çok yavaşken yön gürültülüdür; kutu yerinde fırıl fırıl dönmesin
                if (rb.linearVelocity.sqrMagnitude > 0.04f)
                {
                    float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
                }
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
        if (a > 0.12f)
            SfxBank.PlayVariant(SfxBank.I.land, Mathf.Lerp(0.3f, 1f, a), Mathf.Lerp(1.1f, 0.95f, a));
        squash = new Vector2(1f + 0.4f * a, 1f - 0.4f * a);
        if (a > 0.3f)
            Puff(Mathf.RoundToInt(3f + 6f * a), 0.25f + 0.35f * a);
        if (a > 0.5f)
            CameraFollow.Shake(0.03f * a, 0.12f);
        if (a > 0.3f)
            Rumble.Pulse(0.5f * a, 0.25f * a, 0.1f + 0.08f * a);
    }

    void Shooting()
    {
        audioSource.volume = jumpVolume * GameSettings.Sfx;
        audioSource.Play();
        rb.linearVelocity = LaunchVelocity();
        squash = new Vector2(0.75f, 1.3f);
        Rumble.Pulse(0.1f, 0.35f, 0.08f); // fırlayışta kısa, ince bir tık
        Puff(4, 0.25f);
    }

    // Fareye uzaklık arttıkça güç artar (yay germe), launchForceLimit ile sınırlı.
    // Gamepad'de sol çubuğun yönü yön, ne kadar itildiği güçtür.
    Vector2 LaunchVelocity()
    {
        if (aiming ? aimWithPad : GameInput.UsingPad)
            return GameInput.Stick * launchForceLimit;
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
