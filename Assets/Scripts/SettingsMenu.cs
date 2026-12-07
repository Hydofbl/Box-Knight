using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ayarlar paneli: müzik ve efekt sesi, ekran sarsıntısı, titreşim, tam ekran ve kontroller listesi.
// Ana menü ve duraklatma menüsü açar.
public class SettingsMenu : MonoBehaviour
{
    static SettingsMenu current;
    public static bool IsOpen => current;
    public static int ClosedFrame { get; private set; } = -1;

    const float LabelX = -470f, ControlX = 90f, ValueX = 500f;
    const float FirstRowY = 245f, RowStep = 110f;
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
        // Kontroller paneli açıkken ESC/B önce onu kapatır
        if (GameInput.BackDown && !ControlsPanel.IsOpen && ControlsPanel.ClosedFrame != Time.frameCount)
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
        PixelUi.MakeText(root, "Settings", 120, PixelUi.TitleColor, new Vector2(0f, 410f), new Vector2(1000f, 160f));

        float y = FirstRowY;
        float NextRow()
        {
            float row = y;
            y -= RowStep;
            return row;
        }

        List<Selectable> items = new List<Selectable>
        {
            SliderRow(root, "Music", NextRow(), GameSettings.Music, v => GameSettings.Music = v, sprite, null),
            SliderRow(root, "Effects", NextRow(), GameSettings.Sfx, v => GameSettings.Sfx = v, sprite, null),
            // Değişince yeni gücü göstermek için ekran bir kez sarsılır (bölümde, duraklatma menüsünün arkasında)
            SliderRow(root, "Screen shake", NextRow(), GameSettings.Shake, v => GameSettings.Shake = v, sprite,
                () => CameraFollow.Shake(0.03f, 0.25f)),
        };

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        items.Add(ToggleRow(root, "Vibration", NextRow(), () => GameSettings.Vibration, on =>
        {
            GameSettings.Vibration = on;
            if (on)
                Rumble.Pulse(0.4f, 0.3f, 0.25f); // gamepad'le açılınca nasıl hissettirdiği hemen duyulur
        }, sprite));
#endif

#if !UNITY_WEBGL
        items.Add(ToggleRow(root, "Fullscreen", NextRow(), () => Screen.fullScreen, on => Screen.fullScreen = on, sprite));
#endif

        Vector2 size = new Vector2(500f, 100f);
        Button controls = PixelUi.MakeButton(root, "Controls", new Vector2(0f, -305f), size, sprite, null);
        controls.onClick.AddListener(() => ControlsPanel.Open(sprite, () =>
        {
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(controls.gameObject);
        }));
        items.Add(controls);
        items.Add(PixelUi.MakeButton(root, "Back", new Vector2(0f, -430f), size, sprite, Close, confirmSound: false));
        PixelUi.ChainVertical(items.ToArray());

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(items[0].gameObject);
    }

    // Açık/kapalı butonu. Durum her tıkta yeniden okunur (tam ekran bir kare sonra değişir).
    static Button ToggleRow(Transform root, string text, float y, Func<bool> get, Action<bool> set, Sprite sprite)
    {
        Label(root, text, y);
        Button button = PixelUi.MakeButton(root, OnOff(get()), new Vector2(ControlX, y), new Vector2(560f, 100f), sprite, null);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        bool state = get();
        button.onClick.AddListener(() =>
        {
            state = !state;
            set(state);
            label.text = OnOff(state);
        });
        return button;
    }

    static string OnOff(bool on) => on ? "On" : "Off";

    static void Label(Transform root, string text, float y)
    {
        TextMeshProUGUI label = PixelUi.MakeText(root, text, 64, Color.white, new Vector2(LabelX, y), new Vector2(480f, 100f));
        label.alignment = TextAlignmentOptions.Left;
    }

    // 0-10 adımlı kaydırıcı; sol/sağ ok ve gamepad ile de değişir
    static Slider SliderRow(Transform root, string text, float y, float value, Action<float> onChange, Sprite sprite, Action preview)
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
            preview?.Invoke();
        });
        return slider;
    }
}
