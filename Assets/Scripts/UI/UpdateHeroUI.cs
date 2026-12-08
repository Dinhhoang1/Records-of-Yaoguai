using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages hero display, stats, equipment slots, prev/next cycling, level up, breakthrough,
/// and audio routing on updatehero, opening on the exact hero selected in HeroSelectionContext.
/// </summary>
public class UpdateHeroUI : MonoBehaviour
{
    [Header("SFX Routing")]
    [SerializeField] private Button[] buttons;
    [SerializeField] private AudioClip clickSound;

    [Header("Optional Scene Overrides (auto-resolved if null)")]
    [SerializeField] private Image heroPortraitImage;
    [SerializeField] private TextMeshProUGUI heroNameText;
    [SerializeField] private TextMeshProUGUI heroLevelText;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI atkText;
    [SerializeField] private TextMeshProUGUI defText;
    [SerializeField] private TextMeshProUGUI spdText;
    [SerializeField] private TextMeshProUGUI topExpText;
    [SerializeField] private TextMeshProUGUI topBreakStoneText;
    [SerializeField] private TextMeshProUGUI levelUpCostText;
    [SerializeField] private TextMeshProUGUI breakCostText;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button levelUpButton;
    [SerializeField] private Button breakthroughButton;

    private readonly Button[] equipButtons = new Button[4];
    private readonly Image[] equipIconImages = new Image[4];
    private readonly Sprite[] defaultEquipIcons = new Sprite[4];
    private readonly EquipmentSlotType[] equipSlotOrder =
    {
        EquipmentSlotType.Weapon,
        EquipmentSlotType.Armor,
        EquipmentSlotType.Boots,
        EquipmentSlotType.Accessory
    };

    private readonly Button[] skillButtons = new Button[2];
    private readonly Image[] skillIconImages = new Image[2];
    private Transform safeAreaRoot;
    private GameObject skillPopup;
    private Image skillPopupIcon;
    private TextMeshProUGUI skillPopupTitle;
    private TextMeshProUGUI skillPopupMeta;
    private TextMeshProUGUI skillPopupBody;
    private bool skillPopupShowingRage;
    private Sprite normalSkillIconSprite;
    private Sprite rageSkillIconSprite;

    // Popup chọn trang bị và hiển thị tướng đang mặc
    private GameObject equipPopup;
    private TextMeshProUGUI equipPopupTitle;
    private TextMeshProUGUI equipPopupSummary;
    private Button equipPopupUnequipBtn;
    private RectTransform equipPopupContent;
    private readonly List<GameObject> equipPopupRows = new List<GameObject>();
    private readonly TextMeshProUGUI[] equipSlotLabels = new TextMeshProUGUI[4];
    private EquipmentSlotType activeEquipSlot = EquipmentSlotType.Weapon;

    private int currentOwnedIndex = -1;
    private OwnedHeroData currentOwned;
    private HeroDataSO currentHeroSo;
    private bool hasBasePortraitPose;
    private Vector2 basePortraitAnchoredPos;
    private Vector3 basePortraitScale = Vector3.one;

    // (dx, dy, uniformScale) relative to HeroStage/Char/Image baseline so every hero stands inside the dark stone ellipse
    private static readonly Dictionary<string, Vector3> PedestalPoseByHeroId =
        new Dictionary<string, Vector3>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "hero_yeuho",       new Vector3(0f,    0f,    1.00f) },
            { "hero_quancu",      new Vector3(-50f,  -55f,  1.00f) },
            { "hero_ruayeu",      new Vector3(-95f,  -35f,  1.00f) },
            { "hero_hoyeu",       new Vector3(10f,   -22f,  1.00f) },
            { "hero_quanma",      new Vector3(-35f,  0f,    1.00f) },
            { "hero_mamecon",     new Vector3(-65f,  18f,   1.00f) },
            { "hero_bachmuc",     new Vector3(-140f, 12f,   1.00f) },
            { "hero_quydaxoa",    new Vector3(-45f,  -16f,  1.00f) },
            { "hero_yeuke",       new Vector3(-135f, 55f,   1.02f) },
            { "hero_conhau",      new Vector3(-75f,  115f,  0.90f) },
            { "hero_quytannuong", new Vector3(-70f,  115f,  0.89f) },
            { "hero_macay",       new Vector3(15f,   82f,   0.98f) },
            { "hero_thantrung",   new Vector3(-45f,  65f,   0.95f) },
        };

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshDisplay;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshDisplay;
    }

    private void Start()
    {
        if (buttons != null)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(PlayClick);
            }
        }

        ResolveSceneReferences();
        BindActionButtons();
        ResolveInitialHeroSelection();
        RefreshDisplay();
    }

    private void ResolveSceneReferences()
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
        safeAreaRoot = safeArea;

        if (heroPortraitImage == null)
            heroPortraitImage = safeArea.Find("HeroStage/Char/Image")?.GetComponent<Image>();

        if (heroPortraitImage != null && !hasBasePortraitPose)
        {
            basePortraitAnchoredPos = heroPortraitImage.rectTransform.anchoredPosition;
            basePortraitScale = heroPortraitImage.rectTransform.localScale;
            hasBasePortraitPose = true;
        }

        Transform heroHud = safeArea.Find("HeroHUD");
        if (heroHud != null)
        {
            if (heroNameText == null) heroNameText = heroHud.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (heroLevelText == null) heroLevelText = heroHud.Find("Lv")?.GetComponent<TextMeshProUGUI>();
            if (previousButton == null) previousButton = heroHud.Find("Previous")?.GetComponent<Button>();
            if (nextButton == null) nextButton = heroHud.Find("Next")?.GetComponent<Button>();

            if (heroNameText != null)
            {
                var nRt = heroNameText.rectTransform;
                nRt.anchorMin = new Vector2(0.08f, nRt.anchorMin.y);
                nRt.anchorMax = new Vector2(0.69f, nRt.anchorMax.y);
                nRt.offsetMin = new Vector2(0f, nRt.offsetMin.y);
                nRt.offsetMax = new Vector2(0f, nRt.offsetMax.y);
                heroNameText.enableAutoSizing = true;
                heroNameText.fontSizeMin = 24f;
                heroNameText.fontSizeMax = 44f;
                heroNameText.textWrappingMode = TextWrappingModes.NoWrap;
                heroNameText.alignment = TextAlignmentOptions.Center;
            }
            if (heroLevelText != null)
            {
                var lRt = heroLevelText.rectTransform;
                lRt.anchorMin = new Vector2(0.71f, lRt.anchorMin.y);
                lRt.anchorMax = new Vector2(0.95f, lRt.anchorMax.y);
                lRt.offsetMin = new Vector2(0f, lRt.offsetMin.y);
                lRt.offsetMax = new Vector2(0f, lRt.offsetMax.y);
                heroLevelText.enableAutoSizing = true;
                heroLevelText.fontSizeMin = 24f;
                heroLevelText.fontSizeMax = 44f;
                heroLevelText.textWrappingMode = TextWrappingModes.NoWrap;
                heroLevelText.alignment = TextAlignmentOptions.MidlineRight;
            }
        }

        Transform statBox = safeArea.Find("UpgradePanelAndStats/HeroStats/StatBox");
        if (statBox != null)
        {
            if (hpText == null) hpText = statBox.Find("HP/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (atkText == null) atkText = statBox.Find("Attack/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (defText == null) defText = statBox.Find("Def/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (spdText == null) spdText = statBox.Find("Speed/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        }

        Transform resGroup = safeArea.Find("TopHUD/ResourceGroup");
        if (resGroup != null)
        {
            if (topExpText == null) topExpText = resGroup.Find("EXP/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (topBreakStoneText == null) topBreakStoneText = resGroup.Find("BreakStone/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        }

        Transform upPanel = safeArea.Find("UpgradePanelAndStats/UpgradePanel");
        if (upPanel != null)
        {
            Transform lvUp = upPanel.Find("LvUp");
            if (lvUp != null)
            {
                if (levelUpButton == null) levelUpButton = lvUp.GetComponent<Button>();
                if (levelUpCostText == null) levelUpCostText = lvUp.Find("EXP (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            }
            Transform brk = upPanel.Find("Break");
            if (brk != null)
            {
                if (breakthroughButton == null) breakthroughButton = brk.GetComponent<Button>();
                if (breakCostText == null) breakCostText = brk.Find("BreakStone (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            }
        }

        Transform equipRoot = safeArea.Find("Equip/EquipmentSlot");
        if (equipRoot != null)
        {
            Canvas.ForceUpdateCanvases();
            if (equipRoot.parent is RectTransform equipParentRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(equipParentRt);
            }
            if (equipRoot is RectTransform equipSlotRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(equipSlotRt);
            }

            string[] btnNames = { "Button", "Button (1)", "Button (2)", "Button (3)" };
            for (int i = 0; i < btnNames.Length; i++)
            {
                Transform slotTf = equipRoot.Find(btnNames[i]);
                if (slotTf == null && i < equipRoot.childCount)
                {
                    slotTf = equipRoot.GetChild(i);
                }
                if (slotTf == null) continue;

                equipButtons[i] = slotTf.GetComponent<Button>();
                if (equipButtons[i] != null)
                {
                    equipButtons[i].interactable = true;
                }

                Transform iconTf = slotTf.Find("Image");
                if (iconTf != null)
                {
                    equipIconImages[i] = iconTf.GetComponent<Image>();
                    if (equipIconImages[i] != null && defaultEquipIcons[i] == null)
                    {
                        defaultEquipIcons[i] = equipIconImages[i].sprite;
                    }
                }

                EnsureEquipSlotLabel(slotTf, i);
            }
        }

        ResolveSkillSlots(safeArea);
    }

    private void ResolveSkillSlots(Transform safeArea)
    {
        Transform skillsRoot = safeArea.Find("SkillSlots");
        if (skillsRoot == null) return;

        // Enforce 2 skill slots across all heroes: remove any extra 3rd slot
        for (int i = skillsRoot.childCount - 1; i >= 2; i--)
        {
            var extra = skillsRoot.GetChild(i).gameObject;
            extra.SetActive(false);
            Destroy(extra);
        }

        normalSkillIconSprite = normalSkillIconSprite != null ? normalSkillIconSprite : Resources.Load<Sprite>("UI/SkillIcons/skill_normal");
        rageSkillIconSprite = rageSkillIconSprite != null ? rageSkillIconSprite : Resources.Load<Sprite>("UI/SkillIcons/skill_rage");

        Vector2[] slotPositions = { new Vector2(-85f, -57.5f), new Vector2(85f, -57.5f) };
        string[] slotNames = { "SkillSlot_1", "SkillSlot_2" };
        Sprite[] slotSprites = { normalSkillIconSprite, rageSkillIconSprite };

        for (int i = 0; i < 2; i++)
        {
            Transform slotTf = skillsRoot.Find(slotNames[i]);
            if (slotTf == null && i < skillsRoot.childCount) slotTf = skillsRoot.GetChild(i);
            if (slotTf == null) continue;

            if (slotTf is RectTransform srt)
            {
                srt.anchorMin = new Vector2(0.5f, 1f);
                srt.anchorMax = new Vector2(0.5f, 1f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = slotPositions[i];
                srt.sizeDelta = new Vector2(114f, 114f);
            }

            skillButtons[i] = slotTf.GetComponent<Button>() ?? slotTf.gameObject.AddComponent<Button>();
            skillButtons[i].interactable = true;

            Transform iconTf = slotTf.Find("Icon");
            if (iconTf != null)
            {
                if (iconTf is RectTransform irt)
                {
                    irt.anchorMin = new Vector2(0.032f, 0.032f);
                    irt.anchorMax = new Vector2(0.968f, 0.968f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                }
                var iconImg = iconTf.GetComponent<Image>();
                if (iconImg != null)
                {
                    if (slotSprites[i] != null) iconImg.sprite = slotSprites[i];
                    iconImg.enabled = true;
                    iconImg.color = Color.white;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }
                skillIconImages[i] = iconImg;
            }

            Transform badgeTf = slotTf.Find("Tag");
            if (badgeTf != null)
            {
                badgeTf.gameObject.SetActive(false);
                Destroy(badgeTf.gameObject);
            }
        }
    }

    private void BindActionButtons()
    {
        if (previousButton != null)
        {
            previousButton.onClick.RemoveListener(OnPreviousHero);
            previousButton.onClick.AddListener(OnPreviousHero);
        }
        if (nextButton != null)
        {
            nextButton.onClick.RemoveListener(OnNextHero);
            nextButton.onClick.AddListener(OnNextHero);
        }
        if (levelUpButton != null)
        {
            levelUpButton.onClick.RemoveListener(OnLevelUpClicked);
            levelUpButton.onClick.AddListener(OnLevelUpClicked);
        }
        if (breakthroughButton != null)
        {
            breakthroughButton.onClick.RemoveListener(OnBreakthroughClicked);
            breakthroughButton.onClick.AddListener(OnBreakthroughClicked);
        }

        for (int i = 0; i < equipButtons.Length; i++)
        {
            if (equipButtons[i] == null) continue;
            EquipmentSlotType slot = equipSlotOrder[i];
            equipButtons[i].onClick.AddListener(() => OnEquipSlotClicked(slot));
        }

        for (int i = 0; i < skillButtons.Length; i++)
        {
            if (skillButtons[i] == null) continue;
            bool isRage = i == 1;
            skillButtons[i].onClick.RemoveAllListeners();
            skillButtons[i].onClick.AddListener(() => OnSkillSlotClicked(isRage));
        }
    }

    private Coroutine toastRoutine;

    private void ShowEquipToast(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        var equipRoot = equipButtons[0] != null ? equipButtons[0].transform.parent?.parent as RectTransform : null;
        if (equipRoot == null) return;

        var existing = equipRoot.Find("EquipToast");
        TextMeshProUGUI tmp;
        if (existing == null)
        {
            var go = new GameObject("EquipToast", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(equipRoot, false);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, 18f);
            rt.sizeDelta = new Vector2(600f, 44f);
            go.GetComponent<LayoutElement>().ignoreLayout = true;

            tmp = go.GetComponent<TextMeshProUGUI>();
            if (heroNameText != null) tmp.font = heroNameText.font;
            tmp.fontSize = 26f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = Color.black;
            tmp.raycastTarget = false;
        }
        else
        {
            tmp = existing.GetComponent<TextMeshProUGUI>();
        }

        tmp.text = message;
        tmp.gameObject.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToastAfterDelay(tmp.gameObject));
    }

    private static System.Collections.IEnumerator HideToastAfterDelay(GameObject obj)
    {
        yield return new WaitForSecondsRealtime(1.4f);
        if (obj != null) obj.SetActive(false);
    }

    private void ResolveInitialHeroSelection()
    {
        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        var ownedList = pdm?.Data?.ownedHeroes;
        currentOwnedIndex = -1;
        currentOwned = null;
        currentHeroSo = null;

        if (ownedList != null && ownedList.Count > 0)
        {
            if (!string.IsNullOrEmpty(HeroSelectionContext.SelectedHeroInstanceId))
            {
                for (int i = 0; i < ownedList.Count; i++)
                {
                    if (ownedList[i] != null && ownedList[i].instanceId == HeroSelectionContext.SelectedHeroInstanceId)
                    {
                        currentOwnedIndex = i;
                        break;
                    }
                }
            }

            if (currentOwnedIndex < 0 && !string.IsNullOrEmpty(HeroSelectionContext.SelectedHeroId))
            {
                for (int i = 0; i < ownedList.Count; i++)
                {
                    if (ownedList[i] != null && ownedList[i].heroId == HeroSelectionContext.SelectedHeroId)
                    {
                        currentOwnedIndex = i;
                        break;
                    }
                }
            }

            if (currentOwnedIndex < 0)
            {
                currentOwnedIndex = 0;
            }

            currentOwned = ownedList[currentOwnedIndex];
            HeroSelectionContext.SelectOwnedHero(currentOwned);
            currentHeroSo = db != null ? db.GetHero(currentOwned.heroId) : null;
        }
        else if (db != null)
        {
            string fallbackId = !string.IsNullOrEmpty(HeroSelectionContext.SelectedHeroId)
                ? HeroSelectionContext.SelectedHeroId
                : "hero_yeuho";
            currentHeroSo = db.GetHero(fallbackId) ?? (db.heroes != null && db.heroes.Count > 0 ? db.heroes[0] : null);
        }
    }

    public void RefreshDisplay()
    {
        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        var ownedList = pdm?.Data?.ownedHeroes;

        if (ownedList != null && ownedList.Count > 0)
        {
            if (currentOwnedIndex < 0 || currentOwnedIndex >= ownedList.Count)
            {
                ResolveInitialHeroSelection();
            }
            else
            {
                currentOwned = ownedList[currentOwnedIndex];
                currentHeroSo = db != null && currentOwned != null ? db.GetHero(currentOwned.heroId) : null;
            }
        }
        else
        {
            currentOwned = null;
            if (currentHeroSo == null && db != null && db.heroes != null && db.heroes.Count > 0)
            {
                currentHeroSo = db.GetHero(HeroSelectionContext.SelectedHeroId) ?? db.heroes[0];
            }
        }

        int lv = currentOwned != null ? Mathf.Max(1, currentOwned.level) : 1;
        int bt = currentOwned != null ? Mathf.Max(0, currentOwned.breakthroughTier) : 0;
        int star = currentOwned != null ? Mathf.Clamp(currentOwned.starLevel, 0, 5) : 0;

        if (currentHeroSo != null)
        {
            if (heroPortraitImage != null)
            {
                Sprite art = currentHeroSo.portraitSprite != null ? currentHeroSo.portraitSprite : currentHeroSo.cardSprite;
                if (art != null) heroPortraitImage.sprite = art;
                heroPortraitImage.preserveAspect = true;
                ApplyPedestalAlignment(currentHeroSo.heroId);
            }

            if (heroNameText != null)
            {
                heroNameText.text = bt > 0 ? $"{currentHeroSo.heroName} +{bt}" : currentHeroSo.heroName;
            }

            int maxLv = db != null ? db.GetHeroMaxLevel(currentHeroSo.rarity, star) : (100 + star * 20);
            if (heroLevelText != null)
            {
                heroLevelText.text = $"{lv}/{maxLv}";
            }

            currentHeroSo.GetStats(lv, bt, star, out int hp, out int atk, out int def, out int spd);
            if (currentOwned != null && db != null)
            {
                AddEquipStats(db, currentOwned.weaponItemId, ref hp, ref atk, ref def, ref spd);
                AddEquipStats(db, currentOwned.armorItemId, ref hp, ref atk, ref def, ref spd);
                AddEquipStats(db, currentOwned.bootsItemId, ref hp, ref atk, ref def, ref spd);
                AddEquipStats(db, currentOwned.accessoryItemId, ref hp, ref atk, ref def, ref spd);
            }

            if (hpText != null) hpText.text = hp.ToString();
            if (atkText != null) atkText.text = atk.ToString();
            if (defText != null) defText.text = def.ToString();
            if (spdText != null) spdText.text = spd.ToString();
        }

        RefreshEquipmentSlots(db);
        RefreshSkillSlots(currentHeroSo, star);
        if (skillPopup != null && skillPopup.activeSelf)
        {
            PopulateSkillPopup(skillPopupShowingRage);
        }

        int havePills = pdm != null ? pdm.GetItemCount("item_exp_pill") : 0;
        int haveStones = pdm != null ? pdm.GetItemCount("item_break_stone") : 0;
        long haveSilver = pdm?.Data != null ? pdm.Data.silver : 0L;

        if (topExpText != null) topExpText.text = PlayerData.FormatCompactNumber(havePills);
        if (topBreakStoneText != null) topBreakStoneText.text = PlayerData.FormatCompactNumber(haveStones);

        if (currentOwned != null && pdm != null)
        {
            bool waitingBt = pdm.IsWaitingForBreakthrough(currentOwned.instanceId, out int btReqLv);
            int pillCost = 0;
            long lvSilver = 0;
            bool canLv = !waitingBt && pdm.GetNextLevelUpCost(currentOwned.instanceId, out _, out pillCost, out lvSilver, out int effectiveMaxLv);
            if (levelUpCostText != null)
            {
                levelUpCostText.enableAutoSizing = true;
                levelUpCostText.fontSizeMin = 15f;
                if (waitingBt)
                {
                    levelUpCostText.text = "Cần Đột phá";
                }
                else if (canLv)
                {
                    levelUpCostText.text = $"{pillCost}/{PlayerData.FormatCompactNumber(havePills)}";
                }
                else
                {
                    int maxStar = db != null && db.upgradeConfig != null ? db.upgradeConfig.maxStarLevel : 5;
                    levelUpCostText.text = star < maxStar ? $"Cần {star + 1} Sao" : "MAX";
                }
            }
            if (levelUpButton != null)
            {
                levelUpButton.interactable = !waitingBt && canLv && havePills >= pillCost && haveSilver >= lvSilver;
            }

            bool canBt = pdm.GetNextBreakthroughCost(currentOwned.instanceId, out int reqLv, out _, out int stoneCost, out long btSilver);
            if (breakCostText != null)
            {
                if (!canBt)
                {
                    breakCostText.text = "MAX";
                }
                else if (lv < reqLv)
                {
                    breakCostText.text = $"{stoneCost}/{PlayerData.FormatCompactNumber(haveStones)} (Lv.{reqLv})";
                }
                else
                {
                    breakCostText.text = $"{stoneCost}/{PlayerData.FormatCompactNumber(haveStones)}";
                }
            }
            if (breakthroughButton != null)
            {
                breakthroughButton.interactable = canBt && lv >= reqLv && haveStones >= stoneCost && haveSilver >= btSilver;
            }
        }
        else
        {
            if (levelUpButton != null) levelUpButton.interactable = false;
            if (breakthroughButton != null) breakthroughButton.interactable = false;
        }

        bool canCycle = ownedList != null && ownedList.Count > 1;
        if (previousButton != null) previousButton.interactable = canCycle;
        if (nextButton != null) nextButton.interactable = canCycle;
    }

    private void ApplyPedestalAlignment(string heroId)
    {
        if (heroPortraitImage == null) return;
        var rt = heroPortraitImage.rectTransform;
        if (!hasBasePortraitPose)
        {
            basePortraitAnchoredPos = rt.anchoredPosition;
            basePortraitScale = rt.localScale;
            hasBasePortraitPose = true;
        }

        if (!string.IsNullOrEmpty(heroId) && PedestalPoseByHeroId.TryGetValue(heroId, out Vector3 pose))
        {
            rt.anchoredPosition = basePortraitAnchoredPos + new Vector2(pose.x, pose.y);
            float scaleMult = pose.z > 0f ? pose.z : 1f;
            rt.localScale = basePortraitScale * scaleMult;
        }
        else
        {
            rt.anchoredPosition = basePortraitAnchoredPos;
            rt.localScale = basePortraitScale;
        }
    }

    private void EnsureEquipSlotLabel(Transform slotTf, int index)
    {
        if (slotTf == null || index < 0 || index >= equipSlotLabels.Length) return;
        Transform existing = slotTf.Find("EquipSlotLabel");
        if (existing != null)
        {
            equipSlotLabels[index] = existing.GetComponent<TextMeshProUGUI>();
            return;
        }

        var go = new GameObject("EquipSlotLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(slotTf, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, -22f);
        rt.sizeDelta = new Vector2(18f, 30f);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset fnt = ResolveReadableFont();
        if (fnt != null) tmp.font = fnt;
        tmp.fontSize = 20f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 13f;
        tmp.fontSizeMax = 21f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        equipSlotLabels[index] = tmp;
    }

    private void RefreshEquipmentSlots(GameDatabase db)
    {
        for (int i = 0; i < equipIconImages.Length; i++)
        {
            var img = equipIconImages[i];
            if (img == null) continue;

            string equippedId = currentOwned != null
                ? PlayerDataManager.GetEquippedItemId(currentOwned, equipSlotOrder[i])
                : string.Empty;
            var item = !string.IsNullOrEmpty(equippedId) && db != null ? db.GetItem(equippedId) : null;

            if (item != null && item.icon != null)
            {
                img.sprite = item.icon;
                img.color = Color.white;
            }
            else
            {
                img.sprite = defaultEquipIcons[i];
                img.color = new Color(1f, 1f, 1f, 0.72f);
            }
            img.preserveAspect = true;

            var lbl = equipSlotLabels[i];
            if (lbl != null)
            {
                if (item != null)
                {
                    lbl.text = item.itemName;
                    lbl.color = new Color(1f, 0.90f, 0.45f, 1f);
                }
                else
                {
                    lbl.text = GetSlotVietnameseName(equipSlotOrder[i]);
                    lbl.color = new Color(0.82f, 0.85f, 0.90f, 0.85f);
                }
            }
        }
    }

    private static void AddEquipStats(GameDatabase db, string itemId, ref int hp, ref int atk, ref int def, ref int spd)
    {
        var item = db.GetItem(itemId);
        if (item == null || item.category != ItemCategory.Equipment) return;
        hp += item.bonusHp;
        atk += item.bonusAtk;
        def += item.bonusDef;
        spd += item.bonusSpd;
    }

    public void OnPreviousHero()
    {
        var ownedList = PlayerDataManager.EnsureInstance()?.Data?.ownedHeroes;
        if (ownedList == null || ownedList.Count <= 1) return;
        currentOwnedIndex = (currentOwnedIndex - 1 + ownedList.Count) % ownedList.Count;
        HeroSelectionContext.SelectOwnedHero(ownedList[currentOwnedIndex]);
        RefreshDisplay();
    }

    public void OnNextHero()
    {
        var ownedList = PlayerDataManager.EnsureInstance()?.Data?.ownedHeroes;
        if (ownedList == null || ownedList.Count <= 1) return;
        currentOwnedIndex = (currentOwnedIndex + 1) % ownedList.Count;
        HeroSelectionContext.SelectOwnedHero(ownedList[currentOwnedIndex]);
        RefreshDisplay();
    }

    public void OnLevelUpClicked()
    {
        if (currentOwned == null || PlayerDataManager.Instance == null) return;
        PlayerDataManager.Instance.LevelUpHero(currentOwned.instanceId);
        RefreshDisplay();
    }

    public void OnBreakthroughClicked()
    {
        if (currentOwned == null || PlayerDataManager.Instance == null) return;
        PlayerDataManager.Instance.BreakthroughHero(currentOwned.instanceId);
        RefreshDisplay();
    }

    public void OnEquipSlotClicked(EquipmentSlotType slot)
    {
        if (currentOwned == null || PlayerDataManager.Instance == null) return;
        PlayClick();
        activeEquipSlot = slot;
        EnsureEquipPopup();
        if (equipPopup == null) return;
        PopulateEquipPopup(slot);
        equipPopup.transform.SetAsLastSibling();
        equipPopup.SetActive(true);
    }

    private void EnsureEquipPopup()
    {
        if (equipPopup != null || safeAreaRoot == null) return;

        TMP_FontAsset font = ResolveReadableFont();

        var overlay = new GameObject("EquipSelectionPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var ovRt = overlay.GetComponent<RectTransform>();
        ovRt.SetParent(safeAreaRoot, false);
        ovRt.anchorMin = Vector2.zero;
        ovRt.anchorMax = Vector2.one;
        ovRt.offsetMin = Vector2.zero;
        ovRt.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        overlay.GetComponent<Button>().onClick.AddListener(() => overlay.SetActive(false));

        var box = new GameObject("PopupBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.SetParent(ovRt, false);
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(920f, 1180f);
        box.GetComponent<Image>().color = new Color(0.11f, 0.12f, 0.17f, 0.97f);
        box.GetComponent<Button>().transition = Selectable.Transition.None;

        equipPopupTitle = CreatePopupText(boxRt, "Title", new Vector2(-95f, -54f), new Vector2(650f, 54f), 38f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, font);
        equipPopupTitle.color = new Color(1f, 0.85f, 0.40f, 1f);

        equipPopupSummary = CreatePopupText(boxRt, "Summary", new Vector2(-95f, -110f), new Vector2(650f, 52f), 23f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, font);
        equipPopupSummary.color = new Color(0.84f, 0.89f, 0.95f, 1f);
        equipPopupSummary.enableAutoSizing = true;
        equipPopupSummary.fontSizeMin = 17f;
        equipPopupSummary.fontSizeMax = 24f;

        // Nút Tháo đồ nhanh ở góc trên bên phải header
        var unequipGo = new GameObject("UnequipHeaderBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var unequipRt = unequipGo.GetComponent<RectTransform>();
        unequipRt.SetParent(boxRt, false);
        unequipRt.anchorMin = new Vector2(1f, 1f);
        unequipRt.anchorMax = new Vector2(1f, 1f);
        unequipRt.anchoredPosition = new Vector2(-115f, -82f);
        unequipRt.sizeDelta = new Vector2(170f, 64f);
        unequipGo.GetComponent<Image>().color = new Color(0.68f, 0.24f, 0.18f, 1f);
        equipPopupUnequipBtn = unequipGo.GetComponent<Button>();

        var unequipLbl = CreatePopupText(unequipRt, "Label", Vector2.zero, new Vector2(160f, 54f), 24f, FontStyles.Bold, TextAlignmentOptions.Center, font);
        unequipLbl.rectTransform.anchorMin = Vector2.zero;
        unequipLbl.rectTransform.anchorMax = Vector2.one;
        unequipLbl.rectTransform.offsetMin = Vector2.zero;
        unequipLbl.rectTransform.offsetMax = Vector2.zero;
        unequipLbl.text = "Tháo đồ";

        // Vùng cuộn danh sách trang bị
        var scrollGo = new GameObject("EquipScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.SetParent(boxRt, false);
        scrollRt.anchorMin = new Vector2(0f, 0f);
        scrollRt.anchorMax = new Vector2(1f, 1f);
        scrollRt.offsetMin = new Vector2(28f, 118f);
        scrollRt.offsetMax = new Vector2(-28f, -152f);
        scrollGo.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 0.85f);

        var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        var vpRt = viewportGo.GetComponent<RectTransform>();
        vpRt.SetParent(scrollRt, false);
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(8f, 8f);
        vpRt.offsetMax = new Vector2(-8f, -8f);
        viewportGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 1f);
        viewportGo.GetComponent<Mask>().showMaskGraphic = false;

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        equipPopupContent = contentGo.GetComponent<RectTransform>();
        equipPopupContent.SetParent(vpRt, false);
        equipPopupContent.anchorMin = new Vector2(0f, 1f);
        equipPopupContent.anchorMax = new Vector2(1f, 1f);
        equipPopupContent.pivot = new Vector2(0.5f, 1f);
        equipPopupContent.anchoredPosition = Vector2.zero;
        equipPopupContent.sizeDelta = new Vector2(0f, 0f);

        var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = scrollGo.GetComponent<ScrollRect>();
        sr.viewport = vpRt;
        sr.content = equipPopupContent;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;

        // Nút Đóng
        var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var closeRt = closeGo.GetComponent<RectTransform>();
        closeRt.SetParent(boxRt, false);
        closeRt.anchorMin = new Vector2(0.5f, 0f);
        closeRt.anchorMax = new Vector2(0.5f, 0f);
        closeRt.anchoredPosition = new Vector2(0f, 56f);
        closeRt.sizeDelta = new Vector2(280f, 72f);
        closeGo.GetComponent<Image>().color = new Color(0.76f, 0.28f, 0.16f, 1f);
        closeGo.GetComponent<Button>().onClick.AddListener(() =>
        {
            PlayClick();
            overlay.SetActive(false);
        });

        var closeTxt = CreatePopupText(closeRt, "Label", Vector2.zero, new Vector2(260f, 60f), 30f, FontStyles.Bold, TextAlignmentOptions.Center, font);
        closeTxt.rectTransform.anchorMin = Vector2.zero;
        closeTxt.rectTransform.anchorMax = Vector2.one;
        closeTxt.rectTransform.offsetMin = Vector2.zero;
        closeTxt.rectTransform.offsetMax = Vector2.zero;
        closeTxt.text = "Đóng";

        overlay.SetActive(false);
        equipPopup = overlay;
    }

    private void PopulateEquipPopup(EquipmentSlotType slot)
    {
        if (equipPopup == null || equipPopupContent == null || currentOwned == null) return;

        for (int i = 0; i < equipPopupRows.Count; i++)
        {
            if (equipPopupRows[i] != null) Destroy(equipPopupRows[i]);
        }
        equipPopupRows.Clear();

        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        if (pdm == null || db == null) return;

        string currentHeroName = currentHeroSo != null ? currentHeroSo.heroName : currentOwned.heroId;
        string slotName = GetSlotVietnameseName(slot);
        string currentEquipId = PlayerDataManager.GetEquippedItemId(currentOwned, slot);
        var currentEquipMeta = !string.IsNullOrEmpty(currentEquipId) ? db.GetItem(currentEquipId) : null;

        if (equipPopupTitle != null)
        {
            equipPopupTitle.text = $"Chọn {slotName} — {currentHeroName}";
        }

        if (equipPopupSummary != null)
        {
            equipPopupSummary.text = currentEquipMeta != null
                ? $"Đang mặc: {currentEquipMeta.itemName} ({FormatEquipStatsSummary(currentEquipMeta)})"
                : $"Hiện chưa mặc {slotName} cho {currentHeroName}";
        }

        if (equipPopupUnequipBtn != null)
        {
            equipPopupUnequipBtn.gameObject.SetActive(currentEquipMeta != null);
            equipPopupUnequipBtn.onClick.RemoveAllListeners();
            if (currentEquipMeta != null)
            {
                string removedName = currentEquipMeta.itemName;
                equipPopupUnequipBtn.onClick.AddListener(() =>
                {
                    PlayClick();
                    if (pdm.UnequipItem(currentOwned.instanceId, slot))
                    {
                        ShowEquipToast($"Đã tháo {removedName}");
                        RefreshDisplay();
                        PopulateEquipPopup(slot);
                    }
                });
            }
        }

        // 1. Trang bị đang mặc trên tướng hiện tại
        if (currentEquipMeta != null)
        {
            CreateEquipRow(
                currentEquipMeta,
                ownerText: $"Đang mặc: {currentHeroName}",
                ownerColor: new Color(0.50f, 1f, 0.65f, 1f),
                actionLabel: "Tháo",
                actionColor: new Color(0.72f, 0.25f, 0.20f, 1f),
                onAction: () =>
                {
                    PlayClick();
                    if (pdm.UnequipItem(currentOwned.instanceId, slot))
                    {
                        ShowEquipToast($"Đã tháo {currentEquipMeta.itemName}");
                        RefreshDisplay();
                        PopulateEquipPopup(slot);
                    }
                });
        }

        // 2. Trang bị có sẵn trong túi đồ
        var bagEntries = new List<(ItemDataSO meta, int qty)>();
        if (pdm.Data?.inventory != null)
        {
            for (int i = 0; i < pdm.Data.inventory.Count; i++)
            {
                var inv = pdm.Data.inventory[i];
                if (inv == null || inv.quantity <= 0) continue;
                var meta = db.GetItem(inv.itemId);
                if (meta == null || meta.category != ItemCategory.Equipment || meta.equipSlot != slot) continue;
                bagEntries.Add((meta, inv.quantity));
            }
        }
        bagEntries.Sort((a, b) => b.meta.GetEquipmentPower().CompareTo(a.meta.GetEquipmentPower()));

        for (int i = 0; i < bagEntries.Count; i++)
        {
            var entry = bagEntries[i];
            CreateEquipRow(
                entry.meta,
                ownerText: $"Trong túi: x{entry.qty}",
                ownerColor: new Color(0.72f, 0.85f, 0.98f, 1f),
                actionLabel: "Đeo",
                actionColor: new Color(0.18f, 0.62f, 0.34f, 1f),
                onAction: () =>
                {
                    PlayClick();
                    if (pdm.EquipItem(currentOwned.instanceId, entry.meta.itemId))
                    {
                        ShowEquipToast($"Đã đeo {entry.meta.itemName}");
                        RefreshDisplay();
                        PopulateEquipPopup(slot);
                    }
                });
        }

        // 3. Trang bị cùng loại đang được các tướng khác mặc
        var wornByOthers = new List<(OwnedHeroData owner, HeroDataSO ownerSo, ItemDataSO item)>();
        if (pdm.Data?.ownedHeroes != null)
        {
            for (int i = 0; i < pdm.Data.ownedHeroes.Count; i++)
            {
                var other = pdm.Data.ownedHeroes[i];
                if (other == null || other.instanceId == currentOwned.instanceId) continue;
                string wornId = PlayerDataManager.GetEquippedItemId(other, slot);
                if (string.IsNullOrEmpty(wornId)) continue;
                var meta = db.GetItem(wornId);
                if (meta == null || meta.category != ItemCategory.Equipment || meta.equipSlot != slot) continue;
                var otherSo = db.GetHero(other.heroId);
                wornByOthers.Add((other, otherSo, meta));
            }
        }
        wornByOthers.Sort((a, b) => b.item.GetEquipmentPower().CompareTo(a.item.GetEquipmentPower()));

        for (int i = 0; i < wornByOthers.Count; i++)
        {
            var w = wornByOthers[i];
            string otherName = w.ownerSo != null && !string.IsNullOrEmpty(w.ownerSo.heroName) ? w.ownerSo.heroName : w.owner.heroId;
            CreateEquipRow(
                w.item,
                ownerText: $"Đang mặc: {otherName}",
                ownerColor: new Color(1f, 0.84f, 0.38f, 1f),
                actionLabel: "Chuyển",
                actionColor: new Color(0.78f, 0.48f, 0.14f, 1f),
                onAction: () =>
                {
                    PlayClick();
                    if (pdm.EquipItemFromHero(currentOwned.instanceId, w.owner.instanceId, w.item.itemId))
                    {
                        ShowEquipToast($"Đã chuyển {w.item.itemName} từ {otherName}");
                        RefreshDisplay();
                        PopulateEquipPopup(slot);
                    }
                });
        }

        if (equipPopupRows.Count == 0)
        {
            TMP_FontAsset font = ResolveReadableFont();
            var emptyGo = new GameObject("EmptyText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            var eRt = emptyGo.GetComponent<RectTransform>();
            eRt.SetParent(equipPopupContent, false);
            eRt.sizeDelta = new Vector2(0f, 140f);
            emptyGo.GetComponent<LayoutElement>().preferredHeight = 140f;

            var tmp = emptyGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = $"Chưa có {slotName} nào trong túi đồ hay trên tướng.";
            tmp.fontSize = 26f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.78f, 0.82f, 0.88f, 0.85f);
            equipPopupRows.Add(emptyGo);
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(equipPopupContent);
    }

    private void CreateEquipRow(
        ItemDataSO item,
        string ownerText,
        Color ownerColor,
        string actionLabel,
        Color actionColor,
        UnityEngine.Events.UnityAction onAction)
    {
        TMP_FontAsset font = ResolveReadableFont();
        var db = GameDatabase.Instance;
        Sprite frameSprite = db != null && db.rarityConfig != null
            ? db.rarityConfig.GetConfig(item.rarity)?.itemFrameSprite
            : null;

        var rowGo = new GameObject($"EquipRow_{item.itemId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        var rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.SetParent(equipPopupContent, false);
        rowRt.sizeDelta = new Vector2(0f, 138f);
        rowGo.GetComponent<LayoutElement>().preferredHeight = 138f;
        rowGo.GetComponent<Image>().color = new Color(0.17f, 0.19f, 0.27f, 0.96f);

        // Khung + Icon trang bị bên trái
        var frameGo = new GameObject("IconFrame", typeof(RectTransform), typeof(Image));
        var fRt = frameGo.GetComponent<RectTransform>();
        fRt.SetParent(rowRt, false);
        fRt.anchorMin = new Vector2(0f, 0.5f);
        fRt.anchorMax = new Vector2(0f, 0.5f);
        fRt.anchoredPosition = new Vector2(68f, 0f);
        fRt.sizeDelta = new Vector2(104f, 104f);
        var fImg = frameGo.GetComponent<Image>();
        if (frameSprite != null) fImg.sprite = frameSprite;
        else fImg.color = new Color(0.26f, 0.26f, 0.34f, 1f);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        var iRt = iconGo.GetComponent<RectTransform>();
        iRt.SetParent(fRt, false);
        iRt.anchorMin = new Vector2(0.08f, 0.08f);
        iRt.anchorMax = new Vector2(0.92f, 0.92f);
        iRt.offsetMin = Vector2.zero;
        iRt.offsetMax = Vector2.zero;
        var iImg = iconGo.GetComponent<Image>();
        Sprite displayIcon = item.icon != null ? item.icon : GetDefaultSlotIcon(item.equipSlot);
        iImg.sprite = displayIcon;
        iImg.preserveAspect = true;
        iImg.color = displayIcon != null ? Color.white : new Color(1f, 1f, 1f, 0.25f);

        // Tên trang bị
        var nameTmp = CreateRowText(rowRt, "Name", new Vector2(138f, -14f), new Vector2(510f, 40f), 28f, FontStyles.Bold, font);
        nameTmp.text = item.itemName;
        nameTmp.color = Color.white;

        // Chỉ số cộng thêm
        var statTmp = CreateRowText(rowRt, "Stats", new Vector2(138f, -54f), new Vector2(510f, 34f), 22f, FontStyles.Normal, font);
        statTmp.text = FormatEquipStatsSummary(item);
        statTmp.color = new Color(0.66f, 0.92f, 0.68f, 1f);

        // Tên tướng đang mặc / số lượng trong túi
        var ownerTmp = CreateRowText(rowRt, "Owner", new Vector2(138f, -92f), new Vector2(510f, 34f), 22f, FontStyles.Bold, font);
        ownerTmp.text = ownerText;
        ownerTmp.color = ownerColor;

        // Nút hành động (Đeo / Chuyển / Tháo)
        var btnGo = new GameObject("ActionBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        var bRt = btnGo.GetComponent<RectTransform>();
        bRt.SetParent(rowRt, false);
        bRt.anchorMin = new Vector2(1f, 0.5f);
        bRt.anchorMax = new Vector2(1f, 0.5f);
        bRt.anchoredPosition = new Vector2(-94f, 0f);
        bRt.sizeDelta = new Vector2(150f, 64f);
        btnGo.GetComponent<Image>().color = actionColor;
        var btn = btnGo.GetComponent<Button>();
        if (onAction != null) btn.onClick.AddListener(onAction);

        var btnTxt = CreatePopupText(bRt, "Label", Vector2.zero, new Vector2(140f, 54f), 25f, FontStyles.Bold, TextAlignmentOptions.Center, font);
        btnTxt.rectTransform.anchorMin = Vector2.zero;
        btnTxt.rectTransform.anchorMax = Vector2.one;
        btnTxt.rectTransform.offsetMin = Vector2.zero;
        btnTxt.rectTransform.offsetMax = Vector2.zero;
        btnTxt.text = actionLabel;

        equipPopupRows.Add(rowGo);
    }

    private static TextMeshProUGUI CreateRowText(
        RectTransform parent,
        string name,
        Vector2 topLeftPos,
        Vector2 size,
        float fontSize,
        FontStyles style,
        TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeftPos;
        rt.sizeDelta = size;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 15f;
        tmp.fontSizeMax = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.outlineWidth = 0.20f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static string FormatEquipStatsSummary(ItemDataSO item)
    {
        if (item == null) return string.Empty;
        var parts = new List<string>();
        if (item.bonusHp > 0) parts.Add($"+{PlayerData.FormatCompactNumber(item.bonusHp)} Máu");
        if (item.bonusAtk > 0) parts.Add($"+{PlayerData.FormatCompactNumber(item.bonusAtk)} Công");
        if (item.bonusDef > 0) parts.Add($"+{PlayerData.FormatCompactNumber(item.bonusDef)} Giáp");
        if (item.bonusSpd > 0) parts.Add($"+{item.bonusSpd} Tốc");
        return parts.Count > 0 ? string.Join("   ", parts) : "Không cộng chỉ số";
    }

    private Sprite GetDefaultSlotIcon(EquipmentSlotType slot)
    {
        for (int i = 0; i < equipSlotOrder.Length; i++)
        {
            if (equipSlotOrder[i] == slot && i < defaultEquipIcons.Length)
            {
                return defaultEquipIcons[i];
            }
        }
        return null;
    }

    private static TMP_FontAsset ResolveReadableFont()
    {
        var f = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        return f != null ? f : TMP_Settings.defaultFontAsset;
    }

    private static string GetSlotVietnameseName(EquipmentSlotType slot)
    {
        return slot switch
        {
            EquipmentSlotType.Weapon => "Vũ khí",
            EquipmentSlotType.Armor => "Giáp",
            EquipmentSlotType.Boots => "Giày",
            EquipmentSlotType.Accessory => "Phụ kiện",
            _ => "Trang bị"
        };
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }
    }

    private void RefreshSkillSlots(HeroDataSO hero, int starLevel)
    {
        Sprite nIcon = hero?.normalSkill != null && hero.normalSkill.icon != null
            ? hero.normalSkill.icon
            : normalSkillIconSprite;
        Sprite rIcon = hero?.rageSkill != null && hero.rageSkill.icon != null
            ? hero.rageSkill.icon
            : rageSkillIconSprite;

        if (skillIconImages[0] != null && nIcon != null)
        {
            skillIconImages[0].sprite = nIcon;
            skillIconImages[0].enabled = true;
            skillIconImages[0].color = Color.white;
        }
        if (skillIconImages[1] != null && rIcon != null)
        {
            skillIconImages[1].sprite = rIcon;
            skillIconImages[1].enabled = true;
            skillIconImages[1].color = Color.white;
        }
    }

    public void OnSkillSlotClicked(bool isRage)
    {
        if (currentHeroSo == null) return;
        PlayClick();
        skillPopupShowingRage = isRage;
        EnsureSkillPopup();
        if (skillPopup == null) return;
        PopulateSkillPopup(isRage);
        skillPopup.transform.SetAsLastSibling();
        skillPopup.SetActive(true);
    }

    private void PopulateSkillPopup(bool isRage)
    {
        if (currentHeroSo == null || skillPopup == null) return;

        int star = currentOwned != null ? Mathf.Clamp(currentOwned.starLevel, 0, 5) : 0;
        int skillLv = HeroDataSO.GetSkillLevel(star);
        SkillConfig skill = isRage
            ? currentHeroSo.GetScaledRageSkill(star)
            : currentHeroSo.GetScaledNormalSkill(star);

        if (skillPopupIcon != null)
        {
            Sprite fallback = isRage ? rageSkillIconSprite : normalSkillIconSprite;
            skillPopupIcon.sprite = skill.icon != null ? skill.icon : fallback;
            skillPopupIcon.enabled = skillPopupIcon.sprite != null;
            skillPopupIcon.color = Color.white;
        }

        if (skillPopupTitle != null)
        {
            skillPopupTitle.text = !string.IsNullOrEmpty(skill.skillName)
                ? skill.skillName
                : (isRage ? currentHeroSo.rageSkillName : currentHeroSo.normalSkillName);
            skillPopupTitle.color = isRage ? new Color(1f, 0.72f, 0.30f, 1f) : new Color(0.60f, 0.88f, 1f, 1f);
        }

        if (skillPopupMeta != null)
        {
            string kind = isRage ? $"Kỹ năng Nộ ({currentHeroSo.maxRage} Nộ)" : "Đánh thường";
            skillPopupMeta.text = $"{kind}  •  Skill Lv.{skillLv}/6  •  {currentHeroSo.heroName} ({star} Sao)";
        }

        if (skillPopupBody != null)
        {
            string desc = !string.IsNullOrEmpty(skill.description)
                ? skill.description
                : (isRage ? currentHeroSo.rageSkillDesc : currentHeroSo.normalSkillDesc);

            int dmgPct = Mathf.RoundToInt(skill.damageMultiplier * 100f);
            string targetStr = GetTargetTypeVietnamese(skill.targetType);
            string effectStr = GetEffectDescription(skill);

            var lines = new System.Text.StringBuilder();
            lines.AppendLine($"<color=#FFD966>Mục tiêu:</color> {targetStr}");
            if (dmgPct > 0)
            {
                lines.AppendLine($"<color=#99FFAA>Uy lực hiện tại:</color> {dmgPct}% ATK");
            }
            if (!string.IsNullOrEmpty(effectStr))
            {
                lines.AppendLine($"<color=#88E0FF>Hiệu ứng:</color> {effectStr}");
            }
            lines.AppendLine();
            lines.Append(desc);

            if (star < 5)
            {
                lines.Append($"\n\n<color=#FFE082>Nâng lên {star + 1} Sao → Skill Lv.{skillLv + 1} (+10% uy lực kỹ năng)</color>");
            }

            skillPopupBody.text = lines.ToString();
        }
    }

    private void EnsureSkillPopup()
    {
        if (skillPopup != null || safeAreaRoot == null) return;

        var overlay = new GameObject("SkillDetailPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var ovRt = overlay.GetComponent<RectTransform>();
        ovRt.SetParent(safeAreaRoot, false);
        ovRt.anchorMin = Vector2.zero;
        ovRt.anchorMax = Vector2.one;
        ovRt.offsetMin = Vector2.zero;
        ovRt.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.70f);
        overlay.GetComponent<Button>().onClick.AddListener(() => overlay.SetActive(false));

        var box = new GameObject("PopupBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.SetParent(ovRt, false);
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(860f, 640f);
        box.GetComponent<Image>().color = new Color(0.11f, 0.12f, 0.17f, 0.97f);
        box.GetComponent<Button>().transition = Selectable.Transition.None;

        var iconFrame = new GameObject("IconFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var ifrRt = iconFrame.GetComponent<RectTransform>();
        ifrRt.SetParent(boxRt, false);
        ifrRt.anchorMin = new Vector2(0f, 1f);
        ifrRt.anchorMax = new Vector2(0f, 1f);
        ifrRt.anchoredPosition = new Vector2(96f, -92f);
        ifrRt.sizeDelta = new Vector2(118f, 118f);
        var frameSprite = skillButtons[0]?.GetComponent<Image>()?.sprite;
        var ifrImg = iconFrame.GetComponent<Image>();
        if (frameSprite != null) ifrImg.sprite = frameSprite;
        else ifrImg.color = new Color(0.28f, 0.14f, 0.12f, 1f);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.SetParent(ifrRt, false);
        iconRt.anchorMin = new Vector2(0.032f, 0.032f);
        iconRt.anchorMax = new Vector2(0.968f, 0.968f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;
        skillPopupIcon = iconGo.GetComponent<Image>();
        skillPopupIcon.preserveAspect = true;
        skillPopupIcon.raycastTarget = false;

        TMP_FontAsset font = heroNameText != null ? heroNameText.font : null;

        skillPopupTitle = CreatePopupText(boxRt, "Title", new Vector2(74f, -66f), new Vector2(630f, 54f), 38f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, font);
        skillPopupMeta = CreatePopupText(boxRt, "Meta", new Vector2(74f, -120f), new Vector2(630f, 44f), 25f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, font);
        skillPopupMeta.color = new Color(0.82f, 0.86f, 0.92f, 1f);

        skillPopupBody = CreatePopupText(boxRt, "Body", new Vector2(0f, -342f), new Vector2(780f, 340f), 27f, FontStyles.Normal, TextAlignmentOptions.TopLeft, font);
        skillPopupBody.richText = true;
        skillPopupBody.textWrappingMode = TextWrappingModes.Normal;
        skillPopupBody.enableAutoSizing = true;
        skillPopupBody.fontSizeMin = 21f;
        skillPopupBody.fontSizeMax = 28f;

        var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var closeRt = closeGo.GetComponent<RectTransform>();
        closeRt.SetParent(boxRt, false);
        closeRt.anchorMin = new Vector2(0.5f, 0f);
        closeRt.anchorMax = new Vector2(0.5f, 0f);
        closeRt.anchoredPosition = new Vector2(0f, 58f);
        closeRt.sizeDelta = new Vector2(260f, 72f);
        closeGo.GetComponent<Image>().color = new Color(0.76f, 0.28f, 0.16f, 1f);
        closeGo.GetComponent<Button>().onClick.AddListener(() => overlay.SetActive(false));

        var closeTxt = CreatePopupText(closeRt, "Label", Vector2.zero, new Vector2(240f, 60f), 30f, FontStyles.Bold, TextAlignmentOptions.Center, font);
        closeTxt.rectTransform.anchorMin = Vector2.zero;
        closeTxt.rectTransform.anchorMax = Vector2.one;
        closeTxt.rectTransform.offsetMin = Vector2.zero;
        closeTxt.rectTransform.offsetMax = Vector2.zero;
        closeTxt.text = "Đóng";

        overlay.SetActive(false);
        skillPopup = overlay;
    }

    private static TextMeshProUGUI CreatePopupText(
        RectTransform parent,
        string name,
        Vector2 pos,
        Vector2 size,
        float fontSize,
        FontStyles style,
        TextAlignmentOptions align,
        TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.20f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static string GetTargetTypeVietnamese(SkillTargetType t)
    {
        return t switch
        {
            SkillTargetType.SingleFront => "1 kẻ địch hàng trước",
            SkillTargetType.SingleBack => "1 kẻ địch hàng sau",
            SkillTargetType.SingleLowestHp => "1 kẻ địch thấp HP nhất",
            SkillTargetType.FrontRow => "Toàn bộ hàng trước địch",
            SkillTargetType.BackRow => "Toàn bộ hàng sau địch",
            SkillTargetType.AllEnemies => "Toàn bộ đội hình địch",
            SkillTargetType.LowestHpAlly => "1 đồng minh thấp HP nhất",
            SkillTargetType.AllAllies => "Toàn bộ đồng minh",
            _ => "1 kẻ địch"
        };
    }

    private static string GetEffectDescription(SkillConfig s)
    {
        if (s == null || s.effectType == SkillEffectType.None) return string.Empty;

        int valPct = Mathf.RoundToInt(s.effectValue * 100f);
        int chancePct = Mathf.Clamp(Mathf.RoundToInt(s.effectChance * 100f), 0, 100);
        string chanceNote = chancePct > 0 && chancePct < 100 ? $" ({chancePct}% tỉ lệ)" : string.Empty;
        string durNote = s.effectDuration > 0 ? $" trong {s.effectDuration} lượt" : string.Empty;

        return s.effectType switch
        {
            SkillEffectType.Heal => $"Hồi {valPct}% ATK sinh lực{chanceNote}",
            SkillEffectType.Stun => $"Gây Choáng{durNote}{chanceNote}",
            SkillEffectType.Burn => $"Gây Thiêu Đốt {valPct}% ATK/lượt{durNote}{chanceNote}",
            SkillEffectType.Poison => $"Gây Trúng Độc {valPct}% ATK/lượt{durNote}{chanceNote}",
            SkillEffectType.DefenseBreak => $"Giảm {valPct}% Giáp mục tiêu{durNote}{chanceNote}",
            SkillEffectType.AttackBuff => $"Tăng {valPct}% ATK đồng minh{durNote}{chanceNote}",
            SkillEffectType.Shield => $"Tạo khiên {valPct}% ATK{durNote}{chanceNote}",
            SkillEffectType.Lifesteal => $"Hút {valPct}% sát thương thành HP",
            SkillEffectType.RageDrain => $"Giảm {Mathf.Max(15, valPct)} Nộ mục tiêu{chanceNote}",
            _ => string.Empty
        };
    }
}
