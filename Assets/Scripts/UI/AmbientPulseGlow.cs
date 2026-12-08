using UnityEngine;

/// <summary>
/// Organic dual-sine alpha and scale pulse for lanterns, mystic runes, and moon halos.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class AmbientPulseGlow : MonoBehaviour
{
    [SerializeField] private float minAlpha = 0.20f;
    [SerializeField] private float maxAlpha = 0.55f;
    [SerializeField] private float speedPrimary = 2.4f;
    [SerializeField] private float speedSecondary = 5.3f;
    [SerializeField] private float scalePulse = 0.08f;
    [SerializeField] private float phaseOffset = 0f;

    [Header("Optional Local Dim Mask (Opposite Phase)")]
    [SerializeField] private UnityEngine.UI.Image oppositeDimImage;
    [SerializeField] private float maxDimAlpha = 0f;

    private RectTransform rectTransform;
    private UnityEngine.UI.Image glowImage;
    private Vector3 baseScale = Vector3.one;
    private Color baseColor = Color.white;
    private Color dimBaseColor = new Color(0.05f, 0.06f, 0.12f, 1f);

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        glowImage = GetComponent<UnityEngine.UI.Image>();
        baseScale = rectTransform.localScale;
        if (glowImage != null)
        {
            baseColor = glowImage.color;
        }
        if (oppositeDimImage != null)
        {
            dimBaseColor = oppositeDimImage.color;
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime + phaseOffset;
        float wave = (Mathf.Sin(t * speedPrimary) * 0.68f) + (Mathf.Sin(t * speedSecondary) * 0.32f);
        float norm = (wave + 1f) * 0.5f;

        if (glowImage != null)
        {
            Color c = baseColor;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, norm);
            glowImage.color = c;
        }

        if (oppositeDimImage != null && maxDimAlpha > 0f)
        {
            Color dc = dimBaseColor;
            dc.a = Mathf.Lerp(maxDimAlpha, 0f, norm);
            oppositeDimImage.color = dc;
        }

        rectTransform.localScale = baseScale * (1f + ((norm - 0.5f) * 2f * scalePulse));
    }
}
