using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Kontroller listesi; Ayarlar'dan açılır. Klavye ve gamepad yan yana durur, son kullanılan
// aygıtın sütunu vurgulanır. Tuşlar GameInput'taki eşlemeyle aynıdır.
public class ControlsPanel : MonoBehaviour
{
    static ControlsPanel current;
    public static bool IsOpen => current;
    public static int ClosedFrame { get; private set; } = -1;

    static readonly (string action, string keyboard, string pad)[] Rows =
    {
        ("Move", "A / D", "Left stick / D-pad"),
        ("Climb", "W / S", "Left stick / D-pad"),
        ("Box mode", "Space", "X"),
        ("Jump (in the box)", "Hold click, drag, release", "Hold A, tilt, release"),
        ("Open the door", "E", "Y"),
        ("Restart", "R", "View"),
        ("Pause", "Esc", "Menu"),
    };

    const float ActionX = -640f, KeyboardX = -80f, PadX = 560f;
    const float ActionWidth = 440f, KeyWidth = 640f, PadWidth = 600f;
    static readonly Color Dimmed = new Color(1f, 1f, 1f, 0.45f);

    Action onClose;
    TMP_Text[] keyboardColumn, padColumn;
    bool shownPad;

    public static void Open(Sprite sprite, Action onClose)
    {
        if (current)
            return;
        GameObject root = PixelUi.CreateCanvas("ControlsPanel", 700); // ayarların (600) üstünde
        current = root.AddComponent<ControlsPanel>();
        current.onClose = onClose;
        current.Build(sprite);
    }

    void Update()
    {
        if (GameInput.BackDown)
            Close();
        if (shownPad != GameInput.UsingPad)
            Highlight(GameInput.UsingPad);
    }

    void OnDestroy()
    {
        if (current == this)
            current = null;
    }

    void Close()
    {
        SfxBank.UiBack();
        ClosedFrame = Time.frameCount; // aynı karedeki ESC ayarları da kapatmasın
        current = null;
        Destroy(gameObject);
        onClose?.Invoke();
    }

    void Build(Sprite sprite)
    {
        Transform root = transform;
        PixelUi.Dim(root).color = new Color(0.06f, 0.05f, 0.07f, 0.92f);
        PixelUi.MakeText(root, "Controls", 120, PixelUi.TitleColor, new Vector2(0f, 410f), new Vector2(1000f, 160f));

        float y = 270f;
        keyboardColumn = new TMP_Text[Rows.Length + 1];
        padColumn = new TMP_Text[Rows.Length + 1];
        keyboardColumn[0] = Cell(root, "Keyboard", KeyboardX, KeyWidth, y, 52, PixelUi.Accent, TextAlignmentOptions.Center);
        padColumn[0] = Cell(root, "Gamepad", PadX, PadWidth, y, 52, PixelUi.Accent, TextAlignmentOptions.Center);

        for (int i = 0; i < Rows.Length; i++)
        {
            y -= 85f;
            Cell(root, Rows[i].action, ActionX, ActionWidth, y, 48, Color.white, TextAlignmentOptions.Left);
            keyboardColumn[i + 1] = Cell(root, Rows[i].keyboard, KeyboardX, KeyWidth, y, 44, Color.white, TextAlignmentOptions.Center);
            padColumn[i + 1] = Cell(root, Rows[i].pad, PadX, PadWidth, y, 44, Color.white, TextAlignmentOptions.Center);
        }

        Button back = PixelUi.MakeButton(root, "Back", new Vector2(0f, -430f), new Vector2(500f, 100f), sprite, Close, confirmSound: false);
        back.navigation = new Navigation { mode = Navigation.Mode.None };
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(back.gameObject);

        Highlight(GameInput.UsingPad);
    }

    static TMP_Text Cell(Transform root, string text, float x, float width, float y, float size, Color color, TextAlignmentOptions align)
    {
        TMP_Text t = PixelUi.MakeText(root, text, size, color, new Vector2(x, y), new Vector2(width, 80f));
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    // Kullanılan aygıtın sütunu tam parlak, diğeri soluk
    void Highlight(bool pad)
    {
        shownPad = pad;
        for (int i = 0; i < keyboardColumn.Length; i++)
        {
            Color on = i == 0 ? PixelUi.Accent : Color.white;
            keyboardColumn[i].color = pad ? on * Dimmed : on;
            padColumn[i].color = pad ? on : on * Dimmed;
        }
    }
}
