using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyBottomBarsPlayMode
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
            pdm.CompleteStarterSetup("TestPlayer");

            string[] scenes = { "mainscreen", "phubanscreen", "bagscreen", "heroscreen", "sumscreen" };
            foreach (var sc in scenes)
            {
                SceneManager.LoadScene(sc);
                float w = 0f;
                while (SceneManager.GetActiveScene().name != sc && w < 4f) { await Task.Delay(100); w += 0.1f; }
                await Task.Delay(250);

                var mgr = Object.FindFirstObjectByType<BottomTabManager>();
                if (mgr == null) { issues++; sb.AppendLine($"{sc}: Missing BottomTabManager"); continue; }

                int maxOverflowCount = 0;
                for (int i = 0; i < mgr.transform.childCount; i++)
                {
                    var bt = mgr.transform.GetChild(i) as RectTransform;
                    for (int c = 0; c < bt.childCount; c++)
                    {
                        var ch = bt.GetChild(c) as RectTransform;
                        if (ch.name.ToLower().Contains("border")) continue;
                        float scaledW = ch.rect.width * ch.localScale.x;
                        float scaledH = ch.rect.height * ch.localScale.y;
                        if (scaledW > bt.rect.width + 1f || scaledH > bt.rect.height + 1f)
                        {
                            maxOverflowCount++;
                        }
                    }
                }
                if (maxOverflowCount > 0) issues++;
                sb.AppendLine($"{sc}: barSize={mgr.GetComponent<RectTransform>().rect.size}, overflowIcons={maxOverflowCount}");

                if (sc == "mainscreen" || sc == "phubanscreen" || sc == "bagscreen")
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"bottombar_{sc}.png"));
                    await Task.Delay(150);
                }
            }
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
        File.WriteAllText(Path.Combine(outDir, "bottombar_verify.txt"), sb.ToString());
        return $"OK: BottomBarVerify issues={issues}";
    }
}
