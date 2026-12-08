using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Populates the Đồ Giám (Hero Encyclopedia) grid on dogiamscreen with all HeroDataSO entries
/// from GameDatabase, supporting Codex activation (+100 KNB) and Fragment Star Upgrades
/// (which also increase Skill Level and combat skill power).
/// </summary>
public class DoGiamUI : MonoBehaviour
{
    [Header("Prefabs & Containers")]
    [SerializeField] private GameObject heroCardPrefab;
    [SerializeField] private Transform catalogGrid;
    [SerializeField] private RectTransform scrollContent;

    [Header("Audio")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioClip starUpSound;

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private Transform safeArea;
    private ScrollRect scrollRect;
    private HeroFactionFilterBar factionFilterBar;
    private GameObject detailPopup;
    private Image detailPortrait;
    private TextMeshProUGUI detailTitleText;
    private TextMeshProUGUI detailMetaText;
    private TextMeshProUGUI detailStatsText;
    private TextMeshProUGUI detailSkillsText;
    private Button detailActivateButton;
    private Image detailActivateBg;
    private TextMeshProUGUI detailActivateText;
    private Button detailStarUpButton;
    private Image detailStarUpBg;
    private TextMeshProUGUI detailStarUpText;
    private TextMeshProUGUI detailFeedbackText;
    private TMP_FontAsset cachedFont;

    private HeroDataSO activeDetailHero;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += OnDataUpdated;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= OnDataUpdated;
    }

    private void Start()
    {
        ResolveReferences();
        if (starUpSound != null && starUpSound.loadState != AudioDataLoadState.Loaded)
        {
            starUpSound.LoadAudioData();
        }
        Refresh();
    }

    private void OnDataUpdated()
    {
        Refresh();
        if (detailPopup != null && detailPopup.activeSelf && activeDetailHero != null)
        {
            var pdm = PlayerDataManager.EnsureInstance();
            bool isOwned = pdm != null && pdm.GetOwnedHeroByHeroId(activeDetailHero.heroId) != null;
            PopulateDetailContent(activeDetailHero, isOwned, GameDatabase.Instance, justActivated: false);
        }
    }

    private void ResolveReferences()
    {
        if (safeArea == null)
        {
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
        }

        if (safeArea == null) return;

        Transform svTf = safeArea.Find("Scroll View");
        if (scrollRect == null && svTf != null)
        {
            scrollRect = svTf.GetComponent<ScrollRect>();
        }
        if (scrollContent == null && svTf != null)
        {
            scrollContent = svTf.Find("Viewport/Content")?.GetComponent<RectTransform>();
        }
        if (catalogGrid == null && scrollContent != null)
        {
            catalogGrid = scrollContent.Find("Unowned");
        }

        if (cachedFont == null)
        {
            var anyTmp = safeArea.GetComponentInChildren<TextMeshProUGUI>(true);
            if (anyTmp != null) cachedFont = anyTmp.font;
        }

        if (factionFilterBar == null)
        {
            factionFilterBar = HeroFactionFilterBar.AttachAndBuild(this, safeArea, cachedFont, clickSound, HandleFactionChanged);
        }
    }

    private void HandleFactionChanged(HeroFaction? _)
    {
        Refresh();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void Refresh()
    {
        ResolveReferences();
        ClearCards();

        var db = GameDatabase.Instance;
        var pdm = PlayerDataManager.EnsureInstance();
        if (db == null || db.heroes == null || catalogGrid == null)
        {
            return;
        }

        var ownedByHeroId = new Dictionary<string, OwnedHeroData>(StringComparer.OrdinalIgnoreCase);
        if (pdm != null && pdm.Data != null && pdm.Data.ownedHeroes != null)
        {
            for (int i = 0; i < pdm.Data.ownedHeroes.Count; i++)
            {
                var oh = pdm.Data.ownedHeroes[i];
                if (oh != null && !string.IsNullOrEmpty(oh.heroId) && !ownedByHeroId.ContainsKey(oh.heroId))
                {
                    ownedByHeroId[oh.heroId] = oh;
                }
            }
        }

        var sorted = new List<HeroDataSO>(db.heroes.Count);
        for (int i = 0; i < db.heroes.Count; i++)
        {
            var h = db.heroes[i];
            if (h != null && !string.IsNullOrEmpty(h.heroId) && (factionFilterBar == null || factionFilterBar.Matches(h)))
            {
                sorted.Add(h);
            }
        }

        sorted.Sort((a, b) =>
        {
            int rarityCmp = b.rarity.CompareTo(a.rarity);
            if (rarityCmp != 0) return rarityCmp;
            int factionCmp = a.faction.CompareTo(b.faction);
            if (factionCmp != 0) return factionCmp;
            return string.Compare(a.heroName, b.heroName, StringComparison.Ordinal);
        });

        for (int i = 0; i < sorted.Count; i++)
        {
            var hero = sorted[i];
            ownedByHeroId.TryGetValue(hero.heroId, out OwnedHeroData owned);
            bool isActivated = pdm != null && pdm.IsCodexActivated(hero.heroId);
            SpawnEntry(hero, owned, isActivated, db, pdm);
        }

        catalogGrid.gameObject.SetActive(sorted.Count > 0);
        if (scrollContent != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);
        }
    }

    private void SpawnEntry(HeroDataSO hero, OwnedHeroData owned, bool isActivated, GameDatabase db, PlayerDataManager pdm)
    {
        bool isOwned = owned != null;
        GameObject cardGo;
        if (heroCardPrefab != null)
        {
            cardGo = Instantiate(heroCardPrefab, catalogGrid, false);
        }
        else
        {
            cardGo = new GameObject($"DoGiam_{hero.heroId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardGo.transform.SetParent(catalogGrid, false);
            var txtGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(cardGo.transform, false);
        }

        cardGo.name = $"DoGiam_{hero.heroId}";
        spawnedCards.Add(cardGo);

        var img = cardGo.GetComponent<Image>();
        if (img != null)
        {
            Sprite art = hero.cardSprite != null ? hero.cardSprite : hero.portraitSprite;
            if (art != null) img.sprite = art;
            img.color = isOwned ? Color.white : new Color(0.50f, 0.50f, 0.56f, 0.90f);
            img.preserveAspect = true;
        }

        var badge = cardGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (badge != null)
        {
            badge.gameObject.SetActive(false);
        }

        // 5-star gold slots aligned directly over the bottom card star bar (max 5 stars)
        HeroCardStarOverlay.ApplyCardStars(
            cardGo.transform,
            isOwned && owned != null ? owned.starLevel : 0,
            isOwned,
            db.litStarSprite);

        bool canActivate = isOwned && !isActivated;
        int needFrag = 0;
        long needSilver = 0;
        int haveFrag = 0;
        int nextStar = 0;
        bool canStarUp = isOwned && pdm != null && pdm.CanStarUpHero(owned.instanceId, out needFrag, out needSilver, out haveFrag, out nextStar);
        int maxStarCap = db.upgradeConfig != null ? db.upgradeConfig.maxStarLevel : 5;
        bool isMaxStar = isOwned && owned.starLevel >= maxStarCap;

        if (isOwned && !canStarUp && pdm != null)
        {
            var fragItem = db.GetFragmentForHero(hero.heroId);
            haveFrag = fragItem != null ? pdm.GetItemCount(fragItem.itemId) : 0;
            if (db.upgradeConfig != null)
            {
                db.upgradeConfig.GetStarUpCost(owned.starLevel, out needFrag, out needSilver);
            }
            nextStar = owned.starLevel + 1;
        }
        else if (!isOwned && pdm != null)
        {
            var fragItem = db.GetFragmentForHero(hero.heroId);
            haveFrag = fragItem != null ? pdm.GetItemCount(fragItem.itemId) : 0;
            needFrag = fragItem != null ? Mathf.Max(1, fragItem.requiredFragments) : 60;
        }

        bool canSynthesize = !isOwned && haveFrag >= needFrag && needFrag > 0;
        bool showStatusPill = !isOwned || canActivate || !isMaxStar;

        HeroDataSO captured = hero;
        bool capturedOwned = isOwned;

        if (showStatusPill)
        {
            // Bottom status pill placed cleanly below the 5-star row so stars remain unobstructed
            var pillGo = new GameObject("CodexStatus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var pillRt = pillGo.GetComponent<RectTransform>();
            pillRt.SetParent(cardGo.transform, false);
            pillRt.anchorMin = new Vector2(0.06f, 0.005f);
            pillRt.anchorMax = new Vector2(0.94f, 0.145f);
            pillRt.offsetMin = Vector2.zero;
            pillRt.offsetMax = Vector2.zero;

            string pillText;
            Color pillColor;
            Color textColor = Color.white;
            if (canActivate)
            {
                pillText = "Kích hoạt +100 KNB";
                pillColor = new Color(0.86f, 0.52f, 0.06f, 0.96f);
            }
            else if (isOwned && canStarUp)
            {
                pillText = $"Tăng {nextStar} Sao!";
                pillColor = new Color(0.88f, 0.45f, 0.06f, 0.96f);
            }
            else if (isOwned)
            {
                pillText = $"{owned.starLevel} Sao ({haveFrag}/{needFrag})";
                pillColor = new Color(0.10f, 0.52f, 0.30f, 0.94f);
            }
            else if (canSynthesize)
            {
                pillText = $"Đủ ghép ({haveFrag}/{needFrag})";
                pillColor = new Color(0.14f, 0.54f, 0.62f, 0.96f);
            }
            else
            {
                pillText = haveFrag > 0 ? $"Mảnh {haveFrag}/{needFrag}" : "Chưa nhận";
                pillColor = new Color(0.20f, 0.21f, 0.26f, 0.94f);
                textColor = new Color(0.82f, 0.82f, 0.88f, 1f);
            }

            var pillImg = pillGo.GetComponent<Image>();
            pillImg.color = pillColor;

            var pillTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var pillTxtRt = pillTxtGo.GetComponent<RectTransform>();
            pillTxtRt.SetParent(pillRt, false);
            pillTxtRt.anchorMin = Vector2.zero;
            pillTxtRt.anchorMax = Vector2.one;
            pillTxtRt.offsetMin = new Vector2(4f, 0f);
            pillTxtRt.offsetMax = new Vector2(-4f, 0f);

            var pillTmp = pillTxtGo.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) pillTmp.font = cachedFont;
            pillTmp.text = pillText;
            pillTmp.enableAutoSizing = true;
            pillTmp.fontSizeMin = 15f;
            pillTmp.fontSizeMax = 24f;
            pillTmp.fontStyle = FontStyles.Bold;
            pillTmp.alignment = TextAlignmentOptions.Center;
            pillTmp.color = textColor;
            pillTmp.raycastTarget = false;

            var pillBtn = pillGo.GetComponent<Button>();
            pillBtn.onClick.RemoveAllListeners();
            pillBtn.onClick.AddListener(() =>
            {
                if (pdm != null && pdm.TryActivateCodex(captured.heroId, out _))
                {
                    PlayClick();
                    ShowDetail(captured, true, db, justActivated: true);
                }
                else
                {
                    ShowDetail(captured, capturedOwned, db, justActivated: false);
                }
            });
        }

        var btn = cardGo.GetComponent<Button>() ?? cardGo.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.interactable = true;
        btn.onClick.AddListener(() => ShowDetail(captured, capturedOwned, db, justActivated: false));
    }

    private void ShowDetail(HeroDataSO hero, bool isOwned, GameDatabase db, bool justActivated, string customFeedback = null)
    {
        if (hero == null) return;
        if (!justActivated && string.IsNullOrEmpty(customFeedback)) PlayClick();

        EnsureDetailPopup();
        if (detailPopup == null) return;

        activeDetailHero = hero;
        PopulateDetailContent(hero, isOwned, db, justActivated, customFeedback);
        detailPopup.transform.SetAsLastSibling();
        detailPopup.SetActive(true);
    }

    private void PopulateDetailContent(HeroDataSO hero, bool isOwned, GameDatabase db, bool justActivated, string customFeedback = null)
    {
        if (hero == null || db == null) return;

        var pdm = PlayerDataManager.EnsureInstance();
        var owned = pdm != null ? pdm.GetOwnedHeroByHeroId(hero.heroId) : null;
        isOwned = owned != null;

        int curLv = isOwned ? Mathf.Max(1, owned.level) : 1;
        int curBt = isOwned ? Mathf.Max(0, owned.breakthroughTier) : 0;
        int curStar = isOwned ? Mathf.Clamp(owned.starLevel, 0, 5) : 0;
        int skillLv = HeroDataSO.GetSkillLevel(curStar);

        if (detailPortrait != null)
        {
            detailPortrait.sprite = hero.portraitSprite != null ? hero.portraitSprite : hero.cardSprite;
            detailPortrait.preserveAspect = true;
        }

        Color rColor = db.rarityConfig != null ? db.rarityConfig.GetColor(hero.rarity) : Color.white;
        string rHex = ColorUtility.ToHtmlStringRGB(rColor);

        if (detailTitleText != null)
        {
            detailTitleText.richText = true;
            detailTitleText.text = isOwned
                ? $"{hero.heroName}  <color=#{rHex}>[{hero.rarity}]</color>  <color=#FFD966>• {curStar} Sao</color>"
                : $"{hero.heroName}  <color=#{rHex}>[{hero.rarity}]</color>";
        }

        var fragItem = db.GetFragmentForHero(hero.heroId);
        int haveFrags = (pdm != null && fragItem != null) ? pdm.GetItemCount(fragItem.itemId) : 0;
        long playerSilver = pdm != null && pdm.Data != null ? pdm.Data.silver : 0L;

        if (detailMetaText != null)
        {
            detailMetaText.richText = true;
            bool isActivated = pdm != null && pdm.IsCodexActivated(hero.heroId);
            string codexTag = justActivated
                ? "<color=#FFD966>Đã kích hoạt! +100 KNB</color>"
                : (isActivated
                    ? "<color=#55FF99>Đã kích hoạt</color>"
                    : (isOwned ? "<color=#FFCC44>Được kích hoạt (+100 KNB)</color>" : "<color=#AAAAAA>Chưa nhận</color>"));
            string fragName = fragItem != null ? fragItem.itemName : $"Mảnh {hero.heroName}";
            detailMetaText.text =
                $"Hệ: {GetFactionName(hero.faction)}  •  Vai trò: {GetRoleName(hero.role)}  •  {codexTag}\n" +
                $"Mảnh hiện có ({fragName}): <color=#FFD966>{haveFrags}</color>  •  Bạc: <color=#DDE8FF>{PlayerData.FormatCompactNumber(playerSilver)}</color>";
        }

        if (detailStatsText != null)
        {
            detailStatsText.richText = true;
            hero.GetStats(curLv, curBt, curStar, out int hp, out int atk, out int def, out int spd);
            int maxStar = db.upgradeConfig != null ? db.upgradeConfig.maxStarLevel : 5;
            if (isOwned && curStar < maxStar)
            {
                hero.GetStats(curLv, curBt, curStar + 1, out int nHp, out int nAtk, out int nDef, out _);
                int curMaxLv = db.GetHeroMaxLevel(hero.rarity, curStar);
                int nextMaxLv = db.GetHeroMaxLevel(hero.rarity, curStar + 1);
                detailStatsText.text =
                    $"Chỉ số (Lv.{curLv}/{curMaxLv}, {curStar} Sao):  HP {hp}  •  ATK {atk}  •  DEF {def}  •  SPD {spd}\n" +
                    $"<color=#88FFAA>Lên {curStar + 1} Sao (Max Lv.{nextMaxLv}):  HP {nHp} (+{nHp - hp})  •  ATK {nAtk} (+{nAtk - atk})  •  DEF {nDef} (+{nDef - def})</color>";
            }
            else
            {
                int curMaxLv = db.GetHeroMaxLevel(hero.rarity, curStar);
                detailStatsText.text =
                    $"Chỉ số (Lv.{curLv}/{curMaxLv}, {curStar} Sao):  HP {hp}  •  ATK {atk}  •  DEF {def}  •  SPD {spd}\n" +
                    $"Tăng mỗi cấp:  HP +{hero.hpPerLevel}  •  ATK +{hero.atkPerLevel}  •  DEF +{hero.defPerLevel}";
            }
        }

        if (detailSkillsText != null)
        {
            detailSkillsText.richText = true;
            var scaledNormal = hero.GetScaledNormalSkill(curStar);
            var scaledRage = hero.GetScaledRageSkill(curStar);
            int nPct = Mathf.RoundToInt(scaledNormal.damageMultiplier * 100f);
            int rPct = Mathf.RoundToInt(scaledRage.damageMultiplier * 100f);
            string nDesc = !string.IsNullOrEmpty(scaledNormal.description) ? scaledNormal.description : hero.normalSkillDesc;
            string rDesc = !string.IsNullOrEmpty(scaledRage.description) ? scaledRage.description : hero.rageSkillDesc;

            int maxStar = db.upgradeConfig != null ? db.upgradeConfig.maxStarLevel : 5;
            string nextSkillHint = (isOwned && curStar < maxStar)
                ? $"\n<color=#FFE082>Tăng {curStar + 1} Sao → Skill Lv.{skillLv + 1} (+10% uy lực kỹ năng)</color>"
                : string.Empty;

            detailSkillsText.text =
                $"<color=#FFD966>Đánh thường (Skill Lv.{skillLv}) - {scaledNormal.skillName}:</color> {nDesc} <color=#99FFAA>[{nPct}%]</color>\n" +
                $"<color=#FF8844>Nộ kỹ (Skill Lv.{skillLv}) - {scaledRage.skillName}:</color> {rDesc} <color=#99FFAA>[{rPct}%]</color>" +
                nextSkillHint;
        }

        if (detailFeedbackText != null)
        {
            detailFeedbackText.text = !string.IsNullOrEmpty(customFeedback)
                ? customFeedback
                : "Ấn nền tối bên ngoài để đóng";
            detailFeedbackText.color = !string.IsNullOrEmpty(customFeedback)
                ? new Color(1f, 0.86f, 0.35f, 1f)
                : new Color(0.8f, 0.8f, 0.85f, 0.85f);
        }

        RefreshDetailActionButtons(hero, owned, fragItem, haveFrags, playerSilver, db, pdm);
    }

    private void RefreshDetailActionButtons(
        HeroDataSO hero,
        OwnedHeroData owned,
        ItemDataSO fragItem,
        int haveFrags,
        long playerSilver,
        GameDatabase db,
        PlayerDataManager pdm)
    {
        bool isOwned = owned != null;
        bool isActivated = pdm != null && pdm.IsCodexActivated(hero.heroId);
        bool canActivate = isOwned && !isActivated;

        if (detailActivateButton != null)
        {
            detailActivateButton.interactable = canActivate;
            if (detailActivateBg != null)
            {
                detailActivateBg.color = canActivate
                    ? new Color(0.86f, 0.52f, 0.06f, 1f)
                    : (isActivated ? new Color(0.12f, 0.58f, 0.30f, 1f) : new Color(0.28f, 0.29f, 0.34f, 1f));
            }
            if (detailActivateText != null)
            {
                detailActivateText.text = canActivate
                    ? "Kích hoạt (+100 KNB)"
                    : (isActivated ? "Đã kích hoạt" : "Chưa sở hữu");
            }
        }

        if (detailStarUpButton != null)
        {
            if (isOwned)
            {
                int needFrags = 0;
                long needSilver = 0;
                int nextStar = owned.starLevel + 1;
                bool hasNextTier = db.upgradeConfig != null
                    ? db.upgradeConfig.GetStarUpCost(owned.starLevel, out needFrags, out needSilver)
                    : (owned.starLevel < 5 && SetFallbackStarCost(owned.starLevel, out needFrags, out needSilver));

                if (!hasNextTier)
                {
                    detailStarUpButton.interactable = false;
                    if (detailStarUpBg != null) detailStarUpBg.color = new Color(0.14f, 0.54f, 0.32f, 1f);
                    if (detailStarUpText != null) detailStarUpText.text = $"Tối đa {owned.starLevel} Sao";
                }
                else
                {
                    bool canPay = haveFrags >= needFrags && playerSilver >= needSilver;
                    detailStarUpButton.interactable = true;
                    if (detailStarUpBg != null)
                    {
                        detailStarUpBg.color = canPay
                            ? new Color(0.88f, 0.48f, 0.05f, 1f)
                            : new Color(0.36f, 0.33f, 0.32f, 1f);
                    }
                    if (detailStarUpText != null)
                    {
                        detailStarUpText.text =
                            $"Tăng {nextStar} Sao\n({haveFrags}/{needFrags} mảnh • {PlayerData.FormatCompactNumber(needSilver)} Bạc)";
                    }
                }
            }
            else
            {
                int reqFrags = fragItem != null ? Mathf.Max(1, fragItem.requiredFragments) : 60;
                bool canSynth = fragItem != null && haveFrags >= reqFrags;
                detailStarUpButton.interactable = canSynth;
                if (detailStarUpBg != null)
                {
                    detailStarUpBg.color = canSynth
                        ? new Color(0.12f, 0.56f, 0.64f, 1f)
                        : new Color(0.28f, 0.29f, 0.34f, 1f);
                }
                if (detailStarUpText != null)
                {
                    detailStarUpText.text = canSynth
                        ? $"Ghép Tướng ({haveFrags}/{reqFrags} mảnh)"
                        : $"Cần sở hữu ({haveFrags}/{reqFrags} mảnh)";
                }
            }
        }
    }

    private static bool SetFallbackStarCost(int currentStar, out int fragCost, out long silverCost)
    {
        fragCost = 30 + Mathf.Max(0, currentStar) * 60;
        silverCost = 5000L * (Mathf.Max(0, currentStar) + 1);
        return true;
    }

    private void EnsureDetailPopup()
    {
        if (detailPopup != null || safeArea == null) return;

        var overlay = new GameObject("DoGiamDetailPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var overlayRt = overlay.GetComponent<RectTransform>();
        overlayRt.SetParent(safeArea, false);
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        var closeBtn = overlay.GetComponent<Button>();
        closeBtn.onClick.AddListener(() => overlay.SetActive(false));

        var box = new GameObject("PopupBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.SetParent(overlayRt, false);
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(920f, 1210f);
        box.GetComponent<Image>().color = new Color(0.11f, 0.12f, 0.16f, 0.97f);
        var boxBtn = box.GetComponent<Button>();
        boxBtn.transition = Selectable.Transition.None;

        var portGo = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var portRt = portGo.GetComponent<RectTransform>();
        portRt.SetParent(boxRt, false);
        portRt.anchorMin = new Vector2(0.5f, 1f);
        portRt.anchorMax = new Vector2(0.5f, 1f);
        portRt.anchoredPosition = new Vector2(0f, -185f);
        portRt.sizeDelta = new Vector2(310f, 310f);
        detailPortrait = portGo.GetComponent<Image>();
        detailPortrait.raycastTarget = false;

        detailTitleText = CreateText(boxRt, "Title", new Vector2(0f, -365f), new Vector2(860f, 60f), 38f, FontStyles.Bold, TextAlignmentOptions.Center);
        detailMetaText = CreateText(boxRt, "Meta", new Vector2(0f, -455f), new Vector2(860f, 110f), 25f, FontStyles.Normal, TextAlignmentOptions.Center);
        detailStatsText = CreateText(boxRt, "Stats", new Vector2(0f, -585f), new Vector2(860f, 110f), 24f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        detailSkillsText = CreateText(boxRt, "Skills", new Vector2(0f, -790f), new Vector2(860f, 255f), 24f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        detailSkillsText.enableAutoSizing = true;
        detailSkillsText.fontSizeMin = 19f;
        detailSkillsText.fontSizeMax = 25f;

        // Left button: Activate Codex (+100 KNB)
        var actGo = new GameObject("ActivateBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var actRt = actGo.GetComponent<RectTransform>();
        actRt.SetParent(boxRt, false);
        actRt.anchorMin = new Vector2(0.5f, 1f);
        actRt.anchorMax = new Vector2(0.5f, 1f);
        actRt.anchoredPosition = new Vector2(-215f, -1030f);
        actRt.sizeDelta = new Vector2(400f, 96f);
        detailActivateBg = actGo.GetComponent<Image>();
        detailActivateButton = actGo.GetComponent<Button>();
        detailActivateText = CreateButtonLabel(actRt, 28f);

        detailActivateButton.onClick.AddListener(() =>
        {
            if (activeDetailHero == null) return;
            var pdm = PlayerDataManager.EnsureInstance();
            if (pdm != null && pdm.TryActivateCodex(activeDetailHero.heroId, out _))
            {
                PlayStarUp();
                ShowDetail(activeDetailHero, true, GameDatabase.Instance, justActivated: true);
            }
        });

        // Right button: Star Up with Fragments / Synthesize Hero
        var starGo = new GameObject("StarUpBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var starRt = starGo.GetComponent<RectTransform>();
        starRt.SetParent(boxRt, false);
        starRt.anchorMin = new Vector2(0.5f, 1f);
        starRt.anchorMax = new Vector2(0.5f, 1f);
        starRt.anchoredPosition = new Vector2(215f, -1030f);
        starRt.sizeDelta = new Vector2(420f, 96f);
        detailStarUpBg = starGo.GetComponent<Image>();
        detailStarUpButton = starGo.GetComponent<Button>();
        detailStarUpText = CreateButtonLabel(starRt, 24f);

        detailStarUpButton.onClick.AddListener(OnDetailStarUpClicked);

        detailFeedbackText = CreateText(boxRt, "Hint", new Vector2(0f, -1145f), new Vector2(860f, 54f), 24f, FontStyles.Italic, TextAlignmentOptions.Center);
        detailFeedbackText.text = "Ấn nền tối bên ngoài để đóng";
        detailFeedbackText.color = new Color(0.8f, 0.8f, 0.85f, 0.85f);

        detailPopup = overlay;
        detailPopup.SetActive(false);
    }

    private void OnDetailStarUpClicked()
    {
        if (activeDetailHero == null) return;
        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        if (pdm == null || db == null) return;

        var owned = pdm.GetOwnedHeroByHeroId(activeDetailHero.heroId);
        if (owned != null)
        {
            if (pdm.StarUpHeroWithFragments(owned.instanceId))
            {
                PlayStarUp();
                int newStar = owned.starLevel;
                int newSkillLv = HeroDataSO.GetSkillLevel(newStar);
                ShowDetail(activeDetailHero, true, db, justActivated: false, $"Tăng lên {newStar} Sao! Skill tăng lên Lv.{newSkillLv}!");
            }
            else
            {
                PlayClick();
                pdm.CanStarUpHero(owned.instanceId, out int needF, out long needS, out int haveF, out _);
                string reason = haveF < needF
                    ? $"Cần {needF} mảnh (đang có {haveF} mảnh)!"
                    : $"Cần {PlayerData.FormatCompactNumber(needS)} Bạc!";
                ShowDetail(activeDetailHero, true, db, justActivated: false, reason);
            }
        }
        else
        {
            var frag = db.GetFragmentForHero(activeDetailHero.heroId);
            if (frag != null && pdm.SynthesizeHeroFromFragment(frag.itemId) != null)
            {
                PlayStarUp();
                ShowDetail(activeDetailHero, true, db, justActivated: false, $"Ghép thành công {activeDetailHero.heroName}!");
            }
        }
    }

    private TextMeshProUGUI CreateButtonLabel(RectTransform parent, float maxSize)
    {
        var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.SetParent(parent, false);
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(10f, 4f);
        txtRt.offsetMax = new Vector2(-10f, -4f);

        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) tmp.font = cachedFont;
        tmp.fontSize = maxSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 17f;
        tmp.fontSizeMax = maxSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private TextMeshProUGUI CreateText(RectTransform parent, string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) tmp.font = cachedFont;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void PlayStarUp()
    {
        AudioClip clip = starUpSound != null ? starUpSound : clickSound;
        if (AudioManager.Instance != null && clip != null)
        {
            AudioManager.Instance.PlaySFX(clip, 0.55f);
        }
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }
    }

    private static string GetFactionName(HeroFaction f) => f switch
    {
        HeroFaction.Yeu => "Yêu",
        HeroFaction.Ma => "Ma",
        HeroFaction.Quy => "Quỷ",
        _ => f.ToString()
    };

    private static string GetRoleName(HeroRole r) => r switch
    {
        HeroRole.Tank => "Đỡ Đòn",
        HeroRole.Damage => "Sát Thương",
        HeroRole.Support => "Hỗ Trợ",
        HeroRole.Control => "Khống Chế",
        _ => r.ToString()
    };

    private void ClearCards()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
        }
        spawnedCards.Clear();
    }
}
