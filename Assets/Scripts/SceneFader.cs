using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Sahne geçişlerinde basamaklı (retro) kararma; ilk çağrıda kendini kurar
public class SceneFader : MonoBehaviour
{
    const float Duration = 0.22f;
    const int Steps = 4;
    static readonly Color FadeColor = new Color(0.06f, 0.05f, 0.07f, 1f);

    static SceneFader instance;
    Image image;
    bool busy;

    // Kararma ya da açılma sürüyor mu
    public static bool Busy => instance && instance.busy;

    public static void Load(int buildIndex)
    {
        if (!instance)
            Create();
        if (!instance.busy)
            instance.StartCoroutine(instance.Run(buildIndex));
    }

    static void Create()
    {
        GameObject go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        GameObject fade = new GameObject("Fade");
        fade.transform.SetParent(go.transform, false);
        Image img = fade.AddComponent<Image>();
        img.raycastTarget = false;
        img.rectTransform.anchorMin = Vector2.zero;
        img.rectTransform.anchorMax = Vector2.one;
        img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;

        instance = go.AddComponent<SceneFader>();
        instance.image = img;
        instance.SetAlpha(0f);
    }

    IEnumerator Run(int buildIndex)
    {
        busy = true;
        yield return Fade(0f, 1f);
        yield return SceneManager.LoadSceneAsync(buildIndex);
        yield return Fade(1f, 0f);
        busy = false;
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Duration)
        {
            SetAlpha(Mathf.Lerp(from, to, Mathf.Floor(t * Steps) / Steps));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        Color c = FadeColor;
        c.a = a;
        image.color = c;
    }
}
