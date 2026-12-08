using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CampaignCatalog", menuName = "Game Data/Campaign Catalog")]
public class CampaignCatalogSO : ScriptableObject
{
    [Serializable]
    public class RewardEntry
    {
        public string itemId;
        public int quantity = 1;
    }

    [Serializable]
    public class MilestoneChestConfig
    {
        public int requiredStars = 10;
        public long goldReward = 100;
        public long silverReward = 10000;
        public List<RewardEntry> itemRewards = new List<RewardEntry>();
    }

    [Serializable]
    public class StageConfig
    {
        public int stageNumber;
        public string stageName;
        public string bossName;
        public Sprite icon;
        public int staminaCost = 6;
        public long recommendedPower = 1000;
        public List<string> enemyMonsterIds = new List<string>();
        public long playerExpReward = 25;
        public long silverReward = 1500;
        public long firstClearGold = 50;
        public List<RewardEntry> dropRewards = new List<RewardEntry>();
    }

    [Serializable]
    public class ChapterConfig
    {
        public int chapterNumber;
        public string chapterName;
        public List<StageConfig> stages = new List<StageConfig>();
        public List<MilestoneChestConfig> milestoneChests = new List<MilestoneChestConfig>();
    }

    public List<ChapterConfig> chapters = new List<ChapterConfig>();

    public ChapterConfig GetChapter(int chapterNumber)
    {
        for (int i = 0; i < chapters.Count; i++)
        {
            if (chapters[i] != null && chapters[i].chapterNumber == chapterNumber)
            {
                return chapters[i];
            }
        }
        return null;
    }

    public StageConfig GetStage(int chapterNumber, int stageNumber)
    {
        var ch = GetChapter(chapterNumber);
        if (ch == null)
        {
            return null;
        }

        for (int i = 0; i < ch.stages.Count; i++)
        {
            if (ch.stages[i] != null && ch.stages[i].stageNumber == stageNumber)
            {
                return ch.stages[i];
            }
        }
        return null;
    }
}
