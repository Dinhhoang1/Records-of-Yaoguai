using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public static class VerifyPhuBan
{
    public static string EnsureResetBeforePlay()
    {
        CampaignProgress.ResetProgress();
        return $"Reset OK: unlocked={CampaignProgress.HighestUnlockedChapter}";
    }

    public static async Task<string> TestUnlockFlow()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(400);

        var mgr = Object.FindFirstObjectByType<PhuBanManager>();
        if (mgr == null) return "ERROR: PhuBanManager not found";

        var b1 = GameObject.Find("map1")?.GetComponent<Button>();
        var b2 = GameObject.Find("map1 (1)")?.GetComponent<Button>();
        var b3 = GameObject.Find("map1 (2)")?.GetComponent<Button>();

        bool init1 = b1 != null && b1.interactable;
        bool init2 = b2 != null && b2.interactable;
        bool init3 = b3 != null && b3.interactable;

        // Trigger clear Hồi 1 -> dotted path -> light up Hồi 2
        mgr.TestClearCurrentChapter();
        await Task.Delay(1900);

        bool after2 = b2 != null && b2.interactable;
        bool after3 = b3 != null && b3.interactable;
        var dot = GameObject.Find("Dot_1_0")?.GetComponent<Image>();
        float dotAlpha = dot != null ? dot.color.a : -1f;
        var img2 = GameObject.Find("map1 (1)")?.GetComponent<Image>();
        float img2R = img2 != null ? img2.color.r : -1f;

        return $"OK: init=({init1},{init2},{init3}), afterUnlock=({after2},{after3}), dot0Alpha={dotAlpha:F2}, hoi2Bright={img2R:F2}";
    }

    public static string ResetAfterTest()
    {
        CampaignProgress.ResetProgress();
        return "Reset clean to Hoi 1.";
    }
}
