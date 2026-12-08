using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SummonPool", menuName = "Game Data/Summon Pool")]
public class SummonPoolSO : ScriptableObject
{
    [Serializable]
    public class PoolEntry
    {
        public string heroId;
        public HeroRarity rarity;
        public int weight = 100;
    }

    [Header("Cost & Pity")]
    public string ticketItemId = "item_summon_ticket";
    public int singlePullGoldCost = 200;
    public int tenPullGoldCost = 1800;
    public int pityGuaranteeCount = 30;

    [Header("Drop Rates")]
    [Range(0.01f, 1f)] public float fullHeroChance = 0.25f;
    public int[] fragmentDropAmounts = new[] { 1, 3, 5 };

    [Header("Banner Pool")]
    public List<PoolEntry> entries = new List<PoolEntry>();

    public bool ShouldDropFullHero(int currentPityCount)
    {
        if (currentPityCount + 1 >= Mathf.Max(1, pityGuaranteeCount))
        {
            return true;
        }
        float chance = fullHeroChance > 0f ? Mathf.Clamp01(fullHeroChance) : 0.25f;
        return UnityEngine.Random.value < chance;
    }

    public int RollFragmentDropAmount()
    {
        if (fragmentDropAmounts != null && fragmentDropAmounts.Length > 0)
        {
            return Mathf.Max(1, fragmentDropAmounts[UnityEngine.Random.Range(0, fragmentDropAmounts.Length)]);
        }

        int[] defaultCounts = { 1, 3, 5 };
        return defaultCounts[UnityEngine.Random.Range(0, defaultCounts.Length)];
    }

    public PoolEntry RollOne(int currentPityCount)
    {
        if (entries == null || entries.Count == 0)
        {
            return null;
        }

        bool forceHighRarity = currentPityCount + 1 >= Mathf.Max(1, pityGuaranteeCount);
        int totalWeight = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (forceHighRarity && e.rarity < HeroRarity.SSR)
            {
                continue;
            }
            totalWeight += Mathf.Max(1, e.weight);
        }

        if (totalWeight <= 0)
        {
            return entries[UnityEngine.Random.Range(0, entries.Count)];
        }

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int acc = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (forceHighRarity && e.rarity < HeroRarity.SSR)
            {
                continue;
            }
            acc += Mathf.Max(1, e.weight);
            if (roll < acc)
            {
                return e;
            }
        }

        return entries[0];
    }
}
