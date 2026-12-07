using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ESC ile açılan duraklatma menüsü; arayüzünü kodla kurar, bölümlerde GameManager ekler
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    GameObject root;
    Sprite buttonSprite;
    Button resumeButton, settingsButton;

    public void Init(Sprite sprite)
    {
        IsPaused = false;
        buttonSprite = sprite;
        Build();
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
        // Ayarlar açıkken ESC (ya da B) önce ayarları kapatır; duraklatılmışken B de devam ettirir
        if ((GameInput.PauseDown || (IsPaused && GameInput.BackDown)) && !SettingsMenu.IsOpen && SettingsMenu.ClosedFrame != Time.frameCount)
        {
            if (IsPaused)
                SfxBank.UiBack();
            else
                SfxBank.UiConfirm();
            SetPaused(!IsPaused);
        }
    }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        // Nişan alırken durdurulursa nişan iptal olur; devamda zaman hep normale döner
        Time.timeScale = paused ? 0f : 1f;
        Time.fixedDeltaTime = 0.02f;
        MusicPlayer.SetSlowMo(paused);
        if (paused)
            Rumble.Stop(); // ölüm titreşimi menünün altında sürmesin
        root.SetActive(paused);
        if (paused)
            Select(resumeButton);
    }

    static void Select(Selectable s)
    {
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(s.gameObject);
    }

    void Resume() => SetPaused(false);
    void OpenSettings() => SettingsMenu.Open(buttonSprite, () => Select(settingsButton));
    void Restart()
    {
        PlayerManager player = FindFirstObjectByType<PlayerManager>();
        if (player)
            player.Restart(); // süre korunur
        else
            SceneFader.Load(SceneManager.GetActiveScene().buildIndex);
    }
    void MainMenu() => SceneFader.Load(0);

    void Build()
    {
        root = PixelUi.CreateCanvas("PauseMenu", 500);
        PixelUi.Dim(root.transform);
        PixelUi.MakeText(root.transform, "Paused", 120, PixelUi.TitleColor, new Vector2(0f, 290f), new Vector2(1000f, 160f));

        Vector2 size = new Vector2(500f, 110f);
        resumeButton = PixelUi.MakeButton(root.transform, "Resume", new Vector2(0f, 120f), size, buttonSprite, Resume);
        settingsButton = PixelUi.MakeButton(root.transform, "Settings", new Vector2(0f, -10f), size, buttonSprite, OpenSettings);
        Button restart = PixelUi.MakeButton(root.transform, "Restart", new Vector2(0f, -140f), size, buttonSprite, Restart);
        Button menu = PixelUi.MakeButton(root.transform, "Main Menu", new Vector2(0f, -270f), size, buttonSprite, MainMenu);
        PixelUi.ChainVertical(resumeButton, settingsButton, restart, menu);
    }
}
