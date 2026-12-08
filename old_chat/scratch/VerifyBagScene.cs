using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyBagScene
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", 1);
        int prevPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", 0);
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            pdm.CompleteStarterSetup("TestPlayer"); // adds 10 item_summon_ticket!

            SceneManager.LoadScene("bagscreen");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "bagscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            var content = GameObject.Find("Canvas/SafeArea/BagPanel/item Scroll View/Viewport/Content")?.transform;
            var filter = Object.FindFirstObjectByType<BagFilterTabUI>();
            if (content == null || filter == null) return "ERR: BagPanel Content or BagFilterTabUI not found";

            int allCount = content.childCount;
            var ticketRow = content.Find("ItemRow_item_summon_ticket");
            string ticketQty = ticketRow != null ? ticketRow.Find("ItemSlot/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text : "";
            string ticketName = ticketRow != null ? ticketRow.Find("InfoGr/NameText")?.GetComponent<TextMeshProUGUI>()?.text : "";
            string ticketBtn = ticketRow != null ? ticketRow.Find("UseButton")?.GetComponentInChildren<TextMeshProUGUI>()?.text : "";
            string frameName = ticketRow != null ? ticketRow.Find("ItemSlot")?.GetComponent<Image>()?.sprite?.name : "";
            if (allCount < 7 || ticketRow == null || ticketQty != "10" || ticketBtn != "Triệu hồi" || frameName != "khungqua") issues++;
            sb.AppendLine($"TabAll: count={allCount}, ticket='{ticketName}' qty={ticketQty} btn='{ticketBtn}' frame='{frameName}'");

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "bag_all_items.png"));
            await Task.Delay(180);

            // Also test 0-ticket visibility
            pdm.ConsumeItem("item_summon_ticket", 10);
            await Task.Delay(150);
            var ticketRowZero = content.Find("ItemRow_item_summon_ticket");
            string zeroQty = ticketRowZero != null ? ticketRowZero.Find("ItemSlot/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text : "";
            if (ticketRowZero == null || zeroQty != "0") issues++;
            sb.AppendLine($"ZeroTicketVisible: rowExists={ticketRowZero != null}, qty='{zeroQty}'");

            // Restore 10 for tab material check
            pdm.AddItem("item_summon_ticket", 10);
            await Task.Delay(100);

            // Switch to Tab 2 (Nguyên Liệu) -> should keep summon ticket, exp pill, break stone
            filter.SelectTab(2, false);
            await Task.Delay(150);
            int matCount = content.childCount;
            bool matHasTicket = content.Find("ItemRow_item_summon_ticket") != null;
            if (matCount != 3 || !matHasTicket) issues++;
            sb.AppendLine($"TabMaterial: count={matCount}, hasTicket={matHasTicket}");

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "bag_materials.png"));
            await Task.Delay(180);

            // Switch to Tab 1 (Vật Phẩm) -> equipment items (4 default gear)
            filter.SelectTab(1, false);
            await Task.Delay(150);
            int itemCount = content.childCount;
            if (itemCount != 4) issues++;
            sb.AppendLine($"TabItems: count={itemCount}");
        }
        finally
        {
            PlayerPrefs.SetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", prevHighest);
            PlayerPrefs.SetInt("CAMPAIGN_PENDING_UNLOCK_FROM", prevPending);
            PlayerPrefs.Save();
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
            PlayerDataManager.EnsureInstance()?.Load();
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(Path.Combine(outDir, "bag_verify.txt"), sb.ToString());
        return $"OK: BagVerify issues={issues}";
    }
}
