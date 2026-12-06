using UnityEngine;

// Sahnedeki müzik kaynağının yerine sahneler arası yaşayan tek bir kaynak kullanır:
// müzik ölümde ve sahne geçişinde baştan başlamaz, ses seviyesi sabit kalır.
public class MusicPlayer : MonoBehaviour
{
    const float OpenCutoff = 22000f, SlowMoCutoff = 900f, SlowMoPitch = 0.9f;

    static AudioSource music, sfx;
    static AudioLowPassFilter lowPass;
    static float basePitch, baseVolume;
    static bool slowMo;

    void Awake()
    {
        AudioSource local = GetComponent<AudioSource>();
        if (music == null)
        {
            GameObject go = new GameObject("PersistentMusic");
            DontDestroyOnLoad(go);
            music = go.AddComponent<AudioSource>();
            music.clip = local.clip;
            music.volume = (baseVolume = local.volume) * GameSettings.Music;
            music.pitch = basePitch = local.pitch;
            music.loop = true;
            music.Play();
            lowPass = go.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = OpenCutoff;

            GameObject sfxGo = new GameObject("PersistentSfx");
            DontDestroyOnLoad(sfxGo);
            sfx = sfxGo.AddComponent<AudioSource>();
        }
        local.Stop();
        local.enabled = false;
        slowMo = false;
    }

    void Update()
    {
        float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
        float targetCutoff = slowMo ? SlowMoCutoff : OpenCutoff;
        lowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(lowPass.cutoffFrequency), Mathf.Log(targetCutoff), k));
        music.pitch = Mathf.Lerp(music.pitch, basePitch * (slowMo ? SlowMoPitch : 1f), k);
        music.volume = baseVolume * GameSettings.Music;
        sfx.volume = GameSettings.Sfx;
    }

    public static void SetSlowMo(bool on)
    {
        slowMo = on;
    }

    // Sahne değişse de kesilmeyen ses efekti
    public static void PlaySfx(AudioClip clip)
    {
        if (sfx != null && clip != null)
            sfx.PlayOneShot(clip);
    }
}
