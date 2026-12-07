using System.Collections;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject openGate, closeGate;
    public GameObject doorText;
    [SerializeField] private TMP_Text keyAmount;
    [SerializeField] private RectTransform keyIcon;
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private AudioClip gateOpenSound;
    [SerializeField] private AudioClip levelCompleteSound;

    public int neededKey = 2;
    public bool isGateOpen;

    public AudioClip LevelCompleteSound => levelCompleteSound;
    public Bounds DoorBounds => openGate.GetComponentInChildren<SpriteRenderer>().bounds;

    static readonly Color DoneColor = new Color(1f, 0.82f, 0.35f, 1f);
    int totalKeys;
    Vector3 gateScale;

    void Start()
    {
        totalKeys = neededKey;
        gateScale = openGate.transform.localScale;
        Refresh();
        gameObject.AddComponent<PauseMenu>().Init(buttonSprite);
        MusicPlayer.SetAmbience(SfxBank.I.caveAmbience);
        if (!LevelSession.Restarted) // ölüp yeniden başlayınca bölüm adı tekrar çıkmaz
            LevelBanner.Show();
    }

    public void KeyCollected()
    {
        bool wasOpen = isGateOpen;
        neededKey--;
        Refresh();
        StartCoroutine(Punch(keyAmount.transform, Vector3.one, 0.35f));
        if (keyIcon)
            StartCoroutine(Punch(keyIcon, Vector3.one, 0.35f));

        if (isGateOpen && !wasOpen)
            OpenGateFeedback();
    }

    void OpenGateFeedback()
    {
        MusicPlayer.PlaySfx(gateOpenSound);
        CameraFollow.Shake(0.02f, 0.15f);
        Rumble.Pulse(0.3f, 0.2f, 0.2f);
        Bounds b = openGate.GetComponentInChildren<SpriteRenderer>().bounds;
        Dust.Burst(new Vector2(b.center.x, b.min.y), 12, 0.5f);
        StartCoroutine(Punch(openGate.transform, gateScale, 0.12f));
    }

    void Refresh()
    {
        keyAmount.text = $"{Mathf.Clamp(totalKeys - neededKey, 0, totalKeys)}/{totalKeys}";
        isGateOpen = neededKey <= 0;
        keyAmount.color = isGateOpen ? DoneColor : Color.white;
        openGate.SetActive(isGateOpen);
        closeGate.SetActive(!isGateOpen);
    }

    // Kısa büyüyüp yerine oturma
    static IEnumerator Punch(Transform t, Vector3 baseScale, float amount)
    {
        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.2f)
        {
            float p = 1f - k;
            t.localScale = baseScale * (1f + amount * p * p);
            yield return null;
        }
        t.localScale = baseScale;
    }
}
