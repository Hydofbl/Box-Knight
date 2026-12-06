using UnityEngine;

// Oyuncu ayarları; PlayerPrefs ile kalıcı. Ses seviyeleri 0..1.
public static class GameSettings
{
    const string MusicKey = "settings.music";
    const string SfxKey = "settings.sfx";

    static float? music, sfx;

    public static float Music
    {
        get => music ??= PlayerPrefs.GetFloat(MusicKey, 1f);
        set => Store(MusicKey, ref music, value);
    }

    public static float Sfx
    {
        get => sfx ??= PlayerPrefs.GetFloat(SfxKey, 1f);
        set => Store(SfxKey, ref sfx, value);
    }

    static void Store(string key, ref float? field, float value)
    {
        field = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(key, field.Value);
        PlayerPrefs.Save();
    }
}
