using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerManager : MonoBehaviour
{
    [SerializeField] private GameObject body;
    [SerializeField] private GameObject box;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private AudioClip keySound;
    [SerializeField] private AudioClip deathSound;

    public bool isBoxModeOn;
    public bool onTheDoor;
    public bool isDead;
    public bool isExiting;
    bool spawning;

    // Ölürken, yeniden belirirken ya da kapıdan çıkarken oyuncu girdisi ve hareketi durur
    public bool Frozen => isDead || isExiting || spawning;

    // Bölüm süresi: gerçek zaman (nişandaki ağır çekim de sayılır), duraklatma sayılmaz.
    // Ölünce sahne baştan yüklenir ama süre LevelSession ile kaldığı yerden sürer.
    float runTime;

    // Dağılan parçaların renkleri sprite'lardan alındı
    static readonly Color[] KnightColors =
    {
        new Color32(114, 214, 206, 255), new Color32(65, 112, 137, 255), new Color32(34, 34, 34, 255),
        new Color32(253, 247, 237, 255), new Color32(247, 134, 151, 255), new Color32(220, 74, 123, 255),
    };
    static readonly Color[] BoxColors =
    {
        new Color32(206, 152, 92, 255), new Color32(158, 104, 64, 255), new Color32(34, 34, 34, 255),
        new Color32(240, 214, 160, 255), new Color32(104, 64, 44, 255),
    };

    public GameObject Box => box;
    public GameObject Body => body;

    private PlayerMovement playerMovement;

    private void Awake()
    {
        Time.timeScale = 1;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }

    void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();
        isBoxModeOn = false;
        onTheDoor = false;
        runTime = LevelSession.CarriedTime;
        if (LevelSession.Restarted)
        {
            spawning = true;
            StartCoroutine(Respawned());
        }
    }

    // Yeniden başlayınca: ekran açıldıktan sonra parçalar şövalyenin yerinde toplanır, şövalye zıplayarak belirir.
    // Ekran açılmadan oynarsa kararmanın içinde kalıp görünmez.
    IEnumerator Respawned()
    {
        yield return null; // PlayerMovement.Start sprite'ları hazırlasın
        Bounds b = playerMovement.VisibleBounds;
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (SpriteRenderer sr in renderers)
            sr.enabled = false;

        while (SceneFader.Busy)
            yield return null;
        yield return new WaitForSeconds(0.05f);

        const float GatherTime = 0.35f;
        Dust.Gather(b.center, KnightColors, 22, GatherTime);
        yield return new WaitForSeconds(GatherTime);

        foreach (SpriteRenderer sr in renderers)
            if (sr)
                sr.enabled = true;
        MusicPlayer.PlaySfx(SfxBank.I.boxOut, 0.8f, 1.1f);
        playerMovement.PopBody();
        playerMovement.Puff(10, 0.4f);
        spawning = false;
    }

    public void Restart() => LevelSession.Restart(runTime);

    void Update()
    {
        if (Frozen || PauseMenu.IsPaused)
            return;
        runTime += Time.unscaledDeltaTime;

        if (GameInput.BoxToggleDown && !playerMovement.onAir)
        {
            isBoxModeOn = !isBoxModeOn;
            InOut();
        }

        if (GameInput.RestartDown)
        {
            Restart();
        }

        if (GameInput.DoorDown && gameManager.isGateOpen && onTheDoor)
        {
            StartCoroutine(ExitLevel());
            return;
        }

        if (onTheDoor && !gameManager.doorText.activeInHierarchy)
        {
            gameManager.doorText.SetActive(true);
        }

        if (!onTheDoor && gameManager.doorText.activeInHierarchy)
        {
            gameManager.doorText.SetActive(false);
        }
    }

    void InOut()
    {
        MusicPlayer.PlaySfx(isBoxModeOn ? SfxBank.I.boxIn : SfxBank.I.boxOut, 1f, Random.Range(0.96f, 1.04f));
        if (isBoxModeOn)
        {
            box.SetActive(true);
            body.SetActive(false);
            playerMovement.Pop();
            playerMovement.Puff(6, 0.3f);
        }
        else
        {
            body.SetActive(true);
            box.SetActive(false);
            playerMovement.PopBody();
            playerMovement.Puff(6, 0.3f);
        }
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (TryBreak(other))
            return;

        if (other.gameObject.CompareTag("Enemy"))
            Kill();
    }

    // cause: ölüm sesinin üstüne çalan sebep sesi (diken vb.)
    public void Kill(AudioClip cause = null)
    {
        if (Frozen)
            return;
        MusicPlayer.PlaySfx(cause);
        StartCoroutine(Die());
    }

    // Taşa yaslanmışken fırlatılırsa temas sürdüğü için Enter gelmez; Stay de bakar
    private void OnCollisionStay2D(Collision2D other) => TryBreak(other);

    bool TryBreak(Collision2D other)
    {
        if (Frozen || !isBoxModeOn || !other.collider.TryGetComponent(out BreakableBlock block))
            return false;

        // Yalnız çarpma yönündeki hız sayılır; taşa sürtünerek kaymak kırmaz
        Vector2 v = playerMovement.LastVelocity;
        ContactPoint2D contact = other.GetContact(0);
        float impact = Mathf.Abs(Vector2.Dot(v, contact.normal));
        if (impact >= BreakableBlock.BreakSpeed)
        {
            block.Break(v);
            playerMovement.SetVelocity(v * 0.6f); // taşı kırıp hızının bir kısmıyla geçer
        }
        else if (impact >= BreakableBlock.BumpSpeed)
        {
            block.Bump(contact.point, v);
        }
        return true;
    }

    // Zaman durur, kırmızıya boyanır, kısa bir an sonra piksel piksel dağılır; sonra bölüm baştan kurulur
    IEnumerator Die()
    {
        isDead = true;
        Time.timeScale = 0;
        MusicPlayer.PlaySfx(deathSound);
        CameraFollow.Shake(0.05f, 0.35f);
        Rumble.Pulse(0.8f, 0.6f, 0.4f);
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (SpriteRenderer sr in renderers)
            sr.color = new Color(1f, 0.25f, 0.25f, sr.color.a);

        yield return DeathPause(0.1f);
        Bounds b = playerMovement.VisibleBounds;
        foreach (SpriteRenderer sr in renderers)
            sr.enabled = false;
        Dust.Shatter(b.center, isBoxModeOn ? BoxColors : KnightColors, isBoxModeOn ? 18 : 26);

        yield return DeathPause(0.45f);
        Restart();
    }

    // Ölüm anı da bölüm süresine sayılır
    IEnumerator DeathPause(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            runTime += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // Kapıya doğru küçülüp kaybolur, kısa bir müzik cümlesi çalar, sonra sonraki bölüm
    IEnumerator ExitLevel()
    {
        isExiting = true;
        Progress.Complete(SceneManager.GetActiveScene().buildIndex, runTime);
        gameManager.doorText.SetActive(false);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        MusicPlayer.SetSlowMo(false);
        MusicPlayer.PlaySfx(gameManager.LevelCompleteSound);

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        Bounds door = gameManager.DoorBounds;
        Dust.Sparkle(door.center + Vector3.up * 0.06f);
        Vector3 startPos = transform.position;
        Vector3 startScale = transform.localScale;
        Vector3 target = new Vector3(door.center.x, startPos.y, startPos.z);
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            float e = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(startPos, target, e);
            transform.localScale = startScale * Mathf.Lerp(1f, 0.4f, e);
            foreach (SpriteRenderer sr in renderers)
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - e);
            yield return null;
        }

        for (int i = 0; i < 3; i++)
            Dust.Sparkle(door.center + (Vector3)(Random.insideUnitCircle * 0.08f));
        yield return new WaitForSeconds(0.3f);
        SceneFader.Load(SceneManager.GetActiveScene().buildIndex + 1);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Key"))
        {
            other.enabled = false;
            StartCoroutine(CollectKey(other.transform));
            gameManager.KeyCollected();
        }
        else if (other.gameObject.CompareTag("Door"))
        {
            onTheDoor = true;
        }
    }

    IEnumerator CollectKey(Transform key)
    {
        MusicPlayer.PlaySfx(keySound);
        if (key.TryGetComponent(out Bob bob))
            bob.enabled = false; // süzülmeyi durdur, konum dinlenme yerine döner
        SpriteRenderer sr = key.GetComponent<SpriteRenderer>();
        Vector3 startScale = key.localScale;
        Vector3 startPos = key.position;
        Color startColor = sr.color;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
        {
            key.localScale = startScale * (1f + 0.6f * t);
            key.position = startPos + Vector3.up * 0.08f * t;
            sr.color = new Color(startColor.r, startColor.g, startColor.b, 1f - t);
            yield return null;
        }
        Destroy(key.gameObject);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Door"))
        {
            onTheDoor = false;
        }
    }
}
