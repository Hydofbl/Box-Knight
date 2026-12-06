using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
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

    public void PlayGame()
    {
        // Sahne değişince kesilmesin diye kalıcı kaynaktan çal
        MusicPlayer.PlaySfx(clickSound);
        SceneFader.Load(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void OpenSettings()
    {
        MusicPlayer.PlaySfx(clickSound);
        // Ayarlar kapanınca odak tıklanan butona döner (klavye ile devam edilebilsin)
        GameObject from = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        SettingsMenu.Open(quitButton.GetComponent<Image>().sprite, () =>
        {
            if (from && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(from);
        });
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
