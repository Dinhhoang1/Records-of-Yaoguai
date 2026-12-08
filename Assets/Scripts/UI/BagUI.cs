using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Populates bagscreen using ItemRow.prefab from PlayerDataManager inventory
/// (including summon tickets / Chiêu Yêu Phiên), filtered by BagFilterTabUI.
/// </summary>
public class BagUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject itemRowPrefab;
    [SerializeField] private Transform contentRoot;
    [SerializeField] private BagFilterTabUI filterTabs;
    [SerializeField] private AudioClip useItemSound;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private GameObject emptyLabelGo;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshBag;
        if (filterTabs == null) filterTabs = GetComponent<BagFilterTabUI>();
        if (filterTabs != null) filterTabs.OnTabChanged += HandleTabChanged;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshBag;
        if (filterTabs != null) filterTabs.OnTabChanged -= HandleTabChanged;
    }

    private void Start()
    {
        ResolveReferences();
        RefreshBag();
    }

    private void ResolveReferences()
    {
        if (filterTabs == null) filterTabs = GetComponent<BagFilterTabUI>();

        if (contentRoot == null)
        {
            contentRoot = transform.Find("item Scroll View/Viewport/Content");
        }

        if (contentRoot != null)
        {
            var vlg = contentRoot.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.padding = new RectOffset(18, 18, 14, 14);
                vlg.spacing = 16f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
            }
        }

        Transform scrollTf = transform.Find("item Scroll View");
        if (scrollTf != null)
        {
            Transform bgFrame = scrollTf.Find("Image");
            Transform viewport = scrollTf.Find("Viewport");
            if (bgFrame != null && viewport != null && bgFrame.GetSiblingIndex() > viewport.GetSiblingIndex())
            {
                bgFrame.SetSiblingIndex(0);
                var frameImg = bgFrame.GetComponent<Image>();
                if (frameImg != null) frameImg.raycastTarget = false;
            }
        }
    }

    private void HandleTabChanged(int _)
    {
        RefreshBag();
    }

    public void RefreshBag()
    {
        ResolveReferences();
        if (contentRoot == null || itemRowPrefab == null)
        {
            return;
        }

        ClearSpawnedRows();

        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        var inventory = pdm?.Data?.inventory;

        var entries = new List<(InventoryItemData inv, ItemDataSO meta)>();
        var seenItemIds = new HashSet<string>();
        int tab = filterTabs != null ? filterTabs.ActiveTabIndex : 0;
        bool hasSummonTicket = false;

        if (inventory != null)
        {
            for (int i = 0; i < inventory.Count; i++)
            {
                var inv = inventory[i];
                if (inv == null || string.IsNullOrEmpty(inv.itemId) || inv.quantity <= 0) continue;

                var meta = db != null ? db.GetItem(inv.itemId) : null;
                if (!MatchesTab(tab, meta)) continue;

                if (inv.itemId == "item_summon_ticket") hasSummonTicket = true;
                seenItemIds.Add(inv.itemId);
                entries.Add((inv, meta));
            }
        }

        // Hiển thị cả các món trang bị đang được tướng mặc dù trong túi còn 0
        if (pdm?.Data?.ownedHeroes != null && db != null && (tab == 0 || tab == 1))
        {
            for (int i = 0; i < pdm.Data.ownedHeroes.Count; i++)
            {
                var owned = pdm.Data.ownedHeroes[i];
                if (owned == null) continue;
                string[] wornIds = { owned.weaponItemId, owned.armorItemId, owned.bootsItemId, owned.accessoryItemId };
                for (int w = 0; w < wornIds.Length; w++)
                {
                    string wornId = wornIds[w];
                    if (string.IsNullOrEmpty(wornId) || seenItemIds.Contains(wornId)) continue;
                    var meta = db.GetItem(wornId);
                    if (meta == null || !MatchesTab(tab, meta)) continue;

                    seenItemIds.Add(wornId);
                    entries.Add((new InventoryItemData { itemId = wornId, quantity = 0 }, meta));
                }
            }
        }

        // Always keep Chiêu Yêu Phiên visible in Tất Cả & Nguyên Liệu tabs even when count is 0
        if (!hasSummonTicket && (tab == 0 || tab == 2))
        {
            var ticketMeta = db != null ? db.GetItem("item_summon_ticket") : null;
            entries.Add((new InventoryItemData { itemId = "item_summon_ticket", quantity = 0 }, ticketMeta));
        }

        entries.Sort((a, b) => GetSortOrder(a.inv.itemId, a.meta).CompareTo(GetSortOrder(b.inv.itemId, b.meta)));

        if (entries.Count == 0)
        {
            ShowEmptyMessage();
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            SpawnItemRow(entries[i].inv, entries[i].meta);
        }
    }

    private static bool MatchesTab(int tabIndex, ItemDataSO meta)
    {
        if (tabIndex <= 0) return true; // Tất Cả
        if (meta == null) return tabIndex == 1;

        if (tabIndex == 1) // Vật Phẩm
        {
            return meta.category == ItemCategory.Consumable || meta.category == ItemCategory.Equipment;
        }

        // tabIndex == 2: Nguyên Liệu
        return meta.category == ItemCategory.Material || meta.category == ItemCategory.Fragment;
    }

    private static int GetSortOrder(string itemId, ItemDataSO meta)
    {
        if (itemId == "item_summon_ticket") return 0;
        if (itemId == "item_exp_pill") return 1;
        if (itemId == "item_break_stone") return 2;
        if (meta == null) return 99;
        return meta.category switch
        {
            ItemCategory.Consumable => 10,
            ItemCategory.Material => 20,
            ItemCategory.Equipment => 30,
            ItemCategory.Fragment => 40,
            _ => 50
        };
    }

    private void SpawnItemRow(InventoryItemData inv, ItemDataSO meta)
    {
        GameObject rowGo = Instantiate(itemRowPrefab, contentRoot, false);
        rowGo.name = $"ItemRow_{inv.itemId}";
        rowGo.SetActive(true);

        var rowRt = rowGo.GetComponent<RectTransform>();
        if (rowRt != null)
        {
            rowRt.sizeDelta = new Vector2(rowRt.sizeDelta.x, 184f);
        }

        // ItemSlot -> Frame (khungqua), Icon, Quantity
        Transform slotTf = rowGo.transform.Find("ItemSlot");
        if (slotTf != null)
        {
            var db = GameDatabase.Instance;
            Sprite frameSprite = db != null && db.rarityConfig != null
                ? db.rarityConfig.GetConfig(HeroRarity.R)?.itemFrameSprite
                : null;
            var slotBg = slotTf.GetComponent<Image>();
            if (slotBg != null && frameSprite != null)
            {
                slotBg.sprite = frameSprite;
                slotBg.color = Color.white;
            }

            var iconImg = slotTf.Find("Image")?.GetComponent<Image>();
            if (iconImg != null)
            {
                iconImg.sprite = meta != null ? meta.icon : null;
                iconImg.color = iconImg.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                iconImg.preserveAspect = true;
            }

            var qtyTmp = slotTf.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (qtyTmp != null)
            {
                qtyTmp.transform.SetAsLastSibling();
                List<string> owners = meta != null && meta.category == ItemCategory.Equipment
                    ? PlayerDataManager.EnsureInstance()?.GetEquippedHeroNames(inv.itemId)
                    : null;
                bool wornOnly = inv.quantity <= 0 && owners != null && owners.Count > 0;
                qtyTmp.text = wornOnly
                    ? "Đang mặc"
                    : (inv.quantity > 0 ? PlayerData.FormatCompactNumber(inv.quantity) : "0");
                qtyTmp.fontSize = wornOnly ? 26f : 36f;
                qtyTmp.enableAutoSizing = true;
                qtyTmp.fontSizeMin = 16f;
                qtyTmp.fontSizeMax = wornOnly ? 26f : 36f;
                qtyTmp.fontStyle = FontStyles.Bold;
                qtyTmp.color = wornOnly
                    ? new Color(1f, 0.85f, 0.35f, 1f)
                    : (inv.quantity > 0 ? Color.white : new Color(1f, 0.35f, 0.35f, 1f));
                qtyTmp.outlineWidth = 0.28f;
                qtyTmp.outlineColor = Color.black;
            }
        }

        // InfoGr -> NameText, DescText (expand width to fit full InfoGr area on cream row background)
        Transform infoTf = rowGo.transform.Find("InfoGr");
        if (infoTf != null)
        {
            var infoRt = infoTf.GetComponent<RectTransform>();
            if (infoRt != null)
            {
                infoRt.anchoredPosition = new Vector2(-6f, 0f);
                infoRt.sizeDelta = new Vector2(-336f, -24f);
            }

            var nameTmp = infoTf.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            if (nameTmp != null)
            {
                var rt = nameTmp.rectTransform;
                rt.anchorMin = new Vector2(0f, 0.58f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                nameTmp.text = meta != null ? meta.itemName : inv.itemId;
                nameTmp.fontSize = 38f;
                nameTmp.enableAutoSizing = true;
                nameTmp.fontSizeMin = 26f;
                nameTmp.fontSizeMax = 40f;
                nameTmp.fontStyle = FontStyles.Bold;
                nameTmp.alignment = TextAlignmentOptions.Left;
                nameTmp.color = GetItemTitleColor(meta);
                nameTmp.outlineWidth = 0f;
            }

            var descTmp = infoTf.Find("DescText")?.GetComponent<TextMeshProUGUI>();
            if (descTmp != null)
            {
                var rt = descTmp.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0.56f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                descTmp.text = BuildItemDescription(inv, meta);
                descTmp.richText = true;
                descTmp.fontSize = 28f;
                descTmp.enableAutoSizing = true;
                descTmp.fontSizeMin = 20f;
                descTmp.fontSizeMax = 29f;
                descTmp.alignment = TextAlignmentOptions.TopLeft;
                descTmp.color = new Color(0.28f, 0.25f, 0.22f, 1f);
                descTmp.outlineWidth = 0f;
            }
        }

        // UseButton
        Transform btnTf = rowGo.transform.Find("UseButton");
        if (btnTf != null)
        {
            ConfigureUseButton(btnTf, inv, meta);
        }

        spawnedRows.Add(rowGo);
    }

    private void ConfigureUseButton(Transform btnTf, InventoryItemData inv, ItemDataSO meta)
    {
        var btn = btnTf.GetComponent<Button>();
        var btnTmp = btnTf.GetComponentInChildren<TextMeshProUGUI>(true);
        if (btn == null) return;

        bool isSummonTicket = inv.itemId == "item_summon_ticket";
        bool isConsumable = meta != null && meta.category == ItemCategory.Consumable;
        bool isEquipment = meta != null && meta.category == ItemCategory.Equipment;
        bool isHeroMaterial = inv.itemId == "item_exp_pill" || inv.itemId == "item_break_stone";

        if (!isSummonTicket && !isConsumable && !isEquipment && !isHeroMaterial)
        {
            btnTf.gameObject.SetActive(false);
            return;
        }

        btnTf.gameObject.SetActive(true);
        var btnRt = btnTf.GetComponent<RectTransform>();
        if (btnRt != null)
        {
            btnRt.sizeDelta = new Vector2(150f, 68f);
        }
        btn.onClick.RemoveAllListeners();

        if (btnTmp != null)
        {
            btnTmp.color = Color.white;
            btnTmp.fontStyle = FontStyles.Bold;
            btnTmp.fontSize = 28f;
            btnTmp.enableAutoSizing = true;
            btnTmp.fontSizeMin = 20f;
            btnTmp.fontSizeMax = 30f;
            btnTmp.outlineWidth = 0.24f;
            btnTmp.outlineColor = Color.black;
        }

        if (isSummonTicket)
        {
            if (btnTmp != null) btnTmp.text = "Triệu hồi";
            btn.onClick.AddListener(() =>
            {
                PlayUseSound();
                SceneTransitionManager.LoadScene("sumscreen", 0.18f, 0.22f);
            });
        }
        else if (isConsumable)
        {
            if (btnTmp != null) btnTmp.text = meta.isChest ? "Mở" : "Dùng";
            string id = inv.itemId;
            btn.onClick.AddListener(() =>
            {
                PlayUseSound();
                PlayerDataManager.EnsureInstance()?.UseConsumableItem(id, 1);
            });
        }
        else if (isEquipment)
        {
            if (btnTmp != null) btnTmp.text = "Trang bị";
            btn.onClick.AddListener(() =>
            {
                PlayUseSound();
                var pdm = PlayerDataManager.EnsureInstance();
                if (pdm?.Data?.ownedHeroes != null && pdm.Data.ownedHeroes.Count > 0)
                {
                    HeroSelectionContext.SelectOwnedHero(pdm.Data.ownedHeroes[0]);
                    SceneTransitionManager.LoadScene("updatehero", 0.18f, 0.22f);
                }
                else
                {
                    SceneTransitionManager.LoadScene("heroscreen", 0.18f, 0.22f);
                }
            });
        }
        else
        {
            if (btnTmp != null) btnTmp.text = "Nâng cấp";
            btn.onClick.AddListener(() =>
            {
                PlayUseSound();
                SceneTransitionManager.LoadScene("heroscreen", 0.18f, 0.22f);
            });
        }
    }

    private static Color GetItemTitleColor(ItemDataSO meta)
    {
        if (meta == null) return new Color(0.16f, 0.14f, 0.12f, 1f);
        return meta.rarity switch
        {
            HeroRarity.SSR or HeroRarity.UR => new Color(0.68f, 0.19f, 0.04f, 1f), // Đỏ cam đậm (SSR/UR)
            HeroRarity.SR => new Color(0.42f, 0.14f, 0.62f, 1f),                   // Tím đậm (SR)
            HeroRarity.R => new Color(0.10f, 0.34f, 0.62f, 1f),                    // Xanh lam đậm (R)
            _ => new Color(0.18f, 0.13f, 0.09f, 1f)
        };
    }

    private static string BuildItemDescription(InventoryItemData inv, ItemDataSO meta)
    {
        if (meta != null && meta.category == ItemCategory.Equipment)
        {
            var owners = PlayerDataManager.EnsureInstance()?.GetEquippedHeroNames(inv.itemId);
            string ownerLine = owners != null && owners.Count > 0
                ? $"<color=#0E6B38><b>Đang mặc:</b> {string.Join(", ", owners)}</color>"
                : "<color=#6E655B><i>Chưa tướng nào mặc</i></color>";
            string baseDesc = !string.IsNullOrEmpty(meta.description)
                ? meta.description
                : $"Số lượng trong túi: {inv.quantity}";
            return $"{ownerLine}\n{baseDesc}";
        }

        return meta != null && !string.IsNullOrEmpty(meta.description)
            ? meta.description
            : $"Số lượng hiện có: {inv.quantity}";
    }

    private void ShowEmptyMessage()
    {
        emptyLabelGo = new GameObject("EmptyBagText", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = emptyLabelGo.GetComponent<RectTransform>();
        rt.SetParent(contentRoot, false);
        rt.sizeDelta = new Vector2(800f, 160f);

        var tmp = emptyLabelGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "Túi đồ hiện chưa có vật phẩm nào.";
        tmp.fontSize = 36f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.28f, 0.25f, 0.22f, 0.90f);
        tmp.outlineWidth = 0f;
        spawnedRows.Add(emptyLabelGo);
    }

    private void ClearSpawnedRows()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null) Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();
        emptyLabelGo = null;
    }

    private void PlayUseSound()
    {
        if (AudioManager.Instance != null && useItemSound != null)
        {
            AudioManager.Instance.PlaySFX(useItemSound);
        }
    }
}
