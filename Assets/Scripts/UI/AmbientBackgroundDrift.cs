using UnityEngine;

/// <summary>
/// Subtle breathing zoom and slow drift on the background layer to give depth
/// while keeping foreground logos and buttons completely stationary.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class AmbientBackgroundDrift : MonoBehaviour
{
    [SerializeField] private float minScale = 1.02f;
    [SerializeField] private float maxScale = 1.055f;
    [SerializeField] private float zoomSpeed = 0.38f;
    [SerializeField] private float driftAmplitudeX = 8f;
    [SerializeField] private float driftAmplitudeY = 6f;
    [SerializeField] private float driftSpeed = 0.31f;

    private RectTransform rectTransform;
    private Vector2 baseAnchoredPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        baseAnchoredPosition = rectTransform.anchoredPosition;
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        float zoomT = (1f - Mathf.Cos(t * zoomSpeed)) * 0.5f;
        float scale = Mathf.Lerp(minScale, maxScale, zoomT);
        rectTransform.localScale = new Vector3(scale, scale, 1f);

        float dx = Mathf.Sin(t * driftSpeed) * driftAmplitudeX;
        float dy = Mathf.Cos(t * driftSpeed * 0.8f) * driftAmplitudeY;
        rectTransform.anchoredPosition = baseAnchoredPosition + new Vector2(dx, dy);
    }
}
