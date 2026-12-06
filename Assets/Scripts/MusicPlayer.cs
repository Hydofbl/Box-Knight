using UnityEngine;
using UnityEngine.EventSystems;

// Sahnedeki müzik kaynağının yerine sahneler arası yaşayan tek bir kaynak kullanır:
// müzik ölümde ve sahne geçişinde baştan başlamaz, ses seviyesi sabit kalır.
public class MusicPlayer : MonoBehaviour
{
    const float OpenCutoff = 22000f, SlowMoCutoff = 900f, SlowMoPitch = 0.9f;

    static AudioSource music, sfx;
    static AudioSource[] voices; // perdesi oynayan sesler için; PlayOneShot kaynağın perdesini paylaşır
    static int nextVoice;
    static GameObject lastSelected;
    static int uiSoundFrame = -10;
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
            voices = new AudioSource[6];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = sfxGo.AddComponent<AudioSource>();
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
        NavigationTick();
    }

    // Klavye ya da gamepad ile menüde odak değişince kısa tık; fareyle tıklama ve onay sesiyle aynı anda çalmaz
    static void NavigationTick()
    {
        GameObject selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (selected == lastSelected)
            return;
        if (selected && lastSelected && !Input.GetMouseButton(0) && Time.frameCount - uiSoundFrame > 2)
            PlayUi(SfxBank.I.uiMove);
        lastSelected = selected;
    }

    public static void SetSlowMo(bool on)
    {
        slowMo = on;
    }

    // Sahne değişse de kesilmeyen ses efekti
    public static void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (sfx == null || clip == null)
            return;
        if (pitch == 1f)
        {
            sfx.PlayOneShot(clip, volume);
            return;
        }
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.pitch = pitch;
        voice.volume = volume * GameSettings.Sfx;
        voice.clip = clip;
        voice.Play();
    }

    // Arayüz sesi: aynı anda gelen odak değişimi ayrıca tıklamasın
    public static void PlayUi(AudioClip clip, float pitch = 1f)
    {
        uiSoundFrame = Time.frameCount;
        PlaySfx(clip, 1f, pitch);
    }
}
