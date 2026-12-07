using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Diken karoları: şövalyeyi öldürür, kutuya zarar vermez. Dikenin içindeyken kutudan çıkmak da öldürür.
// Düşmanlar dikenin önünde döner. Bölümün bütün dikenleri tek bir tilemap'te (Spikes ızgarası) durur;
// karo çarpıştırıcısı tetikleyicidir ve hücrenin tamamını kaplar, ölüm ise yalnız dikenin dibinde olur:
// uçlara sürtünmek affedilir. Tavandaki (180° döndürülmüş) dikende bu bölge hücrenin üst yarısıdır.
public class Spikes : MonoBehaviour
{
    static readonly List<Spikes> all = new List<Spikes>();

    // Öldüren bölge, hücre merkezine göre (dik duran diken için): 12x8 piksel, hücrenin alt yarısı
    static readonly Vector2 HitSize = new Vector2(0.12f, 0.08f);
    const float HitOffset = -0.04f;

    Tilemap tilemap;

    void Awake() => tilemap = GetComponent<Tilemap>();
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    // Tilemap'i olmayan (eski tek tek diken nesnesi) bileşen hiçbir şey yapmaz
    void OnTriggerEnter2D(Collider2D other) => Hit(other);
    void OnTriggerStay2D(Collider2D other) => Hit(other);

    void Hit(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (tilemap && body && body.TryGetComponent(out PlayerManager player) && !player.isBoxModeOn && Touches(other.bounds))
            player.Kill(SfxBank.I.spikeHit);
    }

    // Gövdenin kapladığı hücrelerdeki dikenlerin öldüren bölgesine değiyor mu
    bool Touches(Bounds b)
    {
        Vector3Int min = tilemap.WorldToCell(b.min), max = tilemap.WorldToCell(b.max);
        for (int y = min.y; y <= max.y; y++)
        {
            for (int x = min.x; x <= max.x; x++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!tilemap.HasTile(cell))
                    continue;
                bool ceiling = Vector3.Dot(tilemap.GetTransformMatrix(cell).MultiplyVector(Vector3.up), Vector3.up) < 0f;
                Vector2 center = (Vector2)tilemap.GetCellCenterWorld(cell) + Vector2.up * (ceiling ? -HitOffset : HitOffset);
                Bounds hit = new Bounds(center, HitSize);
                if (hit.Intersects(b))
                    return true;
            }
        }
        return false;
    }

    // Verilen noktanın bulunduğu karoda diken var mı
    public static bool At(Vector2 point)
    {
        foreach (Spikes s in all)
            if (s.tilemap && s.tilemap.HasTile(s.tilemap.WorldToCell(point)))
                return true;
        return false;
    }
}
