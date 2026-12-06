using UnityEngine;
using UnityEngine.SceneManagement;

// Aynı bölümün yeniden başlaması (ölüm, R, duraklatma menüsünden Restart) bölüme yeni girişten ayrılır.
// Yeniden başlamada bulmaca baştan kurulur ama süre kaldığı yerden sürer: en iyi süre, bölümü ölümler
// dahil bitirmenin gerçek süresidir. Bölüm adı da yeniden gösterilmez.
public static class LevelSession
{
    static int pending = -1;

    public static bool Restarted { get; private set; }
    public static float CarriedTime { get; private set; }

    public static void Restart(float runTime)
    {
        int index = SceneManager.GetActiveScene().buildIndex;
        pending = index;
        CarriedTime = runTime;
        SceneFader.Load(index);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        pending = -1;
        Restarted = false;
        CarriedTime = 0f;
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
    }

    // Sahnenin Start'larından önce gelir
    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        Restarted = scene.buildIndex == pending;
        pending = -1;
        if (!Restarted)
            CarriedTime = 0f;
    }
}
