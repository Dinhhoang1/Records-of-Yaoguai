using System.IO;
using System.Text;
using UnityEngine;

public static class InspectSaveState
{
    public static string Go()
    {
        var sb = new StringBuilder();
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        sb.AppendLine($"savePath={savePath}, exists={File.Exists(savePath)}");
        sb.AppendLine($"Prefs.HighestUnlocked={PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", -1)}");
        sb.AppendLine($"Prefs.PendingFrom={PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", -1)}");
        if (File.Exists(savePath))
        {
            var data = JsonUtility.FromJson<PlayerData>(File.ReadAllText(savePath));
            sb.AppendLine($"Player: gold={data.gold}, silver={data.silver}, power={data.combatPower}, heroes={data.ownedHeroes?.Count}");
            if (data.campaignChapters != null)
            {
                foreach (var ch in data.campaignChapters)
                {
                    int stars = 0;
                    if (ch.stageStars != null) foreach (var s in ch.stageStars) stars += s;
                    sb.AppendLine($"  ch={ch.chapterNumber}: unlocked={ch.unlocked}, stars={stars}, stage10={(ch.stageStars != null && ch.stageStars.Length >= 10 ? ch.stageStars[9] : 0)}");
                }
            }
        }
        return sb.ToString();
    }
}
