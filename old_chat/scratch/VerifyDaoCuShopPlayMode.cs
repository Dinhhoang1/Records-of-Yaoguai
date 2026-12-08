using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyDaoCuShopPlayMode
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
            mgr.Data.gold = 1000;
            mgr.Data.stamina = 50;
            mgr.Data.activity = 20;
            mgr.Data.shopPurchases.Clear();
            int startTickets = mgr.GetItemCount("item_summon_ticket");
            int startLc = mgr.GetItemCount("item_long_chau");
            int startHd = mgr.GetItemCount("item_hon_dang");

            SceneManager.LoadScene("daocuscreen", LoadSceneMode.Single);
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "daocuscreen" && w < 5f)
            {
                await Task.Delay(100);
                w += 0.1f;
            }
            await Task.Delay(300);

            var content = GameObject.Find("Canvas/SafeArea/Scroll View/Viewport/Content")?.transform;
            if (content == null) return "ERR: Content not found";

            sb.AppendLine($"RowCount={content.childCount}");
            if (content.childCount != 3) issues++;

            for (int i = 0; i < content.childCount; i++)
            {
                var r = content.GetChild(i);
                var nm = r.Find("InfoGrp/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
                var desc = r.Find("InfoGrp/Text (TMP) (1)")?.GetComponent<TextMeshProUGUI>()?.text;
                var pr = r.Find("Price/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
                sb.AppendLine($"  [{i}] {r.name}: name=\"{nm}\", price=\"{pr}\", desc=\"{desc?.Replace("\n", " | ")}\"");
            }

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "daocuscreen_initial.png"));
            await Task.Delay(150);

            // 1. Buy Chiêu Yêu Phiên (200 KNB)
            long gBefore = mgr.Data.gold;
            content.GetChild(0).Find("Buy").GetComponent<Button>().onClick.Invoke();
            await Task.Delay(100);
            long gAfterTicket = mgr.Data.gold;
            int ticketsAfter = mgr.GetItemCount("item_summon_ticket");
            sb.AppendLine($"Buy Ticket: gold {gBefore} -> {gAfterTicket}, tickets {startTickets} -> {ticketsAfter}");
            if (gAfterTicket != 800 || ticketsAfter != startTickets + 1) issues++;

            // 2. Buy Long Châu 5 times (25 KNB each = 125) + 6th time (50 KNB)
            for (int i = 0; i < 5; i++)
            {
                content.GetChild(1).Find("Buy").GetComponent<Button>().onClick.Invoke();
                await Task.Delay(40);
            }
            long gAfterLc5 = mgr.Data.gold;
            string lcPriceAfter5 = content.GetChild(1).Find("Price/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            content.GetChild(1).Find("Buy").GetComponent<Button>().onClick.Invoke();
            await Task.Delay(60);
            long gAfterLc6 = mgr.Data.gold;
            int lcCount = mgr.GetItemCount("item_long_chau");
            sb.AppendLine($"Buy LongChau: after5={gAfterLc5} (priceNow={lcPriceAfter5}), after6={gAfterLc6}, count={lcCount}");
            if (gAfterLc5 != 675 || lcPriceAfter5 != "50" || gAfterLc6 != 625 || lcCount != startLc + 6) issues++;

            // 3. Buy Hồn Đăng 5 times (25 KNB each = 125) + 6th time (50 KNB)
            for (int i = 0; i < 5; i++)
            {
                content.GetChild(2).Find("Buy").GetComponent<Button>().onClick.Invoke();
                await Task.Delay(40);
            }
            long gAfterHd5 = mgr.Data.gold;
            string hdPriceAfter5 = content.GetChild(2).Find("Price/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            content.GetChild(2).Find("Buy").GetComponent<Button>().onClick.Invoke();
            await Task.Delay(120);
            long gAfterHd6 = mgr.Data.gold;
            int hdCount = mgr.GetItemCount("item_hon_dang");
            sb.AppendLine($"Buy HonDang: after5={gAfterHd5} (priceNow={hdPriceAfter5}), after6={gAfterHd6}, count={hdCount}");
            if (gAfterHd5 != 500 || hdPriceAfter5 != "50" || gAfterHd6 != 450 || hdCount != startHd + 6) issues++;

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "daocuscreen_after_tier2.png"));
            await Task.Delay(150);

            // 4. Verify using Long Châu & Hồn Đăng in Bag
            SceneManager.LoadScene("bagscreen", LoadSceneMode.Single);
            w = 0f;
            while (SceneManager.GetActiveScene().name != "bagscreen" && w < 5f)
            {
                await Task.Delay(100);
                w += 0.1f;
            }
            await Task.Delay(300);

            int stam0 = mgr.Data.stamina;
            int act0 = mgr.Data.activity;
            var lcRow = GameObject.Find("ItemRow_item_long_chau");
            var hdRow = GameObject.Find("ItemRow_item_hon_dang");
            if (lcRow == null || hdRow == null)
            {
                issues++;
                sb.AppendLine($"Bag missing rows: lc={lcRow != null}, hd={hdRow != null}");
            }
            else
            {
                lcRow.transform.Find("UseButton").GetComponent<Button>().onClick.Invoke();
                await Task.Delay(120);
                hdRow = GameObject.Find("ItemRow_item_hon_dang");
                hdRow.transform.Find("UseButton").GetComponent<Button>().onClick.Invoke();
                await Task.Delay(150);
                int stam1 = mgr.Data.stamina;
                int act1 = mgr.Data.activity;
                sb.AppendLine($"Use in Bag: stamina {stam0}->{stam1}, activity {act0}->{act1}, lcLeft={mgr.GetItemCount("item_long_chau")}, hdLeft={mgr.GetItemCount("item_hon_dang")}");
                if (stam1 != stam0 + 25 || act1 != act0 + 10) issues++;
            }

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "daocuscreen_bag_after.png"));
            await Task.Delay(150);

            sb.AppendLine($"TOTAL_ISSUES={issues}");
            File.WriteAllText(Path.Combine(outDir, "daocuscreen_verify.txt"), sb.ToString());
            return $"OK: gold=1000->450, lc={lcCount}, hd={hdCount}, issues={issues}";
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
