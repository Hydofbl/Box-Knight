using UnityEngine;

// Düşman sesleri: koşu animasyonuna bağlı adımlar ve arada bir homurtu.
// Kameraya uzaklıkla kısılır (ekran dışına çıkınca susar), ekrandaki yerine göre sağa-sola kayar.
public class EnemyAudio : MonoBehaviour
{
    const float Near = 0.5f, Far = 2.0f; // birim; ekranın yarı genişliği ~1.6
    const float CallMin = 4f, CallMax = 9f;

    AudioSource source;
    Animator animator;
    AudioClip[] steps, calls;
    int stepPhase = -1, lastStep = -1, lastCall = -1;
    float nextCall;

    public void Init(bool swampy)
    {
        SfxBank bank = SfxBank.I;
        steps = swampy ? bank.swampySteps : bank.chortSteps;
        calls = swampy ? bank.swampyCalls : bank.chortCalls;
        animator = GetComponentInChildren<Animator>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        nextCall = Time.time + Random.Range(1f, CallMax); // düşmanlar aynı anda homurdanmasın
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (!source || !cam || PauseMenu.IsPaused || Time.timeScale == 0f)
            return;

        Vector2 offset = transform.position - cam.transform.position;
        float v = Mathf.Clamp01(1f - (offset.magnitude - Near) / (Far - Near));
        v *= v;
        source.panStereo = Mathf.Clamp(offset.x / Far, -1f, 1f) * 0.6f;
        source.volume = GameSettings.Sfx;

        if (animator)
        {
            int phase = Mathf.FloorToInt(animator.GetCurrentAnimatorStateInfo(0).normalizedTime * 2f);
            if (phase != stepPhase)
            {
                stepPhase = phase;
                if (v > 0.01f)
                    Play(steps, ref lastStep, v * Random.Range(0.8f, 1f));
            }
        }

        if (Time.time >= nextCall)
        {
            nextCall = Time.time + Random.Range(CallMin, CallMax);
            if (v > 0.05f)
                Play(calls, ref lastCall, v);
        }
    }

    void Play(AudioClip[] clips, ref int last, float volume)
    {
        if (clips == null || clips.Length == 0)
            return;
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && i == last)
            i = (i + 1) % clips.Length;
        last = i;
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(clips[i], volume);
    }
}
