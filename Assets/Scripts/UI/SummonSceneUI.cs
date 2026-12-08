using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls data-driven summon interactions on sumscreen:
/// Bắt Yêu x1 / x10 pulls via PlayerDataManager & SummonPoolSO, ticket counter display,
/// result card rendering inside SummonResultPopup/ResultGrid, and skip toggles.
/// </summary>
public class SummonSceneUI : MonoBehaviour
{
    private const string SkipReminderPrefKey = "SUMMON_SKIP_REMINDER";
    private const string SkipAnimPrefKey = "SUMMON_SKIP_ANIM";
    // Synced to sumcard.WAV envelope: swirl build-up (0.25..3.70s), climax reveal boom (3.80s), sparkle tail (3.85..6.10s)
    private const float ChargePhaseDuration = 3.74f;
    private const float SkipDropOffsetSeconds = 3.68f;

    [Header("Summon Buttons & Counters")]
    [SerializeField] private Button summonOneButton;
    [SerializeField] private Button summonTenButton;
    [SerializeField] private TextMeshProUGUI x1TicketText;
    [SerializeField] private TextMeshProUGUI x10TicketText;

    [Header("Options")]
    [SerializeField] private Toggle skipReminderToggle;
    [SerializeField] private Toggle skipAnimToggle;

    [Header("Result Popup")]
    [SerializeField] private GameObject summonResultPopup;
    [SerializeField] private RectTransform popupBoxTransform;
    [SerializeField] private Button closePopupButton;
    [SerializeField] private TextMeshProUGUI popupTitleText;
    [SerializeField] private TextMeshProUGUI exitHintText;
    [SerializeField] private Transform resultGrid;

    [Header("Audio & FX")]
    [SerializeField] private AudioClip summonSound;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private SummonVortexAnimator vortexAnimator;

    private Coroutine animRoutine;
    private Coroutine summonSequenceRoutine;
    private Transform safeAreaRoot;
    private SummonAudioController summonAudio;
    private GameObject summonFxOverlay;
    private Image summonDimImage;
    private Image summonFlashImage;
    private bool skipChargeRequested;
    private bool isSummoningSequence;
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshTicketCounters;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshTicketCounters;
        StopSummonAudioAndSequence();
    }

    private void Start()
    {
        ResolveReferences();

        if (summonResultPopup != null)
        {
            summonResultPopup.SetActive(false);
        }

        if (summonOneButton != null)
        {
            summonOneButton.onClick.RemoveAllListeners();
            summonOneButton.onClick.AddListener(() => PerformSummon(1));
        }

        if (summonTenButton != null)
        {
            summonTenButton.onClick.RemoveAllListeners();
            summonTenButton.onClick.AddListener(() => PerformSummon(10));
        }

        if (closePopupButton != null)
        {
            closePopupButton.onClick.RemoveAllListeners();
            closePopupButton.onClick.AddListener(CloseSummonResult);
        }

        SetupToggle(skipReminderToggle, SkipReminderPrefKey, true);
        SetupToggle(skipAnimToggle, SkipAnimPrefKey, false);
        RefreshTicketCounters();
    }

    private void ResolveReferences()
    {
        Transform safeArea = null;
        var roots = gameObject.scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            var cand = roots[i].transform.Find("SafeArea");
            if (cand != null)
            {
                safeArea = cand;
                break;
            }
        }

        if (safeArea == null) return;
        safeAreaRoot = safeArea;

        if (summonOneButton == null) summonOneButton = safeArea.Find("SumButton/sum1")?.GetComponent<Button>();
        if (summonTenButton == null) summonTenButton = safeArea.Find("SumButton/sumx10")?.GetComponent<Button>();
        if (x1TicketText == null) x1TicketText = safeArea.Find("Icon sum/x1/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        if (x10TicketText == null) x10TicketText = safeArea.Find("Icon sum/x10/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        if (skipReminderToggle == null) skipReminderToggle = safeArea.Find("Toggle")?.GetComponent<Toggle>();
        if (skipAnimToggle == null) skipAnimToggle = safeArea.Find("Toggle (1)")?.GetComponent<Toggle>();

        if (vortexAnimator == null)
        {
            Transform charsum = safeArea.Find("charsum");
            if (charsum != null)
            {
                vortexAnimator = charsum.GetComponent<SummonVortexAnimator>() ?? charsum.gameObject.AddComponent<SummonVortexAnimator>();
            }
        }

        if (summonResultPopup == null) summonResultPopup = safeArea.Find("SummonResultPopup")?.gameObject;
        if (summonResultPopup != null)
        {
            Transform popTf = summonResultPopup.transform;
            if (closePopupButton == null) closePopupButton = popTf.GetComponent<Button>();
            if (popupBoxTransform == null) popupBoxTransform = (popTf.Find("Image") ?? popTf) as RectTransform;
            if (popupTitleText == null) popupTitleText = popTf.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (exitHintText == null) exitHintText = popTf.Find("ExitHint")?.GetComponent<TextMeshProUGUI>();
            if (resultGrid == null) resultGrid = popTf.Find("ResultGrid");
        }
    }

    private void SetupToggle(Toggle toggle, string prefKey, bool defaultValue)
    {
        if (toggle == null) return;

        bool saved = PlayerPrefs.GetInt(prefKey, defaultValue ? 1 : 0) == 1;
        toggle.SetIsOnWithoutNotify(saved);
        toggle.onValueChanged.RemoveAllListeners();
        toggle.onValueChanged.AddListener(isOn =>
        {
            PlayClick();
            PlayerPrefs.SetInt(prefKey, isOn ? 1 : 0);
        });
    }

    public void RefreshTicketCounters()
    {
        ResolveReferences();
        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        string ticketId = db != null && db.summonPool != null && !string.IsNullOrEmpty(db.summonPool.ticketItemId)
            ? db.summonPool.ticketItemId
            : "item_summon_ticket";

        int tickets = pdm != null ? pdm.GetItemCount(ticketId) : 0;

        if (x1TicketText != null)
        {
            x1TicketText.richText = true;
            x1TicketText.textWrappingMode = TextWrappingModes.NoWrap;
            x1TicketText.text = tickets >= 1 ? "1/1" : "<color=#FF4444>0</color>/1";
        }

        if (x10TicketText != null)
        {
            x10TicketText.richText = true;
            x10TicketText.textWrappingMode = TextWrappingModes.NoWrap;
            x10TicketText.text = tickets >= 10 ? "10/10" : $"<color=#FF4444>{tickets}</color>/10";
        }
    }

    public void OpenSummonResult(int count)
    {
        PerformSummon(count);
    }

    public void PerformSummon(int count)
    {
        if (isSummoningSequence) return;
        ResolveReferences();
        if (summonResultPopup == null) return;

        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        if (pdm == null || db == null) return;

        bool allowGoldFallback = true;
        if (!pdm.SummonHeroes(count, allowGoldFallback, out var results, out bool spentGold, out long goldSpent, out string failReason))
        {
            PlayClick();
            ShowErrorPopup(failReason);
            RefreshTicketCounters();
            return;
        }

        RefreshTicketCounters();
        bool skipAnim = skipAnimToggle != null && skipAnimToggle.isOn;
        if (skipAnim)
        {
            EnsureSummonAudio().StopSummon();
            if (vortexAnimator != null) vortexAnimator.TriggerBurst(0.65f);
            RenderSummonResults(count, results, spentGold, goldSpent, db, pdm, animateReveal: false);
            return;
        }

        if (summonSequenceRoutine != null) StopCoroutine(summonSequenceRoutine);
        summonSequenceRoutine = StartCoroutine(PlaySummonChoreography(count, results, spentGold, goldSpent, db, pdm));
    }

    private IEnumerator PlaySummonChoreography(
        int count,
        List<PlayerDataManager.SummonPullOutcome> results,
        bool spentGold,
        long goldSpent,
        GameDatabase db,
        PlayerDataManager pdm)
    {
        isSummoningSequence = true;
        skipChargeRequested = false;
        SetSummonButtonsInteractable(false);
        EnsureSummonFxOverlay();

        PlaySummon(startAtDrop: false);
        if (vortexAnimator != null) vortexAnimator.TriggerCharge(ChargePhaseDuration);

        if (summonFxOverlay != null)
        {
            summonFxOverlay.SetActive(true);
            summonFxOverlay.transform.SetAsLastSibling();
        }

        float elapsed = 0f;
        bool skipped = false;
        while (elapsed < ChargePhaseDuration)
        {
            if (skipChargeRequested && elapsed >= 0.22f)
            {
                skipped = true;
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / ChargePhaseDuration);

            // Sync dimming with vortex swirl build-up and spike flash right into the 3.80s climax drop
            if (summonDimImage != null)
            {
                float dimA = Mathf.Lerp(0f, 0.56f, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, p / 0.85f)));
                summonDimImage.color = new Color(0.03f, 0.01f, 0.06f, dimA);
            }
            if (summonFlashImage != null)
            {
                float flashStart = 0.91f; // ~3.40s -> rises sharply into the 3.80s peak
                float flashA = p > flashStart
                    ? Mathf.Pow((p - flashStart) / (1f - flashStart), 1.6f) * 0.90f
                    : 0f;
                summonFlashImage.color = new Color(1f, 0.92f, 0.72f, flashA);
            }

            yield return null;
        }

        if (skipped)
        {
            PlaySummon(startAtDrop: true);
            if (vortexAnimator != null) vortexAnimator.TriggerBurst(0.65f);
        }

        if (summonDimImage != null) summonDimImage.color = new Color(0.03f, 0.01f, 0.06f, 0f);
        RenderSummonResults(count, results, spentGold, goldSpent, db, pdm, animateReveal: true);

        // Ensure flash overlay draws on top of popup for the 0.32s burst fade-out
        if (summonFxOverlay != null && summonFlashImage != null)
        {
            summonFxOverlay.transform.SetAsLastSibling();
            float fDur = 0.32f;
            float ft = 0f;
            while (ft < fDur)
            {
                ft += Time.unscaledDeltaTime;
                float fa = Mathf.Lerp(0.92f, 0f, Mathf.Clamp01(ft / fDur));
                summonFlashImage.color = new Color(1f, 0.93f, 0.76f, fa);
                yield return null;
            }
            summonFxOverlay.SetActive(false);
        }

        SetSummonButtonsInteractable(true);
        isSummoningSequence = false;
        summonSequenceRoutine = null;
    }

    private void SetSummonButtonsInteractable(bool interactable)
    {
        if (summonOneButton != null) summonOneButton.interactable = interactable;
        if (summonTenButton != null) summonTenButton.interactable = interactable;
    }

    private void EnsureSummonFxOverlay()
    {
        if (summonFxOverlay != null || safeAreaRoot == null) return;

        var overlayGo = new GameObject("SummonFXOverlay", typeof(RectTransform));
        var rt = overlayGo.GetComponent<RectTransform>();
        rt.SetParent(safeAreaRoot, false);
        rt.anchorMin = new Vector2(-0.2f, -0.2f);
        rt.anchorMax = new Vector2(1.2f, 1.2f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.SetParent(rt, false);
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        summonDimImage = dimGo.GetComponent<Image>();
        summonDimImage.color = new Color(0.03f, 0.01f, 0.06f, 0f);
        var skipBtn = dimGo.GetComponent<Button>();
        skipBtn.transition = Selectable.Transition.None;
        skipBtn.onClick.AddListener(() => skipChargeRequested = true);

        var flashGo = new GameObject("ClimaxFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var flashRt = flashGo.GetComponent<RectTransform>();
        flashRt.SetParent(rt, false);
        flashRt.anchorMin = Vector2.zero;
        flashRt.anchorMax = Vector2.one;
        flashRt.offsetMin = Vector2.zero;
        flashRt.offsetMax = Vector2.zero;
        summonFlashImage = flashGo.GetComponent<Image>();
        summonFlashImage.color = new Color(1f, 0.92f, 0.72f, 0f);
        summonFlashImage.raycastTarget = false;

        summonFxOverlay = overlayGo;
        summonFxOverlay.SetActive(false);
    }

    private void RenderSummonResults(
        int count,
        List<PlayerDataManager.SummonPullOutcome> results,
        bool spentGold,
        long goldSpent,
        GameDatabase db,
        PlayerDataManager pdm,
        bool animateReveal = false)
    {
        ClearSpawnedCards();

        if (popupBoxTransform != null && popupBoxTransform != summonResultPopup.transform)
        {
            popupBoxTransform.anchoredPosition = new Vector2(0f, 80f);
            popupBoxTransform.sizeDelta = new Vector2(1040f, 820f);
        }

        if (popupTitleText != null)
        {
            var titleRt = popupTitleText.rectTransform;
            titleRt.anchoredPosition = new Vector2(0f, 555f);
            string baseTitle = count > 1 ? "Chúc Mừng Nhận Được (x10)" : "Chúc Mừng Nhận Được (x1)";
            popupTitleText.text = spentGold ? $"{baseTitle} (-{PlayerData.FormatCompactNumber(goldSpent)} KNB)" : baseTitle;
        }

        int pityCap = db.summonPool != null ? Mathf.Max(1, db.summonPool.pityGuaranteeCount) : 30;
        int pityRemaining = Mathf.Max(1, pityCap - (pdm.Data != null ? pdm.Data.summonPityCount : 0));
        if (exitHintText != null)
        {
            exitHintText.rectTransform.anchoredPosition = new Vector2(0f, -545f);
            exitHintText.fontSize = 32f;
            exitHintText.text = $"Ấn bất kì để thoát  •  Bảo hiểm SSR: {pityRemaining}";
        }

        if (resultGrid != null)
        {
            var gridRt = resultGrid as RectTransform;
            if (gridRt != null)
            {
                gridRt.anchoredPosition = new Vector2(0f, 80f);
                gridRt.sizeDelta = new Vector2(970f, 700f);
            }

            var grid = resultGrid.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.childAlignment = TextAnchor.MiddleCenter;
                if (results.Count <= 1)
                {
                    grid.cellSize = new Vector2(332f, 540f);
                    grid.spacing = new Vector2(20f, 20f);
                    grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    grid.constraintCount = 1;
                }
                else
                {
                    grid.cellSize = new Vector2(180f, 294f);
                    grid.spacing = new Vector2(12f, 22f);
                    grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    grid.constraintCount = 5;
                }
            }

            TMP_FontAsset sharedFont = popupTitleText != null ? popupTitleText.font : null;
            bool isSingle = results.Count <= 1;
            for (int i = 0; i < results.Count; i++)
            {
                var pull = results[i];
                var hero = db.GetHero(pull.heroId);
                SpawnPullCard(resultGrid, pull, hero, db, sharedFont, isSingle);
            }
        }

        OpenPopupAnimated(animateReveal);
    }

    private void SpawnPullCard(
        Transform parent,
        PlayerDataManager.SummonPullOutcome pull,
        HeroDataSO hero,
        GameDatabase db,
        TMP_FontAsset font,
        bool isSingle)
    {
        var cardGo = new GameObject($"Pull_{pull.heroId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardGo.transform.SetParent(parent, false);
        spawnedCards.Add(cardGo);

        Color rarityColor = db.rarityConfig != null
            ? db.rarityConfig.GetColor(pull.rarity)
            : Color.white;

        var bgImg = cardGo.GetComponent<Image>();
        bgImg.color = Color.clear;
        bgImg.raycastTarget = false;

        var artGo = new GameObject("Art", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var artRt = artGo.GetComponent<RectTransform>();
        artRt.SetParent(cardGo.transform, false);
        artRt.anchorMin = new Vector2(0f, 0.14f);
        artRt.anchorMax = Vector2.one;
        artRt.offsetMin = Vector2.zero;
        artRt.offsetMax = Vector2.zero;

        var artImg = artGo.GetComponent<Image>();
        Sprite cardSprite = hero != null ? (hero.cardSprite != null ? hero.cardSprite : hero.portraitSprite) : null;
        if (cardSprite != null) artImg.sprite = cardSprite;
        artImg.preserveAspect = true;
        artImg.raycastTarget = false;

        var badgeGo = new GameObject("StatusBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var badgeRt = badgeGo.GetComponent<RectTransform>();
        badgeRt.SetParent(cardGo.transform, false);
        badgeRt.anchorMin = new Vector2(0.05f, 0f);
        badgeRt.anchorMax = new Vector2(0.95f, 0.13f);
        badgeRt.offsetMin = Vector2.zero;
        badgeRt.offsetMax = Vector2.zero;
        badgeGo.GetComponent<Image>().color = pull.isNew
            ? new Color(0.10f, 0.65f, 0.42f, 0.96f)
            : (pull.isHeroDrop
                ? new Color(0.80f, 0.44f, 0.08f, 0.96f)
                : new Color(0.16f, 0.44f, 0.72f, 0.96f));

        var badgeTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var badgeTxtRt = badgeTxtGo.GetComponent<RectTransform>();
        badgeTxtRt.SetParent(badgeRt, false);
        badgeTxtRt.anchorMin = Vector2.zero;
        badgeTxtRt.anchorMax = Vector2.one;
        badgeTxtRt.offsetMin = new Vector2(4f, 0f);
        badgeTxtRt.offsetMax = new Vector2(-4f, 0f);
        var badgeTmp = badgeTxtGo.GetComponent<TextMeshProUGUI>();
        if (font != null) badgeTmp.font = font;
        badgeTmp.text = pull.isNew
            ? "MỚI!"
            : (pull.convertedFragmentAmount > 0 ? $"+{pull.convertedFragmentAmount} Mảnh" : "Trùng");
        badgeTmp.enableAutoSizing = true;
        badgeTmp.fontSizeMin = 15f;
        badgeTmp.fontSizeMax = isSingle ? 30f : 22f;
        badgeTmp.fontStyle = FontStyles.Bold;
        badgeTmp.alignment = TextAlignmentOptions.Center;
        badgeTmp.color = Color.white;
        badgeTmp.raycastTarget = false;
    }

    private void ShowErrorPopup(string message)
    {
        ClearSpawnedCards();
        if (popupTitleText != null) popupTitleText.text = "Không Đủ Tài Nguyên";
        if (exitHintText != null) exitHintText.text = "Ấn bất kì để thoát";

        if (resultGrid != null)
        {
            var grid = resultGrid.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.cellSize = new Vector2(720f, 180f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 1;
                grid.childAlignment = TextAnchor.MiddleCenter;
            }

            var msgGo = new GameObject("ErrorMsg", typeof(RectTransform), typeof(TextMeshProUGUI));
            msgGo.transform.SetParent(resultGrid, false);
            spawnedCards.Add(msgGo);

            var tmp = msgGo.GetComponent<TextMeshProUGUI>();
            if (popupTitleText != null) tmp.font = popupTitleText.font;
            tmp.text = message;
            tmp.fontSize = 32f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.85f, 0.65f, 1f);
            tmp.raycastTarget = false;
        }

        OpenPopupAnimated(false);
    }

    private void OpenPopupAnimated(bool forceAnimateCards = false)
    {
        summonResultPopup.SetActive(true);
        if (animRoutine != null) StopCoroutine(animRoutine);

        bool skipAnim = !forceAnimateCards && skipAnimToggle != null && skipAnimToggle.isOn;
        if (!skipAnim && popupBoxTransform != null)
        {
            animRoutine = StartCoroutine(AnimatePopupOpen(animateCards: forceAnimateCards));
        }
        else if (popupBoxTransform != null)
        {
            popupBoxTransform.localScale = Vector3.one;
            ResetSpawnedCardScales();
        }
    }

    public void CloseSummonResult()
    {
        PlayClick();
        EnsureSummonAudio().StopSummon();
        if (summonResultPopup != null)
        {
            summonResultPopup.SetActive(false);
        }
    }

    private void StopSummonAudioAndSequence()
    {
        if (summonSequenceRoutine != null)
        {
            StopCoroutine(summonSequenceRoutine);
            summonSequenceRoutine = null;
        }
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
        EnsureSummonAudio().StopSummon();
        if (summonFxOverlay != null) summonFxOverlay.SetActive(false);
        if (vortexAnimator != null) vortexAnimator.ResetBurst();
        SetSummonButtonsInteractable(true);
        isSummoningSequence = false;
    }

    private void ClearSpawnedCards()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
        }
        spawnedCards.Clear();
    }

    private void ResetSpawnedCardScales()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null) spawnedCards[i].transform.localScale = Vector3.one;
        }
    }

    private IEnumerator AnimatePopupOpen(bool animateCards = false)
    {
        if (animateCards)
        {
            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] != null) spawnedCards[i].transform.localScale = Vector3.zero;
            }
        }

        float dur = 0.22f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            float scale = Mathf.Lerp(0.82f, 1.0f, Mathf.SmoothStep(0f, 1f, p));
            popupBoxTransform.localScale = Vector3.one * scale;
            yield return null;
        }

        popupBoxTransform.localScale = Vector3.one;

        if (animateCards && spawnedCards.Count > 0)
        {
            float stagger = spawnedCards.Count <= 1 ? 0f : 0.045f;
            float popDur = 0.16f;
            float totalCardTime = (spawnedCards.Count - 1) * stagger + popDur;
            float t = 0f;
            while (t < totalCardTime)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < spawnedCards.Count; i++)
                {
                    var card = spawnedCards[i];
                    if (card == null) continue;
                    float localT = (t - i * stagger) / popDur;
                    if (localT <= 0f)
                    {
                        card.transform.localScale = Vector3.zero;
                    }
                    else if (localT >= 1f)
                    {
                        card.transform.localScale = Vector3.one;
                    }
                    else
                    {
                        float s = localT < 0.72f
                            ? Mathf.Lerp(0.25f, 1.12f, localT / 0.72f)
                            : Mathf.Lerp(1.12f, 1.0f, (localT - 0.72f) / 0.28f);
                        card.transform.localScale = Vector3.one * s;
                    }
                }
                yield return null;
            }
            ResetSpawnedCardScales();
        }
    }

    private SummonAudioController EnsureSummonAudio()
    {
        if (summonAudio == null)
        {
            summonAudio = GetComponent<SummonAudioController>();
            if (summonAudio == null)
            {
                summonAudio = gameObject.AddComponent<SummonAudioController>();
            }
        }
        return summonAudio;
    }

    private void PlaySummon(bool startAtDrop)
    {
        bool skipEnabled = skipAnimToggle != null && skipAnimToggle.isOn;
        EnsureSummonAudio().PlaySummon(summonSound, startAtDrop, SkipDropOffsetSeconds, skipEnabled, clickSound);
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }
    }
}
