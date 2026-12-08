using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the 3 star-milestone chests in MHoi1, keeps the chapter star counter & progress bar
/// updated from PlayerDataManager, claims milestone chest rewards, and shows the chest popup.
/// </summary>
public class StageChestUI : MonoBehaviour
{
    [Header("Chests")]
    [SerializeField] private Button[] chestButtons;

    [Header("Star Progress Bar (auto-resolved if null)")]
    [SerializeField] private TextMeshProUGUI starCountText;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private Transform rewardGrid;

    [Header("Popup")]
    [SerializeField] private GameObject chestRewardPopup;
    [SerializeField] private RectTransform popupBoxTransform;
    [SerializeField] private Image openChestArtImage;
    [SerializeField] private Button closePopupButton;
    [SerializeField] private TextMeshProUGUI popupTitleText;

    [Header("Audio")]
    [SerializeField] private AudioClip openChestSound;
    [SerializeField] private AudioClip closeSound;

    private Coroutine animRoutine;
    private readonly List<GameObject> spawnedRewardSlots = new List<GameObject>();

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshProgress;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshProgress;
    }

    private void Start()
    {
        ResolveProgressReferences();

        if (chestRewardPopup != null)
        {
            chestRewardPopup.SetActive(false);
        }

        if (chestButtons != null)
        {
            for (int i = 0; i < chestButtons.Length; i++)
            {
                if (chestButtons[i] == null) continue;
                int chestIdx = i;
                int milestone = (i + 1) * 10;
                chestButtons[i].onClick.RemoveAllListeners();
                chestButtons[i].onClick.AddListener(() => OnChestClicked(chestIdx, milestone));
            }
        }

        if (closePopupButton != null)
        {
            closePopupButton.onClick.RemoveAllListeners();
            closePopupButton.onClick.AddListener(CloseChestPopup);
        }

        if (openChestSound != null && openChestSound.loadState != AudioDataLoadState.Loaded)
        {
            openChestSound.LoadAudioData();
        }

        RefreshProgress();
    }

    private void ResolveProgressReferences()
    {
        var roots = gameObject.scene.GetRootGameObjects();
        Transform safeArea = null;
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

        Transform bar = safeArea.Find("StarRewardBox/StarRewardBar");
        if (bar != null)
        {
            if (starCountText == null)
            {
                starCountText = bar.Find("StarCountGrp/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            }
            if (progressFillImage == null)
            {
                progressFillImage = bar.Find("ProgressBarBG/ProgressFill")?.GetComponent<Image>();
            }
        }

        if (rewardGrid == null && chestRewardPopup != null)
        {
            rewardGrid = chestRewardPopup.transform.Find("PopupBox/RewardGird");
        }
    }

    public void RefreshProgress()
    {
        ResolveProgressReferences();

        var pdm = PlayerDataManager.EnsureInstance();
        int chapter = Mathf.Max(1, CampaignProgress.SelectedChapter);
        int totalStars = pdm != null ? pdm.GetChapterTotalStars(chapter) : 0;
        var chapterData = pdm != null ? pdm.GetOrCreateChapterProgress(chapter) : null;

        if (starCountText != null)
        {
            starCountText.text = $"{totalStars}/30";
        }

        if (progressFillImage != null)
        {
            progressFillImage.type = Image.Type.Filled;
            progressFillImage.fillMethod = Image.FillMethod.Horizontal;
            progressFillImage.fillOrigin = 0;
            progressFillImage.fillAmount = Mathf.Clamp01(totalStars / 30f);
        }

        if (chestButtons != null)
        {
            for (int i = 0; i < chestButtons.Length; i++)
            {
                var btn = chestButtons[i];
                if (btn == null) continue;

                int required = (i + 1) * 10;
                bool claimed = chapterData?.claimedChests != null && i < chapterData.claimedChests.Length && chapterData.claimedChests[i];
                bool canClaim = totalStars >= required && !claimed;

                Transform redot = btn.transform.Find("Redot");
                if (redot != null)
                {
                    redot.gameObject.SetActive(canClaim);
                }

                var img = btn.GetComponent<Image>();
                if (img != null)
                {
                    img.color = claimed ? new Color(0.55f, 0.55f, 0.58f, 0.85f) : Color.white;
                }
            }
        }
    }

    public void OnChestClicked(int chestIndex, int milestoneStars)
    {
        ResolveProgressReferences();
        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        int chapter = Mathf.Max(1, CampaignProgress.SelectedChapter);

        var chCfg = db != null ? db.GetChapter(chapter) : null;
        var chestCfg = (chCfg != null && chCfg.milestoneChests != null && chestIndex >= 0 && chestIndex < chCfg.milestoneChests.Count)
            ? chCfg.milestoneChests[chestIndex]
            : null;
        int requiredStars = chestCfg != null && chestCfg.requiredStars > 0 ? chestCfg.requiredStars : milestoneStars;

        var chData = pdm != null ? pdm.GetOrCreateChapterProgress(chapter) : null;
        bool wasAlreadyClaimed = chData?.claimedChests != null
            && chestIndex >= 0
            && chestIndex < chData.claimedChests.Length
            && chData.claimedChests[chestIndex];

        bool claimedNow = pdm != null && pdm.ClaimChapterChest(chapter, chestIndex);
        if (claimedNow && chestCfg != null)
        {
            if (chestCfg.silverReward > 0) pdm.AddSilver(chestCfg.silverReward);
            if (chestCfg.goldReward > 0) pdm.AddGold(chestCfg.goldReward);
            if (chestCfg.itemRewards != null)
            {
                for (int i = 0; i < chestCfg.itemRewards.Count; i++)
                {
                    var r = chestCfg.itemRewards[i];
                    if (r != null && !string.IsNullOrEmpty(r.itemId) && r.quantity > 0)
                    {
                        pdm.AddItem(r.itemId, r.quantity, notify: i == chestCfg.itemRewards.Count - 1);
                    }
                }
            }
            RefreshProgress();
        }

        OpenChestPopup(requiredStars, chestCfg, claimedNow, wasAlreadyClaimed, pdm != null ? pdm.GetChapterTotalStars(chapter) : 0);
    }

    public void OpenChestPopup(int milestoneStars, bool justClaimed = false, int currentStars = 0)
    {
        var db = GameDatabase.Instance;
        int chapter = Mathf.Max(1, CampaignProgress.SelectedChapter);
        var chCfg = db != null ? db.GetChapter(chapter) : null;
        int idx = Mathf.Clamp((milestoneStars / 10) - 1, 0, 2);
        var chestCfg = (chCfg != null && chCfg.milestoneChests != null && idx < chCfg.milestoneChests.Count)
            ? chCfg.milestoneChests[idx]
            : null;
        OpenChestPopup(milestoneStars, chestCfg, justClaimed, false, currentStars);
    }

    private void OpenChestPopup(
        int milestoneStars,
        CampaignCatalogSO.MilestoneChestConfig chestCfg,
        bool justClaimed,
        bool alreadyClaimed,
        int currentStars)
    {
        if (chestRewardPopup == null)
        {
            return;
        }

        ResolveProgressReferences();

        if (AudioManager.Instance != null && openChestSound != null)
        {
            AudioManager.Instance.PlaySFX(openChestSound);
        }

        chestRewardPopup.SetActive(true);

        if (popupTitleText != null)
        {
            TMP_FontAsset normalFont = ResolveNormalFont();
            if (normalFont != null)
            {
                popupTitleText.font = normalFont;
                if (normalFont.material != null)
                {
                    popupTitleText.fontSharedMaterial = normalFont.material;
                }
            }
            popupTitleText.color = Color.white;
            popupTitleText.fontStyle = FontStyles.Bold;
            popupTitleText.outlineWidth = 0.28f;
            popupTitleText.outlineColor = Color.black;

            if (justClaimed)
            {
                popupTitleText.text = $"Đã Nhận Rương {milestoneStars} Sao!";
            }
            else if (alreadyClaimed)
            {
                popupTitleText.text = $"Rương {milestoneStars} Sao (Đã Nhận)";
            }
            else
            {
                popupTitleText.text = $"Rương Mốc {milestoneStars} Sao";
            }
        }

        PopulateRewardGrid(chestCfg);

        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
        }
        animRoutine = StartCoroutine(AnimatePopupOpen());
    }

    private void PopulateRewardGrid(CampaignCatalogSO.MilestoneChestConfig chestCfg)
    {
        if (rewardGrid == null) return;

        for (int i = 0; i < spawnedRewardSlots.Count; i++)
        {
            if (spawnedRewardSlots[i] != null) Destroy(spawnedRewardSlots[i]);
        }
        spawnedRewardSlots.Clear();

        for (int i = rewardGrid.childCount - 1; i >= 0; i--)
        {
            Destroy(rewardGrid.GetChild(i).gameObject);
        }

        var hlg = rewardGrid.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            hlg.spacing = 28f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        if (chestCfg == null) return;

        var db = GameDatabase.Instance;
        Sprite frameSprite = db != null && db.rarityConfig != null
            ? db.rarityConfig.GetConfig(HeroRarity.R)?.itemFrameSprite
            : null;

        if (chestCfg.goldReward > 0)
        {
            CreateRewardSlot(frameSprite, db != null ? db.goldIconSprite : null,
                $"x{PlayerData.FormatCompactNumber(chestCfg.goldReward)}", "KNB");
        }

        if (chestCfg.silverReward > 0)
        {
            CreateRewardSlot(frameSprite, null,
                $"x{PlayerData.FormatCompactNumber(chestCfg.silverReward)}", "Bạc");
        }

        if (chestCfg.itemRewards != null)
        {
            for (int i = 0; i < chestCfg.itemRewards.Count; i++)
            {
                var entry = chestCfg.itemRewards[i];
                if (entry == null || string.IsNullOrEmpty(entry.itemId) || entry.quantity <= 0) continue;
                var item = db != null ? db.GetItem(entry.itemId) : null;
                string label = item != null ? item.itemName : entry.itemId;
                CreateRewardSlot(frameSprite, item != null ? item.icon : null,
                    $"x{PlayerData.FormatCompactNumber(entry.quantity)}", label);
            }
        }
    }

    private void CreateRewardSlot(Sprite frameSprite, Sprite iconSprite, string amountText, string itemLabel)
    {
        var slotGo = new GameObject($"ChestReward_{itemLabel}", typeof(RectTransform), typeof(LayoutElement));
        slotGo.transform.SetParent(rewardGrid, false);

        var slotRt = slotGo.GetComponent<RectTransform>();
        slotRt.sizeDelta = new Vector2(185f, 196f);

        var le = slotGo.GetComponent<LayoutElement>();
        le.preferredWidth = 185f;
        le.preferredHeight = 196f;

        var frameGo = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var frameRt = frameGo.GetComponent<RectTransform>();
        frameRt.SetParent(slotGo.transform, false);
        frameRt.anchorMin = new Vector2(0.5f, 1f);
        frameRt.anchorMax = new Vector2(0.5f, 1f);
        frameRt.pivot = new Vector2(0.5f, 1f);
        frameRt.anchoredPosition = Vector2.zero;
        frameRt.sizeDelta = new Vector2(150f, 150f);

        var bg = frameGo.GetComponent<Image>();
        bg.sprite = frameSprite;
        bg.color = frameSprite != null ? Color.white : new Color(0.22f, 0.20f, 0.28f, 0.9f);
        bg.preserveAspect = true;

        TMP_FontAsset slotFont = ResolveNormalFont();

        if (iconSprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.SetParent(frameGo.transform, false);
            iconRt.anchorMin = new Vector2(0.12f, 0.20f);
            iconRt.anchorMax = new Vector2(0.88f, 0.90f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
        }
        else
        {
            var badgeGo = new GameObject("BadgeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.SetParent(frameGo.transform, false);
            badgeRt.anchorMin = new Vector2(0.10f, 0.34f);
            badgeRt.anchorMax = new Vector2(0.90f, 0.88f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;
            var badgeTmp = badgeGo.GetComponent<TextMeshProUGUI>();
            if (slotFont != null) badgeTmp.font = slotFont;
            badgeTmp.text = itemLabel;
            badgeTmp.fontSize = 34f;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = new Color(1f, 0.84f, 0.20f, 1f);
            badgeTmp.outlineWidth = 0.28f;
            badgeTmp.outlineColor = Color.black;
        }

        var amtGo = new GameObject("Amount", typeof(RectTransform), typeof(TextMeshProUGUI));
        var amtRt = amtGo.GetComponent<RectTransform>();
        amtRt.SetParent(frameGo.transform, false);
        amtRt.anchorMin = new Vector2(0f, 0f);
        amtRt.anchorMax = new Vector2(1f, 0.34f);
        amtRt.offsetMin = Vector2.zero;
        amtRt.offsetMax = Vector2.zero;
        var amtTmp = amtGo.GetComponent<TextMeshProUGUI>();
        if (slotFont != null) amtTmp.font = slotFont;
        amtTmp.text = amountText;
        amtTmp.fontSize = 28f;
        amtTmp.enableAutoSizing = true;
        amtTmp.fontSizeMin = 18f;
        amtTmp.fontSizeMax = 30f;
        amtTmp.fontStyle = FontStyles.Bold;
        amtTmp.alignment = TextAlignmentOptions.Center;
        amtTmp.color = Color.white;
        amtTmp.outlineWidth = 0.28f;
        amtTmp.outlineColor = Color.black;

        var nameGo = new GameObject("ItemName", typeof(RectTransform), typeof(TextMeshProUGUI));
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.SetParent(slotGo.transform, false);
        nameRt.anchorMin = new Vector2(0f, 0f);
        nameRt.anchorMax = new Vector2(1f, 0f);
        nameRt.pivot = new Vector2(0.5f, 0f);
        nameRt.anchoredPosition = Vector2.zero;
        nameRt.sizeDelta = new Vector2(0f, 40f);
        var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
        if (slotFont != null) nameTmp.font = slotFont;
        nameTmp.text = itemLabel;
        nameTmp.fontSize = 24f;
        nameTmp.enableAutoSizing = true;
        nameTmp.fontSizeMin = 16f;
        nameTmp.fontSizeMax = 24f;
        nameTmp.fontStyle = FontStyles.Bold;
        nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
        nameTmp.alignment = TextAlignmentOptions.Center;
        nameTmp.color = Color.white;
        nameTmp.outlineWidth = 0.28f;
        nameTmp.outlineColor = Color.black;

        spawnedRewardSlots.Add(slotGo);
    }

    private static TMP_FontAsset ResolveNormalFont()
    {
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null)
        {
            return font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    public void CloseChestPopup()
    {
        if (AudioManager.Instance != null && closeSound != null)
        {
            AudioManager.Instance.PlayUiClick(closeSound);
        }

        if (chestRewardPopup != null)
        {
            chestRewardPopup.SetActive(false);
        }
    }

    private IEnumerator AnimatePopupOpen()
    {
        if (popupBoxTransform != null)
        {
            float dur = 0.24f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / dur);
                float scale = Mathf.Lerp(0.78f, 1.0f, Mathf.SmoothStep(0f, 1f, p));
                popupBoxTransform.localScale = Vector3.one * scale;
                yield return null;
            }
            popupBoxTransform.localScale = Vector3.one;
        }

        if (openChestArtImage != null)
        {
            RectTransform artRt = openChestArtImage.rectTransform;
            float elapsed = 0f;
            float dur = 0.30f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / dur);
                float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.14f;
                artRt.localScale = Vector3.one * bounce;
                yield return null;
            }
            artRt.localScale = Vector3.one;
        }
    }
}
