using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject openGate, closeGate;
    public GameObject doorText;
    [SerializeField] private TMP_Text keyAmount;

    public int neededKey = 2;
    public bool isGateOpen;

    void Start()
    {
        Refresh();
    }

    public void KeyCollected()
    {
        neededKey--;
        Refresh();
    }

    void Refresh()
    {
        keyAmount.text = neededKey.ToString();
        isGateOpen = neededKey <= 0;
        openGate.SetActive(isGateOpen);
        closeGate.SetActive(!isGateOpen);
    }
}
