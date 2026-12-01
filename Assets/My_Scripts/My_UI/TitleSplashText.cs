using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class TitleSplashText : MonoBehaviour
{
    [SerializeField, Range(1f, 1.5f)] private float peakScale = 1.12f;
    [SerializeField, Min(0.05f)] private float pulsePeriod = 0.55f;

    private Vector3 baseScale;
    private float startedAt;

    private void OnEnable()
    {
        baseScale = transform.localScale;
        startedAt = Time.unscaledTime;
    }

    private void Update()
    {
        float phase = (Time.unscaledTime - startedAt) / Mathf.Max(0.05f, pulsePeriod);
        float pulse = 0.5f - 0.5f * Mathf.Cos(phase * 2f * Mathf.PI);
        transform.localScale = baseScale * Mathf.Lerp(1f, peakScale, pulse);
    }

    private void OnDisable()
    {
        transform.localScale = baseScale;
    }
}
