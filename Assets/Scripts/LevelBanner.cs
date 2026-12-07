using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Bölüm açılınca adını kısa süre gösterir ("Level1" -> "Level 1")
public class LevelBanner : MonoBehaviour
{
    static readonly Color TitleColor = new Color(0.204f, 0.663f, 0.792f, 1f);

    public static void Show()
    {
        string name = Progress.DisplayName(SceneManager.GetActiveScene().buildIndex);

        GameObject root = new GameObject("LevelBanner");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400; // duraklatma menüsünün (500) altında
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        // 1920x1080'den dar ya da uzun ekranda (16:10, 4:3, 21:9) tuval o yönde büyür: yerleşim
        // 1080p'deki gibi kalır, kenara bağlı öğeler ekranın kenarında durur
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(root.transform, false);
        TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = name;
        text.fontSize = 110;
        text.color = TitleColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = new Vector2(1400f, 200f);
        text.rectTransform.anchoredPosition = new Vector2(0f, 220f);

        root.AddComponent<LevelBanner>().StartCoroutine(Play(root, text));
    }

    static IEnumerator Play(GameObject root, TMP_Text text)
    {
        Vector2 basePos = text.rectTransform.anchoredPosition;
        yield return Fade(text, basePos, 0f, 1f, 0.25f, 24f);
        yield return new WaitForSecondsRealtime(1.1f);
        yield return Fade(text, basePos, 1f, 0f, 0.4f, 0f);
        Destroy(root);
    }

    // Saydamlık değişirken yazı biraz aşağıdan yerine oturur
    static IEnumerator Fade(TMP_Text text, Vector2 basePos, float from, float to, float duration, float rise)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            float e = 1f - (1f - t) * (1f - t);
            text.alpha = Mathf.Lerp(from, to, e);
            text.rectTransform.anchoredPosition = basePos + Vector2.down * (rise * (1f - e));
            yield return null;
        }
        text.alpha = to;
        text.rectTransform.anchoredPosition = basePos;
    }
}
