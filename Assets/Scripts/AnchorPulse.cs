using UnityEngine;

public class AnchorPulse : MonoBehaviour
{
    [Header("Pulse Settings")]
    public float pulseAmount = 0.15f;     // wie stark
    public float pulseSpeed = 4f;          // wie schnell

    private Vector3 baseScale;
    private bool pulsing = false;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (pulsing)
        {
            float s = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            transform.localScale = baseScale * s;
        }
        else
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                baseScale,
                Time.deltaTime * 10f
            );
        }
    }

    public void SetPulsing(bool value)
    {
        pulsing = value;
    }
}