using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyStarterOnboarding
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

            SceneManager.LoadScene("mainscreen");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "mainscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            var ui = Object.FindFirstObjectByType<MainScreenUI>();
            if (ui == null) return "ERR: MainScreenUI not found";

            var t = ui.GetType();
            var popup = t.GetField("starterOnboardingPopup", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as GameObject;
            var input = t.GetField("starterNameInput", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as TMP_InputField;
            var err = t.GetField("starterErrorText", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as TextMeshProUGUI;
            var confirmBtn = t.GetField("starterConfirmButton", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as Button;
            var hudName = t.GetField("playerNameText", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as TextMeshProUGUI;

            if (popup == null || input == null || err == null || confirmBtn == null)
                return "ERR: Missing onboarding references on MainScreenUI";

            bool initialOpen = popup.activeSelf;
            int ticketsBefore = pdm.GetItemCount("item_summon_ticket");
            if (!initialOpen || ticketsBefore != 0) issues++;
            sb.AppendLine($"InitialOpen={initialOpen}, ticketsBefore={ticketsBefore}");

            // Empty submit -> error prompt & stays open
            confirmBtn.onClick.Invoke();
            await Task.Delay(120);
            if (!popup.activeSelf || string.IsNullOrEmpty(err.text)) issues++;
            sb.AppendLine($"EmptySubmit: open={popup.activeSelf}, error='{err.text}'");

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "onboarding_popup.png"));
            await Task.Delay(180);

            // Enter name -> confirms, closes popup, saves name, grants 10 summon tickets
            input.text = "Thiên Ma";
            confirmBtn.onClick.Invoke();
            await Task.Delay(200);

            int ticketsAfter = pdm.GetItemCount("item_summon_ticket");
            string savedName = pdm.Data.playerName;
            string hudText = hudName != null ? hudName.text : "";
            if (popup.activeSelf || savedName != "Thiên Ma" || hudText != "Thiên Ma" || ticketsAfter != 10 || !pdm.Data.hasCompletedStarterSetup)
            {
                issues++;
            }
            sb.AppendLine($"Confirmed: open={popup.activeSelf}, savedName='{savedName}', hudName='{hudText}', ticketsAfter={ticketsAfter}, flag={pdm.Data.hasCompletedStarterSetup}");

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "mainscreen_after_onboarding.png"));
            await Task.Delay(180);

            // Reload mainscreen -> verify popup stays closed & name persists
            pdm.Load();
            SceneManager.LoadScene("mainscreen");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "mainscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(300);

            var ui2 = Object.FindFirstObjectByType<MainScreenUI>();
            var popup2 = t.GetField("starterOnboardingPopup", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui2) as GameObject;
            var hudName2 = t.GetField("playerNameText", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui2) as TextMeshProUGUI;
            if (popup2 == null || popup2.activeSelf || hudName2 == null || hudName2.text != "Thiên Ma")
            {
                issues++;
            }
            sb.AppendLine($"ReloadMain: popupOpen={popup2?.activeSelf}, hudName='{hudName2?.text}'");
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
        File.WriteAllText(Path.Combine(outDir, "starter_onboarding_verify.txt"), sb.ToString());
        return $"OK: StarterOnboardingVerify issues={issues}";
    }
}
