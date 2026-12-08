using System.IO;
using System.Text;
using UnityEngine;

public static class InspectBagSave
{
    public static string Go()
    {
        var sb = new StringBuilder();
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        if (!File.Exists(savePath)) return "No save file";
        var data = JsonUtility.FromJson<PlayerData>(File.ReadAllText(savePath));
        sb.AppendLine($"player={data.playerName}, hasStarter={data.hasCompletedStarterSetup}");
        if (data.inventory != null)
        {
            foreach (var it in data.inventory)
                sb.AppendLine($"  item={it.itemId}, qty={it.quantity}");
        }
        return sb.ToString();
    }
}
