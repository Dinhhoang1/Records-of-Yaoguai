using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Runtime save record for an owned hero instance and its upgrades/equipment.
/// </summary>
[Serializable]
public class OwnedHeroData
{
    public string instanceId;
    public string heroId;
    public int level = 1;
    public int breakthroughTier = 0;
    public int starLevel = 0;
    public string weaponItemId;
    public string armorItemId;
    public string bootsItemId;
    public string accessoryItemId;
}

/// <summary>
/// Runtime save record for a stacked item or equipment in the player's bag.
/// </summary>
[Serializable]
public class InventoryItemData
{
    public string itemId;
    public int quantity;
}

/// <summary>
/// Runtime save record tracking total purchases per shop offer (used for tiered pricing).
/// </summary>
[Serializable]
public class ShopPurchaseRecord
{
    public string offerId;
    public int count;
}

/// <summary>
/// Runtime save record for chapter unlock state, per-stage stars (1..10), and milestone chests (10/20/30).
/// </summary>
[Serializable]
public class ChapterProgressData
{
    public int chapterNumber = 1;
    public bool unlocked = false;
    public int[] stageStars = new int[10];
    public bool[] claimedChests = new bool[3];
}

/// <summary>
/// Serializable player profile, currency, stamina, hero roster, bag inventory, and campaign save state.
/// </summary>
[Serializable]
public class PlayerData
{
    public string playerName = "Yêu Sư";
    public bool hasCompletedStarterSetup = false;
    public int level = 1;
    public long currentExp = 0;
    public int vipLevel = 0;
    public long combatPower = 0;

    public int stamina = 100;
    public int maxStamina = 100;
    public long lastStaminaRegenUtcTicks;

    public int activity = 60;
    public int maxActivity = 60;
    public long lastActivityRegenUtcTicks;

    public long silver = 50000;
    public long gold = 500;

    public int summonPityCount = 0;
    public List<OwnedHeroData> ownedHeroes = new List<OwnedHeroData>();
    public List<string> claimedCodexHeroIds = new List<string>();
    public string[] formationSlots = new string[6];
    public List<InventoryItemData> inventory = new List<InventoryItemData>();
    public List<ShopPurchaseRecord> shopPurchases = new List<ShopPurchaseRecord>();
    public List<ChapterProgressData> campaignChapters = new List<ChapterProgressData>();

    public static readonly int[] FormationSlotUnlockLevels = { 1, 5, 10, 15, 20, 25 };

    public static int GetFormationSlotUnlockLevel(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= FormationSlotUnlockLevels.Length)
        {
            return 999;
        }
        return FormationSlotUnlockLevels[slotIndex];
    }

    public bool IsFormationSlotUnlocked(int slotIndex)
    {
        return level >= GetFormationSlotUnlockLevel(slotIndex);
    }

    public static long GetExpRequiredForLevel(int targetLevel)
    {
        int lv = Math.Max(1, targetLevel);
        if (lv < 25)
        {
            // Fast early progression so players reach Lv.25 quickly and unlock all 6 formation slots
            return 100L * lv;
        }

        // Slower progression curve after Lv.25
        long over = lv - 24;
        return 2500L + over * 1000L + over * (over - 1L) * 350L;
    }

    public static string FormatCompactNumber(long value)
    {
        if (value >= 100_000_000L)
        {
            double uc = value / 100_000_000.0;
            return $"{uc.ToString("0.##", CultureInfo.InvariantCulture)} ức";
        }

        if (value >= 100_000L)
        {
            double van = value / 10_000.0;
            return $"{van.ToString("0.#", CultureInfo.InvariantCulture)} vạn";
        }

        return value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
    }

    public static PlayerData CreateDefault()
    {
        long nowTicks = DateTime.UtcNow.Ticks;
        var data = new PlayerData
        {
            lastStaminaRegenUtcTicks = nowTicks,
            lastActivityRegenUtcTicks = nowTicks,
            formationSlots = new string[6],
            inventory = new List<InventoryItemData>
            {
                new InventoryItemData { itemId = "item_exp_pill", quantity = 100 },
                new InventoryItemData { itemId = "item_break_stone", quantity = 20 },
                new InventoryItemData { itemId = "equip_weapon_1", quantity = 1 },
                new InventoryItemData { itemId = "equip_armor_1", quantity = 1 },
                new InventoryItemData { itemId = "equip_boots_1", quantity = 1 },
                new InventoryItemData { itemId = "equip_acc_1", quantity = 1 }
            },
            campaignChapters = new List<ChapterProgressData>
            {
                new ChapterProgressData { chapterNumber = 1, unlocked = true }
            }
        };
        return data;
    }
}
