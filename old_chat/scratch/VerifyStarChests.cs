using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyStarChests
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", 1);
        int prevPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", 0);
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            CampaignProgress.SelectedChapter = 1;

            SceneManager.LoadScene("MHoi1");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "MHoi1" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            var chestUI = UnityEngine.Object.FindFirstObjectByType<StageChestUI>();
            if (chestUI == null) return "ERR: StageChestUI not found in MHoi1";

            // 1. Click chest 0 at 0 stars -> preview only
            var soChest = chestUI.GetType();
            var chestBtnsField = soChest.GetField("chestButtons", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var btns = chestBtnsField?.GetValue(chestUI) as Button[];
            var popupField = soChest.GetField("chestRewardPopup", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var popup = popupField?.GetValue(chestUI) as GameObject;
            var titleField = soChest.GetField("popupTitleText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var titleTmp = titleField?.GetValue(chestUI) as TextMeshProUGUI;
            var gridField = soChest.GetField("rewardGrid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var closeBtnField = soChest.GetField("closePopupButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var closeBtn = closeBtnField?.GetValue(chestUI) as Button;

            if (btns == null || btns.Length < 3) { issues++; sb.AppendLine("ERR: chestButtons < 3"); }

            int stoneBefore0 = pdm.GetItemCount("item_break_stone");
            btns[0].onClick.Invoke();
            await Task.Delay(320);
            var gridTf = gridField?.GetValue(chestUI) as Transform;
            string previewTitle = titleTmp != null ? titleTmp.text : "";
            int previewCount = gridTf != null ? gridTf.childCount : 0;
            if (pdm.GetItemCount("item_break_stone") != stoneBefore0 || !previewTitle.Contains("0/10") || previewCount != 1) issues++;
            sb.AppendLine($"PreviewChest10: title='{previewTitle}', slots={previewCount}, stoneDelta={pdm.GetItemCount("item_break_stone") - stoneBefore0}");
            closeBtn?.onClick.Invoke();
            await Task.Delay(150);

            // 2. Grant 30 stars on chapter 1
            for (int st = 1; st <= 10; st++) pdm.RecordStageClear(1, st, 3);
            await Task.Delay(200);
            int starsNow = pdm.GetChapterTotalStars(1);
            if (starsNow != 30) issues++;
            sb.AppendLine($"Chapter1Stars={starsNow}");

            // 3. Claim chest 0 (10 sao -> 200 Đá Đột Phá)
            int stoneBefore = pdm.GetItemCount("item_break_stone");
            btns[0].onClick.Invoke();
            await Task.Delay(350);
            int stoneGain = pdm.GetItemCount("item_break_stone") - stoneBefore;
            string t10 = titleTmp != null ? titleTmp.text : "";
            int c10 = gridTf != null ? gridTf.childCount : 0;
            string s10Name = gridTf != null && c10 > 0 ? gridTf.GetChild(0).name : "";
            string frameSpriteName = gridTf != null && c10 > 0 ? gridTf.GetChild(0).Find("Frame")?.GetComponent<Image>()?.sprite?.name : "";
            if (stoneGain != 200 || !t10.Contains("Đã Nhận") || c10 != 1 || !s10Name.Contains("Đá Đột Phá") || frameSpriteName != "khungqua") issues++;
            sb.AppendLine($"Chest10: title='{t10}', stoneGain={stoneGain}, slot0='{s10Name}', frame='{frameSpriteName}'");
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "chest_10_claimed.png"));
            await Task.Delay(180);
            closeBtn?.onClick.Invoke();
            await Task.Delay(150);

            // 4. Claim chest 1 (20 sao -> 500 KNB)
            long goldBefore = pdm.Data.gold;
            btns[1].onClick.Invoke();
            await Task.Delay(350);
            long goldGain = pdm.Data.gold - goldBefore;
            string t20 = titleTmp != null ? titleTmp.text : "";
            int c20 = gridTf != null ? gridTf.childCount : 0;
            string s20Name = gridTf != null && c20 > 0 ? gridTf.GetChild(0).name : "";
            if (goldGain != 500 || !t20.Contains("Đã Nhận") || c20 != 1 || !s20Name.Contains("KNB")) issues++;
            sb.AppendLine($"Chest20: title='{t20}', goldGain={goldGain}, slot0='{s20Name}'");
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "chest_20_claimed.png"));
            await Task.Delay(180);
            closeBtn?.onClick.Invoke();
            await Task.Delay(150);

            // 5. Claim chest 2 (30 sao -> 10 Chiêu Yêu Phiên)
            int ticketBefore = pdm.GetItemCount("item_summon_ticket");
            btns[2].onClick.Invoke();
            await Task.Delay(350);
            int ticketGain = pdm.GetItemCount("item_summon_ticket") - ticketBefore;
            string t30 = titleTmp != null ? titleTmp.text : "";
            int c30 = gridTf != null ? gridTf.childCount : 0;
            string s30Name = gridTf != null && c30 > 0 ? gridTf.GetChild(0).name : "";
            if (ticketGain != 10 || !t30.Contains("Đã Nhận") || c30 != 1) issues++;
            sb.AppendLine($"Chest30: title='{t30}', ticketGain={ticketGain}, slot0='{s30Name}'");
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "chest_30_claimed.png"));
            await Task.Delay(180);
            closeBtn?.onClick.Invoke();
            await Task.Delay(150);

            // 6. Click chest 2 again -> verify no duplicate grant & already-claimed title
            int ticketReBefore = pdm.GetItemCount("item_summon_ticket");
            btns[2].onClick.Invoke();
            await Task.Delay(250);
            string t30Re = titleTmp != null ? titleTmp.text : "";
            int ticketReGain = pdm.GetItemCount("item_summon_ticket") - ticketReBefore;
            if (ticketReGain != 0 || !t30Re.Contains("Đã Nhận")) issues++;
            sb.AppendLine($"Chest30Reclick: title='{t30Re}', ticketGain={ticketReGain}");
            closeBtn?.onClick.Invoke();
        }
        finally
        {
            CampaignProgress.SelectedChapter = prevChap;
            PlayerPrefs.SetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", prevHighest);
            PlayerPrefs.SetInt("CAMPAIGN_PENDING_UNLOCK_FROM", prevPending);
            PlayerPrefs.Save();
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
            PlayerDataManager.EnsureInstance()?.Load();
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(Path.Combine(outDir, "star_chests_verify.txt"), sb.ToString());
        return $"OK: StarChestsVerify issues={issues}";
    }
}
