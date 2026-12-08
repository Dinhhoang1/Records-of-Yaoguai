using UnityEngine;

/// <summary>
/// Persists campaign chapter unlock progress and tracks pending unlock animations
/// when returning to the chapter map after clearing a chapter.
/// </summary>
public static class CampaignProgress
{
    private const string UnlockedChapterKey = "CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER";
    private const string PendingFromChapterKey = "CAMPAIGN_PENDING_UNLOCK_FROM";
    public const int TotalChapters = 10;

    public static int SelectedChapter { get; set; } = 1;
    public static int SelectedStage { get; set; } = 1;
    public static string SelectedStageLabel { get; set; } = "Hồi 1 - Ải 1";

    public static int HighestUnlockedChapter
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedChapterKey, 1), 1, TotalChapters);
        private set => PlayerPrefs.SetInt(UnlockedChapterKey, Mathf.Clamp(value, 1, TotalChapters));
    }

    public static int PendingUnlockFromChapter
    {
        get => PlayerPrefs.GetInt(PendingFromChapterKey, 0);
        private set => PlayerPrefs.SetInt(PendingFromChapterKey, value);
    }

    public static bool IsChapterUnlocked(int chapter)
    {
        return chapter >= 1 && chapter <= HighestUnlockedChapter;
    }

    /// <summary>
    /// Marks <paramref name="clearedChapter"/> as completed and unlocks the next chapter,
    /// queueing the dotted-path + light-up animation when the player returns to phubanscreen.
    /// </summary>
    public static bool CompleteChapter(int clearedChapter)
    {
        if (clearedChapter < 1 || clearedChapter >= TotalChapters)
        {
            return false;
        }

        int current = HighestUnlockedChapter;
        if (clearedChapter >= current)
        {
            HighestUnlockedChapter = clearedChapter + 1;
            PendingUnlockFromChapter = clearedChapter;
            PlayerPrefs.Save();
            return true;
        }

        return false;
    }

    public static void ClearPendingUnlock()
    {
        if (PendingUnlockFromChapter != 0)
        {
            PendingUnlockFromChapter = 0;
            PlayerPrefs.Save();
        }
    }

    public static void ResetProgress()
    {
        HighestUnlockedChapter = 1;
        PendingUnlockFromChapter = 0;
        SelectedChapter = 1;
        PlayerPrefs.Save();
    }
}
