using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime visual slot for a single hero or monster on the UICombat 2x3 team grid.
/// Binds cleanly to an existing UniSlot.prefab hierarchy (ShadowImage, CharacterImage, HPBar/HPFill, RageBar/HPFill, Name)
/// or builds a minimal runtime structure as fallback.
/// </summary>
public class BattleUnitView : MonoBehaviour
{
    private CanvasGroup canvasGroup;
    private RectTransform motionTarget;
    private RectTransform shadowRect;
    private RectTransform hpBarRect;
    private RectTransform rageBarRect;
    private RectTransform nameRect;
    private RectTransform statusRect;
    private GameObject shadowObject;
    private GameObject hpBarObject;
    private GameObject rageBarObject;
    private Image portraitImage;
    private Image hpFill;
    private Image rageFill;
    private RectTransform shieldBarRect;
    private Image shieldFill;
    private int currentMaxShield;
    private RectTransform rageOverflowRect;
    private Image rageOverflowFill;
    private TextMeshProUGUI rageStackLabel;
    private TextMeshProUGUI nameLabel;
    private TextMeshProUGUI statusLabel;

    private BattleUnitState boundState;
    private int currentMaxHp = 1;
    private int currentMaxRage = 100;
    private Vector2 baseMotionAnchoredPos;
    private Vector3 baseShadowScale = Vector3.one;
    private float baseHpBarY = 152.8f;
    private float baseRageBarY = 137.8f;
    private float baseNameY = 170.7f;
    private float baseStatusY = 198f;
    private bool isUniSlotPrefab;
    private Coroutine motionRoutine;
    private Coroutine chargeRoutine;
    private Image chargeGlowImage;

    public string UnitId => boundState != null ? boundState.unitId : string.Empty;
    public string DisplayName => nameLabel != null ? nameLabel.text : string.Empty;
    public bool IsOccupied => boundState != null;
    public RectTransform CardRect => motionTarget != null ? motionTarget : (RectTransform)transform;

    public void InitializeStructure(TMP_FontAsset preferredFont)
    {
        var rootRt = GetComponent<RectTransform>();
        if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Detect UniSlot.prefab hierarchy
        Transform shadowTf = transform.Find("ShadowImage");
        Transform charTf = transform.Find("CharacterImage");
        Transform hpBarTf = transform.Find("HPBar");
        Transform rageBarTf = transform.Find("RageBar");
        Transform hpTf = transform.Find("HPBar/HPFill");
        Transform rageTf = transform.Find("RageBar/HPFill");
        Transform nameTf = transform.Find("Name");

        if (charTf != null && hpTf != null && rageTf != null && nameTf != null)
        {
            isUniSlotPrefab = true;
            shadowRect = shadowTf as RectTransform;
            hpBarRect = hpBarTf as RectTransform;
            rageBarRect = rageBarTf as RectTransform;
            nameRect = nameTf as RectTransform;

            shadowObject = shadowTf != null ? shadowTf.gameObject : null;
            hpBarObject = hpBarTf != null ? hpBarTf.gameObject : null;
            rageBarObject = rageBarTf != null ? rageBarTf.gameObject : null;
            portraitImage = charTf.GetComponent<Image>();
            motionTarget = charTf as RectTransform;
            baseMotionAnchoredPos = motionTarget != null ? motionTarget.anchoredPosition : Vector2.zero;

            hpFill = hpTf.GetComponent<Image>();
            rageFill = rageTf.GetComponent<Image>();
            nameLabel = nameTf.GetComponent<TextMeshProUGUI>();

            if (portraitImage != null)
            {
                portraitImage.preserveAspect = true;
                portraitImage.raycastTarget = false;
            }

            float centerX = shadowRect != null ? shadowRect.anchoredPosition.x : 0f;
            if (shadowRect != null) baseShadowScale = shadowRect.localScale;
            if (hpBarRect != null)
            {
                baseHpBarY = hpBarRect.anchoredPosition.y;
                hpBarRect.anchoredPosition = new Vector2(centerX, baseHpBarY);
            }
            if (rageBarRect != null)
            {
                baseRageBarY = rageBarRect.anchoredPosition.y;
                rageBarRect.anchoredPosition = new Vector2(centerX, baseRageBarY);
            }
            if (nameRect != null)
            {
                baseNameY = nameRect.anchoredPosition.y;
                nameRect.anchoredPosition = new Vector2(centerX, baseNameY);
                nameRect.sizeDelta = new Vector2(Mathf.Max(nameRect.sizeDelta.x, 280f), nameRect.sizeDelta.y);
            }

            if (nameLabel != null)
            {
                if (preferredFont != null && nameLabel.font == null) nameLabel.font = preferredFont;
                nameLabel.alignment = TextAlignmentOptions.Center;
                nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
                nameLabel.overflowMode = TextOverflowModes.Overflow;
                nameLabel.enableAutoSizing = true;
                nameLabel.fontSizeMin = 20f;
                nameLabel.fontSizeMax = 28f;
                nameLabel.fontStyle = FontStyles.Bold;
                nameLabel.outlineWidth = 0.25f;
                nameLabel.outlineColor = Color.black;
                nameLabel.raycastTarget = false;
            }

            Transform existingStatus = transform.Find("StatusLabel");
            if (existingStatus == null)
            {
                var stGo = new GameObject("StatusLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                statusRect = stGo.GetComponent<RectTransform>();
                statusRect.SetParent(transform, false);
                statusRect.anchorMin = new Vector2(0.05f, 0.5f);
                statusRect.anchorMax = new Vector2(0.95f, 0.5f);
                statusRect.anchoredPosition = new Vector2(centerX, 198f);
                statusRect.sizeDelta = new Vector2(0f, 36f);
                statusLabel = stGo.GetComponent<TextMeshProUGUI>();
                if (nameLabel != null) statusLabel.font = nameLabel.font;
                statusLabel.fontSize = 22f;
                statusLabel.alignment = TextAlignmentOptions.Center;
                statusLabel.color = new Color(1f, 0.9f, 0.3f, 1f);
                statusLabel.outlineWidth = 0.25f;
                statusLabel.outlineColor = Color.black;
                statusLabel.raycastTarget = false;
            }
            else
            {
                statusRect = existingStatus as RectTransform;
                statusLabel = existingStatus.GetComponent<TextMeshProUGUI>();
            }
            if (hpFill != null)
            {
                EnsureShieldBar(hpBarRect, isUniSlot: true);
            }
            if (rageFill != null)
            {
                EnsureRageOverflowUI(rageBarRect, isUniSlot: true);
            }
        }
        else
        {
            BuildFallbackStructure(rootRt, preferredFont);
        }

        SetEmpty();
    }

    private void BuildFallbackStructure(RectTransform rootRt, TMP_FontAsset preferredFont)
    {
        var charGo = new GameObject("CharacterImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        motionTarget = charGo.GetComponent<RectTransform>();
        motionTarget.SetParent(rootRt, false);
        motionTarget.anchorMin = Vector2.zero;
        motionTarget.anchorMax = Vector2.one;
        motionTarget.offsetMin = Vector2.zero;
        motionTarget.offsetMax = Vector2.zero;
        baseMotionAnchoredPos = Vector2.zero;

        portraitImage = charGo.GetComponent<Image>();
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;

        var nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.SetParent(rootRt, false);
        nameRt.anchorMin = new Vector2(0f, 0.85f);
        nameRt.anchorMax = new Vector2(1f, 1f);
        nameRt.offsetMin = Vector2.zero;
        nameRt.offsetMax = Vector2.zero;
        nameLabel = nameGo.GetComponent<TextMeshProUGUI>();
        if (preferredFont != null) nameLabel.font = preferredFont;
        nameLabel.fontSize = 24f;
        nameLabel.alignment = TextAlignmentOptions.Center;
        nameLabel.color = Color.white;
        nameLabel.outlineWidth = 0.25f;
        nameLabel.outlineColor = Color.black;
        nameLabel.raycastTarget = false;

        hpFill = CreateFallbackBar(rootRt, "HPBar", new Vector2(0.10f, 0.78f), new Vector2(0.90f, 0.84f), new Color(0.18f, 0.85f, 0.35f, 1f));
        hpBarRect = hpFill.transform.parent as RectTransform;
        hpBarObject = hpBarRect != null ? hpBarRect.gameObject : null;
        rageFill = CreateFallbackBar(rootRt, "RageBar", new Vector2(0.10f, 0.72f), new Vector2(0.90f, 0.77f), new Color(1f, 0.78f, 0.18f, 1f));
        rageBarRect = rageFill.transform.parent as RectTransform;
        rageBarObject = rageBarRect != null ? rageBarRect.gameObject : null;
        EnsureShieldBar(hpBarRect, isUniSlot: false);
        EnsureRageOverflowUI(rageBarRect, isUniSlot: false);
    }

    private static RectTransform CreateBarOverlayContainer(RectTransform barParent, string name, bool isUniSlot, Vector2 uniCenter, Vector2 uniSize)
    {
        var containerGo = new GameObject(name, typeof(RectTransform));
        var containerRt = containerGo.GetComponent<RectTransform>();
        containerRt.SetParent(barParent, false);
        if (isUniSlot)
        {
            containerRt.anchorMin = new Vector2(0.5f, 0.5f);
            containerRt.anchorMax = new Vector2(0.5f, 0.5f);
            containerRt.pivot = new Vector2(0.5f, 0.5f);
            containerRt.anchoredPosition = uniCenter;
            containerRt.sizeDelta = uniSize;
        }
        else
        {
            containerRt.anchorMin = Vector2.zero;
            containerRt.anchorMax = Vector2.one;
            containerRt.offsetMin = new Vector2(1f, 1f);
            containerRt.offsetMax = new Vector2(-1f, -1f);
        }
        return containerRt;
    }

    private void EnsureShieldBar(RectTransform hpBarParent, bool isUniSlot)
    {
        if (hpBarParent == null || shieldBarRect != null) return;

        // Align flush to ragebar.png opaque bar region inside HPBar (-1.40, 0.69), size (180, 13.16)
        RectTransform containerRt = CreateBarOverlayContainer(hpBarParent, "ShieldContainer", isUniSlot, new Vector2(-1.40f, 0.69f), new Vector2(180f, 13.16f));

        var fillGo = new GameObject("ShieldFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        shieldBarRect = fillGo.GetComponent<RectTransform>();
        shieldBarRect.SetParent(containerRt, false);
        shieldBarRect.anchorMin = new Vector2(0f, 0f);
        shieldBarRect.anchorMax = new Vector2(0f, 1f);
        shieldBarRect.offsetMin = Vector2.zero;
        shieldBarRect.offsetMax = Vector2.zero;

        shieldFill = fillGo.GetComponent<Image>();
        shieldFill.color = new Color(0.16f, 0.68f, 1f, 1f);
        shieldFill.raycastTarget = false;

        // Subtle bright ice-blue upper highlight so the shield segment stands out crisply against green/red HP
        var highlightGo = new GameObject("Highlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var hlRt = highlightGo.GetComponent<RectTransform>();
        hlRt.SetParent(shieldBarRect, false);
        hlRt.anchorMin = new Vector2(0f, 0.68f);
        hlRt.anchorMax = new Vector2(1f, 1f);
        hlRt.offsetMin = Vector2.zero;
        hlRt.offsetMax = Vector2.zero;
        var hlImg = highlightGo.GetComponent<Image>();
        hlImg.color = new Color(0.65f, 0.92f, 1f, 0.95f);
        hlImg.raycastTarget = false;

        fillGo.SetActive(false);
    }

    private void EnsureRageOverflowUI(RectTransform rageBarParent, bool isUniSlot)
    {
        if (rageBarParent == null) return;

        if (rageOverflowRect == null)
        {
            // Align flush to ragebar.png inside RageBar (-0.60, 0.97), size (180, 9.6)
            RectTransform containerRt = CreateBarOverlayContainer(rageBarParent, "RageOverflowContainer", isUniSlot, new Vector2(-0.60f, 0.97f), new Vector2(180f, 9.6f));

            var overGo = new GameObject("RageOverflowFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rageOverflowRect = overGo.GetComponent<RectTransform>();
            rageOverflowRect.SetParent(containerRt, false);
            rageOverflowRect.anchorMin = Vector2.zero;
            rageOverflowRect.anchorMax = new Vector2(0f, 1f);
            rageOverflowRect.offsetMin = Vector2.zero;
            rageOverflowRect.offsetMax = Vector2.zero;

            rageOverflowFill = overGo.GetComponent<Image>();
            rageOverflowFill.color = new Color(1f, 0.42f, 0.08f, 0.96f);
            rageOverflowFill.raycastTarget = false;
            overGo.SetActive(false);
        }

        if (rageStackLabel == null)
        {
            var stackGo = new GameObject("RageStackLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            var sRt = stackGo.GetComponent<RectTransform>();
            sRt.SetParent(rageBarParent, false);
            sRt.anchorMin = new Vector2(1f, 0.5f);
            sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.pivot = new Vector2(0f, 0.5f);
            sRt.anchoredPosition = new Vector2(6f, 1f);
            sRt.sizeDelta = new Vector2(54f, 26f);

            rageStackLabel = stackGo.GetComponent<TextMeshProUGUI>();
            if (nameLabel != null) rageStackLabel.font = nameLabel.font;
            rageStackLabel.fontSize = 20f;
            rageStackLabel.fontStyle = FontStyles.Bold;
            rageStackLabel.alignment = TextAlignmentOptions.MidlineLeft;
            rageStackLabel.textWrappingMode = TextWrappingModes.NoWrap;
            rageStackLabel.overflowMode = TextOverflowModes.Overflow;
            rageStackLabel.color = new Color(1f, 0.85f, 0.22f, 1f);
            rageStackLabel.outlineWidth = 0.32f;
            rageStackLabel.outlineColor = Color.black;
            rageStackLabel.raycastTarget = false;
            stackGo.SetActive(false);
        }
    }

    private static Image CreateFallbackBar(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color fillColor)
    {
        var bgGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.SetParent(parent, false);
        bgRt.anchorMin = anchorMin;
        bgRt.anchorMax = anchorMax;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        var fillGo = new GameObject("HPFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.SetParent(bgRt, false);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(1f, 1f);
        fillRt.offsetMax = new Vector2(-1f, -1f);
        var fillImg = fillGo.GetComponent<Image>();
        fillImg.color = fillColor;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = 0;
        fillImg.fillAmount = 1f;
        return fillImg;
    }

    private void SetSlotVisualsActive(bool visible)
    {
        if (shadowObject != null) shadowObject.SetActive(visible);
        if (portraitImage != null) portraitImage.gameObject.SetActive(visible);
        if (hpBarObject != null) hpBarObject.SetActive(visible);
        if (rageBarObject != null) rageBarObject.SetActive(visible);
        if (nameLabel != null) nameLabel.gameObject.SetActive(visible);
        if (statusLabel != null) statusLabel.gameObject.SetActive(visible);
    }

    public void SetEmpty()
    {
        StopChargeVisual();
        boundState = null;
        SetSlotVisualsActive(false);
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }
    }

    public void BindUnit(BattleUnitState state, GameDatabase db)
    {
        boundState = state;
        if (state == null)
        {
            SetEmpty();
            return;
        }

        SetSlotVisualsActive(true);
        currentMaxHp = Mathf.Max(1, state.maxHp);
        currentMaxRage = Mathf.Max(1, state.maxRage);
        currentMaxShield = Mathf.Max(0, state.shieldAmount);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = state.IsAlive ? 1f : 0.25f;
        }

        if (portraitImage != null)
        {
            Sprite art = state.portraitSprite != null ? state.portraitSprite : state.cardSprite;
            if (art != null) portraitImage.sprite = art;
            portraitImage.preserveAspect = true;
            portraitImage.color = state.IsAlive ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.7f);
            if (isUniSlotPrefab && art != null)
            {
                AlignCharacterToShadow(art, state.visualScale, state.sourceConfigId);
            }
        }

        if (nameLabel != null)
        {
            nameLabel.text = state.displayName;
            nameLabel.color = state.side == BattleSide.Player
                ? new Color(1f, 0.92f, 0.45f, 1f)
                : new Color(1f, 0.55f, 0.22f, 1f);
        }

        if (hpFill != null)
        {
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = 0;
            hpFill.color = state.side == BattleSide.Player
                ? new Color(0.18f, 0.88f, 0.35f, 1f)
                : new Color(0.92f, 0.25f, 0.22f, 1f);
        }

        if (rageFill != null)
        {
            rageFill.type = Image.Type.Filled;
            rageFill.fillMethod = Image.FillMethod.Horizontal;
            rageFill.fillOrigin = 0;
            rageFill.color = new Color(1f, 0.80f, 0.16f, 1f);
        }

        UpdateVitals(state.currentHp, state.shieldAmount, state.currentRage, string.Empty);
    }

    // Normalized foot-center offset from tight-rect center (dxRight, mistBottomFraction)
    // measured from sprite alpha cores so every hero & monster stands centered inside ShadowImage.
    private static readonly System.Collections.Generic.Dictionary<string, Vector2> FootAlignmentById =
        new System.Collections.Generic.Dictionary<string, Vector2>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "monster_chuotquy", new Vector2(+0.043f, 0.082f) },
            { "monster_lanyeu", new Vector2(+0.016f, 0.038f) },
            { "monster_quytuong", new Vector2(+0.019f, 0.015f) },
            { "monster_yeuco", new Vector2(-0.108f, 0.010f) },
            { "hero_bachmuc", new Vector2(+0.087f, 0.010f) },
            { "hero_conhau", new Vector2(-0.050f, 0.010f) },
            { "hero_hoyeu", new Vector2(-0.152f, 0.010f) },
            { "hero_macay", new Vector2(-0.154f, 0.010f) },
            { "hero_mamecon", new Vector2(-0.093f, 0.010f) },
            { "hero_quancu", new Vector2(-0.040f, 0.010f) },
            { "hero_quanma", new Vector2(-0.029f, 0.010f) },
            { "hero_quydaxoa", new Vector2(+0.080f, 0.010f) },
            { "hero_quytannuong", new Vector2(-0.048f, 0.010f) },
            { "hero_ruayeu", new Vector2(-0.036f, 0.010f) },
            { "hero_thantrung", new Vector2(+0.279f, 0.010f) },
            { "hero_yeuho", new Vector2(-0.045f, 0.120f) },
            { "hero_yeuke", new Vector2(+0.206f, 0.010f) }
        };

    private void AlignCharacterToShadow(Sprite sprite, float visualScale, string sourceConfigId)
    {
        if (motionTarget == null || sprite == null) return;

        float mult = Mathf.Clamp(visualScale <= 0f ? 1f : visualScale, 0.75f, 1.8f);
        float fullW = Mathf.Max(1f, sprite.rect.width);
        float fullH = Mathf.Max(1f, sprite.rect.height);
        float tightW = Mathf.Max(1f, sprite.textureRect.width);
        float tightH = Mathf.Max(1f, sprite.textureRect.height);
        float offsetX = sprite.textureRectOffset.x;
        float offsetY = sprite.textureRectOffset.y;

        // Fit tight artwork cleanly above the shadow and below HP/Rage bars
        float maxVisualW = 245f * mult;
        float maxVisualH = 240f * mult;
        float scale = Mathf.Min(maxVisualW / tightW, maxVisualH / tightH);

        float renderW = fullW * scale;
        float renderH = fullH * scale;
        float actualVisualW = tightW * scale;
        float actualVisualH = tightH * scale;

        motionTarget.anchorMin = new Vector2(0.5f, 0.5f);
        motionTarget.anchorMax = new Vector2(0.5f, 0.5f);
        motionTarget.pivot = new Vector2(0.5f, 0.5f);
        motionTarget.sizeDelta = new Vector2(renderW, renderH);

        float shadowCoreX = shadowRect != null ? shadowRect.anchoredPosition.x : 0f;
        float shadowCoreY = shadowRect != null ? shadowRect.anchoredPosition.y : -114f;

        if (shadowRect != null)
        {
            float sx = 1f + Mathf.Max(0f, mult - 1f) * 0.55f;
            float sy = 1f + Mathf.Max(0f, mult - 1f) * 0.40f;
            shadowRect.localScale = new Vector3(baseShadowScale.x * sx, baseShadowScale.y * sy, baseShadowScale.z);
            // shadowimage.png dark ink disc sits ~2.7% left of texture geometric center
            shadowCoreX -= shadowRect.rect.width * baseShadowScale.x * sx * 0.027f;
        }

        Vector2 footOffset = Vector2.zero;
        if (!string.IsNullOrEmpty(sourceConfigId))
        {
            FootAlignmentById.TryGetValue(sourceConfigId, out footOffset);
        }

        // Anchor unit feet at the center of the elliptical floor shadow disc
        float shadowFootY = shadowCoreY - 12f - footOffset.y * actualVisualH;

        float opaqueCenterX = (-fullW * 0.5f + offsetX + tightW * 0.5f) * scale;
        float opaqueBottomY = (-fullH * 0.5f + offsetY) * scale;
        float footCenterX = opaqueCenterX + footOffset.x * actualVisualW;

        baseMotionAnchoredPos = new Vector2(shadowCoreX - footCenterX, shadowFootY - opaqueBottomY);
        motionTarget.anchoredPosition = baseMotionAnchoredPos;

        float topY = shadowFootY + actualVisualH;
        float extraY = Mathf.Clamp(topY - 122f, 0f, 52f);
        if (rageBarRect != null) rageBarRect.anchoredPosition = new Vector2(shadowCoreX, baseRageBarY + extraY);
        if (hpBarRect != null) hpBarRect.anchoredPosition = new Vector2(shadowCoreX, baseHpBarY + extraY);
        if (nameRect != null) nameRect.anchoredPosition = new Vector2(shadowCoreX, baseNameY + extraY);
        if (statusRect != null) statusRect.anchoredPosition = new Vector2(shadowCoreX, baseStatusY + extraY);
    }

    public void UpdateVitals(int hp, int shield, int rage, string statusText = null)
    {
        float hpRatio = Mathf.Clamp01((float)hp / currentMaxHp);
        float shownHpFrac = hpRatio;

        if (shield > 0)
        {
            if (shield > currentMaxShield) currentMaxShield = shield;
            float rawShieldRatio = (float)shield / currentMaxHp;
            // Ensure even high-HP Boss shields (~1-3% of maxHp) remain unmistakably readable and scale down as absorbed
            float minReadableSpan = 0.22f * Mathf.Clamp01((float)shield / Mathf.Max(1, currentMaxShield));
            float visualShieldRatio = Mathf.Clamp(Mathf.Max(rawShieldRatio, minReadableSpan), 0.03f, 1f);
            float denom = Mathf.Max(1f, hpRatio + visualShieldRatio);
            shownHpFrac = hpRatio / denom;
            float shownEndFrac = Mathf.Clamp01((hpRatio + visualShieldRatio) / denom);

            if (shieldBarRect != null)
            {
                shieldBarRect.anchorMin = new Vector2(shownHpFrac, 0f);
                shieldBarRect.anchorMax = new Vector2(shownEndFrac, 1f);
                shieldBarRect.offsetMin = Vector2.zero;
                shieldBarRect.offsetMax = Vector2.zero;
                shieldBarRect.gameObject.SetActive(true);
            }
        }
        else
        {
            currentMaxShield = 0;
            if (shieldBarRect != null)
            {
                shieldBarRect.gameObject.SetActive(false);
            }
        }

        if (hpFill != null)
        {
            hpFill.fillAmount = ComputeBarFillAmount(hpFill, shownHpFrac);
        }
        if (rageFill != null)
        {
            float baseRageRatio = Mathf.Clamp01((float)rage / currentMaxRage);
            rageFill.fillAmount = ComputeBarFillAmount(rageFill, baseRageRatio);
        }

        UpdateRageOverflowVisual(rage);
        if (statusLabel != null && statusText != null)
        {
            statusLabel.text = shield > 0 && string.IsNullOrEmpty(statusText) ? $"KHIÊN {shield}" : statusText;
        }

        bool alive = hp > 0;
        if (canvasGroup != null)
        {
            canvasGroup.alpha = alive ? 1f : 0.25f;
        }
        if (portraitImage != null)
        {
            portraitImage.color = alive ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.7f);
        }
    }

    private float ComputeBarFillAmount(Image fillImg, float ratio)
    {
        if (ratio <= 0f || fillImg == null) return 0f;

        Sprite sp = fillImg.sprite;
        if (!isUniSlotPrefab || sp == null)
        {
            return Mathf.Clamp01(ratio);
        }

        // Image.Type.Filled interpolates across sp.textureRect (tight mesh bounds),
        // while the opaque bar inside ragebar.png spans [0.1514 .. 0.8486] of sp.rect.width.
        float rectW = Mathf.Max(1f, sp.rect.width);
        float texMinX = sp.textureRectOffset.x;
        float texW = Mathf.Max(1f, sp.textureRect.width);
        float startFill = Mathf.Clamp01((0.1514f * rectW - texMinX) / texW);
        float endFill = Mathf.Clamp01((0.8486f * rectW - texMinX) / texW);
        if (endFill >= 0.99f) endFill = 1f;

        return Mathf.Lerp(startFill, endFill, Mathf.Clamp01(ratio));
    }

    private void UpdateRageOverflowVisual(int rage)
    {
        int stacks = currentMaxRage > 0 ? Mathf.Max(0, rage) / currentMaxRage : 0;
        bool isOverflowing = rage > currentMaxRage;

        if (rageOverflowRect != null)
        {
            if (isOverflowing)
            {
                int rem = rage % currentMaxRage;
                float overFrac = rem > 0 ? Mathf.Clamp01((float)rem / currentMaxRage) : 1f;
                rageOverflowRect.anchorMin = Vector2.zero;
                rageOverflowRect.anchorMax = new Vector2(overFrac, 1f);
                rageOverflowRect.offsetMin = Vector2.zero;
                rageOverflowRect.offsetMax = Vector2.zero;
                if (rageOverflowFill != null)
                {
                    rageOverflowFill.color = stacks >= 3
                        ? new Color(0.38f, 0.90f, 1.0f, 0.98f)
                        : (stacks == 2 ? new Color(1.0f, 0.25f, 0.52f, 0.96f) : new Color(1.0f, 0.44f, 0.08f, 0.96f));
                }
                rageOverflowRect.gameObject.SetActive(true);
            }
            else
            {
                rageOverflowRect.gameObject.SetActive(false);
            }
        }

        if (rageStackLabel != null)
        {
            if (stacks >= 2)
            {
                rageStackLabel.text = $"x{stacks}";
                rageStackLabel.color = stacks >= 3
                    ? new Color(0.45f, 0.94f, 1f, 1f)
                    : new Color(1f, 0.86f, 0.24f, 1f);
                rageStackLabel.gameObject.SetActive(true);
            }
            else
            {
                rageStackLabel.gameObject.SetActive(false);
            }
        }
    }

    public void PlayAttackMotion(bool moveUp, float distance = 34f, float halfDuration = 0.11f)
    {
        if (motionTarget == null) return;
        StopChargeVisual();
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        motionRoutine = StartCoroutine(AnimateLunge(moveUp ? distance : -distance, halfDuration));
    }

    public void PlayRageChargeMotion(float duration, bool isPlayer, Sprite glowSprite)
    {
        if (motionTarget == null) return;
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        if (chargeRoutine != null) StopCoroutine(chargeRoutine);
        chargeRoutine = StartCoroutine(AnimateRageCharge(duration, isPlayer, glowSprite));
    }

    public void StopChargeVisual()
    {
        if (chargeRoutine != null)
        {
            StopCoroutine(chargeRoutine);
            chargeRoutine = null;
        }
        if (motionTarget != null)
        {
            motionTarget.localScale = Vector3.one;
            motionTarget.anchoredPosition = baseMotionAnchoredPos;
        }
        if (chargeGlowImage != null)
        {
            chargeGlowImage.gameObject.SetActive(false);
        }
    }

    public void PlayHitMotion()
    {
        if (motionTarget == null) return;
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        motionRoutine = StartCoroutine(AnimateShake());
    }

    private IEnumerator AnimateRageCharge(float duration, bool isPlayer, Sprite glowSprite)
    {
        EnsureChargeGlow(glowSprite);
        if (chargeGlowImage != null)
        {
            chargeGlowImage.gameObject.SetActive(true);
            int targetIdx = motionTarget != null ? motionTarget.GetSiblingIndex() : 0;
            chargeGlowImage.transform.SetSiblingIndex(Mathf.Max(0, targetIdx));
        }

        Color glowColor = isPlayer
            ? new Color(1f, 0.80f, 0.25f, 1f)
            : new Color(0.95f, 0.28f, 0.42f, 1f);

        Vector2 origPos = baseMotionAnchoredPos;
        float crouchOffsetY = isPlayer ? -14f : 14f;
        float elapsed = 0f;
        float total = Mathf.Max(0.2f, duration);

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / total);
            float ease = Mathf.SmoothStep(0f, 1f, p);

            // Subtle crouch + swelling power + increasing vibration toward release
            float vib = Mathf.Sin(elapsed * 42f) * (2.5f + 6.5f * ease);
            motionTarget.anchoredPosition = origPos + new Vector2(vib, crouchOffsetY * ease);
            motionTarget.localScale = Vector3.one * (1f + 0.14f * ease);

            if (chargeGlowImage != null)
            {
                Color c = glowColor;
                c.a = Mathf.Lerp(0.32f, 0.96f, ease);
                chargeGlowImage.color = c;
                float gScale = Mathf.Lerp(0.75f, 1.65f, ease);
                chargeGlowImage.rectTransform.localScale = Vector3.one * gScale;
            }

            yield return null;
        }

        chargeRoutine = null;
    }

    private void EnsureChargeGlow(Sprite glowSprite)
    {
        if (chargeGlowImage != null || motionTarget == null) return;
        var parent = motionTarget.parent;
        if (parent == null) return;

        var glowGo = new GameObject("ChargeGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = glowGo.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = shadowRect != null ? shadowRect.anchoredPosition + new Vector2(0f, 82f) : new Vector2(0f, 20f);
        rt.sizeDelta = new Vector2(270f, 270f);

        chargeGlowImage = glowGo.GetComponent<Image>();
        chargeGlowImage.sprite = glowSprite;
        chargeGlowImage.raycastTarget = false;
        chargeGlowImage.gameObject.SetActive(false);
    }

    private IEnumerator AnimateLunge(float offsetY, float halfDuration)
    {
        Vector2 orig = baseMotionAnchoredPos;
        Vector2 target = orig + new Vector2(0f, offsetY);
        float half = Mathf.Max(0.05f, halfDuration);
        float t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            motionTarget.anchoredPosition = Vector2.Lerp(orig, target, t / half);
            yield return null;
        }
        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            motionTarget.anchoredPosition = Vector2.Lerp(target, orig, t / half);
            yield return null;
        }
        motionTarget.anchoredPosition = orig;
    }

    private IEnumerator AnimateShake()
    {
        Vector2 orig = baseMotionAnchoredPos;
        float dur = 0.18f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float x = Mathf.Sin(t * 70f) * 10f * (1f - t / dur);
            motionTarget.anchoredPosition = orig + new Vector2(x, 0f);
            yield return null;
        }
        motionTarget.anchoredPosition = orig;
    }
}
