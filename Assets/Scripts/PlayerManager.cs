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
    }

    void Update()
    {
        if (isDead || PauseMenu.IsPaused)
            return;

        if (Input.GetKeyDown(KeyCode.Space) && !playerMovement.onAir)
        {
            isBoxModeOn = !isBoxModeOn;
            InOut();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneFader.Load(SceneManager.GetActiveScene().buildIndex);
        }

        if (Input.GetKeyDown(KeyCode.E) && gameManager.isGateOpen && onTheDoor)
        {
            SceneFader.Load(SceneManager.GetActiveScene().buildIndex + 1);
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
        if (!isDead && other.gameObject.CompareTag("Enemy"))
        {
            StartCoroutine(Die());
        }
    }

    IEnumerator Die()
    {
        isDead = true;
        Time.timeScale = 0;
        MusicPlayer.PlaySfx(deathSound);
        CameraFollow.Shake(0.05f, 0.35f);
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            sr.color = new Color(1f, 0.25f, 0.25f, sr.color.a);

        yield return new WaitForSecondsRealtime(0.4f);
        SceneFader.Load(SceneManager.GetActiveScene().buildIndex);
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
