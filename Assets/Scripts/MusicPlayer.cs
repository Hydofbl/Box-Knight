using UnityEngine;

// Sahnedeki müzik kaynağının yerine sahneler arası yaşayan tek bir kaynak kullanır:
// müzik ölümde ve sahne geçişinde baştan başlamaz, ses seviyesi sabit kalır.
public class MusicPlayer : MonoBehaviour
{
    static AudioSource music, sfx;

    void Awake()
    {
        AudioSource local = GetComponent<AudioSource>();
        if (music == null)
        {
            GameObject go = new GameObject("PersistentAudio");
            DontDestroyOnLoad(go);
            music = go.AddComponent<AudioSource>();
            music.clip = local.clip;
            music.volume = local.volume;
            music.pitch = local.pitch;
            music.loop = true;
            music.Play();
            sfx = go.AddComponent<AudioSource>();
        }
        local.Stop();
        local.enabled = false;
    }

    // Sahne değişse de kesilmeyen ses efekti
    public static void PlaySfx(AudioClip clip)
    {
        if (sfx != null && clip != null)
            sfx.PlayOneShot(clip);
    }
}
