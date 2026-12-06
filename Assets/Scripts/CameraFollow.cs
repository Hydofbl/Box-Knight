using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform followTransform;
    public float smoothSpeed = 0.5f;

    void LateUpdate()
    {
        float t = 1f - Mathf.Pow(1f - smoothSpeed, Time.deltaTime * 60f);
        Vector3 target = new Vector3(followTransform.position.x, followTransform.position.y, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, target, t);
    }
}
