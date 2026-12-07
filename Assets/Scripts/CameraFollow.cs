using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform followTransform;
    public float smoothSpeed = 0.5f;

    static float shakeAmount, shakeTime, shakeDuration;
    Vector3 followPos;

    void Start()
    {
        followPos = transform.position;
        shakeTime = 0f;
    }

    // Güç, ayarlardaki sarsıntı oranıyla ölçeklenir; 0'da hiç sarsılmaz
    public static void Shake(float amount, float duration)
    {
        amount *= GameSettings.Shake;
        if (amount <= 0f)
            return;
        if (shakeTime > 0f && amount < shakeAmount * shakeTime / shakeDuration)
            return;
        shakeAmount = amount;
        shakeDuration = shakeTime = duration;
    }

    void LateUpdate()
    {
        float t = 1f - Mathf.Pow(1f - smoothSpeed, Time.deltaTime * 60f);
        // Takip edilen yoksa (jenerik) kamera yerinde durur, yalnız sarsılır
        Vector3 target = followTransform ? new Vector3(followTransform.position.x, followTransform.position.y, followPos.z) : followPos;
        followPos = Vector3.Lerp(followPos, target, t);

        Vector3 offset = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            offset = (Vector3)Random.insideUnitCircle * shakeAmount * Mathf.Max(shakeTime / shakeDuration, 0f);
        }
        transform.position = followPos + offset;
    }
}
