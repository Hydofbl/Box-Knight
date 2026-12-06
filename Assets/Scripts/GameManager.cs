using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject openGate, closeGate;
    public GameObject doorText;
    [SerializeField] private TMP_Text keyAmount;
    [SerializeField] private AudioClip gateOpenSound;

    public int neededKey = 2;
    public bool isGateOpen;

    void Start()
    {
        Refresh();
    }

    public void KeyCollected()
    {
        bool wasOpen = isGateOpen;
        neededKey--;
        Refresh();
        if (isGateOpen && !wasOpen)
            MusicPlayer.PlaySfx(gateOpenSound);
    }

    void Refresh()
    {
        keyAmount.text = neededKey.ToString();
        isGateOpen = neededKey <= 0;
        openGate.SetActive(isGateOpen);
        closeGate.SetActive(!isGateOpen);
    }
}
