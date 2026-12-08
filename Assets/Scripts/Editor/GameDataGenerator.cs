using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-click Editor generator that builds ScriptableObject data assets under Assets/Resources/Data
/// and maps existing Sprites from Assets/AssetChuan.
/// </summary>
public static class GameDataGenerator
{
    private const string DataRoot = "Assets/Resources/Data";
    private const string HeroesDir = DataRoot + "/Heroes";
    private const string MonstersDir = DataRoot + "/Monsters";
    private const string ItemsDir = DataRoot + "/Items";

    [MenuItem("Tools/Game Data/Generate All Data Assets")]
    public static string GenerateAll()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder(DataRoot);
        EnsureFolder(HeroesDir);
        EnsureFolder(MonstersDir);
        EnsureFolder(ItemsDir);

        var heroes = GenerateHeroes();
        var monsters = GenerateMonsters();
        var items = GenerateItems();
        var shop = GenerateShopCatalog(items);
        var summon = GenerateSummonPool(heroes);
        var campaign = GenerateCampaignCatalog();
        GenerateGameDatabase(heroes, monsters, items, shop, summon, campaign);

        // Clear stale player_data.json so currentExp = 0 & combatPower = 0 apply cleanly
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"OK: Generated {heroes.Count} heroes, {monsters.Count} monsters, {items.Count} items, ShopCatalog, SummonPool, CampaignCatalog (15 chapters), and GameDatabase.";
    }

    private static List<MonsterDataSO> GenerateMonsters()
    {
        var specs = new (string id, string name, HeroFaction faction, MonsterTier tier, HeroRole role,
            int hp, int atk, int def, int spd, int hpLv, int atkLv, int defLv, float spdLv, float battleScale,
            string spritePath, string normalSkill, string rageSkill, string desc)[]
        {
            ("monster_lanyeu", "Lân Yêu", HeroFaction.Yeu, MonsterTier.Elite, HeroRole.Damage,
                2100, 220, 80, 64, 320, 26, 10, 0.40f, 1.42f,
                "Assets/AssetChuan/quai1.png",
                "Lân Trảo", "Lôi Nộ Xung Kích",
                "Boss Ải 5 — Hung thú Lân Yêu mang lôi hỏa, trấn giữ trung lộ các hồi."),
            ("monster_yeuco", "Yêu Cò", HeroFaction.Yeu, MonsterTier.Normal, HeroRole.Damage,
                750, 125, 42, 60, 130, 17, 6, 0.35f, 0.85f,
                "Assets/AssetChuan/quai2.png",
                "Thủy Tán Kích", "Linh Yến Loạn Vũ",
                "Quái thường — Yêu nữ điều khiển thủy linh và én nhỏ, ra đòn nhanh nhẹn."),
            ("monster_chuotquy", "Chuột Quỷ", HeroFaction.Quy, MonsterTier.Boss, HeroRole.Control,
                2800, 265, 100, 70, 420, 32, 12, 0.45f, 1.58f,
                "Assets/AssetChuan/quai3.png",
                "Phù Chú Trượng", "Ám Chú Bách Quỷ",
                "Boss Ải 10 — Lão yêu đội nón lá dùng bùa chú và trượng gỗ gọi âm khí."),
            ("monster_quytuong", "Quỷ Giáp Tướng", HeroFaction.Ma, MonsterTier.Boss, HeroRole.Tank,
                3200, 250, 125, 58, 450, 30, 14, 0.40f, 1.60f,
                "Assets/AssetChuan/quai4.png",
                "Hắc Thiết Trảm", "Ma Giáp Trấn Hồn",
                "Boss Ải 10 — Ma tướng mặc khải giáp đen vác đại đao, thủ dày sức trâu.")
        };

        var result = new List<MonsterDataSO>();
        foreach (var s in specs)
        {
            string assetPath = $"{MonstersDir}/{s.id}.asset";
            var so = LoadOrCreate<MonsterDataSO>(assetPath);
            so.monsterId = s.id;
            so.monsterName = s.name;
            so.faction = s.faction;
            so.tier = s.tier;
            so.role = s.role;
            so.baseHp = s.hp;
            so.baseAtk = s.atk;
            so.baseDef = s.def;
            so.baseSpd = s.spd;
            so.hpPerLevel = s.hpLv;
            so.atkPerLevel = s.atkLv;
            so.defPerLevel = s.defLv;
            so.spdPerLevel = s.spdLv;
            so.normalSkillName = s.normalSkill;
            so.rageSkillName = s.rageSkill;
            so.description = s.desc;
            so.sprite = LoadSprite(s.spritePath);
            so.battleScale = s.battleScale;
            EditorUtility.SetDirty(so);
            result.Add(so);
        }

        return result;
    }

    private static List<HeroDataSO> GenerateHeroes()
    {
        var specs = new (string id, string name, HeroFaction faction, HeroRarity rarity, HeroRole role,
            int hp, int atk, int def, int spd, string cardPath, string portraitPath, string desc)[]
        {
            // Yêu (7)
            ("hero_yeuho", "Yêu Hổ", HeroFaction.Yeu, HeroRarity.SSR, HeroRole.Damage, 2400, 340, 110, 68,
                "Assets/AssetChuan/Thetuong/Yêu/yeuho.png", "Assets/AssetChuan/yeu3-Photoroom.png",
                "Bạch Hổ yêu tộc hung mãnh, sát thương đơn mục tiêu cực cao."),
            ("hero_conhau", "Con Hẩu", HeroFaction.Yeu, HeroRarity.SR, HeroRole.Damage, 1950, 290, 95, 72,
                "Assets/AssetChuan/Thetuong/Yêu/conhau.png", "Assets/AssetChuan/yeu1-Photoroom.png",
                "Linh hầu nhanh nhẹn, ra đòn liên kích xé giáp đối thủ."),
            ("hero_hoyeu", "Hồ Yêu", HeroFaction.Yeu, HeroRarity.SSR, HeroRole.Control, 1850, 310, 88, 76,
                "Assets/AssetChuan/Thetuong/Yêu/hoyeu.png", "Assets/AssetChuan/yeu5-Photoroom.png",
                "Cửu Vĩ hồ mị hoặc chúng sinh, khống chế hàng sau."),
            ("hero_quancu", "Quận Cú", HeroFaction.Yeu, HeroRarity.SR, HeroRole.Tank, 2750, 215, 145, 58,
                "Assets/AssetChuan/Thetuong/Yêu/quancu.png", "Assets/AssetChuan/yeu7.png",
                "Thú cổ hộ thể, khiên chắn vững vàng cho tuyến đầu."),
            ("hero_ruayeu", "Rùa Yêu", HeroFaction.Yeu, HeroRarity.R, HeroRole.Tank, 2600, 185, 155, 50,
                "Assets/AssetChuan/Thetuong/Yêu/ruayeu.png", "Assets/AssetChuan/yeu2.png",
                "Huyền quy giáp dày, giảm sát thương gánh chịu."),
            ("hero_thantrung", "Thần Trùng", HeroFaction.Yeu, HeroRarity.SR, HeroRole.Support, 2000, 245, 105, 70,
                "Assets/AssetChuan/Thetuong/Yêu/thantrung.png", "Assets/AssetChuan/yeu6.png",
                "Linh trùng cổ đại, hồi phục và tăng tốc đồng đội."),
            ("hero_yeuke", "Yêu Kê", HeroFaction.Yeu, HeroRarity.R, HeroRole.Damage, 1750, 250, 82, 74,
                "Assets/AssetChuan/Thetuong/Yêu/yeuke.png", "Assets/AssetChuan/yeu4.png",
                "Kim kê báo hiểu, công kích nhanh vào mục tiêu thấp máu."),

            // Ma (3)
            ("hero_quanma", "Quan Ma", HeroFaction.Ma, HeroRarity.UR, HeroRole.Damage, 2650, 390, 120, 75,
                "Assets/AssetChuan/Thetuong/Ma/quanmacard.png", "Assets/AssetChuan/ma2.png",
                "Ma tôn tái thế, uy áp toàn chiến trường bằng ma hỏa."),
            ("hero_macay", "Ma Cây", HeroFaction.Ma, HeroRarity.SR, HeroRole.Tank, 2850, 210, 148, 54,
                "Assets/AssetChuan/Thetuong/Ma/macaycard.png", "Assets/AssetChuan/quy1.png",
                "Cổ mộc thành tinh, hút sinh lực địch để tự hồi phục."),
            ("hero_mamecon", "Ma Mẹ Con", HeroFaction.Ma, HeroRarity.SSR, HeroRole.Support, 2150, 285, 102, 71,
                "Assets/AssetChuan/Thetuong/Ma/mamecon.png", "Assets/AssetChuan/ma1.png",
                "Song hồn nương tựa, vừa trị liệu vừa tăng công cho đồng minh."),

            // Quỷ (3)
            ("hero_bachmuc", "Bách Mục Quỷ", HeroFaction.Quy, HeroRarity.SSR, HeroRole.Control, 2050, 325, 98, 78,
                "Assets/AssetChuan/Thetuong/Quỷ/bachmucquycard.png", "Assets/AssetChuan/quy3.png",
                "Trăm mắt nhìn thấu tử huyệt, gây choáng và giảm nộ địch."),
            ("hero_quydaxoa", "Quỷ Dạ Xoa", HeroFaction.Quy, HeroRarity.SR, HeroRole.Damage, 2100, 315, 95, 73,
                "Assets/AssetChuan/Thetuong/Quỷ/quydaxoa.png", "Assets/AssetChuan/quy4.png",
                "Dạ Xoa u minh, chém xuyên giáp gây sát thương bạo kích."),
            ("hero_quytannuong", "Quỷ Tân Nương", HeroFaction.Quy, HeroRarity.SSR, HeroRole.Control, 1980, 320, 92, 77,
                "Assets/AssetChuan/Thetuong/Quỷ/quytannuongcard.png", "Assets/AssetChuan/quy2.png",
                "Hồng y oán linh, nguyền rủa toàn đội hình địch.")
        };

        var result = new List<HeroDataSO>();
        foreach (var s in specs)
        {
            string assetPath = $"{HeroesDir}/{s.id}.asset";
            var so = LoadOrCreate<HeroDataSO>(assetPath);
            so.heroId = s.id;
            so.heroName = s.name;
            so.faction = s.faction;
            so.rarity = s.rarity;
            so.role = s.role;
            so.description = s.desc;
            so.baseHp = s.hp;
            so.baseAtk = s.atk;
            so.baseDef = s.def;
            so.baseSpd = s.spd;
            so.cardSprite = LoadSprite(s.cardPath);
            so.portraitSprite = LoadSprite(s.portraitPath) ?? so.cardSprite;
            so.avatarSprite = so.cardSprite ?? so.portraitSprite;
            EditorUtility.SetDirty(so);
            result.Add(so);
        }

        return result;
    }

    private static List<ItemDataSO> GenerateItems()
    {
        var specs = new (string id, string name, ItemCategory cat, HeroRarity rarity, EquipmentSlotType slot,
            int hp, int atk, int def, int spd, int stam, int act, long silver, long gold, string iconPath, string desc)[]
        {
            // Materials & Consumables
            ("item_summon_ticket", "Chiêu Yêu Phiên", ItemCategory.Material, HeroRarity.SSR, EquipmentSlotType.None,
                0, 0, 0, 0, 0, 0, 0, 0, "Assets/AssetChuan/ts_ft.png",
                "Dùng để triệu hồi Yêu Ma trong điện Triệu Hồi."),
            ("item_exp_pill", "Yêu Linh Đan", ItemCategory.Material, HeroRarity.R, EquipmentSlotType.None,
                0, 0, 0, 0, 0, 0, 0, 0, "Assets/AssetChuan/exp char.png",
                "Nguyên liệu tăng cấp Yêu Ma."),
            ("item_break_stone", "Đá Đột Phá", ItemCategory.Material, HeroRarity.SR, EquipmentSlotType.None,
                0, 0, 0, 0, 0, 0, 0, 0, "Assets/AssetChuan/breakstone.png",
                "Nguyên liệu đột phá cảnh giới Yêu Ma."),
            ("item_stamina_peach", "Tiên Đào", ItemCategory.Consumable, HeroRarity.SR, EquipmentSlotType.None,
                0, 0, 0, 0, 30, 0, 0, 0, "Assets/AssetChuan/theluc.png",
                "Dùng để hồi ngay 30 Thể lực."),
            ("item_activity_elixir", "Linh Lộ", ItemCategory.Consumable, HeroRarity.SR, EquipmentSlotType.None,
                0, 0, 0, 0, 0, 20, 0, 0, "Assets/AssetChuan/phapbao.png",
                "Dùng để hồi ngay 20 Hoạt lực."),
            ("item_silver_pouch", "Túi Bạc", ItemCategory.Consumable, HeroRarity.R, EquipmentSlotType.None,
                0, 0, 0, 0, 0, 0, 25000, 0, "Assets/AssetChuan/vangbac__base_res__money.png",
                "Mở ra nhận 25.000 Bạc."),

            // Equipment Tier 1 (R)
            ("equip_weapon_1", "Thanh Phong Kiếm", ItemCategory.Equipment, HeroRarity.R, EquipmentSlotType.Weapon,
                0, 120, 0, 4, 0, 0, 0, 0, "Assets/AssetChuan/vkset1@4x.png", "Vũ khí nhập môn tăng công."),
            ("equip_armor_1", "Thanh Văn Giáp", ItemCategory.Equipment, HeroRarity.R, EquipmentSlotType.Armor,
                600, 0, 45, 0, 0, 0, 0, 0, "Assets/AssetChuan/aoset1.png", "Chiến giáp cơ bản tăng HP và thủ."),
            ("equip_boots_1", "Vân Hành Hài", ItemCategory.Equipment, HeroRarity.R, EquipmentSlotType.Boots,
                220, 0, 18, 12, 0, 0, 0, 0, "Assets/AssetChuan/giayset1.png", "Hài nhẹ tăng tốc độ ra đòn."),
            ("equip_acc_1", "Linh Ngọc Bội", ItemCategory.Equipment, HeroRarity.R, EquipmentSlotType.Accessory,
                320, 45, 20, 4, 0, 0, 0, 0, "Assets/AssetChuan/daychuyenset1.png", "Ngọc bội tụ linh khí."),

            // Equipment Tier 2 (SR)
            ("equip_weapon_2", "Phá Thiên Kích", ItemCategory.Equipment, HeroRarity.SR, EquipmentSlotType.Weapon,
                0, 260, 0, 8, 0, 0, 0, 0, "Assets/AssetChuan/vkset2.png", "Thần kích rèn từ hỏa thiết."),
            ("equip_armor_2", "Huyền Thiết Khải", ItemCategory.Equipment, HeroRarity.SR, EquipmentSlotType.Armor,
                1300, 0, 95, 0, 0, 0, 0, 0, "Assets/AssetChuan/aoset2.png", "Giáp huyền thiết chống bạo kích."),
            ("equip_boots_2", "Truy Phong Ngoa", ItemCategory.Equipment, HeroRarity.SR, EquipmentSlotType.Boots,
                480, 0, 38, 24, 0, 0, 0, 0, "Assets/AssetChuan/giayset2.png", "Chiến ngoa lướt gió."),
            ("equip_acc_2", "U Minh Liên", ItemCategory.Equipment, HeroRarity.SR, EquipmentSlotType.Accessory,
                700, 95, 45, 8, 0, 0, 0, 0, "Assets/AssetChuan/daychuyenset2.png", "Pháp liên u minh gia tăng toàn diện."),

            // Equipment Tier 3 (SSR)
            ("equip_weapon_3", "Thiên Cương Đao", ItemCategory.Equipment, HeroRarity.SSR, EquipmentSlotType.Weapon,
                0, 520, 0, 14, 0, 0, 0, 0, "Assets/AssetChuan/vkset3.png", "Thần binh thượng cổ uy lực vô song."),
            ("equip_armor_3", "Long Lân Chiến Bào", ItemCategory.Equipment, HeroRarity.SSR, EquipmentSlotType.Armor,
                2600, 0, 190, 0, 0, 0, 0, 0, "Assets/AssetChuan/aoset3.png", "Chiến bào dệt từ vảy rồng."),
            ("equip_boots_3", "Lăng Ba Bộ", ItemCategory.Equipment, HeroRarity.SSR, EquipmentSlotType.Boots,
                950, 0, 75, 42, 0, 0, 0, 0, "Assets/AssetChuan/giayset3.png", "Thần hài đạp mây vượt gió."),
            ("equip_acc_3", "Chân Long Châu", ItemCategory.Equipment, HeroRarity.SSR, EquipmentSlotType.Accessory,
                1400, 190, 90, 15, 0, 0, 0, 0, "Assets/AssetChuan/longchauset1.png", "Long châu chí bảo chứa linh lực vô tận.")
        };

        var result = new List<ItemDataSO>();
        foreach (var s in specs)
        {
            string assetPath = $"{ItemsDir}/{s.id}.asset";
            var so = LoadOrCreate<ItemDataSO>(assetPath);
            so.itemId = s.id;
            so.itemName = s.name;
            so.category = s.cat;
            so.rarity = s.rarity;
            so.equipSlot = s.slot;
            so.bonusHp = s.hp;
            so.bonusAtk = s.atk;
            so.bonusDef = s.def;
            so.bonusSpd = s.spd;
            so.staminaRestore = s.stam;
            so.activityRestore = s.act;
            so.silverGrant = s.silver;
            so.goldGrant = s.gold;
            so.description = s.desc;
            so.icon = LoadSprite(s.iconPath);
            EditorUtility.SetDirty(so);
            result.Add(so);
        }

        return result;
    }

    private static ShopCatalogSO GenerateShopCatalog(List<ItemDataSO> items)
    {
        var catalog = LoadOrCreate<ShopCatalogSO>($"{DataRoot}/ShopCatalog.asset");
        catalog.itemOffers = new List<ShopCatalogSO.ShopOfferEntry>
        {
            new ShopCatalogSO.ShopOfferEntry { offerId = "shop_ticket", itemId = "item_summon_ticket", displayName = "Chiêu Yêu Phiên", grantQuantity = 1, currency = ShopCurrencyType.Gold, price = 200, dailyLimit = 20, overrideIcon = FindItemIcon(items, "item_summon_ticket") },
            new ShopCatalogSO.ShopOfferEntry { offerId = "shop_exp", itemId = "item_exp_pill", displayName = "Yêu Linh Đan x50", grantQuantity = 50, currency = ShopCurrencyType.Silver, price = 15000, dailyLimit = 10, overrideIcon = FindItemIcon(items, "item_exp_pill") },
            new ShopCatalogSO.ShopOfferEntry { offerId = "shop_stone", itemId = "item_break_stone", displayName = "Đá Đột Phá x10", grantQuantity = 10, currency = ShopCurrencyType.Gold, price = 120, dailyLimit = 10, overrideIcon = FindItemIcon(items, "item_break_stone") },
            new ShopCatalogSO.ShopOfferEntry { offerId = "shop_peach", itemId = "item_stamina_peach", displayName = "Tiên Đào", grantQuantity = 1, currency = ShopCurrencyType.Gold, price = 50, dailyLimit = 5, overrideIcon = FindItemIcon(items, "item_stamina_peach") },
            new ShopCatalogSO.ShopOfferEntry { offerId = "shop_elixir", itemId = "item_activity_elixir", displayName = "Linh Lộ", grantQuantity = 1, currency = ShopCurrencyType.Gold, price = 50, dailyLimit = 5, overrideIcon = FindItemIcon(items, "item_activity_elixir") },
            new ShopCatalogSO.ShopOfferEntry { offerId = "shop_silver", itemId = "item_silver_pouch", displayName = "Túi Bạc", grantQuantity = 1, currency = ShopCurrencyType.Gold, price = 40, dailyLimit = 10, overrideIcon = FindItemIcon(items, "item_silver_pouch") }
        };

        catalog.kbnPacks = new List<ShopCatalogSO.GiftPackEntry>
        {
            new ShopCatalogSO.GiftPackEntry { packId = "pack_60", packTitle = "60 KNB", goldAmount = 60, bonusGold = 60, priceLabel = "22.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_60.png"), isHot = false },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_300", packTitle = "300 KNB", goldAmount = 300, bonusGold = 300, priceLabel = "109.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_300.png"), isHot = false },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_680", packTitle = "680 KNB", goldAmount = 680, bonusGold = 680, priceLabel = "249.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_680.png"), isHot = true },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_1280", packTitle = "1280 KNB", goldAmount = 1280, bonusGold = 1280, priceLabel = "449.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_1280.png"), isHot = false },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_2880", packTitle = "2880 KNB", goldAmount = 2880, bonusGold = 2880, priceLabel = "999.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_2880.png"), isHot = false },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_5480", packTitle = "5480 KNB", goldAmount = 5480, bonusGold = 5480, priceLabel = "1.799.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_5480.png"), isHot = false },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_6480", packTitle = "6480 KNB", goldAmount = 6480, bonusGold = 6480, priceLabel = "2.199.000đ", icon = LoadSprite("Assets/AssetChuan/charge_new_res__icon_6480.png"), isHot = true }
        };

        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    [MenuItem("Tools/Game Data/Sync Summon Pool From Hero Assets")]
    public static string SyncSummonPoolFromHeroes()
    {
        var db = AssetDatabase.LoadAssetAtPath<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        if (db == null || db.heroes == null || db.summonPool == null)
        {
            return "ERR: GameDatabase or SummonPool not found.";
        }

        var heroMap = new Dictionary<string, HeroDataSO>();
        foreach (var h in db.heroes)
        {
            if (h != null && !string.IsNullOrEmpty(h.heroId))
            {
                heroMap[h.heroId] = h;
            }
        }

        if (db.summonPool.entries == null)
        {
            db.summonPool.entries = new List<SummonPoolSO.PoolEntry>();
        }

        foreach (var entry in db.summonPool.entries)
        {
            if (entry != null && heroMap.TryGetValue(entry.heroId, out var hero))
            {
                entry.rarity = hero.rarity;
                entry.weight = GetDefaultWeightForRarity(hero.rarity);
            }
        }

        EditorUtility.SetDirty(db.summonPool);
        AssetDatabase.SaveAssets();
        return "OK: Synced SummonPool rarities & weights from HeroDataSO assets.";
    }

    [MenuItem("Tools/Game Data/Sync Combat Skills (Safe - Keeps Rarities)")]
    public static string SyncCombatSkills()
    {
        int heroUpdated = 0;
        var heroSkills = new Dictionary<string, (SkillConfig normal, SkillConfig rage)>
        {
            ["hero_yeuho"] = (
                Skill("Hổ Trảo", "Cào xé 1 kẻ địch hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Bạch Hổ Phá Quân", "Lao kích gây 230% ATK và hút 30% sát thương thành HP.", SkillTargetType.SingleFront, 2.30f, SkillEffectType.Lifesteal, 1f, 0, 0.30f)),
            ["hero_conhau"] = (
                Skill("Linh Hầu Kích", "Tấn công nhanh 1 kẻ địch hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Loạn Côn Xé Giáp", "Liên kích gây 195% ATK và giảm 25% giáp trong 2 lượt.", SkillTargetType.SingleFront, 1.95f, SkillEffectType.DefenseBreak, 0.85f, 2, 0.25f)),
            ["hero_hoyeu"] = (
                Skill("Mị Hồn Ấn", "Bắn hồ hỏa vào 1 mục tiêu hàng sau gây 100% ATK.", SkillTargetType.SingleBack, 1.0f),
                Skill("Cửu Vĩ Mị Hoặc", "Tấn công toàn hàng sau 165% ATK, 60% tỉ lệ Choáng 1 lượt.", SkillTargetType.BackRow, 1.65f, SkillEffectType.Stun, 0.60f, 1, 0f)),
            ["hero_quancu"] = (
                Skill("Cổ Thú Chùy", "Đập mạnh 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Huyền Giáp Hộ Chủ", "Tạo khiên 25% ATK cho toàn đội trong 2 lượt.", SkillTargetType.AllAllies, 0f, SkillEffectType.Shield, 1f, 2, 0.25f)),
            ["hero_ruayeu"] = (
                Skill("Thiết Quy Đụng", "Húc 1 kẻ địch hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Bất Động Minh Giáp", "Gây 150% ATK lên hàng trước và tạo khiên 30% ATK.", SkillTargetType.FrontRow, 1.50f, SkillEffectType.Shield, 1f, 2, 0.30f)),
            ["hero_thantrung"] = (
                Skill("Linh Trùng Châm", "Tấn công 1 kẻ địch hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Thần Trùng Tế Thế", "Hồi 140% ATK sinh lực cho toàn đội và tăng 15% công.", SkillTargetType.AllAllies, 0f, SkillEffectType.Heal, 1f, 2, 1.40f)),
            ["hero_yeuke"] = (
                Skill("Kim Kê Mổ", "Đánh 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Phá Hiểu Trảm", "Truy kích mục tiêu thấp máu nhất gây 215% ATK.", SkillTargetType.SingleLowestHp, 2.15f)),
            ["hero_quanma"] = (
                Skill("Ma Hỏa Tiễn", "Đánh 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Địa Ngục Ma Viêm", "Phun ma hỏa toàn đội địch 165% ATK, gây Thiêu Đốt 2 lượt.", SkillTargetType.AllEnemies, 1.65f, SkillEffectType.Burn, 0.80f, 2, 0.35f)),
            ["hero_macay"] = (
                Skill("Độc Đằng Quất", "Quất rễ cây vào 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Huyết Thụ Hấp Tinh", "Gây 180% ATK và hút 45% sát thương hồi máu.", SkillTargetType.SingleFront, 1.80f, SkillEffectType.Lifesteal, 1f, 0, 0.45f)),
            ["hero_mamecon"] = (
                Skill("Oán Linh Khiển", "Đánh 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Song Hồn Cộng Hưởng", "Hồi 150% ATK cho đồng minh và tăng 20% công 2 lượt.", SkillTargetType.AllAllies, 0f, SkillEffectType.AttackBuff, 1f, 2, 0.20f)),
            ["hero_bachmuc"] = (
                Skill("Tà Nhãn Quang", "Bắn tia mắt vào 1 mục tiêu hàng sau gây 100% ATK.", SkillTargetType.SingleBack, 1.0f),
                Skill("Bách Mục Trấn Hồn", "Gây 150% ATK toàn đội địch, 55% tỉ lệ giảm 35 nộ.", SkillTargetType.AllEnemies, 1.50f, SkillEffectType.RageDrain, 0.55f, 0, 35f)),
            ["hero_quydaxoa"] = (
                Skill("Dạ Xoa Đao", "Chém 1 mục tiêu hàng sau gây 105% ATK.", SkillTargetType.SingleBack, 1.05f),
                Skill("U Minh Xuyên Giáp", "Chém chí mạng mục tiêu hàng sau 210% ATK, phá giáp 2 lượt.", SkillTargetType.SingleBack, 2.10f, SkillEffectType.DefenseBreak, 0.90f, 2, 0.30f)),
            ["hero_quytannuong"] = (
                Skill("Hồng Lệ Trảo", "Tấn công 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Oán Hồn Nguyền Rủa", "Gây 155% ATK toàn đội địch và Trúng Độc 2 lượt.", SkillTargetType.AllEnemies, 1.55f, SkillEffectType.Poison, 0.85f, 2, 0.35f))
        };

        foreach (var kv in heroSkills)
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>($"{HeroesDir}/{kv.Key}.asset");
            if (hero == null) continue;
            hero.maxRage = 100;
            hero.rageGainOnAttack = 50;
            hero.normalSkill = kv.Value.normal;
            hero.rageSkill = kv.Value.rage;
            hero.normalSkillName = kv.Value.normal.skillName;
            hero.normalSkillDesc = kv.Value.normal.description;
            hero.rageSkillName = kv.Value.rage.skillName;
            hero.rageSkillDesc = kv.Value.rage.description;
            hero.rageMultiplier = kv.Value.rage.damageMultiplier > 0f ? kv.Value.rage.damageMultiplier : 1.5f;
            EditorUtility.SetDirty(hero);
            heroUpdated++;
        }

        int monsterUpdated = 0;
        var monsterSkills = new Dictionary<string, (SkillConfig normal, SkillConfig rage)>
        {
            ["monster_lanyeu"] = (
                Skill("Lân Trảo", "Cào 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Lôi Nộ Xung Kích", "Tấn công hàng trước 175% ATK, 45% Choáng 1 lượt.", SkillTargetType.FrontRow, 1.75f, SkillEffectType.Stun, 0.45f, 1, 0f)),
            ["monster_yeuco"] = (
                Skill("Thủy Tán Kích", "Đánh 1 mục tiêu hàng trước gây 100% ATK.", SkillTargetType.SingleFront, 1.0f),
                Skill("Linh Yến Loạn Vũ", "Đánh mục tiêu thấp máu nhất gây 165% ATK.", SkillTargetType.SingleLowestHp, 1.65f)),
            ["monster_chuotquy"] = (
                Skill("Phù Chú Trượng", "Đánh 1 mục tiêu hàng sau gây 100% ATK.", SkillTargetType.SingleBack, 1.0f),
                Skill("Ám Chú Bách Quỷ", "Gây 145% ATK toàn đội và Trúng Độc 2 lượt.", SkillTargetType.AllEnemies, 1.45f, SkillEffectType.Poison, 0.75f, 2, 0.30f)),
            ["monster_quytuong"] = (
                Skill("Hắc Thiết Trảm", "Chém 1 mục tiêu hàng trước gây 105% ATK.", SkillTargetType.SingleFront, 1.05f),
                Skill("Ma Giáp Trấn Hồn", "Chém hàng trước 185% ATK và tạo khiên 25% ATK.", SkillTargetType.FrontRow, 1.85f, SkillEffectType.Shield, 1f, 2, 0.25f))
        };

        foreach (var kv in monsterSkills)
        {
            var monster = AssetDatabase.LoadAssetAtPath<MonsterDataSO>($"{MonstersDir}/{kv.Key}.asset");
            if (monster == null) continue;
            monster.maxRage = 100;
            monster.rageGainOnAttack = 50;
            monster.normalSkill = kv.Value.normal;
            monster.rageSkill = kv.Value.rage;
            monster.normalSkillName = kv.Value.normal.skillName;
            monster.normalSkillDesc = kv.Value.normal.description;
            monster.rageSkillName = kv.Value.rage.skillName;
            monster.rageSkillDesc = kv.Value.rage.description;
            monster.rageMultiplier = kv.Value.rage.damageMultiplier > 0f ? kv.Value.rage.damageMultiplier : 1.6f;
            EditorUtility.SetDirty(monster);
            monsterUpdated++;
        }

        AssetDatabase.SaveAssets();
        return $"OK: Updated combat skills on {heroUpdated} heroes and {monsterUpdated} monsters (rarities preserved).";
    }

    private static SkillConfig Skill(string name, string desc, SkillTargetType target, float mult,
        SkillEffectType effect = SkillEffectType.None, float chance = 0f, int duration = 0, float value = 0f)
    {
        return new SkillConfig
        {
            skillName = name,
            description = desc,
            targetType = target,
            damageMultiplier = mult,
            effectType = effect,
            effectChance = chance,
            effectDuration = duration,
            effectValue = value
        };
    }

    private static int GetDefaultWeightForRarity(HeroRarity rarity)
    {
        return rarity switch
        {
            HeroRarity.UR => 8,
            HeroRarity.SSR => 28,
            HeroRarity.SR => 90,
            _ => 160
        };
    }

    private static SummonPoolSO GenerateSummonPool(List<HeroDataSO> heroes)
    {
        var pool = LoadOrCreate<SummonPoolSO>($"{DataRoot}/SummonPool.asset");
        pool.ticketItemId = "item_summon_ticket";
        pool.singlePullGoldCost = 200;
        pool.tenPullGoldCost = 1800;
        pool.pityGuaranteeCount = 30;
        pool.entries = new List<SummonPoolSO.PoolEntry>();

        for (int i = 0; i < heroes.Count; i++)
        {
            var h = heroes[i];
            pool.entries.Add(new SummonPoolSO.PoolEntry
            {
                heroId = h.heroId,
                rarity = h.rarity,
                weight = GetDefaultWeightForRarity(h.rarity)
            });
        }

        EditorUtility.SetDirty(pool);
        return pool;
    }

    [MenuItem("Tools/Game Data/Regenerate 10 Campaign Maps Only")]
    public static string RegenerateCampaignCatalogOnly()
    {
        var catalog = GenerateCampaignCatalog();
        var db = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        db.campaignCatalog = catalog;
        db.BuildLookup();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        return $"OK: Generated {catalog.chapters.Count} campaign chapters (Map 2+ = 6 enemies/stage, Stage 5 & 10 boss in back row).";
    }

    private static CampaignCatalogSO GenerateCampaignCatalog()
    {
        var catalog = LoadOrCreate<CampaignCatalogSO>($"{DataRoot}/CampaignCatalog.asset");
        catalog.chapters = new List<CampaignCatalogSO.ChapterConfig>();

        Sprite yeuCo = LoadSprite("Assets/AssetChuan/quai2.png");
        Sprite lanYeu = LoadSprite("Assets/AssetChuan/quai1.png");
        Sprite chuotQuy = LoadSprite("Assets/AssetChuan/quai3.png");
        Sprite quyTuong = LoadSprite("Assets/AssetChuan/quai4.png");

        for (int ch = 1; ch <= 10; ch++)
        {
            var chapterCfg = new CampaignCatalogSO.ChapterConfig
            {
                chapterNumber = ch,
                chapterName = $"Hồi {ch}",
                stages = new List<CampaignCatalogSO.StageConfig>(),
                milestoneChests = new List<CampaignCatalogSO.MilestoneChestConfig>
                {
                    new CampaignCatalogSO.MilestoneChestConfig
                    {
                        requiredStars = 10,
                        goldReward = 0,
                        silverReward = 0,
                        itemRewards = new List<CampaignCatalogSO.RewardEntry>
                        {
                            new CampaignCatalogSO.RewardEntry { itemId = "item_break_stone", quantity = 200 }
                        }
                    },
                    new CampaignCatalogSO.MilestoneChestConfig
                    {
                        requiredStars = 20,
                        goldReward = 500,
                        silverReward = 0,
                        itemRewards = new List<CampaignCatalogSO.RewardEntry>()
                    },
                    new CampaignCatalogSO.MilestoneChestConfig
                    {
                        requiredStars = 30,
                        goldReward = 0,
                        silverReward = 0,
                        itemRewards = new List<CampaignCatalogSO.RewardEntry>
                        {
                            new CampaignCatalogSO.RewardEntry { itemId = "item_summon_ticket", quantity = 10 }
                        }
                    }
                }
            };

            for (int st = 1; st <= 10; st++)
            {
                bool isMidBoss = (st == 5);
                bool isFinalBoss = (st == 10);

                string midBossId = (ch % 2 == 1) ? "monster_lanyeu" : "monster_quytuong";
                string finalBossId = (ch % 2 == 1) ? "monster_chuotquy" : "monster_quytuong";
                string enemyName;
                Sprite icon;
                List<string> enemyList;

                if (isMidBoss)
                {
                    enemyName = midBossId == "monster_lanyeu" ? "Lân Yêu (Boss)" : "Quỷ Giáp Tướng (Boss)";
                    icon = midBossId == "monster_lanyeu" ? lanYeu : (quyTuong != null ? quyTuong : chuotQuy);
                    if (ch == 1)
                    {
                        // Map 1 stage 5: 4 enemies, Boss index 0 -> back row
                        enemyList = new List<string> { "monster_lanyeu", "monster_yeuco", "monster_yeuco", "monster_yeuco" };
                    }
                    else
                    {
                        // Maps 2..10 stage 5: 6 enemies, Boss index 0 -> back row
                        enemyList = new List<string>
                        {
                            midBossId,
                            "monster_quytuong",
                            "monster_lanyeu",
                            "monster_yeuco",
                            "monster_chuotquy",
                            "monster_yeuco"
                        };
                    }
                }
                else if (isFinalBoss)
                {
                    enemyName = finalBossId == "monster_chuotquy" ? "Chuột Quỷ (Boss)" : "Quỷ Giáp Tướng (Boss)";
                    icon = finalBossId == "monster_chuotquy" ? chuotQuy : (quyTuong != null ? quyTuong : chuotQuy);
                    // Stage 10 always 6 enemies, Boss index 0 -> back row
                    enemyList = new List<string>
                    {
                        finalBossId,
                        "monster_quytuong",
                        "monster_lanyeu",
                        "monster_lanyeu",
                        "monster_yeuco",
                        "monster_chuotquy"
                    };
                }
                else if (ch == 1)
                {
                    // Map 1 normal stages ramp smoothly 2 -> 5 enemies mixing all 4 monster types
                    if (st <= 2)
                    {
                        enemyName = st == 1 ? "Yêu Cò" : "Lân Yêu";
                        icon = st == 1 ? yeuCo : lanYeu;
                        enemyList = st == 1
                            ? new List<string> { "monster_yeuco", "monster_yeuco" }
                            : new List<string> { "monster_lanyeu", "monster_yeuco", "monster_yeuco" };
                    }
                    else if (st <= 4)
                    {
                        enemyName = st == 3 ? "Yêu Cò" : "Chuột Quỷ";
                        icon = st == 3 ? yeuCo : chuotQuy;
                        enemyList = new List<string> { "monster_lanyeu", "monster_yeuco", "monster_yeuco", "monster_chuotquy" };
                    }
                    else if (st <= 7)
                    {
                        enemyName = "Lân Yêu";
                        icon = lanYeu;
                        enemyList = new List<string> { "monster_lanyeu", "monster_lanyeu", "monster_yeuco", "monster_yeuco", "monster_chuotquy" };
                    }
                    else
                    {
                        enemyName = "Quỷ Giáp Tướng";
                        icon = quyTuong != null ? quyTuong : yeuCo;
                        enemyList = new List<string> { "monster_quytuong", "monster_lanyeu", "monster_yeuco", "monster_yeuco", "monster_chuotquy" };
                    }
                }
                else
                {
                    // Maps 2..10: ALWAYS 6 enemies mixing the 4 monster types cleanly
                    int pattern = (ch + st) % 3;
                    if (pattern == 0)
                    {
                        enemyName = "Quỷ Giáp Tướng";
                        icon = quyTuong != null ? quyTuong : chuotQuy;
                        enemyList = new List<string> { "monster_quytuong", "monster_lanyeu", "monster_yeuco", "monster_yeuco", "monster_chuotquy", "monster_yeuco" };
                    }
                    else if (pattern == 1)
                    {
                        enemyName = "Lân Yêu";
                        icon = lanYeu;
                        enemyList = new List<string> { "monster_lanyeu", "monster_quytuong", "monster_lanyeu", "monster_yeuco", "monster_chuotquy", "monster_chuotquy" };
                    }
                    else
                    {
                        enemyName = "Yêu Cò";
                        icon = yeuCo;
                        enemyList = new List<string> { "monster_quytuong", "monster_lanyeu", "monster_yeuco", "monster_lanyeu", "monster_chuotquy", "monster_yeuco" };
                    }
                }

                var drops = new List<CampaignCatalogSO.RewardEntry>
                {
                    new CampaignCatalogSO.RewardEntry { itemId = "item_exp_pill", quantity = isFinalBoss ? 1800 : (isMidBoss ? 1500 : 1200) },
                    new CampaignCatalogSO.RewardEntry { itemId = "item_break_stone", quantity = isFinalBoss ? 12 : (isMidBoss ? 6 : 3) }
                };

                long basePower = (ch - 1) * 9000L + st * 650L;
                long bossExtra = isFinalBoss ? 3000L : (isMidBoss ? 1400L : 0L);

                // Generous early EXP in Map 1 (~35k across 10 stages) to push player straight to Lv.25,
                // then steadier EXP in Maps 2..10 where post-Lv.25 curve slows leveling pace down.
                long expReward = ch == 1
                    ? (2200L + st * 220L + (isMidBoss || isFinalBoss ? 600L : 0L))
                    : (2200L + ch * 320L + st * 120L + (isFinalBoss ? 600L : (isMidBoss ? 300L : 0L)));

                chapterCfg.stages.Add(new CampaignCatalogSO.StageConfig
                {
                    stageNumber = st,
                    stageName = $"Hồi {ch} - Ải {st}",
                    bossName = enemyName,
                    icon = icon,
                    staminaCost = 5,
                    recommendedPower = basePower + bossExtra,
                    enemyMonsterIds = enemyList,
                    playerExpReward = expReward,
                    silverReward = 5000L * ch + st * 1500L,
                    firstClearGold = 0,
                    dropRewards = drops
                });
            }

            catalog.chapters.Add(chapterCfg);
        }

        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    private static void AssignSharedDatabaseSprites(GameDatabase db)
    {
        if (db == null) return;
        db.litStarSprite = LoadSprite("Assets/AssetChuan/saoheroandmap.png")
            ?? LoadSprite("Assets/AssetChuan/金色星星五角星游戏素材_爱给网_aigei_com.png");
        db.goldIconSprite = LoadSprite("Assets/AssetChuan/vangbac__base_res__yuanbao.png");
    }

    [MenuItem("Tools/Game Data/Sync Campaign Rewards & Stars (Safe)")]
    public static string SyncCampaignRewardsSafe()
    {
        EnsureFolder(DataRoot);
        var catalog = GenerateCampaignCatalog();
        var db = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        db.campaignCatalog = catalog;
        AssignSharedDatabaseSprites(db);
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        return $"OK: Updated CampaignCatalog (chapters={catalog.chapters.Count}, stamina=5, breakStone drops, litStar={(db.litStarSprite != null ? db.litStarSprite.name : "NULL")}).";
    }

    [MenuItem("Tools/Game Data/Sync Rarity, Monster & Boss Stats (Safe)")]
    public static string SyncRarityMonstersAndCampaignSafe()
    {
        EnsureFolder(DataRoot);
        SyncPart2Configs();

        var db = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        var rarityCfg = db.rarityConfig;

        int updatedHeroes = 0;
        var heroGuids = AssetDatabase.FindAssets("t:HeroDataSO", new[] { HeroesDir });
        foreach (string guid in heroGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>(path);
            if (hero == null || rarityCfg == null) continue;

            if (rarityCfg.ComputeHeroProfile(hero.rarity, hero.role,
                out int hp, out int atk, out int def, out int spd,
                out int hpLv, out int atkLv, out int defLv, out float spdLv))
            {
                hero.baseHp = hp;
                hero.baseAtk = atk;
                hero.baseDef = def;
                hero.baseSpd = spd;
                hero.hpPerLevel = hpLv;
                hero.atkPerLevel = atkLv;
                hero.defPerLevel = defLv;
                hero.spdPerLevel = spdLv;
                EditorUtility.SetDirty(hero);
                updatedHeroes++;
            }
        }

        var monsters = GenerateMonsters();
        db.monsters = monsters;
        var catalog = GenerateCampaignCatalog();
        db.campaignCatalog = catalog;
        AssignSharedDatabaseSprites(db);
        EditorUtility.SetDirty(db);

        SyncCombatSkills();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"OK: Updated {updatedHeroes} heroes (rarity preserved), {monsters.Count} monsters, and {catalog.chapters.Count} campaign chapters (Stage 5 & 10 solo big bosses).";
    }

    [MenuItem("Tools/Game Data/Sync Part 2 (Rarity & Upgrade Configs)")]
    public static string SyncPart2Configs()
    {
        EnsureFolder(DataRoot);

        var rarityCfg = LoadOrCreate<RarityConfigSO>($"{DataRoot}/RarityConfig.asset");
        Sprite rFrame = LoadSprite("Assets/AssetChuan/khung hero 3-Photoroom.png");
        Sprite srFrame = LoadSprite("Assets/AssetChuan/khung hero 2-Photoroom.png");
        Sprite ssrFrame = LoadSprite("Assets/AssetChuan/khung hero-Photoroom.png");
        Sprite itemFrame = LoadSprite("Assets/AssetChuan/khungqua.png")
            ?? LoadSprite("Assets/AssetChuan/khungvatpham.png");

        rarityCfg.entries = new List<RarityConfigSO.RarityEntry>
        {
            new RarityConfigSO.RarityEntry
            {
                rarity = HeroRarity.N,
                label = "N",
                primaryColor = new Color(0.65f, 0.68f, 0.72f, 1f),
                textColor = Color.white,
                cardFrameSprite = rFrame,
                itemFrameSprite = itemFrame,
                maxLevelCap = 100,
                baseHp = 1050, baseAtk = 155, baseDef = 60, baseSpd = 56,
                hpPerLevel = 55, atkPerLevel = 9, defPerLevel = 4, spdPerLevel = 0.35f,
                breakthroughBonusPerTier = 0.15f, starBonusPerStar = 0.10f
            },
            new RarityConfigSO.RarityEntry
            {
                rarity = HeroRarity.R,
                label = "R",
                primaryColor = new Color(0.24f, 0.78f, 0.74f, 1f),
                textColor = new Color(0.82f, 0.98f, 0.96f, 1f),
                cardFrameSprite = rFrame,
                itemFrameSprite = itemFrame,
                maxLevelCap = 100,
                baseHp = 1450, baseAtk = 215, baseDef = 82, baseSpd = 64,
                hpPerLevel = 75, atkPerLevel = 13, defPerLevel = 6, spdPerLevel = 0.45f,
                breakthroughBonusPerTier = 0.16f, starBonusPerStar = 0.11f
            },
            new RarityConfigSO.RarityEntry
            {
                rarity = HeroRarity.SR,
                label = "SR",
                primaryColor = new Color(0.70f, 0.38f, 0.95f, 1f),
                textColor = new Color(0.95f, 0.85f, 1f, 1f),
                cardFrameSprite = srFrame,
                itemFrameSprite = itemFrame,
                maxLevelCap = 100,
                baseHp = 2000, baseAtk = 300, baseDef = 112, baseSpd = 72,
                hpPerLevel = 110, atkPerLevel = 19, defPerLevel = 8, spdPerLevel = 0.55f,
                breakthroughBonusPerTier = 0.18f, starBonusPerStar = 0.12f
            },
            new RarityConfigSO.RarityEntry
            {
                rarity = HeroRarity.SSR,
                label = "SSR",
                primaryColor = new Color(1.00f, 0.68f, 0.16f, 1f),
                textColor = new Color(1.00f, 0.94f, 0.72f, 1f),
                cardFrameSprite = ssrFrame,
                itemFrameSprite = itemFrame,
                maxLevelCap = 100,
                baseHp = 2750, baseAtk = 410, baseDef = 150, baseSpd = 80,
                hpPerLevel = 150, atkPerLevel = 27, defPerLevel = 11, spdPerLevel = 0.65f,
                breakthroughBonusPerTier = 0.20f, starBonusPerStar = 0.14f
            },
            new RarityConfigSO.RarityEntry
            {
                rarity = HeroRarity.UR,
                label = "UR",
                primaryColor = new Color(1.00f, 0.28f, 0.22f, 1f),
                textColor = new Color(1.00f, 0.90f, 0.75f, 1f),
                cardFrameSprite = ssrFrame,
                itemFrameSprite = itemFrame,
                maxLevelCap = 100,
                baseHp = 3450, baseAtk = 510, baseDef = 185, baseSpd = 88,
                hpPerLevel = 190, atkPerLevel = 34, defPerLevel = 14, spdPerLevel = 0.75f,
                breakthroughBonusPerTier = 0.22f, starBonusPerStar = 0.16f
            }
        };
        EditorUtility.SetDirty(rarityCfg);

        var upgradeCfg = LoadOrCreate<HeroUpgradeConfigSO>($"{DataRoot}/HeroUpgradeConfig.asset");
        upgradeCfg.levelUpItemId = "item_exp_pill";
        upgradeCfg.baseExpItemCost = 30;
        upgradeCfg.expItemCostPerLevel = 15;
        upgradeCfg.baseLevelSilverCost = 0;
        upgradeCfg.silverCostPerLevel = 0;
        upgradeCfg.maxHeroLevel = 100;
        upgradeCfg.levelCapBonusPerStar = 20;
        upgradeCfg.maxBreakthroughTier = 10;
        upgradeCfg.breakthroughTiers = new List<HeroUpgradeConfigSO.BreakthroughTierCost>();
        for (int tier = 1; tier <= 10; tier++)
        {
            upgradeCfg.breakthroughTiers.Add(new HeroUpgradeConfigSO.BreakthroughTierCost
            {
                targetTier = tier,
                requiredHeroLevel = tier * 20,
                materialItemId = "item_break_stone",
                materialCost = 15 * tier,
                silverCost = 0L
            });
        }

        upgradeCfg.maxStarLevel = 5;
        upgradeCfg.starUpTiers = new List<HeroUpgradeConfigSO.StarUpTierCost>();
        for (int star = 1; star <= 5; star++)
        {
            int idx = star - 1;
            upgradeCfg.starUpTiers.Add(new HeroUpgradeConfigSO.StarUpTierCost
            {
                targetStar = star,
                fragmentCost = 30 + idx * 60,
                silverCost = 5000L * star
            });
        }
        EditorUtility.SetDirty(upgradeCfg);

        var db = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        db.rarityConfig = rarityCfg;
        db.upgradeConfig = upgradeCfg;
        db.BuildLookup();
        EditorUtility.SetDirty(db);

        AssetDatabase.SaveAssets();
        return $"OK: Generated Part 2 configs (Rarity entries={rarityCfg.entries.Count}, Breakthrough={upgradeCfg.breakthroughTiers.Count}, StarUp={upgradeCfg.starUpTiers.Count}).";
    }

    [MenuItem("Tools/Game Data/Sync Part 3 (Fragments & Chests)")]
    public static string SyncPart3Items()
    {
        EnsureFolder(DataRoot);
        EnsureFolder(ItemsDir);

        var db = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        if (db.items == null) db.items = new List<ItemDataSO>();

        var generated = new List<ItemDataSO>();

        // 1. 13 Hero Fragment items synced from live HeroDataSO assets (preserving rarities!)
        int fragCount = 0;
        if (db.heroes != null)
        {
            for (int i = 0; i < db.heroes.Count; i++)
            {
                var hero = db.heroes[i];
                if (hero == null || string.IsNullOrEmpty(hero.heroId)) continue;

                string shortSlug = hero.heroId.StartsWith("hero_") ? hero.heroId.Substring(5) : hero.heroId;
                string fragId = $"frag_{shortSlug}";
                var so = LoadOrCreate<ItemDataSO>($"{ItemsDir}/{fragId}.asset");
                so.itemId = fragId;
                so.itemName = $"Mảnh {hero.heroName}";
                so.category = ItemCategory.Fragment;
                so.rarity = hero.rarity;
                so.equipSlot = EquipmentSlotType.None;
                so.targetHeroId = hero.heroId;
                so.requiredFragments = hero.rarity switch
                {
                    HeroRarity.UR => 80,
                    HeroRarity.SSR => 60,
                    HeroRarity.SR => 40,
                    _ => 20
                };
                so.icon = hero.cardSprite != null ? hero.cardSprite : hero.portraitSprite;
                so.description = $"Mảnh hồn {hero.heroName} ({hero.rarity}). Dùng {so.requiredFragments} mảnh để ghép tướng hoặc tăng sao.";
                EditorUtility.SetDirty(so);
                generated.Add(so);
                fragCount++;
            }
        }

        // 2. 3 Consumable Reward Chests
        Sprite starterChestIcon = LoadSprite("Assets/AssetChuan/open_chest_reward.png");
        Sprite equipChestIcon = LoadSprite("Assets/AssetChuan/宝箱 游戏道具 游戏UI图标8_爱给网_aigei_com.png") ?? starterChestIcon;

        var starterChest = LoadOrCreate<ItemDataSO>($"{ItemsDir}/chest_starter.asset");
        starterChest.itemId = "chest_starter";
        starterChest.itemName = "Rương Tân Thủ";
        starterChest.category = ItemCategory.Consumable;
        starterChest.rarity = HeroRarity.SR;
        starterChest.equipSlot = EquipmentSlotType.None;
        starterChest.isChest = true;
        starterChest.silverGrant = 10000;
        starterChest.goldGrant = 50;
        starterChest.chestRewards = new List<CampaignCatalogSO.RewardEntry>
        {
            new CampaignCatalogSO.RewardEntry { itemId = "item_exp_pill", quantity = 30 },
            new CampaignCatalogSO.RewardEntry { itemId = "item_break_stone", quantity = 10 },
            new CampaignCatalogSO.RewardEntry { itemId = "item_summon_ticket", quantity = 2 }
        };
        starterChest.icon = starterChestIcon;
        starterChest.description = "Mở nhận 10.000 Bạc, 50 KNB, 30 Yêu Linh Đan, 10 Đá Đột Phá và 2 Chiêu Yêu Phiên.";
        EditorUtility.SetDirty(starterChest);
        generated.Add(starterChest);

        var equipChestR = LoadOrCreate<ItemDataSO>($"{ItemsDir}/chest_equip_r.asset");
        equipChestR.itemId = "chest_equip_r";
        equipChestR.itemName = "Rương Trang Bị Lam";
        equipChestR.category = ItemCategory.Consumable;
        equipChestR.rarity = HeroRarity.R;
        equipChestR.equipSlot = EquipmentSlotType.None;
        equipChestR.isChest = true;
        equipChestR.silverGrant = 0;
        equipChestR.goldGrant = 0;
        equipChestR.chestRewards = new List<CampaignCatalogSO.RewardEntry>
        {
            new CampaignCatalogSO.RewardEntry { itemId = "equip_weapon_1", quantity = 1 },
            new CampaignCatalogSO.RewardEntry { itemId = "equip_armor_1", quantity = 1 },
            new CampaignCatalogSO.RewardEntry { itemId = "equip_boots_1", quantity = 1 },
            new CampaignCatalogSO.RewardEntry { itemId = "equip_acc_1", quantity = 1 }
        };
        equipChestR.icon = equipChestIcon;
        equipChestR.description = "Mở nhận trọn bộ 4 trang bị phẩm R (Kiếm, Giáp, Hài, Ngọc Bội).";
        EditorUtility.SetDirty(equipChestR);
        generated.Add(equipChestR);

        var equipChestSR = LoadOrCreate<ItemDataSO>($"{ItemsDir}/chest_equip_sr.asset");
        equipChestSR.itemId = "chest_equip_sr";
        equipChestSR.itemName = "Rương Trang Bị Tím";
        equipChestSR.category = ItemCategory.Consumable;
        equipChestSR.rarity = HeroRarity.SR;
        equipChestSR.equipSlot = EquipmentSlotType.None;
        equipChestSR.isChest = true;
        equipChestSR.silverGrant = 0;
        equipChestSR.goldGrant = 0;
        equipChestSR.chestRewards = new List<CampaignCatalogSO.RewardEntry>
        {
            new CampaignCatalogSO.RewardEntry { itemId = "equip_weapon_2", quantity = 1 },
            new CampaignCatalogSO.RewardEntry { itemId = "equip_armor_2", quantity = 1 },
            new CampaignCatalogSO.RewardEntry { itemId = "equip_boots_2", quantity = 1 },
            new CampaignCatalogSO.RewardEntry { itemId = "equip_acc_2", quantity = 1 }
        };
        equipChestSR.icon = equipChestIcon;
        equipChestSR.description = "Mở nhận trọn bộ 4 trang bị phẩm SR (Đao, Khải, Ngoa, Liên).";
        EditorUtility.SetDirty(equipChestSR);
        generated.Add(equipChestSR);

        // Register all generated items into db.items without duplicating existing IDs
        var seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < db.items.Count; i++)
        {
            if (db.items[i] != null && !string.IsNullOrEmpty(db.items[i].itemId))
            {
                seen.Add(db.items[i].itemId);
            }
        }
        for (int i = 0; i < generated.Count; i++)
        {
            if (generated[i] != null && !seen.Contains(generated[i].itemId))
            {
                db.items.Add(generated[i]);
                seen.Add(generated[i].itemId);
            }
        }

        db.BuildLookup();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        return $"OK: Generated Part 3 items (fragments={fragCount}, chests=3, totalDbItems={db.items.Count}).";
    }

    private static void GenerateGameDatabase(
        List<HeroDataSO> heroes,
        List<MonsterDataSO> monsters,
        List<ItemDataSO> items,
        ShopCatalogSO shop,
        SummonPoolSO summon,
        CampaignCatalogSO campaign)
    {
        var db = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset");
        db.heroes = heroes;
        db.monsters = monsters;
        db.items = items;
        db.shopCatalog = shop;
        db.summonPool = summon;
        db.campaignCatalog = campaign;
        db.BuildLookup();
        EditorUtility.SetDirty(db);
    }

    private static Sprite FindItemIcon(List<ItemDataSO> items, string itemId)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].itemId == itemId)
            {
                return items[i].icon;
            }
        }
        return null;
    }

    private static Sprite LoadSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (existing != null)
        {
            return existing;
        }
        var created = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(created, assetPath);
        return created;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }
        string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
        string name = Path.GetFileName(folderPath);
        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
        {
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
