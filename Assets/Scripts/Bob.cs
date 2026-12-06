using UnityEngine;

// Nesneyi piksel adımlarıyla aşağı yukarı süzdürür; istenirse ara sıra parlatır
public class Bob : MonoBehaviour
{
    [SerializeField] private float pixels = 2f;
    [SerializeField] private float period = 1.4f;
    [SerializeField] private bool sparkle;

    Vector3 start;
    float phase, nextSparkle;

    void OnEnable()
    {
        start = transform.position;
        phase = Random.value * period;
        nextSparkle = Time.time + Random.Range(0.5f, 2.5f);
    }

    void OnDisable()
    {
        transform.position = start;
    }

    void Update()
    {
        float s = Mathf.Sin((Time.time + phase) / period * 2f * Mathf.PI);
        transform.position = start + Vector3.up * (Mathf.Round(s * pixels) * 0.01f);

        if (sparkle && Time.time >= nextSparkle)
        {
            nextSparkle = Time.time + Random.Range(1.5f, 3f);
            Vector2 jitter = new Vector2(Random.Range(-3, 4), Random.Range(-2, 3)) * 0.01f;
            Dust.Sparkle((Vector2)transform.position + jitter);
        }
    }
}
