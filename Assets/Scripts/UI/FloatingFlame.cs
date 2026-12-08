using UnityEngine;

/// <summary>
/// Animates a UI spirit flame with a slow, fluid looping rise-and-fall,
/// wind-driven tilt, and organic flame-tongue squash-and-stretch so it never feels rigid.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class FloatingFlame : MonoBehaviour
{
    [Header("Slow Floating Motion (Loop)")]
    [SerializeField] private float floatHeight = 160f;
    [SerializeField] private float floatSpeedY = 0.55f;
    [SerializeField] private float swayAmplitudeX = 16f;
    [SerializeField] private float swaySpeedX = 0.45f;
    [SerializeField] private float phaseOffset = 0f;

    [Header("Fluid Flame Deformation & Flicker")]
    [SerializeField] private float tiltAmplitudeDeg = 5.5f;
    [SerializeField] private float stretchAmountY = 0.07f;
    [SerializeField] private float squashAmountX = 0.045f;
    [SerializeField] private float flickerSpeed = 1.6f;
    [SerializeField] private float minAlpha = 0.76f;
    [SerializeField] private float maxAlpha = 0.98f;

    private RectTransform rectTransform;
    private UnityEngine.UI.Image flameImage;
    private Vector2 baseAnchoredPosition;
    private Vector3 baseScale = Vector3.one;
    private Color baseColor = Color.white;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        flameImage = GetComponent<UnityEngine.UI.Image>();

        baseAnchoredPosition = rectTransform.anchoredPosition;
        baseScale = rectTransform.localScale;
        if (flameImage != null)
        {
            baseColor = flameImage.color;
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        float riseProgress = (1f - Mathf.Cos((t * floatSpeedY) + phaseOffset)) * 0.5f;
        float offsetY = riseProgress * floatHeight;

        float swayPhase = (t * swaySpeedX) + phaseOffset * 1.7f;
        float offsetX = Mathf.Sin(swayPhase) * swayAmplitudeX;
        rectTransform.anchoredPosition = baseAnchoredPosition + new Vector2(offsetX, offsetY);

        // Tilt gently into the sway direction + secondary wisp wobble
        float tilt = -Mathf.Cos(swayPhase) * tiltAmplitudeDeg
                     + Mathf.Sin((t * flickerSpeed * 0.9f) + phaseOffset) * (tiltAmplitudeDeg * 0.45f);
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);

        // Organic flame squash-and-stretch (taller when narrower, wider when shorter)
        float deform = Mathf.Sin((t * flickerSpeed) + phaseOffset * 2.1f);
        float sx = 1f - (deform * squashAmountX);
        float sy = 1f + (deform * stretchAmountY);
        rectTransform.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z);

        if (flameImage != null)
        {
            float alphaT = (Mathf.Sin((t * flickerSpeed * 1.15f) + phaseOffset * 2.3f) + 1f) * 0.5f;
            Color c = baseColor;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, alphaT);
            flameImage.color = c;
        }
    }
}
