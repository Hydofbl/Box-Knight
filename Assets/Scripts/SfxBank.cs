using System.Collections.Generic;
using UnityEngine;

// Oyun içi küçük sesler tek bir varlıkta durur (Resources/SfxBank); sahnelere tek tek bağlamak gerekmez.
// Klipler normalize kapalı içe aktarılır: dosyadaki seviye, seslerin birbirine göre önem sırasıdır.
[CreateAssetMenu(menuName = "Box Knight/Sfx Bank")]
public class SfxBank : ScriptableObject
{
    public AudioClip boxIn, boxOut, stoneBump;
    public AudioClip uiMove, uiConfirm, uiBack;
    public AudioClip[] land, steps, ladder;
    public AudioClip spikeHit, caveAmbience;
    public AudioClip[] chortSteps, chortCalls, swampySteps, swampyCalls;

    static SfxBank instance;
    public static SfxBank I => instance ? instance : instance = Resources.Load<SfxBank>("SfxBank") ?? CreateInstance<SfxBank>();

    static readonly Dictionary<AudioClip[], int> lastPick = new Dictionary<AudioClip[], int>();

    // Sık çalan sesler: art arda aynı çeşit gelmez, perde ve şiddet biraz oynar
    public static void PlayVariant(AudioClip[] clips, float volume = 1f, float pitch = 1f, float jitter = 0.06f)
    {
        if (clips == null || clips.Length == 0)
            return;
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && lastPick.TryGetValue(clips, out int last) && i == last)
            i = (i + 1) % clips.Length;
        lastPick[clips] = i;
        MusicPlayer.PlaySfx(clips[i], volume * Random.Range(1f - 2f * jitter, 1f), pitch * Random.Range(1f - jitter, 1f + jitter));
    }

    public static void UiConfirm() => MusicPlayer.PlayUi(I.uiConfirm);
    public static void UiBack() => MusicPlayer.PlayUi(I.uiBack);
}
