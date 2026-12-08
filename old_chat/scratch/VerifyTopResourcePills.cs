using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public static class VerifyTopResourcePills
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string dir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        bool hadSave = File.Exists(savePath);
        string backupJson = hadSave ? File.ReadAllText(savePath) : null;
        int prevHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", -999);
        int prevPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", -999);

        var sb = new StringBuilder();
        try
        {
            var mgr = PlayerDataManager.EnsureInstance();
            mgr.Data.hasCompletedStarterSetup = true;
            mgr.Data.playerName = "TestPlayer";
            mgr.Data.silver = 112000;
            mgr.Data.gold = 125000;

            SceneManager.LoadScene("mainscreen", LoadSceneMode.Single);
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "mainscreen" && w < 5f)
            {
                await Task.Delay(100);
                w += 0.1f;
            }
            await Task.Delay(250);

            var ui = Object.FindFirstObjectByType<MainScreenUI>();
            ui.RefreshPlayerHUD();
            Canvas.ForceUpdateCanvases();
            await Task.Delay(100);

            var textGroup = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/Text");
            int multiLineCount = 0;
            foreach (Transform c in textGroup.transform)
            {
                var tmp = c.GetComponent<TextMeshProUGUI>();
                tmp.ForceMeshUpdate();
                int lines = tmp.textInfo.lineCount;
                if (lines > 1) multiLineCount++;
                sb.AppendLine($"{c.name}: text=\"{tmp.text}\", lines={lines}, renderedFontSize={tmp.fontSize:F1}, rectPos={(c as RectTransform).anchoredPosition}, rectSize={(c as RectTransform).sizeDelta}");
            }

            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "top_resources_11_2_van.png"));
            await Task.Delay(200);

            sb.AppendLine($"MULTILINE_COUNT={multiLineCount}");
            File.WriteAllText(Path.Combine(dir, "top_resources_verify.txt"), sb.ToString());
            return $"OK: multiLineCount={multiLineCount}";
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
