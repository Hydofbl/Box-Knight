using UnityEngine;

// Credits'te herhangi bir tuş ya da tıkla ana menüye döner
public class ReturnToMenu : MonoBehaviour
{
    const float MinDelay = 1f; // credits açılır açılmaz yanlışlıkla geçilmesin

    void Update()
    {
        if (Time.timeSinceLevelLoad > MinDelay && Input.anyKeyDown)
            SceneFader.Load(0);
    }
}
