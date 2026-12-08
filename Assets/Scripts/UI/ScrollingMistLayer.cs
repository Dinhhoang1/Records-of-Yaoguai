using UnityEngine;

/// <summary>
/// Continuously scrolls a seamless RawImage mist/cloud texture along the scene's wind direction
/// with optional gentle vertical bobbing and alpha breathing.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.RawImage))]
public class ScrollingMistLayer : MonoBehaviour
{
    [Header("UV Scroll (Negative X = Left to Right)")]
    [SerializeField] private float scrollSpeedX = -0.012f;
    [SerializeField] private float scrollSpeedY = 0f;
    [SerializeField] private float uvTilingX = 1.4f;

    [Header("Subtle Vertical Float & Breathing")]
    [SerializeField] private float floatAmplitudeY = 10f;
    [SerializeField] private float floatSpeedY = 0.35f;
    [SerializeField] private float minAlpha = 0.14f;
    [SerializeField] private float maxAlpha = 0.26f;
    [SerializeField] private float alphaSpeed = 0.4f;
    [SerializeField] private float phaseOffset = 0f;

    private UnityEngine.UI.RawImage rawImage;
    private RectTransform rectTransform;
    private Rect uvRect;
    private Vector2 baseAnchoredPosition;
    private Color baseColor = Color.white;

    private void Awake()
    {
        rawImage = GetComponent<UnityEngine.UI.RawImage>();
        rectTransform = GetComponent<RectTransform>();
        baseAnchoredPosition = rectTransform.anchoredPosition;

        if (rawImage != null)
        {
            uvRect = new Rect(phaseOffset * 0.17f, 0f, uvTilingX, 1f);
            rawImage.uvRect = uvRect;
            baseColor = rawImage.color;
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime + phaseOffset;

        if (rawImage != null)
        {
            uvRect.x = Mathf.Repeat(uvRect.x + scrollSpeedX * dt, 1f);
            uvRect.y = Mathf.Repeat(uvRect.y + scrollSpeedY * dt, 1f);
            rawImage.uvRect = uvRect;

            float alphaT = (Mathf.Sin(t * alphaSpeed) + 1f) * 0.5f;
            Color c = baseColor;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, alphaT);
            rawImage.color = c;
        }

        if (floatAmplitudeY != 0f)
        {
            float dy = Mathf.Sin(t * floatSpeedY) * floatAmplitudeY;
            rectTransform.anchoredPosition = baseAnchoredPosition + new Vector2(0f, dy);
        }
    }
}
