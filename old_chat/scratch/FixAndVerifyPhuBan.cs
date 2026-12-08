using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FixAndVerifyPhuBan
{
    public static string ResetPrefsOnly()
    {
        CampaignProgress.ResetProgress();
        return $"Reset CampaignProgress: Highest={CampaignProgress.HighestUnlockedChapter}, Pending={CampaignProgress.PendingUnlockFromChapter}";
    }

    public static async Task<string> VerifyPhuBanLocked()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";
        SceneManager.LoadScene("phubanscreen");
        float w = 0f;
        while (SceneManager.GetActiveScene().name != "phubanscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(350);

        ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\phubanscreen_after_reset.png");
        await Task.Delay(150);

        var pdm = PlayerDataManager.EnsureInstance();
        return $"Highest={CampaignProgress.HighestUnlockedChapter}, ch2Unlocked={CampaignProgress.IsChapterUnlocked(2)}, power={pdm?.Data?.combatPower}, gold={pdm?.Data?.gold}, silver={pdm?.Data?.silver}, ch1Stars={pdm?.GetChapterTotalStars(1)}";
    }
}
