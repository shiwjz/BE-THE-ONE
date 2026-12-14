using UnityEngine;

[DefaultExecutionOrder(10000)]
public class ObserverTremble : MonoBehaviour
{
    public Transform chest;

    public float trembleSpeed = 7f;
    public float trembleAmount = 0.8f;

    private float endTime;
    private float strength;

    private Quaternion originalRotation;
    private Quaternion appliedRotation;
    private bool hasOffset;

    public void StartTremble(float duration, float intensity)
    {
        endTime = Time.time + duration;
        strength = intensity;
    }

    void Update()
    {
        RestoreRotation();
    }

    void LateUpdate()
    {
        if (chest == null || Time.time >= endTime)
            return;

        float t = Time.time * trembleSpeed * Mathf.PI * 2f;

        float x = Mathf.Sin(t) * trembleAmount * strength;
        float z = Mathf.Cos(t * 1.3f) * trembleAmount * strength;

        originalRotation = chest.localRotation;

        chest.localRotation =
            originalRotation * Quaternion.Euler(x, 0f, z);

        appliedRotation = chest.localRotation;
        hasOffset = true;
    }

    void RestoreRotation()
    {
        if (hasOffset && chest != null)
        {
            if (chest.localRotation == appliedRotation)
                chest.localRotation = originalRotation;
        }

        hasOffset = false;
    }

    void OnDisable()
    {
        RestoreRotation();
    }
}