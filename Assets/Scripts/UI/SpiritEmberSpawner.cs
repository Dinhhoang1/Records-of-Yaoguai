using UnityEngine;

/// <summary>
/// Spawns and animates slow, fluid UI spirit-flame embers rising from the lower mist
/// across the tower, moon, and sky, fading out at the top and looping endlessly.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SpiritEmberSpawner : MonoBehaviour
{
    [Header("Sprites & Pool")]
    [SerializeField] private Sprite[] emberSprites;
    [SerializeField] private int emberCount = 20;

    [Header("Normalized Anchor Bounds (0..1)")]
    [SerializeField] private float minStartY = 0.06f;
    [SerializeField] private float maxStartY = 0.30f;
    [SerializeField] private float endY = 1.04f;
    [SerializeField] private float minX = 0.04f;
    [SerializeField] private float maxX = 0.96f;

    [Header("Slow Motion & Fluid Size")]
    [SerializeField] private float minRiseDuration = 12.0f;
    [SerializeField] private float maxRiseDuration = 20.0f;
    [SerializeField] private float minSize = 18f;
    [SerializeField] private float maxSize = 42f;
    [SerializeField] private float windDriftX = 0.045f;
    [SerializeField] private float swayAmplitudeX = 0.03f;
    [SerializeField] private float maxTiltDeg = 10f;

    private struct EmberItem
    {
        public RectTransform rect;
        public UnityEngine.UI.Image image;
        public float startX;
        public float startY;
        public float duration;
        public float elapsed;
        public float swayFreq;
        public float swayPhase;
        public float maxAlpha;
    }

    private EmberItem[] embers;

    private void Start()
    {
        if (emberSprites == null || emberSprites.Length == 0 || emberCount <= 0)
        {
            return;
        }

        embers = new EmberItem[emberCount];
        for (int i = 0; i < emberCount; i++)
        {
            embers[i] = CreateEmber(i);
        }
    }

    private EmberItem CreateEmber(int index)
    {
        var go = new GameObject($"Ember_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(transform, false);

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = emberSprites[index % emberSprites.Length];
        img.preserveAspect = true;
        img.raycastTarget = false;

        float size = Random.Range(minSize, maxSize);
        rt.sizeDelta = new Vector2(size, size * 1.28f);

        float dur = Random.Range(minRiseDuration, maxRiseDuration);
        float prewarmProgress = (index + Random.Range(0f, 0.7f)) / emberCount;

        var item = new EmberItem
        {
            rect = rt,
            image = img,
            startX = Random.Range(minX, maxX),
            startY = Random.Range(minStartY, maxStartY),
            duration = dur,
            elapsed = Mathf.Repeat(prewarmProgress, 1f) * dur,
            swayFreq = Random.Range(0.8f, 1.6f),
            swayPhase = Random.Range(0f, Mathf.PI * 2f),
            maxAlpha = Random.Range(0.50f, 0.85f)
        };

        ApplyEmberState(ref item);
        return item;
    }

    private void Update()
    {
        if (embers == null)
        {
            return;
        }

        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < embers.Length; i++)
        {
            embers[i].elapsed += dt;
            if (embers[i].elapsed >= embers[i].duration)
            {
                embers[i].elapsed -= embers[i].duration;
                embers[i].startX = Random.Range(minX, maxX);
                embers[i].startY = Random.Range(minStartY, maxStartY);
            }

            ApplyEmberState(ref embers[i]);
        }
    }

    private void ApplyEmberState(ref EmberItem item)
    {
        float t = Time.unscaledTime;
        float p = Mathf.Clamp01(item.elapsed / item.duration);

        float y = Mathf.Lerp(item.startY, endY, p);
        float swayAngle = (p * Mathf.PI * 2f * item.swayFreq) + item.swayPhase;
        float sway = Mathf.Sin(swayAngle) * swayAmplitudeX;
        float x = item.startX + (p * windDriftX) + sway;

        item.rect.anchorMin = new Vector2(x, y);
        item.rect.anchorMax = new Vector2(x, y);
        item.rect.anchoredPosition = Vector2.zero;

        // Soft rotation following the wind sway
        float tilt = -Mathf.Cos(swayAngle) * maxTiltDeg;
        item.rect.localRotation = Quaternion.Euler(0f, 0f, tilt);

        // Organic squash-and-stretch flame breathing
        float baseShrink = 1f - (p * 0.25f);
        float deform = Mathf.Sin((t * 1.9f) + item.swayPhase);
        float sx = baseShrink * (1f - deform * 0.08f);
        float sy = baseShrink * (1f + deform * 0.11f);
        item.rect.localScale = new Vector3(Mathf.Max(0.2f, sx), Mathf.Max(0.2f, sy), 1f);

        float fadeIn = Mathf.Clamp01(p / 0.18f);
        float fadeOut = Mathf.Clamp01((1f - p) / 0.30f);
        float flicker = 0.82f + 0.18f * Mathf.Sin((t * 2.1f) + item.swayPhase);

        Color c = Color.white;
        c.a = item.maxAlpha * fadeIn * fadeOut * flicker;
        item.image.color = c;
    }
}
