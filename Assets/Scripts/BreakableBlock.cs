using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Çatlak taş: hızla çarpan kutu kırar. Bitişik çatlak taşlar da kırılır; hepsi hemen geçilebilir
// olur, görüntüleri vurulan taştan dışa doğru sırayla dağılır. Böylece duvar ya da kafes tek vuruşla açılır.
public class BreakableBlock : MonoBehaviour
{
    // Kutunun çarpma yönündeki hızı en az bu kadar olmalı (birim/sn; tam güçte atış 5)
    public const float BreakSpeed = 2.2f;
    // Bunun üstündeki ama kırmaya yetmeyen çarpmada taştan toz dökülür: "kırılabilir, daha sert vur"
    public const float BumpSpeed = 0.8f;
    const float CellSize = 0.16f;
    const float CascadeDelay = 0.04f;

    [SerializeField] private AudioClip breakSound;

    static readonly List<BreakableBlock> all = new List<BreakableBlock>();
    bool broken;
    float lastBump = -1f;
    static float lastBumpSound = -1f; // iki taşa birden değince ses üst üste binmesin

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public void Break(Vector2 push)
    {
        if (broken)
            return;
        MusicPlayer.PlaySfx(breakSound);
        CameraFollow.Shake(0.03f, 0.15f);
        Rumble.Pulse(0.45f, 0.35f, 0.18f);

        // Bağlı taşları genişlik öncelikli bul; uzaklık, dağılma sırasını belirler
        Queue<(BreakableBlock block, int ring)> queue = new Queue<(BreakableBlock, int)>();
        broken = true;
        queue.Enqueue((this, 0));
        while (queue.Count > 0)
        {
            (BreakableBlock block, int ring) = queue.Dequeue();
            block.GetComponent<Collider2D>().enabled = false;
            block.StartCoroutine(block.Shatter(ring * CascadeDelay, push * Mathf.Pow(0.7f, ring)));
            foreach (BreakableBlock other in all)
            {
                if (!other.broken && Vector2.Distance(other.transform.position, block.transform.position) < CellSize * 1.1f)
                {
                    other.broken = true;
                    queue.Enqueue((other, ring + 1));
                }
            }
        }
    }

    public void Bump(Vector2 at, Vector2 push)
    {
        if (broken || Time.time - lastBump < 0.25f)
            return;
        lastBump = Time.time;
        Dust.Chunks(at, push * 0.3f, 3);
        if (Time.time - lastBumpSound > 0.1f)
        {
            lastBumpSound = Time.time;
            MusicPlayer.PlaySfx(SfxBank.I.stoneBump, Mathf.Lerp(0.5f, 1f, push.magnitude / BreakSpeed), Random.Range(0.95f, 1.05f));
        }
    }

    IEnumerator Shatter(float delay, Vector2 push)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);
        Dust.Chunks(transform.position, push, 10);
        Destroy(gameObject);
    }
}
