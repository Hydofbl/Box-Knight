using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bölüm ilerlemesi; PlayerPrefs ile kalıcı. Anahtar sahne adıdır, bölümlerin sırası değişse de kayıt bozulmaz.
// Bölümler: build listesinde ana menüden (0) sonra, son sahneden (Credits) önce.
public static class Progress
{
    const string BestKey = "progress.best.";
    public const int FirstLevel = 1;
    public static int LastLevel => SceneManager.sceneCountInBuildSettings - 2;

    public static string SceneName(int buildIndex) => Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));

    // "Level1" -> "Level 1"
    public static string DisplayName(int buildIndex) => Regex.Replace(SceneName(buildIndex), @"(\D)(\d)", "$1 $2");

    public static bool IsLevel(int buildIndex) => buildIndex >= FirstLevel && buildIndex <= LastLevel;

    // En iyi süre (saniye); hiç bitirilmediyse -1
    public static float BestTime(int buildIndex) => PlayerPrefs.GetFloat(BestKey + SceneName(buildIndex), -1f);

    public static bool Completed(int buildIndex) => BestTime(buildIndex) >= 0f;

    public static bool Unlocked(int buildIndex) => buildIndex == FirstLevel || Completed(buildIndex - 1);

    public static bool AnyCompleted
    {
        get
        {
            for (int i = FirstLevel; i <= LastLevel; i++)
                if (Completed(i))
                    return true;
            return false;
        }
    }

    // Sıradaki bölüm: bitirilmemiş ilk açık bölüm; hepsi bittiyse sonuncusu
    public static int Next
    {
        get
        {
            for (int i = FirstLevel; i <= LastLevel; i++)
                if (!Completed(i))
                    return i;
            return LastLevel;
        }
    }

    // Oyun açıkken rekoru kırılan bölümler (bitiş ekranında vurgulanır)
    static readonly HashSet<int> sessionRecords = new HashSet<int>();

    public static bool NewRecordThisSession(int buildIndex) => sessionRecords.Contains(buildIndex);

    // Bitirilen bölümü kaydeder; yeni rekorsa true
    public static bool Complete(int buildIndex, float time)
    {
        if (!IsLevel(buildIndex))
            return false;
        float best = BestTime(buildIndex);
        if (best >= 0f && time >= best)
            return false;
        PlayerPrefs.SetFloat(BestKey + SceneName(buildIndex), time);
        PlayerPrefs.Save();
        sessionRecords.Add(buildIndex);
        return true;
    }

    public static string FormatTime(float seconds)
    {
        int whole = Mathf.FloorToInt(seconds);
        return $"{whole / 60}:{whole % 60:00}.{Mathf.FloorToInt((seconds - whole) * 10f)}";
    }
}
