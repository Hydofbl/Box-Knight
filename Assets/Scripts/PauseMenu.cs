using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ESC ile açılan duraklatma menüsü; arayüzünü kodla kurar, bölümlerde GameManager ekler
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    static readonly Color DimColor = new Color(0.06f, 0.05f, 0.07f, 0.75f);
    static readonly Color TitleColor = new Color(0.204f, 0.663f, 0.792f, 1f);

    GameObject root;
    GameObject firstButton;

    public void Init(Sprite buttonSprite)
    {
        IsPaused = false;
        Build(buttonSprite);
        root.SetActive(false);
    }

    void OnDestroy()
    {
        IsPaused = false;
        if (root)
            Destroy(root);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            SetPaused(!IsPaused);
    }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        // Nişan alırken durdurulursa nişan iptal olur; devamda zaman hep normale döner
        Time.timeScale = paused ? 0f : 1f;
        Time.fixedDeltaTime = 0.02f;
        MusicPlayer.SetSlowMo(paused);
        root.SetActive(paused);
        if (paused && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(firstButton);
    }

    void Resume() => SetPaused(false);
    void Restart() => SceneFader.Load(SceneManager.GetActiveScene().buildIndex);
    void MainMenu() => SceneFader.Load(0);

    void Build(Sprite buttonSprite)
    {
        root = new GameObject("PauseMenu");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        Image dim = NewChild<Image>("Dim", root.transform);
        dim.color = DimColor;
        Stretch(dim.rectTransform);

        TextMeshProUGUI title = NewChild<TextMeshProUGUI>("Title", root.transform);
        title.text = "Paused";
        title.fontSize = 120;
        title.color = TitleColor;
        title.alignment = TextAlignmentOptions.Center;
        title.rectTransform.sizeDelta = new Vector2(1000f, 160f);
        title.rectTransform.anchoredPosition = new Vector2(0f, 230f);

        firstButton = NewButton("Resume", 60f, buttonSprite, Resume);
        NewButton("Restart", -90f, buttonSprite, Restart);
        NewButton("Main Menu", -240f, buttonSprite, MainMenu);
    }

    GameObject NewButton(string label, float y, Sprite sprite, UnityEngine.Events.UnityAction onClick)
    {
        Image image = NewChild<Image>(label + "Button", root.transform);
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / 6f; // panel pikselleri oyun pikseliyle aynı boyda
        image.rectTransform.sizeDelta = new Vector2(500f, 120f);
        image.rectTransform.anchoredPosition = new Vector2(0f, y);

        // Ana menü butonlarıyla aynı renkler
        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.538f, 0.345f, 0.007f, 0.404f);
        colors.highlightedColor = new Color(0.868f, 0.557f, 0.051f, 0.902f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(1f, 0.718f, 0.2f, 1f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI text = NewChild<TextMeshProUGUI>("Label", image.transform);
        text.text = label;
        text.fontSize = 64;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        Stretch(text.rectTransform);
        return image.gameObject;
    }

    static T NewChild<T>(string name, Transform parent) where T : Component
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
