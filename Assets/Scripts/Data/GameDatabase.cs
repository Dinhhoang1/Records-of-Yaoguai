using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central static data registry loaded from Resources/Data/GameDatabase.
/// Holds all Hero, Item, Shop, Summon, and Campaign ScriptableObjects.
/// </summary>
[CreateAssetMenu(fileName = "GameDatabase", menuName = "Game Data/Game Database")]
public class GameDatabase : ScriptableObject
{
    private const string ResourcePath = "Data/GameDatabase";

    private static GameDatabase cachedInstance;

    public static GameDatabase Instance
    {
        get
        {
            if (cachedInstance == null)
            {
                cachedInstance = Resources.Load<GameDatabase>(ResourcePath);
                if (cachedInstance != null)
                {
                    cachedInstance.BuildLookup();
                }
            }
            return cachedInstance;
        }
    }

    [Header("Shared UI Sprites")]
    public Sprite litStarSprite;
    public Sprite goldIconSprite;

    [Header("Level Up Popup Assets")]
    public AudioClip levelUpSfx;
    public AudioClip uiClickSfx;
    public TMPro.TMP_FontAsset uiFont;
    public Sprite levelUpFrameSprite;
    public Sprite levelUpBannerSprite;
    public Sprite levelUpBadgeFrameSprite;
    public Sprite levelUpDividerSprite;
    public Sprite levelUpStaminaSprite;
    public Sprite levelUpFormationSprite;
    public Sprite levelUpGlowSprite;

    [Header("Catalogs")]
    public List<HeroDataSO> heroes = new List<HeroDataSO>();
    public List<MonsterDataSO> monsters = new List<MonsterDataSO>();
    public List<ItemDataSO> items = new List<ItemDataSO>();
    public ShopCatalogSO shopCatalog;
    public SummonPoolSO summonPool;
    public CampaignCatalogSO campaignCatalog;
    public RarityConfigSO rarityConfig;
    public HeroUpgradeConfigSO upgradeConfig;

    private Dictionary<string, HeroDataSO> heroMap;
    private Dictionary<string, MonsterDataSO> monsterMap;
    private Dictionary<string, ItemDataSO> itemMap;

    private void OnEnable()
    {
        BuildLookup();
    }

    public void BuildLookup()
    {
        heroMap = new Dictionary<string, HeroDataSO>(StringComparer.OrdinalIgnoreCase);
        if (heroes != null)
        {
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                if (h != null && !string.IsNullOrEmpty(h.heroId))
                {
                    heroMap[h.heroId] = h;
                }
            }
        }

        monsterMap = new Dictionary<string, MonsterDataSO>(StringComparer.OrdinalIgnoreCase);
        if (monsters != null)
        {
            for (int i = 0; i < monsters.Count; i++)
            {
                var m = monsters[i];
                if (m != null && !string.IsNullOrEmpty(m.monsterId))
                {
                    monsterMap[m.monsterId] = m;
                }
            }
        }

        itemMap = new Dictionary<string, ItemDataSO>(StringComparer.OrdinalIgnoreCase);
        if (items != null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it != null && !string.IsNullOrEmpty(it.itemId))
                {
                    itemMap[it.itemId] = it;
                }
            }
        }
    }

    public HeroDataSO GetHero(string heroId)
    {
        if (string.IsNullOrEmpty(heroId))
        {
            return null;
        }
        if (heroMap == null)
        {
            BuildLookup();
        }
        return heroMap.TryGetValue(heroId, out var hero) ? hero : null;
    }

    public MonsterDataSO GetMonster(string monsterId)
    {
        if (string.IsNullOrEmpty(monsterId))
        {
            return null;
        }
        if (monsterMap == null)
        {
            BuildLookup();
        }
        return monsterMap.TryGetValue(monsterId, out var monster) ? monster : null;
    }

    public List<HeroDataSO> GetHeroesByFaction(HeroFaction faction)
    {
        var result = new List<HeroDataSO>();
        if (heroes == null)
        {
            return result;
        }
        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i] != null && heroes[i].faction == faction)
            {
                result.Add(heroes[i]);
            }
        }
        return result;
    }

    public ItemDataSO GetItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
        {
            return null;
        }
        if (itemMap == null)
        {
            BuildLookup();
        }
        return itemMap.TryGetValue(itemId, out var item) ? item : null;
    }

    public List<ItemDataSO> GetItemsByCategory(ItemCategory category)
    {
        var result = new List<ItemDataSO>();
        if (items == null)
        {
            return result;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].category == category)
            {
                result.Add(items[i]);
            }
        }
        return result;
    }

    public CampaignCatalogSO.ChapterConfig GetChapter(int chapterNumber)
    {
        return campaignCatalog != null ? campaignCatalog.GetChapter(chapterNumber) : null;
    }

    public CampaignCatalogSO.StageConfig GetStage(int chapterNumber, int stageNumber)
    {
        return campaignCatalog != null ? campaignCatalog.GetStage(chapterNumber, stageNumber) : null;
    }

    public RarityConfigSO.RarityEntry GetRarityConfig(HeroRarity rarity)
    {
        return rarityConfig != null ? rarityConfig.GetConfig(rarity) : null;
    }

    public int GetHeroMaxLevel(HeroRarity rarity)
    {
        return GetHeroMaxLevel(rarity, 0);
    }

    public int GetHeroMaxLevel(HeroRarity rarity, int starLevel)
    {
        int rarityCap = rarityConfig != null ? rarityConfig.GetMaxLevelCap(rarity) : 100;
        int upgradeCap = upgradeConfig != null ? upgradeConfig.maxHeroLevel : 100;
        int baseCap = Mathf.Min(rarityCap, upgradeCap);
        int maxStar = upgradeConfig != null ? Mathf.Max(1, upgradeConfig.maxStarLevel) : 5;
        int bonusPerStar = upgradeConfig != null && upgradeConfig.levelCapBonusPerStar > 0 ? upgradeConfig.levelCapBonusPerStar : 20;
        return baseCap + Mathf.Clamp(starLevel, 0, maxStar) * bonusPerStar;
    }

    public ItemDataSO GetFragmentForHero(string heroId)
    {
        if (string.IsNullOrEmpty(heroId) || items == null)
        {
            return null;
        }
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it != null && it.category == ItemCategory.Fragment &&
                string.Equals(it.targetHeroId, heroId, StringComparison.OrdinalIgnoreCase))
            {
                return it;
            }
        }
        return null;
    }
}
