using UnityEngine;
using UnityEngine.SceneManagement;

// Credits'te herhangi bir tuş ya da tıkla ana menüye döner
public class ReturnToMenu : MonoBehaviour
{
    const float MinDelay = 1f; // credits açılır açılmaz yanlışlıkla geçilmesin

    void Update()
    {
        if (Time.timeSinceLevelLoad > MinDelay && Input.anyKeyDown)
            SceneManager.LoadScene(0);
    }
}
