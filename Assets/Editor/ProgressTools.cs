using UnityEditor;
using UnityEngine;

// Bölüm seçimini denemek için: kayıtlı ilerlemeyi sıfırla ya da birkaç bölümü bitmiş say
public static class ProgressTools
{
    [MenuItem("Tools/Box Knight/Progress/Reset")]
    static void Reset()
    {
        for (int i = Progress.FirstLevel; i <= Progress.LastLevel; i++)
            PlayerPrefs.DeleteKey("progress.best." + Progress.SceneName(i));
        PlayerPrefs.Save();
        Debug.Log("Progress: sıfırlandı.");
    }

    [MenuItem("Tools/Box Knight/Progress/Complete First Two Levels")]
    static void CompleteTwo()
    {
        Reset();
        Progress.Complete(Progress.FirstLevel, 41.3f);
        Progress.Complete(Progress.FirstLevel + 1, 83.7f);
        Debug.Log("Progress: ilk iki bölüm bitmiş sayıldı (deneme süreleri).");
    }
}
