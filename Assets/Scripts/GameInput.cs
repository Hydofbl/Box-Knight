using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Klavye-fare ve gamepad tek yerden okunur. Gamepad düğmeleri Xbox düzenindedir; Steam Deck ve
// Steam Input da bu düzeni verir. Son kullanılan aygıt izlenir: sahnedeki tuş ipuçları ona göre
// değişir, gamepad'le oynarken fare imleci gizlenir. Menüde seçili düğme kalmamışsa (fare boşluğa
// tıklayınca seçim düşer) gamepad ya da yön tuşu ilk dokunuşta odağı geri getirir.
//
//   Hareket / tırmanma   A-D, W-S      sol çubuk
//   Kutu modu            Space         X
//   Nişan ve fırlatma    sol tık       A basılı tut, sol çubukla nişan al, bırak
//   Kapı                 E             Y
//   Yeniden başla        R             View
//   Duraklat             Esc           Menu (duraklatılmışken B de devam ettirir)
public class GameInput : MonoBehaviour
{
    public const KeyCode PadA = KeyCode.JoystickButton0, PadB = KeyCode.JoystickButton1,
        PadX = KeyCode.JoystickButton2, PadY = KeyCode.JoystickButton3,
#if UNITY_WEBGL && !UNITY_EDITOR
        // Tarayıcının standart gamepad düzeni: 6-7 tetikler, 8 View, 9 Menu, 12-15 D-pad (bkz. InputAxesSetup)
        PadView = KeyCode.JoystickButton8, PadMenu = KeyCode.JoystickButton9;
#else
        PadView = KeyCode.JoystickButton6, PadMenu = KeyCode.JoystickButton7;
#endif

    public static bool UsingPad { get; private set; }

    public static bool BoxToggleDown => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(PadX);
    public static bool DoorDown => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(PadY);
    public static bool RestartDown => Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(PadView);
    public static bool PauseDown => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(PadMenu);
    public static bool BackDown => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(PadB);

    // Sol çubuk (klavye yön tuşları da aynı eksene yazar); uzunluğu en fazla 1
    public static Vector2 Stick => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);

    // Klavye metni -> gamepad metni. Sahnelerdeki yazılar birebir bu metinlerle eşleşince değişir.
    static readonly Dictionary<string, string> PadPrompts = new Dictionary<string, string>
    {
        { "A / D   Move\nSPACE   Box mode\nESC   Pause", "Stick   Move\nX   Box mode\nMenu   Pause" },
        { "W / S   Climb", "Stick   Climb" },
        { "In the box: hold left click,\ndrag to aim, release to jump", "In the box: hold A,\ntilt to aim, release to jump" },
        { "Collect every key,\nthen press E at the door", "Collect every key,\nthen press Y at the door" },
        { "(E)", "(Y)" },
        { "[R] Restart", "[View] Restart" },
        { "Press any key to return to the menu", "Press any button to return to the menu" },
    };

    static readonly KeyCode[] MoveKeys =
    {
        KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S,
        KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow,
    };

    static readonly KeyCode[] NavKeys =
    {
        KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow,
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Tab,
    };

    static readonly List<(TMP_Text text, string keyboard, string pad)> prompts = new List<(TMP_Text, string, string)>();
    Vector3 lastMouse;
    GameObject lastSelected;
    bool wantsFocus;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        GameObject go = new GameObject("GameInput");
        DontDestroyOnLoad(go);
        go.AddComponent<GameInput>().lastMouse = Input.mousePosition;
        SceneManager.sceneLoaded += (scene, mode) => FindPrompts();
        FindPrompts();
    }

    static void FindPrompts()
    {
        prompts.Clear();
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string keyboard = Normalize(text.text);
            if (PadPrompts.TryGetValue(keyboard, out string pad))
                prompts.Add((text, keyboard, pad));
        }
        ApplyPrompts();
    }

    static string Normalize(string s) => string.Join("\n", s.Replace("\r", "").Split('\n').Select(line => line.Trim()));

    static void ApplyPrompts()
    {
        foreach ((TMP_Text text, string keyboard, string pad) in prompts)
            if (text)
                text.text = UsingPad ? pad : keyboard;
    }

    void Update()
    {
        bool pad = false;
        for (int i = 0; i < 20 && !pad; i++)
            pad = Input.GetKeyDown(KeyCode.JoystickButton0 + i);
        if (!pad && Stick.sqrMagnitude > 0.25f && !MoveKeys.Any(Input.GetKey))
            pad = true;

        Vector3 mouse = Input.mousePosition;
        bool mouseMoved = (mouse - lastMouse).sqrMagnitude > 9f;
        lastMouse = mouse;

        if (pad)
            SetDevice(true);
        else if (Input.anyKeyDown || mouseMoved)
            SetDevice(false);

        if (pad || NavKeys.Any(Input.GetKeyDown))
            wantsFocus = true;
    }

    // Kare sonunda: aynı dokunuş geri getirilen düğmeye tıklamış ya da onu kaydırmış olmasın
    void LateUpdate()
    {
        EventSystem events = EventSystem.current;
        if (!events)
            return;
        GameObject selected = events.currentSelectedGameObject;
        if (Usable(selected))
        {
            lastSelected = selected;
            wantsFocus = false;
            return;
        }
        if (!wantsFocus)
            return;
        wantsFocus = false;

        Selectable top = TopSelectable();
        if (!top)
            return;
        // Son seçilen düğme hâlâ en üstteki menüdeyse ona, değilse o menünün ilk düğmesine dön
        GameObject pick = Usable(lastSelected) && SortingOrder(lastSelected.transform) == SortingOrder(top.transform) ? lastSelected : top.gameObject;
        events.SetSelectedGameObject(pick);
    }

    static bool Usable(GameObject go) =>
        go && go.activeInHierarchy && go.TryGetComponent(out Selectable s) && s.enabled && s.IsInteractable();

    static int SortingOrder(Transform t)
    {
        Canvas canvas = t.GetComponentInParent<Canvas>();
        return canvas ? canvas.rootCanvas.sortingOrder : int.MinValue;
    }

    // En üstte çizilen menünün en üstteki, sonra en soldaki düğmesi
    static Selectable TopSelectable()
    {
        Selectable best = null;
        int bestOrder = int.MinValue;
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (!s.IsInteractable())
                continue;
            int order = SortingOrder(s.transform);
            Vector3 p = s.transform.position, b = best ? best.transform.position : Vector3.zero;
            if (!best || order > bestOrder || (order == bestOrder && (p.y > b.y + 1f || (Mathf.Abs(p.y - b.y) <= 1f && p.x < b.x))))
            {
                best = s;
                bestOrder = order;
            }
        }
        return best;
    }

    static void SetDevice(bool pad)
    {
        if (UsingPad == pad)
            return;
        UsingPad = pad;
        Cursor.visible = !pad;
        ApplyPrompts();
    }
}
