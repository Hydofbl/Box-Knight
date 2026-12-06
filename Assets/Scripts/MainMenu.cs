using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private GameObject quitButton;

    void Start()
    {
#if UNITY_WEBGL
        // Tarayıcıda Application.Quit çalışmaz; kalan iki buton ortaya kayar
        quitButton.SetActive(false);
        foreach (RectTransform child in quitButton.transform.parent)
            if (child.gameObject.activeSelf && child.GetComponent<Button>())
                child.anchoredPosition += Vector2.right * 280f;
#endif
    }

    // İlk oyunda doğrudan Tutorial; ilerleme varsa sıradaki bölüm seçili bölüm seçimi
    public void PlayGame()
    {
        // Sahne değişince kesilmesin diye kalıcı kaynaktan çal
        MusicPlayer.PlayUi(clickSound);
        if (Progress.AnyCompleted)
            LevelSelect.Open(MenuSprite, ReturnFocus());
        else
            SceneFader.Load(Progress.FirstLevel);
    }

    public void OpenSettings()
    {
        MusicPlayer.PlayUi(clickSound);
        SettingsMenu.Open(MenuSprite, ReturnFocus());
    }

    Sprite MenuSprite => quitButton.GetComponent<Image>().sprite;

    // Açılan panel kapanınca odak tıklanan butona döner (klavye ile devam edilebilsin)
    static System.Action ReturnFocus()
    {
        GameObject from = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        return () =>
        {
            if (from && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(from);
        };
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
