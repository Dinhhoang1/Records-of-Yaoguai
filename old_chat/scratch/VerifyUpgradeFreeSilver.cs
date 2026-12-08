using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyUpgradeFreeSilver
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            pdm.Data.silver = 0L;
            pdm.AddItem("item_exp_pill", 1000, notify: false);
            pdm.AddItem("item_break_stone", 20, notify: false);
            var h = pdm.AddOrDuplicateHero("hero_yeuho");
            HeroSelectionContext.SelectOwnedHero(h);

            SceneManager.LoadScene("updatehero");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "updatehero" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            var ui = UnityEngine.Object.FindFirstObjectByType<UpdateHeroUI>();
            if (ui == null) return "ERR: UpdateHeroUI not found";

            var t = ui.GetType();
            var lvBtn = t.GetField("levelUpButton", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as Button;
            var btBtn = t.GetField("breakthroughButton", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as Button;
            if (lvBtn == null || btBtn == null) return "ERR: Upgrade/Breakthrough buttons not found";

            pdm.GetNextLevelUpCost(h.instanceId, out _, out int pillCost1, out long lvSilver1, out _);
            if (lvSilver1 != 0 || !lvBtn.interactable) issues++;
            sb.AppendLine($"InitialLv1: pillCost={pillCost1}, lvSilver={lvSilver1}, lvBtnInteractable={lvBtn.interactable}, silver={pdm.Data.silver}");

            int pillsBefore = pdm.GetItemCount("item_exp_pill");
            for (int step = 0; step < 9; step++)
            {
                lvBtn.onClick.Invoke();
            }
            await Task.Delay(150);

            int pillsSpent = pillsBefore - pdm.GetItemCount("item_exp_pill");
            pdm.GetNextBreakthroughCost(h.instanceId, out int reqLv, out _, out int stoneCost1, out long btSilver1);
            if (h.level != 10 || pdm.Data.silver != 0 || btSilver1 != 0 || !btBtn.interactable || pillsSpent != 270) issues++;
            sb.AppendLine($"AtLv10: level={h.level}, pillsSpent={pillsSpent}, btReqLv={reqLv}, stoneCost={stoneCost1}, btSilver={btSilver1}, btBtnInteractable={btBtn.interactable}, silver={pdm.Data.silver}");

            int stonesBefore = pdm.GetItemCount("item_break_stone");
            btBtn.onClick.Invoke();
            await Task.Delay(150);
            int stonesSpent = stonesBefore - pdm.GetItemCount("item_break_stone");
            if (h.breakthroughTier != 1 || stonesSpent != 5 || pdm.Data.silver != 0 || !lvBtn.interactable) issues++;
            sb.AppendLine($"AfterBreakthrough: btTier={h.breakthroughTier}, stonesSpent={stonesSpent}, silver={pdm.Data.silver}, lvBtnInteractable={lvBtn.interactable}");
        }
        finally
        {
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
            PlayerDataManager.EnsureInstance()?.Load();
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(Path.Combine(outDir, "upgrade_free_silver_verify.txt"), sb.ToString());
        return $"OK: UpgradeFreeSilverVerify issues={issues}";
    }
}
