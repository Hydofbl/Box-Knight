using UnityEngine;

// Koddan üretilen piksel parçacıklar (toz, parıltı); sprite dosyası gerektirmez
public class Dust : MonoBehaviour
{
    const float Pixel = 0.01f; // 100 PPU'da bir oyun pikseli
    static readonly Color DustColor = new Color(0.82f, 0.76f, 0.66f, 1f);
    static Sprite pixelSprite;

    Vector2 pos, velocity;
    float life, maxLife, gravity;
    SpriteRenderer sr;
    Color color;

    // Tek beyaz piksel; ölçekle büyütülür
    public static Sprite PixelSprite
    {
        get
        {
            if (!pixelSprite)
            {
                Texture2D tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 100f);
            }
            return pixelSprite;
        }
    }

    // Yere yayılan toz bulutu
    public static void Burst(Vector2 at, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 v = new Vector2(Random.Range(-1f, 1f) * speed, Random.Range(0.1f, 0.6f) * speed);
            Spawn(at + new Vector2(Random.Range(-3f, 3f) * Pixel, 0f), v, Random.Range(1, 3),
                Random.Range(0.25f, 0.45f), -0.6f, DustColor);
        }
    }

    // Kırılan taştan saçılan parçalar; çarpma yönüne doğru savrulur, sonra düşer
    static readonly Color[] RockColors =
    {
        new Color32(120, 87, 76, 255), new Color32(85, 60, 52, 255), new Color32(55, 37, 35, 255), new Color32(150, 110, 92, 255)
    };

    public static void Chunks(Vector2 at, Vector2 push, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 v = push * Random.Range(0.1f, 0.35f) + Random.insideUnitCircle * 0.9f + Vector2.up * 0.4f;
            Vector2 offset = new Vector2(Random.Range(-6f, 6f), Random.Range(-6f, 6f)) * Pixel;
            Spawn(at + offset, v, Random.Range(1, 4), Random.Range(0.35f, 0.65f), -4f,
                RockColors[Random.Range(0, RockColors.Length)]);
        }
        Burst(at + Vector2.down * 0.06f, 4, 0.4f);
    }

    // Küçük artı şeklinde parıltı
    public static void Sparkle(Vector2 at)
    {
        Spawn(at, Vector2.zero, 1, 0.3f, 0f, Color.white);
        Spawn(at + Vector2.left * Pixel, Vector2.zero, 1, 0.18f, 0f, Color.white);
        Spawn(at + Vector2.right * Pixel, Vector2.zero, 1, 0.18f, 0f, Color.white);
        Spawn(at + Vector2.up * Pixel, Vector2.zero, 1, 0.18f, 0f, Color.white);
        Spawn(at + Vector2.down * Pixel, Vector2.zero, 1, 0.18f, 0f, Color.white);
    }

    static void Spawn(Vector2 at, Vector2 velocity, int size, float life, float gravity, Color color)
    {
        GameObject go = new GameObject("Dust");
        go.transform.localScale = new Vector3(size, size, 1f);
        Dust d = go.AddComponent<Dust>();
        d.sr = go.AddComponent<SpriteRenderer>();
        d.sr.sprite = PixelSprite;
        d.sr.sortingOrder = 20;
        d.sr.color = color;
        d.pos = at;
        d.velocity = velocity;
        d.life = d.maxLife = life;
        d.gravity = gravity;
        d.color = color;
        d.Snap();
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        velocity.y += gravity * Time.deltaTime;
        velocity *= Mathf.Exp(-4f * Time.deltaTime);
        pos += velocity * Time.deltaTime;
        color.a = Mathf.Clamp01(life / maxLife * 1.5f);
        sr.color = color;
        Snap();
    }

    // Piksel ızgarasına oturt, bulanık kaymasın
    void Snap()
    {
        transform.position = new Vector3(Mathf.Round(pos.x / Pixel) * Pixel, Mathf.Round(pos.y / Pixel) * Pixel, 0f);
    }
}
