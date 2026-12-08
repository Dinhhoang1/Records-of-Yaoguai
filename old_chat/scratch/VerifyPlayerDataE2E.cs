using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyPlayerDataE2E
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var failures = new List<string>();
        void Assert(bool cond, string label)
        {
            sb.AppendLine($"[{(cond ? "PASS" : "FAIL")}] {label}");
            if (!cond) failures.Add(label);
        }

        // Start cleanly from default data
        PlayerDataManager.EnsureInstance().ResetToDefaults();

        SceneManager.LoadScene("mainscreen");
        await WaitScene("mainscreen");
        await Task.Delay(250);

        var nameTxt = GameObject.Find("Canvas/SafeArea/TopHUD/NameandLV/name")?.GetComponent<TMP_Text>();
        var lvTxt = GameObject.Find("Canvas/SafeArea/TopHUD/NameandLV/Text (TMP)")?.GetComponent<TMP_Text>();
        var expImg = GameObject.Find("Canvas/SafeArea/TopHUD/thanh exp/exp")?.GetComponent<Image>();
        var lcTxt = GameObject.Find("Canvas/SafeArea/TopHUD/lc/Text (TMP) (1)")?.GetComponent<TMP_Text>();
        var stamTxt = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/Text/theluc")?.GetComponent<TMP_Text>();
        var actTxt = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/Text/hoatluc")?.GetComponent<TMP_Text>();
        var silTxt = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/Text/bac")?.GetComponent<TMP_Text>();
        var goldTxt = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/Text/vang")?.GetComponent<TMP_Text>();

        Assert(nameTxt != null && nameTxt.text == "Yêu Sư", $"Default name: '{nameTxt?.text}'");
        Assert(lvTxt != null && lvTxt.text == "1", $"Default level: '{lvTxt?.text}'");
        Assert(expImg != null && Mathf.Abs(expImg.fillAmount - 0.25f) < 0.01f, $"Default exp fill: {expImg?.fillAmount}");
        Assert(lcTxt != null && lcTxt.text == "0", $"Default power: '{lcTxt?.text}'");
        Assert(stamTxt != null && stamTxt.text == "100/100", $"Default stamina: '{stamTxt?.text}'");
        Assert(actTxt != null && actTxt.text == "60/60", $"Default activity: '{actTxt?.text}'");
        Assert(silTxt != null && silTxt.text == "50.000", $"Default silver: '{silTxt?.text}'");
        Assert(goldTxt != null && goldTxt.text == "500", $"Default gold: '{goldTxt?.text}'");

        // Mutate via PlayerDataManager and verify reactive UI update + save file
        var mgr = PlayerDataManager.Instance;
        mgr.SetPlayerName("Linh Sư");
        mgr.AddExp(100); // 25 + 100 = 125 -> Lv.2, 25/250 exp (0.10)
        mgr.AddSilver(200000); // 50,000 + 200,000 = 250,000 -> "25 vạn"
        mgr.AddGold(1500); // 2.000
        bool spentStam = mgr.TrySpendStamina(15); // 85/100
        await Task.Delay(100);

        Assert(spentStam, "TrySpendStamina(15) succeeded");
        Assert(nameTxt.text == "Linh Sư", $"Updated name: '{nameTxt.text}'");
        Assert(lvTxt.text == "2", $"Leveled up to Lv.2: '{lvTxt.text}'");
        Assert(Mathf.Abs(expImg.fillAmount - 0.1f) < 0.01f, $"Updated exp fill: {expImg.fillAmount}");
        Assert(stamTxt.text == "85/100", $"Updated stamina: '{stamTxt.text}'");
        Assert(silTxt.text == "25 vạn", $"Updated silver compact: '{silTxt.text}'");
        Assert(goldTxt.text == "2.000", $"Updated gold: '{goldTxt.text}'");

        string saveFile = Path.Combine(Application.persistentDataPath, "player_data.json");
        Assert(File.Exists(saveFile), $"JSON save file exists: {saveFile}");

        // Verify persistence reload
        mgr.Load();
        Assert(mgr.Data.level == 2 && mgr.Data.silver == 250000, "JSON reload preserved level & silver");

        // Verify shared resource bar on heroscreen stays in sync
        SceneManager.LoadScene("heroscreen");
        await WaitScene("heroscreen");
        await Task.Delay(250);

        var vipBar = GameObject.Find("Canvas/SafeArea/lcvangbvac/vip")?.GetComponent<TMP_Text>();
        var lcBar = GameObject.Find("Canvas/SafeArea/lcvangbvac/lc")?.GetComponent<TMP_Text>();
        var goldBar = GameObject.Find("Canvas/SafeArea/lcvangbvac/vang/text")?.GetComponent<TMP_Text>();
        var silBar = GameObject.Find("Canvas/SafeArea/lcvangbvac/bac/Text (TMP)")?.GetComponent<TMP_Text>();

        Assert(vipBar != null && vipBar.text == "VIP 0", $"Shared bar VIP: '{vipBar?.text}'");
        Assert(lcBar != null && lcBar.text == "0", $"Shared bar LC: '{lcBar?.text}'");
        Assert(goldBar != null && goldBar.text == "2.000", $"Shared bar gold: '{goldBar?.text}'");
        Assert(silBar != null && silBar.text == "25 vạn", $"Shared bar silver: '{silBar?.text}'");

        // Reset cleanly to starter defaults and load mainscreen so screenshot shows clean starter state
        mgr.ResetToDefaults();
        SceneManager.LoadScene("mainscreen");
        await WaitScene("mainscreen");
        await Task.Delay(250);

        string reportPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\player_data_e2e.txt";
        File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
        return $"PlayerData E2E: failures={failures.Count}. Report={reportPath}";
    }

    private static async Task WaitScene(string sceneName)
    {
        float w = 0f;
        while (SceneManager.GetActiveScene().name != sceneName && w < 3f)
        {
            await Task.Delay(50);
            w += 0.05f;
        }
    }
}
