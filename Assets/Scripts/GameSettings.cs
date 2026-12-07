using UnityEngine;

// Oyuncu ayarları; PlayerPrefs ile kalıcı. Ses seviyeleri ve sarsıntı 0..1.
public static class GameSettings
{
    const string MusicKey = "settings.music";
    const string SfxKey = "settings.sfx";
    const string ShakeKey = "settings.shake";
    const string VibrationKey = "settings.vibration";

    static float? music, sfx, shake;
    static bool? vibration;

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

    // Ekran sarsıntısının gücü; 0 kapatır
    public static float Shake
    {
        get => shake ??= PlayerPrefs.GetFloat(ShakeKey, 1f);
        set => Store(ShakeKey, ref shake, value);
    }

    public static bool Vibration
    {
        get => vibration ??= PlayerPrefs.GetInt(VibrationKey, 1) == 1;
        set
        {
            vibration = value;
            PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    static void Store(string key, ref float? field, float value)
    {
        field = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(key, field.Value);
        PlayerPrefs.Save();
    }
}
