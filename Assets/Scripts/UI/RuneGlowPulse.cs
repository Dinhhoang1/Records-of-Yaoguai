using UnityEngine;

/// <summary>
/// Animates carved stone-pillar rune glyphs with a mystic flare pulse and
/// top-to-bottom/bottom-to-top energy sweep so the runes appear to awaken in sequence.
/// </summary>
public class RuneGlowPulse : MonoBehaviour
{
    [Header("Images")]
    [SerializeField] private UnityEngine.UI.Image baseGlowImage;
    [SerializeField] private UnityEngine.UI.Image sweepGlowImage;

    [Header("Timing & Wave")]
    [SerializeField] private float cycleDuration = 4.2f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private float minAlpha = 0.08f;
    [SerializeField] private float maxAlpha = 1.0f;

    [Header("Colors")]
    [SerializeField] private Color dimColor = new Color(1.0f, 0.38f, 0.14f, 1f);
    [SerializeField] private Color brightColor = new Color(1.0f, 0.94f, 0.68f, 1f);

    private void Awake()
    {
        if (sweepGlowImage != null)
        {
            sweepGlowImage.type = UnityEngine.UI.Image.Type.Filled;
            sweepGlowImage.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;
            sweepGlowImage.fillOrigin = (int)UnityEngine.UI.Image.OriginVertical.Top;
        }
    }

    private void Update()
    {
        float dur = Mathf.Max(0.5f, cycleDuration);
        float cycle = Mathf.Repeat((Time.unscaledTime + phaseOffset) / dur, 1f);

        // Smooth flare envelope: rises smoothly 0..0.45, holds peak briefly, fades gently 0.55..1.0
        float flare;
        if (cycle < 0.45f)
        {
            flare = Mathf.SmoothStep(0f, 1f, cycle / 0.45f);
        }
        else
        {
            flare = 1f - Mathf.SmoothStep(0f, 1f, (cycle - 0.45f) / 0.55f);
        }

        // Subtle high-frequency spirit shimmer at peak
        float shimmer = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 8.5f + phaseOffset);
        float intensity = Mathf.Pow(flare, 1.3f) * shimmer;

        if (baseGlowImage != null)
        {
            Color c = Color.Lerp(dimColor, brightColor, intensity);
            c.a = Mathf.Lerp(minAlpha, maxAlpha, intensity);
            baseGlowImage.color = c;
        }

        if (sweepGlowImage != null)
        {
            // Sweep light down/up the pillar during the awakening phase (0..0.55)
            float sweepT = Mathf.Clamp01(cycle / 0.55f);
            if (cycle < 0.48f)
            {
                sweepGlowImage.fillOrigin = (int)UnityEngine.UI.Image.OriginVertical.Top;
                sweepGlowImage.fillAmount = Mathf.SmoothStep(0f, 1f, sweepT);
            }
            else
            {
                sweepGlowImage.fillOrigin = (int)UnityEngine.UI.Image.OriginVertical.Bottom;
                sweepGlowImage.fillAmount = 1f - Mathf.SmoothStep(0f, 1f, (cycle - 0.48f) / 0.45f);
            }

            Color sc = brightColor;
            sc.a = intensity * 0.92f;
            sweepGlowImage.color = sc;
        }
    }
}
