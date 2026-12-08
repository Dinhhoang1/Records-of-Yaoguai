using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static configuration asset for bag consumables, upgrade materials, fragments, and equipment.
/// </summary>
[CreateAssetMenu(fileName = "Item_", menuName = "Game Data/Item Data")]
public class ItemDataSO : ScriptableObject
{
    [Header("Identity")]
    public string itemId;
    public string itemName;
    public ItemCategory category = ItemCategory.Material;
    public HeroRarity rarity = HeroRarity.R;
    public Sprite icon;
    public int maxStack = 9999;
    [TextArea(2, 4)] public string description;

    [Header("Equipment Bonuses (if category == Equipment)")]
    public EquipmentSlotType equipSlot = EquipmentSlotType.None;
    public int bonusHp;
    public int bonusAtk;
    public int bonusDef;
    public int bonusSpd;

    [Header("Consumable Effects (if category == Consumable)")]
    public int staminaRestore;
    public int activityRestore;
    public long silverGrant;
    public long goldGrant;
    public long expGrant;

    [Header("Chest Rewards (if isChest == true)")]
    public bool isChest;
    public List<CampaignCatalogSO.RewardEntry> chestRewards = new List<CampaignCatalogSO.RewardEntry>();

    [Header("Fragment Settings (if category == Fragment)")]
    public string targetHeroId;
    public int requiredFragments = 50;

    public long GetEquipmentPower()
    {
        if (category != ItemCategory.Equipment)
        {
            return 0L;
        }
        return (bonusHp / 5L) + (bonusAtk * 2L) + (bonusDef * 2L) + (bonusSpd * 5L);
    }
}
