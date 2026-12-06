using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ayarlar paneli: müzik ve efekt sesi, tam ekran. Ana menü ve duraklatma menüsü açar.
public class SettingsMenu : MonoBehaviour
{
    static SettingsMenu current;
    public static bool IsOpen => current;
    public static int ClosedFrame { get; private set; } = -1;

    const float LabelX = -470f, ControlX = 90f, ValueX = 500f;
    static readonly Color TrackColor = new Color(0.25f, 0.21f, 0.3f, 1f);

    Action onClose;

    public static void Open(Sprite sprite, Action onClose)
    {
        if (current)
            return;
        GameObject root = PixelUi.CreateCanvas("SettingsMenu", 600);
        current = root.AddComponent<SettingsMenu>();
        current.onClose = onClose;
        current.Build(sprite);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    void OnDestroy()
    {
        if (current == this)
            current = null;
    }

    void Close()
    {
        SfxBank.UiBack();
        ClosedFrame = Time.frameCount; // aynı karedeki ESC duraklatmayı kapatmasın
        current = null;
        Destroy(gameObject);
        onClose?.Invoke();
    }

    void Build(Sprite sprite)
    {
        Transform root = transform;
        PixelUi.Dim(root);
        PixelUi.MakeText(root, "Settings", 120, PixelUi.TitleColor, new Vector2(0f, 330f), new Vector2(1000f, 160f));

        List<Selectable> items = new List<Selectable>
        {
            VolumeRow(root, "Music", 160f, GameSettings.Music, v => GameSettings.Music = v, sprite),
            VolumeRow(root, "Effects", 30f, GameSettings.Sfx, v => GameSettings.Sfx = v, sprite),
        };

#if !UNITY_WEBGL
        Label(root, "Fullscreen", -100f);
        Button full = PixelUi.MakeButton(root, OnOff(Screen.fullScreen), new Vector2(ControlX, -100f), new Vector2(560f, 100f), sprite, null);
        TMP_Text fullText = full.GetComponentInChildren<TMP_Text>();
        full.onClick.AddListener(() =>
        {
            bool on = !Screen.fullScreen;
            Screen.fullScreen = on;
            fullText.text = OnOff(on);
        });
        items.Add(full);
#endif

        items.Add(PixelUi.MakeButton(root, "Back", new Vector2(0f, -280f), new Vector2(500f, 120f), sprite, Close, confirmSound: false));
        PixelUi.ChainVertical(items.ToArray());

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(items[0].gameObject);
    }

    static string OnOff(bool on) => on ? "On" : "Off";

    static void Label(Transform root, string text, float y)
    {
        TextMeshProUGUI label = PixelUi.MakeText(root, text, 64, Color.white, new Vector2(LabelX, y), new Vector2(400f, 100f));
        label.alignment = TextAlignmentOptions.Left;
    }

    // 0-10 adımlı kaydırıcı; sol/sağ ok ve gamepad ile de değişir
    static Slider VolumeRow(Transform root, string text, float y, float value, Action<float> onChange, Sprite sprite)
    {
        Label(root, text, y);
        TextMeshProUGUI valueText = PixelUi.MakeText(root, "", 56, Color.white, new Vector2(ValueX, y), new Vector2(200f, 100f));

        Image track = PixelUi.NewChild<Image>(text + "Slider", root);
        track.sprite = sprite;
        track.type = Image.Type.Sliced;
        track.pixelsPerUnitMultiplier = 1f / 6f;
        track.color = TrackColor;
        track.rectTransform.sizeDelta = new Vector2(560f, 60f);
        track.rectTransform.anchoredPosition = new Vector2(ControlX, y);

        RectTransform fillArea = PixelUi.NewChild<RectTransform>("Fill Area", track.transform);
        PixelUi.Stretch(fillArea);
        fillArea.offsetMin = new Vector2(12f, 12f);
        fillArea.offsetMax = new Vector2(-12f, -18f);
        Image fill = PixelUi.NewChild<Image>("Fill", fillArea);
        fill.color = PixelUi.Accent;
        fill.raycastTarget = false;
        PixelUi.Stretch(fill.rectTransform);

        RectTransform handleArea = PixelUi.NewChild<RectTransform>("Handle Area", track.transform);
        PixelUi.Stretch(handleArea);
        handleArea.offsetMin = new Vector2(12f, 0f);
        handleArea.offsetMax = new Vector2(-12f, 0f);
        Image handle = PixelUi.NewChild<Image>("Handle", handleArea);
        handle.rectTransform.sizeDelta = new Vector2(24f, 84f);

        Slider slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        ColorBlock colors = slider.colors;
        colors.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.highlightedColor = colors.selectedColor = PixelUi.Accent;
        colors.pressedColor = new Color(1f, 0.718f, 0.2f, 1f);
        colors.fadeDuration = 0.1f;
        slider.colors = colors;
        slider.minValue = 0f;
        slider.maxValue = 10f;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(Mathf.Round(value * 10f));
        valueText.text = $"{slider.value * 10f:0}%";
        slider.onValueChanged.AddListener(v =>
        {
            onChange(v / 10f);
            // Perde değerle yükselir; efekt kaydırıcısında yeni seviyeyi de duyurur
            MusicPlayer.PlayUi(SfxBank.I.uiMove, 0.8f + 0.04f * v);
            valueText.text = $"{v * 10f:0}%";
        });
        return slider;
    }
}
