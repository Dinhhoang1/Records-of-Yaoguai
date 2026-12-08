using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyQuaShopPlayMode
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        bool hadSave = File.Exists(savePath);
        string backupJson = hadSave ? File.ReadAllText(savePath) : null;
        int prevHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", -999);
        int prevPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", -999);

        var sb = new StringBuilder();
        int issues = 0;

        try
        {
            var mgr = PlayerDataManager.EnsureInstance();
            mgr.Data.silver = 50000;
            mgr.Data.gold = 500;

            SceneManager.LoadScene("quascreen", LoadSceneMode.Single);
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "quascreen" && w < 5f)
            {
                await Task.Delay(100);
                w += 0.1f;
            }
            await Task.Delay(300);

            var content = GameObject.Find("Canvas/SafeArea/PackScrollView/Viewport/Content")?.transform;
            if (content == null) return "ERR: Content not found";

            int cardCount = content.childCount;
            sb.AppendLine($"Spawned cards: {cardCount}");
            if (cardCount != 7) issues++;

            for (int i = 0; i < cardCount; i++)
            {
                var c = content.GetChild(i);
                var title = c.Find("NameUI/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
                var price = c.Find("Button/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
                var hot = c.Find("HotBadge")?.gameObject.activeSelf ?? false;
                sb.AppendLine($"  [{i}] {c.name}: title=\"{title}\", price=\"{price}\", hot={hot}");
            }

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "quascreen_shop.png"));
            await Task.Delay(150);

            long g0 = mgr.Data.gold;
            // Click pack_60 bottom button
            content.GetChild(0).Find("Button").GetComponent<Button>().onClick.Invoke();
            await Task.Delay(100);
            long g1 = mgr.Data.gold;

            // Click pack_680 card root button
            content.GetChild(2).GetComponent<Button>().onClick.Invoke();
            await Task.Delay(100);
            long g2 = mgr.Data.gold;

            // Click pack_6480 bottom button
            content.GetChild(6).Find("Button").GetComponent<Button>().onClick.Invoke();
            await Task.Delay(80);
            long g3 = mgr.Data.gold;

            var topGoldTxt = GameObject.Find("Canvas/SafeArea/lcvangbvac/vang/text")?.GetComponent<TextMeshProUGUI>()?.text;
            sb.AppendLine($"Gold progression: start={g0} -> +60={g1} -> +680={g2} -> +6480={g3}, TopBar=\"{topGoldTxt}\"");

            if (g1 != g0 + 60 || g2 != g1 + 680 || g3 != g2 + 6480) issues++;

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "quascreen_after_buy.png"));
            await Task.Delay(150);

            sb.AppendLine($"TOTAL_ISSUES={issues}");
            File.WriteAllText(Path.Combine(outDir, "quascreen_verify.txt"), sb.ToString());
            return $"OK: cards={cardCount}, gold={g0}->{g3}, issues={issues}";
        }
        finally
        {
            if (hadSave) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
            if (prevHighest != -999) PlayerPrefs.SetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", prevHighest);
            else PlayerPrefs.DeleteKey("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER");
            if (prevPending != -999) PlayerPrefs.SetInt("CAMPAIGN_PENDING_UNLOCK_FROM", prevPending);
            else PlayerPrefs.DeleteKey("CAMPAIGN_PENDING_UNLOCK_FROM");
            PlayerPrefs.Save();
            PlayerDataManager.EnsureInstance()?.Load();
        }
    }
}
