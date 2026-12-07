using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Oyunun sonu. Önce bitiş ekranı: her bölümün en iyi süresi ve toplamı, bu oynayışta kırılan rekorlar
// vurgulu. Devam edilince jenerik: mağara odasında şövalye kapıdan çıkıp dolaşır, isim tabelaları
// tavandan düşüp zemine saplanır. Sahne Tools > Box Knight > Build Credits Scene ile kurulur.
public class CreditsSequence : MonoBehaviour
{
    [Serializable]
    public struct Sign
    {
        public string name, role;
    }

    [SerializeField] private Animator knight;
    [SerializeField] private Transform door;
    [SerializeField] private Sprite signSprite;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float floorY, minX, maxX, ceilingY; // odanın iç sınırları (dünya birimi)

    [SerializeField] private Sign[] signs =
    {
        new Sign { name = "Hidayet Furkan Birel", role = "Developer / Game Designer" },
        new Sign { name = "Burak Şahingöz", role = "Game + Level Designer" },
    };

    [SerializeField, TextArea] private string thanks =
        "Font: Pixelify Sans\nSounds: Kenney, Sonniss GDC bundle\nTiles: Cave Platformer Tileset";

    static readonly int IdleState = Animator.StringToHash("KnightIdle");
    static readonly int RunState = Animator.StringToHash("KnightRun");
    static readonly Color Muted = new Color(1f, 1f, 1f, 0.6f);
    const float KnightSpeed = 0.45f;
    const int SignOrder = 7; // şövalye (6) tabelaların arkasından geçer

    float knightBottom;
    int stepPhase = -1;

    IEnumerator Start()
    {
        MusicPlayer.SetAmbience(SfxBank.I.caveAmbience);
        knight.gameObject.SetActive(false);
        knightBottom = knight.GetComponent<SpriteRenderer>().sprite.bounds.min.y;

        yield return Summary();

        GameObject canvas = PixelUi.CreateCanvas("CreditsText", 100);
        TMP_Text title = PixelUi.MakeText(canvas.transform, "Box Knight", 110, PixelUi.TitleColor, new Vector2(0f, 380f), new Vector2(1400f, 150f));
        TMP_Text thanksLine = PixelUi.MakeText(canvas.transform, "Thanks for playing!", 46, Color.white, new Vector2(0f, 285f), new Vector2(1400f, 70f));
        StartCoroutine(FadeIn(title, 0.5f));
        StartCoroutine(FadeIn(thanksLine, 0.5f));

        yield return new WaitForSeconds(0.9f);
        StartCoroutine(Knight());

        float span = maxX - minX;
        for (int i = 0; i < signs.Length; i++)
        {
            yield return new WaitForSeconds(1.2f);
            float x = minX + span * (i + 1f) / (signs.Length + 1f);
            StartCoroutine(Drop(signs[i], x));
        }

        yield return new WaitForSeconds(1.6f);
        TMP_Text assets = PixelUi.MakeText(canvas.transform, thanks, 30, Muted, new Vector2(0f, 175f), new Vector2(1400f, 140f));
        yield return FadeIn(assets, 0.6f);

        yield return new WaitForSeconds(0.8f);
        TMP_Text hint = PixelUi.MakeText(canvas.transform, "", 34, Color.white, new Vector2(0f, -480f), new Vector2(1400f, 60f));
        StartCoroutine(FadeIn(hint, 0.4f));
        while (!Input.anyKeyDown)
        {
            hint.text = GameInput.UsingPad ? "Press any button to return to the menu" : "Press any key to return to the menu";
            yield return null;
        }
        SfxBank.UiConfirm();
        SceneFader.Load(0);
    }

    // ---------- bitiş ekranı ----------

    IEnumerator Summary()
    {
        GameObject root = PixelUi.CreateCanvas("Summary", 500);
        CanvasGroup group = root.AddComponent<CanvasGroup>();
        PixelUi.Dim(root.transform).color = new Color(0.06f, 0.05f, 0.07f, 0.9f);
        PixelUi.MakeText(root.transform, "The End", 120, PixelUi.TitleColor, new Vector2(0f, 390f), new Vector2(1200f, 160f));

        float total = 0f;
        bool allDone = true;
        float y = 250f;
        for (int i = Progress.FirstLevel; i <= Progress.LastLevel; i++, y -= 62f)
        {
            float best = Progress.BestTime(i);
            allDone &= best >= 0f;
            total += Mathf.Max(best, 0f);
            bool record = Progress.NewRecordThisSession(i);
            Row(root.transform, y, Progress.DisplayName(i), best >= 0f ? Progress.FormatTime(best) : "--",
                record ? PixelUi.Accent : Color.white, record ? "New record" : "");
        }
        y -= 24f;
        Row(root.transform, y, "Total", allDone ? Progress.FormatTime(total) : "--", PixelUi.TitleColor, "");

        TMP_Text prompt = PixelUi.MakeText(root.transform, "", 36, Muted, new Vector2(0f, -470f), new Vector2(1400f, 60f));
        for (float t = 0f; t < 0.8f || !Input.anyKeyDown; t += Time.deltaTime) // açılır açılmaz yanlışlıkla geçilmesin
        {
            prompt.text = t < 0.8f ? "" : GameInput.UsingPad ? "Press any button to continue" : "Press any key to continue";
            yield return null;
        }
        SfxBank.UiConfirm();

        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            group.alpha = 1f - t;
            yield return null;
        }
        Destroy(root);
    }

    static void Row(Transform parent, float y, string label, string time, Color color, string tag)
    {
        TMP_Text name = PixelUi.MakeText(parent, label, 52, color, new Vector2(-170f, y), new Vector2(420f, 70f));
        name.alignment = TextAlignmentOptions.Left;
        TMP_Text value = PixelUi.MakeText(parent, time, 52, color, new Vector2(170f, y), new Vector2(260f, 70f));
        value.alignment = TextAlignmentOptions.Right;
        if (tag.Length > 0)
        {
            TMP_Text note = PixelUi.MakeText(parent, tag, 34, PixelUi.Accent, new Vector2(470f, y), new Vector2(320f, 70f));
            note.alignment = TextAlignmentOptions.Left;
        }
    }

    // ---------- şövalye ----------

    // Kapıdan çıkar, odada gezinir; arada durup bakınır
    IEnumerator Knight()
    {
        Transform k = knight.transform;
        Vector2 doorPos = door.position;
        k.position = new Vector3(doorPos.x, floorY - knightBottom, 0f);
        Dust.Sparkle(doorPos + Vector2.up * 0.06f);
        knight.gameObject.SetActive(true);
        MusicPlayer.PlaySfx(SfxBank.I.boxOut, 0.7f, 1.1f);
        yield return Pop(k);

        float dir = doorPos.x < (minX + maxX) * 0.5f ? 1f : -1f;
        float walkUntil = Time.time + UnityEngine.Random.Range(2.5f, 4.5f);
        while (true)
        {
            if (Time.time > walkUntil)
            {
                knight.Play(IdleState);
                stepPhase = -1;
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.8f, 1.6f));
                if (UnityEngine.Random.value < 0.4f)
                    dir = -dir;
                walkUntil = Time.time + UnityEngine.Random.Range(2.5f, 4.5f);
            }

            Vector3 p = k.position;
            p.x += dir * KnightSpeed * Time.deltaTime;
            if (p.x < minX + 0.1f || p.x > maxX - 0.1f)
            {
                dir = -dir;
                p.x = Mathf.Clamp(p.x, minX + 0.1f, maxX - 0.1f);
            }
            k.position = p;
            k.localScale = new Vector3(dir, 1f, 1f);
            if (knight.GetCurrentAnimatorStateInfo(0).shortNameHash != RunState)
                knight.Play(RunState);
            Steps();
            yield return null;
        }
    }

    void Steps()
    {
        int phase = Mathf.FloorToInt(knight.GetCurrentAnimatorStateInfo(0).normalizedTime * 2f);
        if (phase == stepPhase)
            return;
        if (stepPhase >= 0)
            SfxBank.PlayVariant(SfxBank.I.steps, 0.5f);
        stepPhase = phase;
    }

    static IEnumerator Pop(Transform t)
    {
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.2f)
        {
            float p = 1f - k;
            float sy = 1f + 0.3f * p * p;
            t.localScale = new Vector3(1f / sy, sy, 1f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    // ---------- tabelalar ----------

    // Tavanın hemen altında belirir, düşer, zemine saplanınca toz kalkar ve oda sarsılır
    IEnumerator Drop(Sign sign, float x)
    {
        GameObject go = new GameObject("Sign " + sign.name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = signSprite;
        sr.sortingOrder = SignOrder;
        float height = signSprite.bounds.size.y;
        go.transform.position = new Vector3(x, ceilingY - height - 0.02f, 0f);

        Bounds b = signSprite.bounds;
        float boardTop = b.max.y, boardMid = boardTop - 0.11f; // tahta 22 piksel, üstten
        TMP_Text[] labels =
        {
            Label(go.transform, sign.name, 0.48f, Color.white, boardMid + 0.035f),
            Label(go.transform, sign.role, 0.38f, new Color(1f, 0.9f, 0.75f, 0.85f), boardMid - 0.04f),
        };
        float[] labelAlpha = { labels[0].color.a, labels[1].color.a };

        Dust.Sparkle(go.transform.position + Vector3.up * (height * 0.6f));
        for (float t = 0f; t <= 1f; t += Time.deltaTime / 0.2f)
        {
            float a = Mathf.Clamp01(t);
            sr.color = new Color(1f, 1f, 1f, a);
            for (int i = 0; i < labels.Length; i++)
                labels[i].alpha = labelAlpha[i] * a;
            yield return null;
        }
        sr.color = Color.white;
        for (int i = 0; i < labels.Length; i++)
            labels[i].alpha = labelAlpha[i];

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.04f, 0.04f); // yalnız direğin ucu; tahta duvarlara takılmasın
        box.offset = new Vector2(0f, 0.02f);
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 1.5f;

        int ground = LayerMask.GetMask("Ground");
        while (!rb.IsTouchingLayers(ground))
            yield return null;
        SfxBank.PlayVariant(SfxBank.I.land, 0.9f, 0.9f);
        CameraFollow.Shake(0.025f, 0.15f);
        Rumble.Pulse(0.3f, 0.15f, 0.15f);
        Dust.Burst(new Vector2(x, floorY), 10, 0.45f);
    }

    TMP_Text Label(Transform parent, string text, float size, Color color, float y)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, y, 0f);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        if (font)
            tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(0.74f, 0.1f);
        tmp.sortingOrder = SignOrder + 1;
        return tmp; // saydamlığı Drop ilk karede sıfırlar
    }

    static IEnumerator FadeIn(TMP_Text text, float duration)
    {
        float target = text.color.a;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            text.alpha = target * t;
            yield return null;
        }
        text.alpha = target;
    }
}
