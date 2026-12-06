using System.Collections.Generic;
using UnityEngine;

// Diken: şövalyeyi öldürür, kutuya zarar vermez. Dikenin içindeyken kutudan çıkmak da öldürür.
// Düşmanlar dikenin önünde döner.
public class Spikes : MonoBehaviour
{
    static readonly List<Spikes> all = new List<Spikes>();

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void OnTriggerEnter2D(Collider2D other) => Hit(other);
    void OnTriggerStay2D(Collider2D other) => Hit(other);

    static void Hit(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (body && body.TryGetComponent(out PlayerManager player) && !player.isBoxModeOn)
            player.Kill(SfxBank.I.spikeHit);
    }

    // Verilen noktanın bulunduğu karoda diken var mı (karo 0.16 birim)
    public static bool At(Vector2 point)
    {
        foreach (Spikes s in all)
        {
            Vector2 d = point - (Vector2)s.transform.position;
            if (Mathf.Abs(d.x) < 0.08f && Mathf.Abs(d.y) < 0.08f)
                return true;
        }
        return false;
    }
}
