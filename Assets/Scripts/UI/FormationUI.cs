using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Xếp Trận (Formation) modal on heroscreen and dogiamscreen:
/// binds Slot1..Slot6 to PlayerData.formationSlots and populates HeroStorage
/// strictly from owned heroes in PlayerDataManager.
/// </summary>
public class FormationUI : MonoBehaviour
{
    [Header("Optional Explicit References")]
    [SerializeField] private Button xepTranButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject tranHinhBox;
    [SerializeField] private GameObject heroStorage;
    [SerializeField] private Transform tranHinhSlotRoot;
    [SerializeField] private Transform heroStorContainer;
    [SerializeField] private RectTransform heroStorContent;
    [SerializeField] private GameObject heroStorTemplate;

    [Header("Audio")]
    [SerializeField] private AudioClip clickSound;

    private readonly Button[] slotButtons = new Button[6];
    private readonly Image[] slotIconImages = new Image[6];
    private readonly Image[] slotFrameImages = new Image[6];
    private readonly TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[6];
    private readonly TextMeshProUGUI[] slotLockLabels = new TextMeshProUGUI[6];
    private readonly GameObject[] slotRemoveObjs = new GameObject[6];
    private readonly List<GameObject> spawnedStorageCards = new List<GameObject>();

    private Sprite defaultPlusSprite;
    private TMP_FontAsset cachedFont;
    private CanvasGroup toastCanvasGroup;
    private RectTransform toastRect;
    private TextMeshProUGUI toastText;
    private Coroutine toastRoutine;
    private int selectedSlotIndex = 0;
    private bool initialized;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshIfOpen;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshIfOpen;
    }

    private void Start()
    {
        EnsureInitialized();
        RefreshIfOpen();
    }

    private void EnsureInitialized()
    {
        if (initialized) return;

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

        if (xepTranButton == null) xepTranButton = safeArea.Find("XepTran")?.GetComponent<Button>();
        if (closeButton == null) closeButton = safeArea.Find("Close")?.GetComponent<Button>();
        if (tranHinhBox == null) tranHinhBox = safeArea.Find("TranHinhBox")?.gameObject;
        if (heroStorage == null) heroStorage = safeArea.Find("HeroStorage")?.gameObject;

        if (tranHinhSlotRoot == null && tranHinhBox != null)
        {
            tranHinhSlotRoot = tranHinhBox.transform.Find("TranHinhSlot");
        }

        if (heroStorage != null)
        {
            if (heroStorContent == null)
            {
                heroStorContent = heroStorage.transform.Find("Scroll View/Viewport/Content")?.GetComponent<RectTransform>();
            }
            if (heroStorContainer == null && heroStorContent != null)
            {
                heroStorContainer = heroStorContent.Find("HeroStor");
            }
            if (heroStorTemplate == null && heroStorContainer != null && heroStorContainer.childCount > 0)
            {
                heroStorTemplate = heroStorContainer.GetChild(0).gameObject;
            }
        }

        if (cachedFont == null)
        {
            var anyTmp = safeArea.GetComponentInChildren<TextMeshProUGUI>(true);
            if (anyTmp != null) cachedFont = anyTmp.font;
        }

        SetupScrollContainers();
        SetupSlotRefs();

        if (heroStorTemplate != null)
        {
            heroStorTemplate.SetActive(false);
        }

        if (xepTranButton != null)
        {
            xepTranButton.onClick.AddListener(OnXepTranOpened);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(PlayClick);
        }

        initialized = true;
    }

    private void SetupScrollContainers()
    {
        if (heroStorage != null && heroStorage.transform is RectTransform hsRt)
        {
            // Expand HeroStorage from above bottom tab bar (262.4) up to just below TranHinhBox (~1010)
            hsRt.anchorMin = new Vector2(0f, 0f);
            hsRt.anchorMax = new Vector2(1f, 0f);
            hsRt.pivot = new Vector2(0.5f, 0f);
            hsRt.offsetMin = new Vector2(0f, 264f);
            hsRt.offsetMax = new Vector2(0f, 1004f);

            Transform svTf = heroStorage.transform.Find("Scroll View");
            if (svTf is RectTransform svRt)
            {
                svRt.anchorMin = Vector2.zero;
                svRt.anchorMax = Vector2.one;
                svRt.offsetMin = new Vector2(18f, 6f);
                svRt.offsetMax = new Vector2(-18f, -6f);

                Transform vpTf = svTf.Find("Viewport");
                if (vpTf is RectTransform vpRt)
                {
                    vpRt.anchorMin = Vector2.zero;
                    vpRt.anchorMax = Vector2.one;
                    // Inset inside khungvatpham ink brush borders (~30px sides, ~38px top/bottom)
                    vpRt.offsetMin = new Vector2(32f, 40f);
                    vpRt.offsetMax = new Vector2(-32f, -40f);

                    var legacyMask = vpTf.GetComponent<Mask>();
                    if (legacyMask != null) legacyMask.enabled = false;
                    var vpImg = vpTf.GetComponent<Image>();
                    if (vpImg != null) vpImg.enabled = false;

                    if (vpTf.GetComponent<RectMask2D>() == null)
                    {
                        vpTf.gameObject.AddComponent<RectMask2D>();
                    }
                }
            }
        }

        if (heroStorContainer != null)
        {
            var grid = heroStorContainer.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.cellSize = new Vector2(214f, 260f);
                grid.spacing = new Vector2(18f, 18f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 4;
                grid.childAlignment = TextAnchor.UpperCenter;
            }

            var csf = heroStorContainer.GetComponent<ContentSizeFitter>() ?? heroStorContainer.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        if (heroStorContent != null)
        {
            var vlg = heroStorContent.GetComponent<VerticalLayoutGroup>() ?? heroStorContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 14, 14);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = heroStorContent.GetComponent<ContentSizeFitter>() ?? heroStorContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }

    private void SetupSlotRefs()
    {
        if (tranHinhSlotRoot == null) return;

        for (int i = 0; i < 6; i++)
        {
            Transform slotTf = tranHinhSlotRoot.Find($"Slot{i + 1}");
            if (slotTf == null) continue;

            slotFrameImages[i] = slotTf.GetComponent<Image>();
            Transform pTf = slotTf.Find($"p{i + 1}");
            if (pTf != null)
            {
                slotButtons[i] = pTf.GetComponent<Button>();
                slotIconImages[i] = pTf.GetComponent<Image>();
                if (defaultPlusSprite == null && slotIconImages[i] != null)
                {
                    defaultPlusSprite = slotIconImages[i].sprite;
                }

                if (slotButtons[i] != null)
                {
                    int capturedIdx = i;
                    slotButtons[i].onClick.AddListener(() => OnSlotClicked(capturedIdx));
                }
            }

            // Create clean name/level label at bottom of slot
            Transform existingLbl = slotTf.Find("HeroLabel");
            if (existingLbl == null)
            {
                var lblGo = new GameObject("HeroLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                var lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.SetParent(slotTf, false);
                lblRt.anchorMin = new Vector2(0.03f, 0.02f);
                lblRt.anchorMax = new Vector2(0.97f, 0.24f);
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;

                var tmp = lblGo.GetComponent<TextMeshProUGUI>();
                if (cachedFont != null) tmp.font = cachedFont;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 14f;
                tmp.fontSizeMax = 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = Color.black;
                tmp.raycastTarget = false;
                slotLabels[i] = tmp;
            }
            else
            {
                slotLabels[i] = existingLbl.GetComponent<TextMeshProUGUI>();
            }

            // Create corner remove badge "-" for quick unassign
            Transform existingRm = slotTf.Find("RemoveBadge");
            if (existingRm == null)
            {
                var rmGo = new GameObject("RemoveBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                var rmRt = rmGo.GetComponent<RectTransform>();
                rmRt.SetParent(slotTf, false);
                rmRt.anchorMin = new Vector2(1f, 1f);
                rmRt.anchorMax = new Vector2(1f, 1f);
                rmRt.pivot = new Vector2(1f, 1f);
                rmRt.anchoredPosition = new Vector2(-6f, -6f);
                rmRt.sizeDelta = new Vector2(44f, 44f);
                rmGo.GetComponent<Image>().color = new Color(0.80f, 0.16f, 0.16f, 0.94f);

                var xGo = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
                var xRt = xGo.GetComponent<RectTransform>();
                xRt.SetParent(rmRt, false);
                xRt.anchorMin = Vector2.zero;
                xRt.anchorMax = Vector2.one;
                xRt.offsetMin = Vector2.zero;
                xRt.offsetMax = Vector2.zero;
                var xTmp = xGo.GetComponent<TextMeshProUGUI>();
                if (cachedFont != null) xTmp.font = cachedFont;
                xTmp.text = "X";
                xTmp.fontSize = 24f;
                xTmp.fontStyle = FontStyles.Bold;
                xTmp.alignment = TextAlignmentOptions.Center;
                xTmp.color = Color.white;
                xTmp.raycastTarget = false;

                int capturedIdx = i;
                rmGo.GetComponent<Button>().onClick.AddListener(() => OnRemoveSlotClicked(capturedIdx));
                slotRemoveObjs[i] = rmGo;
            }
            else
            {
                slotRemoveObjs[i] = existingRm.gameObject;
            }

            // Create centered lock label for level-gated slots
            Transform existingLock = slotTf.Find("LockLabel");
            if (existingLock == null)
            {
                var lockGo = new GameObject("LockLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                var lockRt = lockGo.GetComponent<RectTransform>();
                lockRt.SetParent(slotTf, false);
                lockRt.anchorMin = new Vector2(0.06f, 0.14f);
                lockRt.anchorMax = new Vector2(0.94f, 0.86f);
                lockRt.offsetMin = Vector2.zero;
                lockRt.offsetMax = Vector2.zero;

                var lockTmp = lockGo.GetComponent<TextMeshProUGUI>();
                if (cachedFont != null) lockTmp.font = cachedFont;
                lockTmp.enableAutoSizing = true;
                lockTmp.fontSizeMin = 18f;
                lockTmp.fontSizeMax = 28f;
                lockTmp.fontStyle = FontStyles.Bold;
                lockTmp.alignment = TextAlignmentOptions.Center;
                lockTmp.color = new Color(1f, 0.88f, 0.52f, 1f);
                lockTmp.outlineWidth = 0.28f;
                lockTmp.outlineColor = Color.black;
                lockTmp.raycastTarget = false;
                slotLockLabels[i] = lockTmp;
            }
            else
            {
                slotLockLabels[i] = existingLock.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    public void OnXepTranOpened()
    {
        EnsureInitialized();
        PlayClick();

        if (tranHinhBox != null) tranHinhBox.SetActive(true);
        if (heroStorage != null) heroStorage.SetActive(true);
        if (closeButton != null) closeButton.gameObject.SetActive(true);

        var pdm = PlayerDataManager.EnsureInstance();
        selectedSlotIndex = FindFirstEmptySlot(pdm);
        RefreshAll();
    }

    private void RefreshIfOpen()
    {
        if (!initialized) return;
        if ((tranHinhBox != null && tranHinhBox.activeInHierarchy) ||
            (heroStorage != null && heroStorage.activeInHierarchy))
        {
            RefreshAll();
        }
    }

    public void RefreshAll()
    {
        EnsureInitialized();
        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        if (pdm == null || pdm.Data == null || db == null) return;

        RefreshFormationSlots(pdm, db);
        RefreshOwnedStorage(pdm, db);
    }

    private void RefreshFormationSlots(PlayerDataManager pdm, GameDatabase db)
    {
        string[] slots = pdm.Data.formationSlots;
        for (int i = 0; i < 6; i++)
        {
            bool isUnlocked = pdm.Data.IsFormationSlotUnlocked(i);
            int reqLv = PlayerData.GetFormationSlotUnlockLevel(i);

            string instId = (isUnlocked && slots != null && i < slots.Length) ? slots[i] : string.Empty;
            OwnedHeroData owned = !string.IsNullOrEmpty(instId) ? pdm.GetOwnedHero(instId) : null;
            HeroDataSO hero = owned != null ? db.GetHero(owned.heroId) : null;

            bool isSelected = isUnlocked && i == selectedSlotIndex;
            if (slotFrameImages[i] != null)
            {
                if (!isUnlocked)
                {
                    slotFrameImages[i].color = new Color(0.42f, 0.42f, 0.46f, 0.85f);
                }
                else
                {
                    slotFrameImages[i].color = isSelected
                        ? new Color(1f, 0.92f, 0.45f, 1f)
                        : Color.white;
                }
                slotFrameImages[i].transform.localScale = isSelected ? Vector3.one * 1.06f : Vector3.one;
            }

            if (slotIconImages[i] != null)
            {
                slotIconImages[i].enabled = isUnlocked;
                if (isUnlocked)
                {
                    if (hero != null)
                    {
                        Sprite art = hero.portraitSprite != null ? hero.portraitSprite : hero.cardSprite;
                        slotIconImages[i].sprite = art != null ? art : defaultPlusSprite;
                        slotIconImages[i].preserveAspect = true;
                        slotIconImages[i].color = Color.white;
                    }
                    else
                    {
                        slotIconImages[i].sprite = defaultPlusSprite;
                        slotIconImages[i].preserveAspect = true;
                        slotIconImages[i].color = Color.white;
                    }
                }
            }

            if (slotLabels[i] != null)
            {
                slotLabels[i].gameObject.SetActive(isUnlocked && hero != null);
                if (isUnlocked && hero != null)
                {
                    slotLabels[i].text = $"{hero.heroName} Lv.{owned.level}";
                }
            }

            if (slotLockLabels[i] != null)
            {
                slotLockLabels[i].gameObject.SetActive(!isUnlocked);
                if (!isUnlocked)
                {
                    slotLockLabels[i].text = $"KHÓA\nMở Lv.{reqLv}";
                }
            }

            if (slotRemoveObjs[i] != null)
            {
                slotRemoveObjs[i].SetActive(isUnlocked && hero != null);
            }
        }
    }

    private void RefreshOwnedStorage(PlayerDataManager pdm, GameDatabase db)
    {
        ClearSpawnedStorage();
        if (heroStorContainer == null) return;

        var ownedList = new List<OwnedHeroData>();
        if (pdm.Data.ownedHeroes != null)
        {
            for (int i = 0; i < pdm.Data.ownedHeroes.Count; i++)
            {
                var oh = pdm.Data.ownedHeroes[i];
                if (oh != null && db.GetHero(oh.heroId) != null)
                {
                    ownedList.Add(oh);
                }
            }
        }

        // Map instanceId -> deployed slot index (only unlocked slots)
        var deployedSlotByInstance = new Dictionary<string, int>(StringComparer.Ordinal);
        if (pdm.Data.formationSlots != null)
        {
            for (int s = 0; s < pdm.Data.formationSlots.Length; s++)
            {
                if (!pdm.Data.IsFormationSlotUnlocked(s)) continue;
                string id = pdm.Data.formationSlots[s];
                if (!string.IsNullOrEmpty(id))
                {
                    deployedSlotByInstance[id] = s;
                }
            }
        }

        ownedList.Sort((a, b) =>
        {
            var ha = db.GetHero(a.heroId);
            var hb = db.GetHero(b.heroId);
            int rCmp = hb.rarity.CompareTo(ha.rarity);
            if (rCmp != 0) return rCmp;
            int lvCmp = b.level.CompareTo(a.level);
            if (lvCmp != 0) return lvCmp;
            return string.Compare(ha.heroName, hb.heroName, StringComparison.Ordinal);
        });

        for (int i = 0; i < ownedList.Count; i++)
        {
            var owned = ownedList[i];
            var hero = db.GetHero(owned.heroId);
            int deployedSlot = deployedSlotByInstance.TryGetValue(owned.instanceId, out int sIdx) ? sIdx : -1;
            SpawnStorageCard(owned, hero, deployedSlot, db);
        }

        if (heroStorContent != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(heroStorContent);
        }
    }

    private void SpawnStorageCard(OwnedHeroData owned, HeroDataSO hero, int deployedSlot, GameDatabase db)
    {
        GameObject cardGo;
        if (heroStorTemplate != null)
        {
            cardGo = Instantiate(heroStorTemplate, heroStorContainer, false);
            cardGo.SetActive(true);
        }
        else
        {
            cardGo = new GameObject($"Stor_{owned.heroId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardGo.transform.SetParent(heroStorContainer, false);
            var artGo = new GameObject("Image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            artGo.transform.SetParent(cardGo.transform, false);
        }

        cardGo.name = $"Stor_{owned.heroId}_{owned.instanceId}";
        spawnedStorageCards.Add(cardGo);

        var bgImg = cardGo.GetComponent<Image>();
        if (bgImg != null && db.rarityConfig != null)
        {
            Color rc = db.rarityConfig.GetColor(hero.rarity);
            bgImg.color = Color.Lerp(Color.white, rc, 0.25f);
        }

        var childImg = cardGo.transform.Find("Image")?.GetComponent<Image>();
        if (childImg != null)
        {
            Sprite art = hero.portraitSprite != null ? hero.portraitSprite : hero.cardSprite;
            if (art != null) childImg.sprite = art;
            childImg.preserveAspect = true;
            childImg.raycastTarget = false;
            var artRt = childImg.rectTransform;
            artRt.anchorMin = new Vector2(0.08f, 0.22f);
            artRt.anchorMax = new Vector2(0.92f, 0.94f);
            artRt.offsetMin = Vector2.zero;
            artRt.offsetMax = Vector2.zero;
        }

        // Name & level strip
        var infoGo = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI));
        var infoRt = infoGo.GetComponent<RectTransform>();
        infoRt.SetParent(cardGo.transform, false);
        infoRt.anchorMin = new Vector2(0.04f, 0.02f);
        infoRt.anchorMax = new Vector2(0.96f, 0.22f);
        infoRt.offsetMin = Vector2.zero;
        infoRt.offsetMax = Vector2.zero;
        var infoTmp = infoGo.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) infoTmp.font = cachedFont;
        infoTmp.text = $"{hero.heroName} Lv.{owned.level}";
        infoTmp.enableAutoSizing = true;
        infoTmp.fontSizeMin = 14f;
        infoTmp.fontSizeMax = 21f;
        infoTmp.fontStyle = FontStyles.Bold;
        infoTmp.alignment = TextAlignmentOptions.Center;
        infoTmp.color = Color.white;
        infoTmp.outlineWidth = 0.25f;
        infoTmp.outlineColor = Color.black;
        infoTmp.raycastTarget = false;

        // Deployed badge if currently placed in a formation slot
        if (deployedSlot >= 0)
        {
            var depGo = new GameObject("DeployedTag", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var depRt = depGo.GetComponent<RectTransform>();
            depRt.SetParent(cardGo.transform, false);
            depRt.anchorMin = new Vector2(0.06f, 0.78f);
            depRt.anchorMax = new Vector2(0.68f, 0.96f);
            depRt.offsetMin = Vector2.zero;
            depRt.offsetMax = Vector2.zero;
            depGo.GetComponent<Image>().color = new Color(0.10f, 0.62f, 0.34f, 0.95f);

            var depTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var depTxtRt = depTxtGo.GetComponent<RectTransform>();
            depTxtRt.SetParent(depRt, false);
            depTxtRt.anchorMin = Vector2.zero;
            depTxtRt.anchorMax = Vector2.one;
            depTxtRt.offsetMin = Vector2.zero;
            depTxtRt.offsetMax = Vector2.zero;
            var depTmp = depTxtGo.GetComponent<TextMeshProUGUI>();
            if (cachedFont != null) depTmp.font = cachedFont;
            depTmp.text = $"Ô {deployedSlot + 1}";
            depTmp.fontSize = 18f;
            depTmp.fontStyle = FontStyles.Bold;
            depTmp.alignment = TextAlignmentOptions.Center;
            depTmp.color = Color.white;
            depTmp.raycastTarget = false;
        }

        var btn = cardGo.GetComponent<Button>() ?? cardGo.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        OwnedHeroData capturedOwned = owned;
        btn.onClick.AddListener(() => OnOwnedHeroClicked(capturedOwned));
    }

    private void OnSlotClicked(int slotIdx)
    {
        EnsureInitialized();
        PlayClick();

        var pdm = PlayerDataManager.EnsureInstance();
        if (pdm != null && pdm.Data != null && !pdm.Data.IsFormationSlotUnlocked(slotIdx))
        {
            int reqLv = PlayerData.GetFormationSlotUnlockLevel(slotIdx);
            ShowToast($"Ô {slotIdx + 1} mở khóa ở Cấp {reqLv} (hiện Lv.{pdm.Data.level})!");
            return;
        }

        if (heroStorage != null) heroStorage.SetActive(true);

        string curInst = (pdm != null && pdm.Data?.formationSlots != null && slotIdx < pdm.Data.formationSlots.Length)
            ? pdm.Data.formationSlots[slotIdx]
            : string.Empty;

        if (!string.IsNullOrEmpty(curInst) && selectedSlotIndex == slotIdx)
        {
            pdm.AssignFormationSlot(slotIdx, string.Empty);
        }
        else
        {
            selectedSlotIndex = slotIdx;
        }

        RefreshAll();
    }

    private void OnRemoveSlotClicked(int slotIdx)
    {
        EnsureInitialized();
        PlayClick();
        var pdm = PlayerDataManager.EnsureInstance();
        if (pdm != null)
        {
            pdm.AssignFormationSlot(slotIdx, string.Empty);
            if (pdm.Data != null && pdm.Data.IsFormationSlotUnlocked(slotIdx))
            {
                selectedSlotIndex = slotIdx;
            }
            else
            {
                selectedSlotIndex = FindFirstEmptySlot(pdm);
            }
        }
        RefreshAll();
    }

    public void OnOwnedHeroClicked(OwnedHeroData owned)
    {
        if (owned == null) return;
        EnsureInitialized();
        PlayClick();

        var pdm = PlayerDataManager.EnsureInstance();
        if (pdm == null || pdm.Data == null) return;

        if (!pdm.Data.IsFormationSlotUnlocked(selectedSlotIndex))
        {
            selectedSlotIndex = FindFirstEmptySlot(pdm);
        }

        int existingSlot = -1;
        if (pdm.Data.formationSlots != null)
        {
            for (int i = 0; i < pdm.Data.formationSlots.Length; i++)
            {
                if (pdm.Data.IsFormationSlotUnlocked(i) && pdm.Data.formationSlots[i] == owned.instanceId)
                {
                    existingSlot = i;
                    break;
                }
            }
        }

        if (existingSlot == selectedSlotIndex && existingSlot >= 0)
        {
            pdm.AssignFormationSlot(existingSlot, string.Empty);
        }
        else
        {
            pdm.AssignFormationSlot(selectedSlotIndex, owned.instanceId);
            selectedSlotIndex = FindFirstEmptySlot(pdm);
        }

        RefreshAll();
    }

    private static int FindFirstEmptySlot(PlayerDataManager pdm)
    {
        if (pdm != null && pdm.Data != null && pdm.Data.formationSlots != null)
        {
            for (int i = 0; i < pdm.Data.formationSlots.Length; i++)
            {
                if (!pdm.Data.IsFormationSlotUnlocked(i)) continue;
                if (string.IsNullOrEmpty(pdm.Data.formationSlots[i]))
                {
                    return i;
                }
            }
        }
        return 0;
    }

    private void ShowToast(string message)
    {
        EnsureToastVisual();
        if (toastCanvasGroup == null || toastText == null) return;

        toastText.text = message;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    private void EnsureToastVisual()
    {
        if (toastCanvasGroup != null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        Transform host = canvas != null ? canvas.transform : transform;

        var go = new GameObject("FormationToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        go.layer = host.gameObject.layer;
        toastRect = go.GetComponent<RectTransform>();
        toastRect.SetParent(host, false);
        toastRect.anchorMin = new Vector2(0.5f, 0.5f);
        toastRect.anchorMax = new Vector2(0.5f, 0.5f);
        toastRect.pivot = new Vector2(0.5f, 0.5f);
        toastRect.anchoredPosition = new Vector2(0f, 30f);
        toastRect.sizeDelta = new Vector2(640f, 76f);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.05f, 0.04f, 0.92f);
        bg.raycastTarget = false;

        toastCanvasGroup = go.GetComponent<CanvasGroup>();
        toastCanvasGroup.alpha = 0f;
        toastCanvasGroup.blocksRaycasts = false;
        toastCanvasGroup.interactable = false;

        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
        txtGo.layer = go.layer;
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.SetParent(toastRect, false);
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(16f, 8f);
        txtRt.offsetMax = new Vector2(-16f, -8f);

        toastText = txtGo.GetComponent<TextMeshProUGUI>();
        if (cachedFont != null) toastText.font = cachedFont;
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.fontSize = 30f;
        toastText.enableAutoSizing = true;
        toastText.fontSizeMin = 20f;
        toastText.fontSizeMax = 30f;
        toastText.fontStyle = FontStyles.Bold;
        toastText.color = new Color(1f, 0.85f, 0.35f, 1f);
        toastText.textWrappingMode = TextWrappingModes.NoWrap;
        toastText.raycastTarget = false;

        var shadow = txtGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -3f);
        go.SetActive(false);
    }

    private System.Collections.IEnumerator ToastRoutine()
    {
        toastCanvasGroup.gameObject.SetActive(true);
        toastCanvasGroup.transform.SetAsLastSibling();
        toastCanvasGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(1.1f);

        float elapsed = 0f;
        while (elapsed < 0.28f)
        {
            elapsed += Time.unscaledDeltaTime;
            toastCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / 0.28f);
            yield return null;
        }
        toastCanvasGroup.alpha = 0f;
        toastCanvasGroup.gameObject.SetActive(false);
        toastRoutine = null;
    }

    private void ClearSpawnedStorage()
    {
        for (int i = 0; i < spawnedStorageCards.Count; i++)
        {
            if (spawnedStorageCards[i] != null) Destroy(spawnedStorageCards[i]);
        }
        spawnedStorageCards.Clear();
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }
    }
}
