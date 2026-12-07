using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Koddan kurulan menüler (duraklatma, ayarlar) için ortak parçalar; ana menüyle aynı görünüm
public static class PixelUi
{
    public static readonly Color DimColor = new Color(0.06f, 0.05f, 0.07f, 0.75f);
    public static readonly Color TitleColor = new Color(0.204f, 0.663f, 0.792f, 1f);
    public static readonly Color Accent = new Color(0.868f, 0.557f, 0.051f, 1f);

    public static ColorBlock MenuColors(ColorBlock colors)
    {
        colors.normalColor = new Color(0.538f, 0.345f, 0.007f, 0.404f);
        colors.highlightedColor = new Color(0.868f, 0.557f, 0.051f, 0.902f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(1f, 0.718f, 0.2f, 1f);
        colors.fadeDuration = 0.1f;
        return colors;
    }

    public static GameObject CreateCanvas(string name, int sortingOrder)
    {
        GameObject root = new GameObject(name);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        // 1920x1080'den dar ya da uzun ekranda (16:10, 4:3, 21:9) tuval o yönde büyür: yerleşim
        // 1080p'deki gibi kalır, kenara bağlı öğeler ekranın kenarında durur
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.AddComponent<GraphicRaycaster>();
        return root;
    }

    public static Image Dim(Transform parent)
    {
        Image dim = NewChild<Image>("Dim", parent);
        dim.color = DimColor;
        Stretch(dim.rectTransform);
        return dim;
    }

    public static TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
    {
        TextMeshProUGUI t = NewChild<TextMeshProUGUI>("Text", parent);
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = box;
        t.rectTransform.anchoredPosition = pos;
        return t;
    }

    // Panel sprite'lı buton; pikseller oyun pikseliyle aynı boyda (6x)
    public static Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, Sprite sprite, UnityAction onClick, bool confirmSound = true)
    {
        Image image = NewChild<Image>(label + "Button", parent);
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / 6f;
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = pos;

        Button button = image.gameObject.AddComponent<Button>();
        button.colors = MenuColors(button.colors);
        if (confirmSound)
            button.onClick.AddListener(SfxBank.UiConfirm);
        if (onClick != null)
            button.onClick.AddListener(onClick);

        TextMeshProUGUI text = MakeText(image.transform, label, 64, Color.white, Vector2.zero, Vector2.zero);
        Stretch(text.rectTransform);
        return button;
    }

    // Klavye ve gamepad gezinmesi yalnız bu menünün içinde kalsın
    public static void ChainVertical(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
            nav.selectOnUp = items[(i + items.Length - 1) % items.Length];
            nav.selectOnDown = items[(i + 1) % items.Length];
            items[i].navigation = nav;
        }
    }

    public static T NewChild<T>(string name, Transform parent) where T : Component
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        // RectTransform zaten var; AddComponent onu ikinci kez ekleyemez ve null döner
        T existing = go.GetComponent<T>();
        return existing ? existing : go.AddComponent<T>();
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
