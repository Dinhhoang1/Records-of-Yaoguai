using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent, self-bootstrapping level-up popup shown automatically whenever
/// PlayerDataManager.AddExp increases the player's level in any scene.
/// </summary>
public class PlayerLevelUpPopup : MonoBehaviour
{
    private const int OverlaySortingOrder = 500;
    private const float CombatRevealDelay = 0.38f;
    private const float DefaultRevealDelay = 0.04f;
    private const float DismissGuardSeconds = 0.25f;

    public static PlayerLevelUpPopup Instance { get; private set; }

    private GameObject canvasGo;
    private GameObject overlayRoot;
    private UnityEngine.CanvasGroup backdropGroup;
    private UnityEngine.RectTransform cardRect;
    private TMPro.TextMeshProUGUI levelTransitionText;
    private TMPro.TextMeshProUGUI staminaValueText;
    private TMPro.TextMeshProUGUI activityValueText;
    private TMPro.TextMeshProUGUI unlockTitleText;
    private TMPro.TextMeshProUGUI unlockValueText;
    private UnityEngine.UI.Image staminaRowBg;
    private UnityEngine.UI.Image unlockRowBg;
    private UnityEngine.UI.Button confirmButton;

    private Coroutine showRoutine;
    private bool isShowing;
    private float shownAtUnscaledTime;
    private bool hasPendingInfo;
    private PlayerDataManager.PlayerLevelUpInfo activeInfo;

    public bool IsShowing => isShowing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static PlayerLevelUpPopup EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        var go = new GameObject("PlayerLevelUpPopup");
        Instance = go.AddComponent<PlayerLevelUpPopup>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        PlayerDataManager.OnPlayerLeveledUp += HandlePlayerLeveledUp;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            PlayerDataManager.OnPlayerLeveledUp -= HandlePlayerLeveledUp;
            Instance = null;
        }
    }

    private void HandlePlayerLeveledUp(PlayerDataManager.PlayerLevelUpInfo info)
    {
        if (info.newLevel <= info.oldLevel)
        {
            return;
        }

        if (isShowing || hasPendingInfo)
        {
            activeInfo = new PlayerDataManager.PlayerLevelUpInfo
            {
                oldLevel = Mathf.Min(activeInfo.oldLevel, info.oldLevel),
                newLevel = Mathf.Max(activeInfo.newLevel, info.newLevel),
                staminaBefore = activeInfo.staminaBefore,
                staminaAfter = info.staminaAfter,
                activityBefore = activeInfo.activityBefore,
                activityAfter = info.activityAfter
            };

            if (isShowing)
            {
                BindDisplay(activeInfo);
                PlayLevelUpSfx();
            }
            return;
        }

        activeInfo = info;
        hasPendingInfo = true;

        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
        }

        float delay = SceneManager.GetActiveScene().name == "UICombat"
            ? CombatRevealDelay
            : DefaultRevealDelay;
        showRoutine = StartCoroutine(ShowAfterDelayRoutine(delay));
    }

    private IEnumerator ShowAfterDelayRoutine(float delay)
    {
        float waited = 0f;
        while (waited < delay)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        while (SceneTransitionManager.IsTransitioning)
        {
            yield return null;
        }

        hasPendingInfo = false;
        ShowNow(activeInfo);
        showRoutine = null;
    }

    public void ShowNow(PlayerDataManager.PlayerLevelUpInfo info)
    {
        EnsureOverlay();
        activeInfo = info;
        hasPendingInfo = false;
        isShowing = true;
        shownAtUnscaledTime = Time.unscaledTime;

        BindDisplay(info);
        overlayRoot.SetActive(true);
        PlayLevelUpSfx();

        StopCoroutine(nameof(AnimateOpenRoutine));
        StartCoroutine(nameof(AnimateOpenRoutine));
    }

    public void Hide(bool playClickSfx = true)
    {
        if (!isShowing)
        {
            return;
        }

        if (playClickSfx)
        {
            var db = GameDatabase.Instance;
            if (db != null && db.uiClickSfx != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(db.uiClickSfx);
            }
        }

        StopCoroutine(nameof(AnimateOpenRoutine));
        isShowing = false;
        hasPendingInfo = false;
        if (overlayRoot != null)
        {
            overlayRoot.SetActive(false);
        }
    }

    private void OnBackdropClicked()
    {
        if (Time.unscaledTime - shownAtUnscaledTime < DismissGuardSeconds)
        {
            return;
        }
        Hide();
    }

    private void OnConfirmClicked()
    {
        if (Time.unscaledTime - shownAtUnscaledTime < DismissGuardSeconds)
        {
            return;
        }
        Hide();
    }

    private static void PlayLevelUpSfx()
    {
        var db = GameDatabase.Instance;
        if (db != null && db.levelUpSfx != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(db.levelUpSfx, 0.92f);
        }
    }

    private void BindDisplay(PlayerDataManager.PlayerLevelUpInfo info)
    {
        if (levelTransitionText != null)
        {
            levelTransitionText.text = $"Cấp {info.oldLevel}   <color=#FFD966>→</color>   <color=#FFE680>Cấp {info.newLevel}</color>";
        }

        int staminaGain = Mathf.Max(0, info.staminaAfter - info.staminaBefore);
        if (staminaValueText != null)
        {
            staminaValueText.text = staminaGain > 0
                ? $"Hồi đầy: {info.staminaBefore} → {info.staminaAfter}, tăng {staminaGain}"
                : $"Đang đầy: {info.staminaAfter}";
        }

        int activityGain = Mathf.Max(0, info.activityAfter - info.activityBefore);
        if (activityValueText != null)
        {
            activityValueText.text = activityGain > 0
                ? $"Hồi đầy: {info.activityBefore} → {info.activityAfter}, tăng {activityGain}"
                : $"Đang đầy: {info.activityAfter}";
        }

        if (staminaRowBg != null)
        {
            staminaRowBg.color = staminaGain > 0
                ? new Color(0.14f, 0.22f, 0.19f, 0.92f)
                : new Color(0.12f, 0.13f, 0.18f, 0.88f);
        }

        BuildFormationUnlockText(info.oldLevel, info.newLevel, out string unlockTitle, out string unlockDetail, out bool unlockedNow);
        if (unlockTitleText != null)
        {
            unlockTitleText.text = unlockTitle;
            unlockTitleText.color = unlockedNow
                ? new Color(1f, 0.88f, 0.36f, 1f)
                : new Color(0.82f, 0.86f, 0.94f, 1f);
        }
        if (unlockValueText != null)
        {
            unlockValueText.text = unlockDetail;
            unlockValueText.color = unlockedNow
                ? new Color(1f, 0.96f, 0.78f, 1f)
                : new Color(0.70f, 0.74f, 0.82f, 1f);
        }
        if (unlockRowBg != null)
        {
            unlockRowBg.color = unlockedNow
                ? new Color(0.26f, 0.18f, 0.09f, 0.95f)
                : new Color(0.12f, 0.13f, 0.18f, 0.88f);
        }
    }

    private static void BuildFormationUnlockText(int oldLevel, int newLevel, out string title, out string detail, out bool unlockedNow)
    {
        var unlockedSlots = new List<int>();
        int nextMilestone = -1;
        int nextSlotNumber = -1;

        for (int i = 0; i < PlayerData.FormationSlotUnlockLevels.Length; i++)
        {
            int reqLv = PlayerData.FormationSlotUnlockLevels[i];
            if (oldLevel < reqLv && newLevel >= reqLv)
            {
                unlockedSlots.Add(i + 1);
            }
            else if (newLevel < reqLv && nextMilestone < 0)
            {
                nextMilestone = reqLv;
                nextSlotNumber = i + 1;
            }
        }

        if (unlockedSlots.Count > 0)
        {
            unlockedNow = true;
            title = "MỞ KHÓA ĐỘI HÌNH MỚI!";
            if (unlockedSlots.Count == 1)
            {
                detail = $"Đã mở Ô Đội Hình thứ {unlockedSlots[0]}";
            }
            else
            {
                var sb = new StringBuilder("Đã mở Ô Đội Hình số ");
                for (int i = 0; i < unlockedSlots.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(unlockedSlots[i]);
                }
                detail = sb.ToString();
            }
            return;
        }

        unlockedNow = false;
        title = "Trận Hình Ra Trận";
        detail = nextMilestone > 0
            ? $"Ô thứ {nextSlotNumber} sẽ mở khóa ở Cấp {nextMilestone}"
            : "Đã mở toàn bộ 6 Ô Đội Hình";
    }

    private IEnumerator AnimateOpenRoutine()
    {
        if (backdropGroup != null) backdropGroup.alpha = 0f;
        if (cardRect != null) cardRect.localScale = Vector3.one * 0.72f;

        float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            if (backdropGroup != null)
            {
                backdropGroup.alpha = Mathf.Clamp01(p * 1.4f);
            }

            if (cardRect != null)
            {
                // Subtle overshoot spring curve (0.72 -> 1.05 -> 1.00)
                float s = p < 0.72f
                    ? Mathf.Lerp(0.72f, 1.05f, Mathf.SmoothStep(0f, 1f, p / 0.72f))
                    : Mathf.Lerp(1.05f, 1.00f, Mathf.SmoothStep(0f, 1f, (p - 0.72f) / 0.28f));
                cardRect.localScale = Vector3.one * s;
            }
            yield return null;
        }

        if (backdropGroup != null) backdropGroup.alpha = 1f;
        if (cardRect != null) cardRect.localScale = Vector3.one;
    }

    private void EnsureOverlay()
    {
        if (overlayRoot != null)
        {
            return;
        }

        var db = GameDatabase.Instance;
        TMPro.TMP_FontAsset font = ResolveNormalUiFont();

        canvasGo = new GameObject(
            "LevelUpCanvas",
            typeof(UnityEngine.RectTransform),
            typeof(UnityEngine.Canvas),
            typeof(UnityEngine.UI.CanvasScaler),
            typeof(UnityEngine.UI.GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<UnityEngine.Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = OverlaySortingOrder;

        var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        canvasGo.AddComponent<ResponsiveCanvasScaler>();

        overlayRoot = new GameObject(
            "LevelUpOverlay",
            typeof(UnityEngine.RectTransform),
            typeof(UnityEngine.CanvasRenderer),
            typeof(UnityEngine.UI.Image),
            typeof(UnityEngine.UI.Button),
            typeof(UnityEngine.CanvasGroup));
        var overlayRt = overlayRoot.GetComponent<UnityEngine.RectTransform>();
        overlayRt.SetParent(canvasGo.transform, false);
        StretchFull(overlayRt);

        var backdropImg = overlayRoot.GetComponent<UnityEngine.UI.Image>();
        backdropImg.color = new Color(0.02f, 0.02f, 0.04f, 0.82f);

        backdropGroup = overlayRoot.GetComponent<UnityEngine.CanvasGroup>();
        var backdropBtn = overlayRoot.GetComponent<UnityEngine.UI.Button>();
        backdropBtn.transition = UnityEngine.UI.Selectable.Transition.None;
        backdropBtn.onClick.AddListener(OnBackdropClicked);

        var safeContainerGo = new GameObject("SafeAreaContainer", typeof(UnityEngine.RectTransform));
        var safeContainerRt = safeContainerGo.GetComponent<UnityEngine.RectTransform>();
        safeContainerRt.SetParent(overlayRt, false);
        StretchFull(safeContainerRt);
        safeContainerGo.AddComponent<SafeAreaFitter>();

        // Outer transparent container sized so OrnateFrame encloses the inner panel cleanly
        var cardGo = new GameObject(
            "LevelUpCard",
            typeof(UnityEngine.RectTransform));
        cardRect = cardGo.GetComponent<UnityEngine.RectTransform>();
        cardRect.SetParent(safeContainerRt, false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, 16f);
        cardRect.sizeDelta = new Vector2(840f, 750f);

        // Panel background fitted exactly inside vien@2x inner border (no corner bleed)
        var panelBg = CreateImageElement(
            cardRect,
            "CardPanelBg",
            new Vector2(0.082f, 0.048f),
            new Vector2(0.918f, 0.952f),
            Vector2.zero,
            Vector2.zero,
            null,
            new Color(0.07f, 0.14f, 0.22f, 0.96f));
        var panelBlockerBtn = panelBg.gameObject.AddComponent<UnityEngine.UI.Button>();
        panelBlockerBtn.transition = UnityEngine.UI.Selectable.Transition.None;

        // Soft inner crimson-teal rim tint inside panel (full height, no harsh seam)
        var innerAccent = CreateImageElement(
            panelBg.rectTransform,
            "PanelInnerTint",
            Vector2.zero,
            Vector2.one,
            new Vector2(6f, 6f),
            new Vector2(-6f, -6f),
            null,
            new Color(0.14f, 0.08f, 0.16f, 0.28f));
        innerAccent.raycastTarget = false;

        // Ornate outer border frame (vien@2x) aligned flush around PanelBg
        if (db != null && db.levelUpFrameSprite != null)
        {
            var frameImg = CreateImageElement(
                cardRect,
                "OrnateFrame",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                db.levelUpFrameSprite,
                Color.white);
            frameImg.raycastTarget = false;
        }

        var titleText = CreateText(
            cardRect,
            "TitleText",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -96f),
            new Vector2(600f, 76f),
            "THĂNG CẤP",
            54f,
            TMPro.FontStyles.Bold,
            new Color(1f, 0.88f, 0.42f, 1f),
            font);
        titleText.outlineWidth = 0.26f;
        titleText.outlineColor = new Color(0.08f, 0.05f, 0.10f, 1f);

        levelTransitionText = CreateText(
            cardRect,
            "LevelTransition",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -164f),
            new Vector2(620f, 56f),
            "Cấp 1  →  Cấp 2",
            38f,
            TMPro.FontStyles.Bold,
            Color.white,
            font);
        levelTransitionText.outlineWidth = 0.24f;

        // Info cards fitted comfortably inside panelBg width (~702px)
        staminaRowBg = CreateBenefitRow(
            cardRect,
            "StaminaRow",
            -258f,
            db != null ? db.levelUpStaminaSprite : null,
            new Color(0.11f, 0.24f, 0.22f, 0.92f),
            "Thể Lực Hồi Phục",
            new Color(0.52f, 0.96f, 0.68f, 1f),
            font,
            out staminaValueText);

        CreateBenefitRow(
            cardRect,
            "ActivityRow",
            -358f,
            db != null ? db.goldIconSprite : null,
            new Color(0.11f, 0.19f, 0.30f, 0.92f),
            "Hoạt Lực Hồi Phục",
            new Color(0.54f, 0.85f, 1f, 1f),
            font,
            out activityValueText);

        unlockRowBg = CreateBenefitRow(
            cardRect,
            "FormationUnlockRow",
            -458f,
            db != null ? db.levelUpFormationSprite : null,
            new Color(0.28f, 0.17f, 0.11f, 0.94f),
            "Trận Hình Ra Trận",
            new Color(1f, 0.88f, 0.36f, 1f),
            font,
            out unlockValueText,
            out unlockTitleText);

        // Confirm button
        var btnGo = new GameObject(
            "ConfirmButton",
            typeof(UnityEngine.RectTransform),
            typeof(UnityEngine.CanvasRenderer),
            typeof(UnityEngine.UI.Image),
            typeof(UnityEngine.UI.Button));
        var btnRt = btnGo.GetComponent<UnityEngine.RectTransform>();
        btnRt.SetParent(cardRect, false);
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 130f);
        btnRt.sizeDelta = new Vector2(320f, 78f);

        var btnImg = btnGo.GetComponent<UnityEngine.UI.Image>();
        btnImg.color = new Color(0.74f, 0.19f, 0.15f, 1f);

        var btnBorder = CreateImageElement(
            btnRt,
            "BtnGoldAccent",
            Vector2.zero,
            Vector2.one,
            new Vector2(3f, 3f),
            new Vector2(-3f, -3f),
            null,
            new Color(0.95f, 0.72f, 0.22f, 0.24f));
        btnBorder.raycastTarget = false;

        confirmButton = btnGo.GetComponent<UnityEngine.UI.Button>();
        confirmButton.onClick.AddListener(OnConfirmClicked);

        var btnLabel = CreateText(
            btnRt,
            "ConfirmLabel",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(280f, 56f),
            "Xác Nhận",
            32f,
            TMPro.FontStyles.Bold,
            new Color(1f, 0.94f, 0.76f, 1f),
            font);
        btnLabel.outlineWidth = 0.22f;

        var hintText = CreateText(
            cardRect,
            "TapHint",
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 72f),
            new Vector2(560f, 32f),
            "Chạm ra ngoài hoặc bấm Xác Nhận để đóng",
            20f,
            TMPro.FontStyles.Normal,
            new Color(0.76f, 0.80f, 0.88f, 0.85f),
            font);
        hintText.outlineWidth = 0.12f;

        overlayRoot.SetActive(false);
    }

    private UnityEngine.UI.Image CreateBenefitRow(
        UnityEngine.RectTransform parent,
        string name,
        float anchoredY,
        Sprite iconSprite,
        Color bgColor,
        string title,
        Color titleColor,
        TMPro.TMP_FontAsset font,
        out TMPro.TextMeshProUGUI valueText)
    {
        return CreateBenefitRow(parent, name, anchoredY, iconSprite, bgColor, title, titleColor, font, out valueText, out _);
    }

    private UnityEngine.UI.Image CreateBenefitRow(
        UnityEngine.RectTransform parent,
        string name,
        float anchoredY,
        Sprite iconSprite,
        Color bgColor,
        string title,
        Color titleColor,
        TMPro.TMP_FontAsset font,
        out TMPro.TextMeshProUGUI valueText,
        out TMPro.TextMeshProUGUI titleTmp)
    {
        var rowImg = CreateImageElement(
            parent,
            name,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, anchoredY),
            new Vector2(636f, 88f),
            null,
            bgColor);
        rowImg.raycastTarget = false;

        if (iconSprite != null)
        {
            var iconImg = CreateImageElement(
                rowImg.rectTransform,
                "Icon",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(46f, 0f),
                new Vector2(58f, 58f),
                iconSprite,
                Color.white);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }
        else
        {
            var badgeImg = CreateImageElement(
                rowImg.rectTransform,
                "IconFallback",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(46f, 0f),
                new Vector2(46f, 46f),
                null,
                new Color(titleColor.r, titleColor.g, titleColor.b, 0.35f));
            badgeImg.raycastTarget = false;
        }

        titleTmp = CreateText(
            rowImg.rectTransform,
            "RowTitle",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(42f, -24f),
            new Vector2(-115f, 36f),
            title,
            24f,
            TMPro.FontStyles.Bold,
            titleColor,
            font,
            TMPro.TextAlignmentOptions.MidlineLeft);
        titleTmp.outlineWidth = 0.18f;

        valueText = CreateText(
            rowImg.rectTransform,
            "RowValue",
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(42f, 24f),
            new Vector2(-115f, 34f),
            string.Empty,
            22f,
            TMPro.FontStyles.Normal,
            new Color(0.95f, 0.95f, 0.98f, 1f),
            font,
            TMPro.TextAlignmentOptions.MidlineLeft);
        valueText.enableAutoSizing = true;
        valueText.fontSizeMin = 17f;
        valueText.fontSizeMax = 22f;
        valueText.outlineWidth = 0.16f;

        return rowImg;
    }

    private static TMPro.TMP_FontAsset ResolveNormalUiFont()
    {
        if (TMPro.TMP_Settings.defaultFontAsset != null)
        {
            return TMPro.TMP_Settings.defaultFontAsset;
        }

        var loaded = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (loaded != null)
        {
            return loaded;
        }

        return null;
    }

    private static void StretchFull(UnityEngine.RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static UnityEngine.UI.Image CreateImageElement(
        UnityEngine.RectTransform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 posOrOffsetMin,
        Vector2 sizeOrOffsetMax,
        Sprite sprite,
        Color color)
    {
        var go = new GameObject(name, typeof(UnityEngine.RectTransform), typeof(UnityEngine.CanvasRenderer), typeof(UnityEngine.UI.Image));
        var rt = go.GetComponent<UnityEngine.RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        if (anchorMin == anchorMax)
        {
            rt.anchoredPosition = posOrOffsetMin;
            rt.sizeDelta = sizeOrOffsetMax;
        }
        else
        {
            rt.offsetMin = posOrOffsetMin;
            rt.offsetMax = sizeOrOffsetMax;
        }

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    private static TMPro.TextMeshProUGUI CreateText(
        UnityEngine.RectTransform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta,
        string text,
        float fontSize,
        TMPro.FontStyles style,
        Color color,
        TMPro.TMP_FontAsset font,
        TMPro.TextAlignmentOptions alignment = TMPro.TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(UnityEngine.RectTransform), typeof(TMPro.TextMeshProUGUI));
        var rt = go.GetComponent<UnityEngine.RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;

        var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        return tmp;
    }
}
