using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central cost & requirement tables for hero Level Up, Breakthrough, and Star Up.
/// </summary>
[CreateAssetMenu(fileName = "HeroUpgradeConfig", menuName = "Game Data/Hero Upgrade Config")]
public class HeroUpgradeConfigSO : ScriptableObject
{
    [Serializable]
    public class BreakthroughTierCost
    {
        public int targetTier = 1;
        public int requiredHeroLevel = 10;
        public string materialItemId = "item_break_stone";
        public int materialCost = 5;
        public long silverCost = 0;
    }

    [Serializable]
    public class StarUpTierCost
    {
        public int targetStar = 1;
        public int fragmentCost = 30;
        public long silverCost = 5000;
    }

    [Header("Level Up Formula")]
    public string levelUpItemId = "item_exp_pill";
    public int baseExpItemCost = 30;
    public int expItemCostPerLevel = 15;
    public long baseLevelSilverCost = 0;
    public long silverCostPerLevel = 0;
    public int maxHeroLevel = 100;
    public int levelCapBonusPerStar = 20;

    [Header("Breakthrough Table (Tier 1..10, every 20 levels)")]
    public int maxBreakthroughTier = 10;
    public List<BreakthroughTierCost> breakthroughTiers = new List<BreakthroughTierCost>();

    [Header("Star Up Table (Star 1..5)")]
    public int maxStarLevel = 5;
    public List<StarUpTierCost> starUpTiers = new List<StarUpTierCost>();

    public int GetEffectiveMaxLevel(int starLevel)
    {
        int baseCap = maxHeroLevel > 0 ? maxHeroLevel : 100;
        int perStar = levelCapBonusPerStar > 0 ? levelCapBonusPerStar : 20;
        return baseCap + Mathf.Clamp(starLevel, 0, Mathf.Max(1, maxStarLevel)) * perStar;
    }

    public bool GetLevelUpCost(int currentLevel, out string itemId, out int itemCost, out long silverCost, int overrideMaxLevel = -1)
    {
        itemId = string.IsNullOrEmpty(levelUpItemId) ? "item_exp_pill" : levelUpItemId;
        int effectiveMax = overrideMaxLevel > 0 ? overrideMaxLevel : maxHeroLevel;
        if (currentLevel >= effectiveMax)
        {
            itemCost = 0;
            silverCost = 0;
            return false;
        }

        int lvOffset = Mathf.Max(0, currentLevel - 1);
        itemCost = Mathf.Max(1, baseExpItemCost + lvOffset * expItemCostPerLevel);
        silverCost = Math.Max(0L, baseLevelSilverCost + lvOffset * silverCostPerLevel);
        return true;
    }

    public bool GetBreakthroughCost(int currentTier, out int requiredHeroLevel, out string itemId, out int stoneCost, out long silverCost)
    {
        int nextTier = currentTier + 1;
        if (nextTier > maxBreakthroughTier)
        {
            requiredHeroLevel = 0;
            itemId = "item_break_stone";
            stoneCost = 0;
            silverCost = 0;
            return false;
        }

        if (breakthroughTiers != null)
        {
            for (int i = 0; i < breakthroughTiers.Count; i++)
            {
                var row = breakthroughTiers[i];
                if (row != null && row.targetTier == nextTier)
                {
                    requiredHeroLevel = Mathf.Max(1, row.requiredHeroLevel);
                    itemId = string.IsNullOrEmpty(row.materialItemId) ? "item_break_stone" : row.materialItemId;
                    stoneCost = Mathf.Max(1, row.materialCost);
                    silverCost = Math.Max(0L, row.silverCost);
                    return true;
                }
            }
        }

        requiredHeroLevel = nextTier * 20;
        itemId = "item_break_stone";
        stoneCost = 15 * nextTier;
        silverCost = 0L;
        return true;
    }

    public bool GetStarUpCost(int currentStar, out int fragmentCost, out long silverCost)
    {
        int nextStar = currentStar + 1;
        if (currentStar < 0 || nextStar > maxStarLevel)
        {
            fragmentCost = 0;
            silverCost = 0;
            return false;
        }

        if (starUpTiers != null)
        {
            for (int i = 0; i < starUpTiers.Count; i++)
            {
                var row = starUpTiers[i];
                if (row != null && row.targetStar == nextStar)
                {
                    fragmentCost = Mathf.Max(1, row.fragmentCost);
                    silverCost = Math.Max(0L, row.silverCost);
                    return true;
                }
            }
        }

        fragmentCost = 30 + Mathf.Max(0, currentStar) * 60;
        silverCost = 5000L * nextStar;
        return true;
    }
}
