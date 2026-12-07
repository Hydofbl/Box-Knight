using System;
using System.Runtime.InteropServices;
using UnityEngine;

// Gamepad titreşimi. Eski Input sistemi titreşim vermez; Windows'ta XInput doğrudan çağrılır
// (Xbox kumandası, Steam Input üzerinden Steam Deck ve diğer kumandalar da XInput görünür).
// Başka platformlarda hiçbir şey yapmaz. Yalnız gamepad'le oynarken ve ayar açıkken titrer;
// duraklatınca (PauseMenu durdurur), pencere odağı gidince ve oyun kapanınca motorlar susar.
//
//   low  : sol (ağır) motor, gövdeden gelen tok sarsıntı
//   high : sağ (hafif) motor, ince vızıltı
public class Rumble : MonoBehaviour
{
    static Rumble instance;
    float low, high, endTime, duration;
    bool running;

    // Aynı anda gelen titreşimlerden güçlüsü kazanır; zayıfı güçlüyü kesmesin
    public static void Pulse(float low, float high, float duration)
    {
        if (!instance || !GameSettings.Vibration || !GameInput.UsingPad)
            return;
        Rumble r = instance;
        if (r.running && Mathf.Max(low, high) < r.Strength * Mathf.Max(r.low, r.high))
            return;
        r.low = Mathf.Clamp01(low);
        r.high = Mathf.Clamp01(high);
        r.duration = Mathf.Max(duration, 0.01f);
        r.endTime = Time.unscaledTime + r.duration;
        r.running = true;
    }

    public static void Stop()
    {
        if (!instance)
            return;
        instance.running = false;
        Send(0f, 0f);
    }

    // Kalan süre oranı; sona doğru söner
    float Strength => Mathf.Clamp01((endTime - Time.unscaledTime) / duration);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        GameObject go = new GameObject("Rumble");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Rumble>();
    }

    void Update()
    {
        if (!running)
            return;
        if (Time.unscaledTime >= endTime || !GameSettings.Vibration || !GameInput.UsingPad)
        {
            Stop();
            return;
        }
        float s = Strength;
        float k = s * s; // hızlı başlar, yumuşak söner
        Send(low * k, high * k);
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus)
            Stop();
    }

    void OnDisable() => Send(0f, 0f);
    void OnApplicationQuit() => Send(0f, 0f);

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [StructLayout(LayoutKind.Sequential)]
    struct XInputVibration
    {
        public ushort left, right;
    }

    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")]
    static extern uint SetState14(uint user, ref XInputVibration vibration);

    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputSetState")]
    static extern uint SetState910(uint user, ref XInputVibration vibration);

    static int api = 14; // xinput1_4 yoksa (eski Windows) xinput9_1_0; o da yoksa kapalı
    static ushort lastLeft, lastRight;

    static void Send(float left, float right)
    {
        XInputVibration v = new XInputVibration
        {
            left = (ushort)(Mathf.Clamp01(left) * ushort.MaxValue),
            right = (ushort)(Mathf.Clamp01(right) * ushort.MaxValue),
        };
        if (v.left == lastLeft && v.right == lastRight)
            return;
        lastLeft = v.left;
        lastRight = v.right;
        // Hangi kumandanın oynadığını eski Input söylemez; bağlı olmayan yuvaya gönderim zararsızdır
        for (uint i = 0; i < 4 && api != 0; i++)
            Call(i, ref v);
    }

    static void Call(uint user, ref XInputVibration v)
    {
        try
        {
            if (api == 14)
                SetState14(user, ref v);
            else
                SetState910(user, ref v);
        }
        catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
        {
            api = api == 14 ? 910 : 0;
            if (api != 0)
                Call(user, ref v);
        }
    }
#else
    static void Send(float left, float right) { }
#endif
}
