using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// İki nokta arasında gidip gelen tahta platform; uçlarda kısa bekler, kalkış ve duruş yumuşaktır.
// Üstünde duranları (şövalye, kutu, düşman) taşır: fizik adımından hemen önce yolcunun hızına
// platformun hızı eklenir, adım biter bitmez geri alınır. Yolcu fizik içinde hareket ettiği için
// ara karelerde yumuşatılır (konumdan ışınlamak 50 Hz'de basamaklı kayar ve titrer); kendi hızı ise
// hiç değişmez: kutudan fırlatma platformun hızını almaz, nişan noktaları gösterdiği yere gider.
// Yolu arkada noktalı bir ray olarak çizilir.
[DefaultExecutionOrder(50)] // yolcuların kendi FixedUpdate'i hızlarını yazdıktan sonra eklensin
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Vector2 start, end;
    [SerializeField] private float speed = 0.5f; // birim/saniye, ortalama
    [SerializeField] private float pause = 0.8f;  // uçlarda bekleme; binmeye vakit kalsın
    [SerializeField] private Sprite railDot, railAnchor;

    const float RailSpacing = 0.04f; // 4 piksel
    const int RailSortingOrder = 1;   // tuğlanın önünde, platformun arkasında

    Rigidbody2D rb;
    BoxCollider2D box;
    float time;
    readonly List<Collider2D> hits = new List<Collider2D>();
    readonly Dictionary<Rigidbody2D, Vector2> carried = new Dictionary<Rigidbody2D, Vector2>();

    public void SetPath(Vector2 from, Vector2 to)
    {
        start = from;
        end = to;
        transform.position = from;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.position = start;
        BuildRail();
        StartCoroutine(AfterPhysics());
    }

    // Fizik adımı bitince eklenen taşıma hızı geri alınır; Update'te yolcunun yalnız kendi hızı görünür
    IEnumerator AfterPhysics()
    {
        WaitForFixedUpdate wait = new WaitForFixedUpdate();
        while (true)
        {
            yield return wait;
            foreach (KeyValuePair<Rigidbody2D, Vector2> pair in carried)
                if (pair.Key)
                    pair.Key.linearVelocity -= pair.Value;
            carried.Clear();
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float travel = Mathf.Max(Vector2.Distance(start, end) / speed, 0.01f);
        float next = (time + dt) % (2f * (travel + pause));

        float u;
        if (next < pause) u = 0f;
        else if (next < pause + travel) u = (next - pause) / travel;
        else if (next < 2f * pause + travel) u = 1f;
        else u = 1f - (next - 2f * pause - travel) / travel;

        Vector2 target = Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, u));
        Vector2 delta = target - rb.position;
        if (delta.y < 0f && SomethingBelow(-delta.y))
            return; // kimseyi ezmez: altı boşalana dek havada bekler
        time = next;
        if (delta == Vector2.zero)
            return;

        CarryRiders(delta / dt);
        rb.MovePosition(target);
    }

    bool SomethingBelow(float distance)
    {
        Vector2 size = box.size;
        float bottom = rb.position.y + box.offset.y - size.y * 0.5f;
        float h = distance + 0.01f;
        Vector2 center = new Vector2(rb.position.x + box.offset.x, bottom - h * 0.5f);
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapBox(center, new Vector2(size.x - 0.02f, h), 0f, filter, hits);
        foreach (Collider2D hit in hits)
            if (hit.attachedRigidbody && hit.attachedRigidbody != rb && hit.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
                return true;
        return false;
    }

    // Üst yüzeyin üstündeki şeritte duran gövdeler yolcudur. Fizik gövdeleri birbirine değmeden
    // ~2 piksel arayla oturtur; şerit dar olursa yolcu bazı adımlarda kaçırılır ve inen asansörde zıplar.
    const float RiderReach = 0.05f;

    void CarryRiders(Vector2 velocity)
    {
        Vector2 size = box.size;
        float top = rb.position.y + box.offset.y + size.y * 0.5f;
        Vector2 center = new Vector2(rb.position.x + box.offset.x, top + (RiderReach - 0.01f) * 0.5f);
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapBox(center, new Vector2(size.x - 0.02f, RiderReach + 0.01f), 0f, filter, hits);

        foreach (Collider2D hit in hits)
        {
            Rigidbody2D body = hit.attachedRigidbody;
            if (!body || body == rb || body.bodyType != RigidbodyType2D.Dynamic || carried.ContainsKey(body))
                continue;
            if (body.linearVelocity.y - velocity.y > 0.3f) // fırlayıp kalkan kutu taşınmaz
                continue;
            body.linearVelocity += velocity;
            carried.Add(body, velocity);
        }
    }

    void BuildRail()
    {
        if (!railDot)
            return;
        Transform rail = new GameObject(name + " Rail").transform;
        rail.SetParent(transform.parent, false);

        Vector2 offset = box ? box.offset : Vector2.zero;
        Vector2 a = start + offset, b = end + offset;
        int count = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / RailSpacing));
        for (int i = 0; i <= count; i++)
            RailPiece(rail, railDot, Vector2.Lerp(a, b, (float)i / count));
        if (railAnchor)
        {
            RailPiece(rail, railAnchor, a);
            RailPiece(rail, railAnchor, b);
        }
    }

    static void RailPiece(Transform parent, Sprite sprite, Vector2 position)
    {
        GameObject go = new GameObject("RailPiece");
        go.transform.SetParent(parent, false);
        // Piksel ızgarasına oturt: 1 piksel = 0.01 birim
        go.transform.position = new Vector3(Mathf.Round(position.x * 100f) / 100f, Mathf.Round(position.y * 100f) / 100f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = RailSortingOrder;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.7f, 0.3f, 0.8f);
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireCube(end, GetComponent<BoxCollider2D>() ? (Vector3)GetComponent<BoxCollider2D>().size : Vector3.one * 0.1f);
    }
}
