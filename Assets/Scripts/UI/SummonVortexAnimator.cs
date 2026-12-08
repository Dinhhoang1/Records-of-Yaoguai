using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animates the dark abyssal energy vortex held between the summon master's hands
/// on sumscreen using layered rotating spiral streaks, pulsing core/aura, and inward-spiraling wisps.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SummonVortexAnimator : MonoBehaviour
{
    [Header("Vortex Placement (Normalized inside charsum)")]
    [SerializeField] private Vector2 normalizedCenter = new Vector2(0.5057f, 0.4374f);
    [SerializeField] private float vortexDiameter = 290f;

    [Header("Motion Settings")]
    [SerializeField] private float outerSpinSpeed = -68f;
    [SerializeField] private float innerSpinSpeed = -135f;
    [SerializeField] private int wispCount = 10;

    private RectTransform vortexRoot;
    private RectTransform outerAuraRt;
    private Image outerAuraImg;
    private RectTransform outerSwirlRt;
    private Image outerSwirlImg;
    private RectTransform innerSwirlRt;
    private Image innerSwirlImg;
    private RectTransform coreRt;

    private struct Wisp
    {
        public RectTransform rt;
        public Image img;
        public float progress;
        public float speed;
        public float angleOffset;
        public float baseSize;
        public Color color;
    }

    private Wisp[] wisps;
    private readonly List<Texture2D> createdTextures = new List<Texture2D>();
    private readonly List<Sprite> createdSprites = new List<Sprite>();
    private float burstTimer;
    private float burstTotalDuration = 0.65f;
    private bool chargeMode;
    private bool initialized;

    private void Start()
    {
        EnsureBuilt();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < createdSprites.Count; i++)
        {
            if (createdSprites[i] != null) Destroy(createdSprites[i]);
        }
        for (int i = 0; i < createdTextures.Count; i++)
        {
            if (createdTextures[i] != null) Destroy(createdTextures[i]);
        }
        createdSprites.Clear();
        createdTextures.Clear();
    }

    public void TriggerBurst(float duration = 0.65f)
    {
        chargeMode = false;
        burstTotalDuration = Mathf.Max(0.1f, duration);
        burstTimer = Mathf.Max(burstTimer, burstTotalDuration);
    }

    public void TriggerCharge(float duration = 3.74f)
    {
        chargeMode = true;
        burstTotalDuration = Mathf.Max(0.2f, duration);
        burstTimer = burstTotalDuration;
    }

    public void ResetBurst()
    {
        chargeMode = false;
        burstTimer = 0f;
    }

    private void EnsureBuilt()
    {
        if (initialized) return;
        initialized = true;

        Transform existing = transform.Find("VortexFX");
        if (existing != null) Destroy(existing.gameObject);

        var rootGo = new GameObject("VortexFX", typeof(RectTransform));
        vortexRoot = rootGo.GetComponent<RectTransform>();
        vortexRoot.SetParent(transform, false);
        vortexRoot.anchorMin = normalizedCenter;
        vortexRoot.anchorMax = normalizedCenter;
        vortexRoot.pivot = new Vector2(0.5f, 0.5f);
        vortexRoot.anchoredPosition = Vector2.zero;
        vortexRoot.sizeDelta = new Vector2(vortexDiameter, vortexDiameter);

        // 1. Soft outer purple-crimson glow halo
        Sprite glowSprite = BuildRadialGlowSprite(128, softEdge: 1.8f);
        (outerAuraRt, outerAuraImg) = CreateLayer("OuterAura", vortexDiameter * 1.18f, glowSprite, new Color(0.72f, 0.16f, 0.88f, 0.42f));

        // 2. Outer rotating 4-arm abyssal spiral
        Sprite outerSpiralSprite = BuildSpiralSprite(256, arms: 4, twist: 3.1f, innerCut: 0.16f, sharpness: 1.8f);
        (outerSwirlRt, outerSwirlImg) = CreateLayer("OuterSwirl", vortexDiameter * 1.02f, outerSpiralSprite, new Color(0.86f, 0.22f, 0.92f, 0.62f));

        // 3. Inner faster crimson-violet swirl
        Sprite innerSpiralSprite = BuildSpiralSprite(192, arms: 3, twist: 2.5f, innerCut: 0.12f, sharpness: 2.3f);
        (innerSwirlRt, innerSwirlImg) = CreateLayer("InnerSwirl", vortexDiameter * 0.68f, innerSpiralSprite, new Color(1.0f, 0.24f, 0.42f, 0.68f));

        // 4. Deep dark black-hole core (pulses subtly to stay abyssal)
        Sprite coreSprite = BuildRadialGlowSprite(128, softEdge: 2.6f);
        (coreRt, _) = CreateLayer("AbyssCore", vortexDiameter * 0.44f, coreSprite, new Color(0.03f, 0.01f, 0.05f, 0.92f));

        // 5. Inward-spiraling crimson/violet sparks
        Sprite sparkSprite = BuildRadialGlowSprite(64, softEdge: 2.2f);
        int count = Mathf.Clamp(wispCount, 4, 20);
        wisps = new Wisp[count];
        for (int i = 0; i < count; i++)
        {
            var (rt, img) = CreateLayer($"Wisp_{i}", 16f, sparkSprite, Color.white);
            bool isCrimson = (i % 3 == 0);
            wisps[i] = new Wisp
            {
                rt = rt,
                img = img,
                progress = (float)i / count,
                speed = 0.42f + (i % 4) * 0.09f,
                angleOffset = i * (Mathf.PI * 2f / count),
                baseSize = 10f + (i % 3) * 4f,
                color = isCrimson ? new Color(1f, 0.28f, 0.36f, 1f) : new Color(0.84f, 0.36f, 1f, 1f)
            };
        }
    }

    private (RectTransform rt, Image img) CreateLayer(string name, float size, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(vortexRoot, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return (rt, img);
    }

    private void Update()
    {
        if (!initialized) return;

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        float burstBoost = 1f;
        float auraSurge = 0f;
        if (burstTimer > 0f)
        {
            burstTimer = Mathf.Max(0f, burstTimer - dt);
            if (chargeMode)
            {
                float progress = 1f - Mathf.Clamp01(burstTimer / Mathf.Max(0.1f, burstTotalDuration));
                float accel = progress * progress;
                burstBoost = Mathf.Lerp(1.35f, 3.85f, accel);
                auraSurge = accel * 0.45f;
            }
            else
            {
                burstBoost = 1f + 1.8f * Mathf.Clamp01(burstTimer / Mathf.Max(0.1f, burstTotalDuration));
                auraSurge = (burstBoost - 1f) * 0.12f;
            }
            if (burstTimer <= 0f) chargeMode = false;
        }

        if (outerSwirlRt != null)
        {
            outerSwirlRt.Rotate(0f, 0f, outerSpinSpeed * burstBoost * dt);
            float s = 1f + Mathf.Sin(t * 2.2f) * 0.05f + auraSurge * 0.42f;
            outerSwirlRt.localScale = new Vector3(s, s, 1f);
        }

        if (innerSwirlRt != null)
        {
            innerSwirlRt.Rotate(0f, 0f, innerSpinSpeed * burstBoost * dt);
            float s = 1f + Mathf.Cos(t * 3.1f) * 0.06f + auraSurge * 0.35f;
            innerSwirlRt.localScale = new Vector3(s, s, 1f);
        }

        if (outerAuraRt != null && outerAuraImg != null)
        {
            float pulse = (Mathf.Sin(t * 2.6f) + 1f) * 0.5f;
            float s = Mathf.Lerp(0.94f, 1.14f, pulse) + auraSurge;
            outerAuraRt.localScale = new Vector3(s, s, 1f);
            Color c = outerAuraImg.color;
            c.a = Mathf.Clamp01(Mathf.Lerp(0.28f, 0.54f, pulse) + auraSurge * 0.85f);
            outerAuraImg.color = c;
        }

        if (coreRt != null)
        {
            float cPulse = 1f + Mathf.Sin(t * 3.4f) * 0.05f;
            coreRt.localScale = new Vector3(cPulse, cPulse, 1f);
        }

        if (wisps != null)
        {
            float maxR = vortexDiameter * 0.54f;
            float minR = vortexDiameter * 0.10f;
            for (int i = 0; i < wisps.Length; i++)
            {
                ref Wisp w = ref wisps[i];
                w.progress = Mathf.Repeat(w.progress + w.speed * burstBoost * dt, 1f);
                float p = w.progress;
                float radius = Mathf.Lerp(maxR, minR, p * p);
                float angle = w.angleOffset - p * 4.4f - t * 0.9f;

                w.rt.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                float sizeScale = Mathf.Lerp(1.1f, 0.35f, p);
                w.rt.sizeDelta = new Vector2(w.baseSize * sizeScale, w.baseSize * sizeScale);

                float alphaEnv = Mathf.Sin(p * Mathf.PI);
                Color col = w.color;
                col.a = alphaEnv * 0.92f;
                w.img.color = col;
            }
        }
    }

    private Sprite BuildRadialGlowSprite(int size, float softEdge)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float half = (size - 1) * 0.5f;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - dist), softEdge);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        createdTextures.Add(tex);

        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        createdSprites.Add(sp);
        return sp;
    }

    private Sprite BuildSpiralSprite(int size, int arms, float twist, float innerCut, float sharpness)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float half = (size - 1) * 0.5f;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 1f || r <= 0.001f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float angle = Mathf.Atan2(dy, dx);
                float wave = Mathf.Sin(angle * arms + r * twist * Mathf.PI);
                float armMask = Mathf.Pow(Mathf.Clamp01((wave + 0.35f) / 1.35f), sharpness);

                float outerFade = Mathf.SmoothStep(1f, 0.52f, r);
                float innerFade = Mathf.SmoothStep(innerCut, innerCut + 0.16f, r);
                float alpha = armMask * outerFade * innerFade;

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        createdTextures.Add(tex);

        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        createdSprites.Add(sp);
        return sp;
    }
}
