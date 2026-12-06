using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Bölüm seçimi: 4 sütunlu karo ızgarası (8 bölüme kadar iki satır, Back ekranda kalır). Açık bölümler seçilir, kilitliler sönük durur.
// Sıradaki bölüm seçili açılır; Enter ile kalınan yerden devam edilir.
public class LevelSelect : MonoBehaviour
{
    static LevelSelect current;
    public static bool IsOpen => current;

    const int Columns = 4;
    static readonly Vector2 TileSize = new Vector2(400f, 220f);
    static readonly Vector2 TileGap = new Vector2(32f, 40f);
    static readonly Color LockedColor = new Color(0.2f, 0.17f, 0.24f, 0.9f);
    static readonly Color MutedText = new Color(1f, 1f, 1f, 0.45f);

    Action onClose;

    public static void Open(Sprite sprite, Action onClose)
    {
        if (current)
            return;
        GameObject root = PixelUi.CreateCanvas("LevelSelect", 600);
        current = root.AddComponent<LevelSelect>();
        current.onClose = onClose;
        current.Build(sprite);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !SettingsMenu.IsOpen)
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
        current = null;
        Destroy(gameObject);
        onClose?.Invoke();
    }

    void Build(Sprite sprite)
    {
        Transform root = transform;
        PixelUi.Dim(root);
        PixelUi.MakeText(root, "Levels", 120, PixelUi.TitleColor, new Vector2(0f, 380f), new Vector2(1000f, 160f));

        int first = Progress.FirstLevel, count = Progress.LastLevel - first + 1;
        int rows = (count + Columns - 1) / Columns;
        Button[] tiles = new Button[count];
        for (int i = 0; i < count; i++)
        {
            int col = i % Columns, row = i / Columns;
            int rowCount = Mathf.Min(Columns, count - row * Columns); // son satır eksikse ortalanır
            Vector2 pos = new Vector2(
                (col - (rowCount - 1) * 0.5f) * (TileSize.x + TileGap.x),
                170f - row * (TileSize.y + TileGap.y));
            tiles[i] = Tile(root, first + i, pos, sprite);
        }

        float backY = 170f - rows * (TileSize.y + TileGap.y) - 30f;
        Button back = PixelUi.MakeButton(root, "Back", new Vector2(0f, backY), new Vector2(500f, 110f), sprite, Close, confirmSound: false);
        Navigate(tiles, back);

        Button start = tiles[Progress.Next - first];
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(start.interactable ? start.gameObject : back.gameObject);
    }

    static Button Tile(Transform root, int level, Vector2 pos, Sprite sprite)
    {
        bool unlocked = Progress.Unlocked(level);
        float best = Progress.BestTime(level);

        Button tile = PixelUi.MakeButton(root, Progress.DisplayName(level), pos, TileSize, sprite, () => Play(level));
        TMP_Text title = tile.GetComponentInChildren<TMP_Text>();
        title.rectTransform.offsetMin = new Vector2(0f, 60f);
        title.rectTransform.offsetMax = new Vector2(0f, -20f);

        string sub = !unlocked ? "Locked" : best >= 0f ? "Best " + Progress.FormatTime(best) : "New";
        Color subColor = !unlocked ? MutedText : best >= 0f ? PixelUi.Accent : Color.white;
        TextMeshProUGUI subText = PixelUi.MakeText(tile.transform, sub, 48, subColor, Vector2.zero, Vector2.zero);
        PixelUi.Stretch(subText.rectTransform);
        subText.rectTransform.offsetMin = new Vector2(0f, 24f);
        subText.rectTransform.offsetMax = new Vector2(0f, -120f);

        if (!unlocked)
        {
            ColorBlock colors = tile.colors;
            colors.disabledColor = LockedColor;
            tile.colors = colors;
            tile.interactable = false;
            title.color = MutedText;
        }
        return tile;
    }

    static void Play(int level)
    {
        if (current)
            current.enabled = false; // geçiş sırasında ESC menüyü kapatmasın
        SceneFader.Load(level);
    }

    // Ok ve gamepad gezinmesi yalnız açık karolar ve Back arasında; kilitli karolar atlanır
    static void Navigate(Button[] tiles, Button back)
    {
        int n = tiles.Length;
        Button At(int i) => i >= 0 && i < n && tiles[i].interactable ? tiles[i] : null;
        Button lastOpen = back;
        for (int i = n - 1; i >= 0; i--)
            if (At(i)) { lastOpen = tiles[i]; break; }

        for (int i = 0; i < n; i++)
        {
            if (!At(i))
                continue;
            int col = i % Columns;
            Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
            nav.selectOnLeft = col > 0 ? At(i - 1) : null;
            nav.selectOnRight = col < Columns - 1 ? At(i + 1) : null;
            nav.selectOnUp = At(i - Columns) ?? (Selectable)back;
            nav.selectOnDown = At(i + Columns) ?? (Selectable)back;
            tiles[i].navigation = nav;
        }

        Navigation backNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lastOpen, selectOnDown = At(0) };
        back.navigation = backNav;
    }
}
