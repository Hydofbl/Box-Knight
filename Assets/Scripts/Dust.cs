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
    bool unscaled; // ölüm anında zaman durmuşken de uçsun
    bool gathering; // dağılmanın tersi: parça bir noktaya doğru toplanır
    Vector2 from, to;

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

    // Ölen şövalye ya da kutu piksel piksel dağılır; zaman durmuşken de hareket eder
    public static void Shatter(Vector2 at, Color[] palette, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = new Vector2(Random.Range(-5f, 5f), Random.Range(-7f, 7f)) * Pixel;
            Vector2 v = (offset.normalized + Random.insideUnitCircle * 0.5f) * Random.Range(0.5f, 1.3f) + Vector2.up * 0.6f;
            Spawn(at + offset, v, Random.Range(1, 3), Random.Range(0.45f, 0.75f), -5f,
                palette[Random.Range(0, palette.Length)], true);
        }
    }

    // Yeniden doğuş: parçalar çevreden gelip şövalyenin yerinde toplanır
    public static void Gather(Vector2 at, Color[] palette, int count, float duration)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 start = at + Random.insideUnitCircle.normalized * Random.Range(0.14f, 0.26f);
            Vector2 end = at + new Vector2(Random.Range(-4f, 4f), Random.Range(-8f, 8f)) * Pixel;
            Dust d = Spawn(start, Vector2.zero, Random.Range(1, 3), duration * Random.Range(0.75f, 1f), 0f,
                palette[Random.Range(0, palette.Length)], true);
            d.gathering = true;
            d.from = start;
            d.to = end;
            d.color.a = 0f;
            d.sr.color = d.color;
        }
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

    static Dust Spawn(Vector2 at, Vector2 velocity, int size, float life, float gravity, Color color, bool unscaled = false)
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
        d.unscaled = unscaled;
        d.Snap();
        return d;
    }

    void Update()
    {
        float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        life -= dt;
        if (life <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        if (gathering)
        {
            float k = 1f - life / maxLife;
            pos = Vector2.Lerp(from, to, k * k); // yavaş başlar, hızlanarak yerine oturur
            color.a = Mathf.Clamp01(k * 2.5f);
        }
        else
        {
            velocity.y += gravity * dt;
            velocity *= Mathf.Exp(-4f * dt);
            pos += velocity * dt;
            color.a = Mathf.Clamp01(life / maxLife * 1.5f);
        }
        sr.color = color;
        Snap();
    }

    // Piksel ızgarasına oturt, bulanık kaymasın
    void Snap()
    {
        transform.position = new Vector3(Mathf.Round(pos.x / Pixel) * Pixel, Mathf.Round(pos.y / Pixel) * Pixel, 0f);
    }
}
