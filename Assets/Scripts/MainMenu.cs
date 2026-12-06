using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private GameObject quitButton;

    void Start()
    {
#if UNITY_WEBGL
        // Tarayıcıda Application.Quit çalışmaz
        quitButton.SetActive(false);
#endif
    }

    public void PlayGame()
    {
        // Sahne değişince kesilmesin diye kalıcı kaynaktan çal
        MusicPlayer.PlaySfx(clickSound);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex+1);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
