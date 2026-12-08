using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyCombatWinSound
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", 1);
        int prevPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", 0);
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h = pdm.AddOrDuplicateHero("hero_yeuho");
            h.level = 10;
            pdm.AssignFormationSlot(0, h.instanceId);

            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;
            SceneManager.LoadScene("UICombat");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            var ui = Object.FindFirstObjectByType<CombatSceneUI>();
            if (ui == null) return "ERR: CombatSceneUI not found";

            var victoryClip = typeof(CombatSceneUI).GetField("victorySound", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as AudioClip;
            var defeatClip = typeof(CombatSceneUI).GetField("defeatSound", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as AudioClip;
            if (victoryClip == null || victoryClip.name != "stage_win_fanfare" || defeatClip == null || defeatClip.name != "stage_lose_sound") issues++;
            sb.AppendLine($"Clips: victory='{victoryClip?.name}' ({victoryClip?.length:F2}s), defeat='{defeatClip?.name}' ({defeatClip?.length:F2}s)");

            var bgmSource = typeof(AudioManager).GetField("bgmSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(AudioManager.Instance) as AudioSource;
            var sfxSource = typeof(AudioManager).GetField("sfxSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(AudioManager.Instance) as AudioSource;
            bool bgmBeforeWin = bgmSource != null && bgmSource.isPlaying;
            sb.AppendLine($"BgmDuringCombat: isPlaying={bgmBeforeWin}, clip='{bgmSource?.clip?.name}'");

            // Test Win -> SFX plays & BGM stops
            GameObject.Find("SkipButton")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(150);

            bool sfxPlayingOnWin = sfxSource != null && sfxSource.isPlaying;
            bool bgmAfterWin = bgmSource != null && bgmSource.isPlaying;
            if (!sfxPlayingOnWin || bgmAfterWin) issues++;
            sb.AppendLine($"OnWin: sfxPlaying={sfxPlayingOnWin}, bgmPlaying={bgmAfterWin}");

            // Test Lose path via ShowBattleResult(lossOutcome) -> SFX plays & BGM stays stopped
            var resPopup = typeof(CombatSceneUI).GetField("resultPopup", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) as GameObject;
            if (resPopup != null) resPopup.SetActive(false);
            sfxSource?.Stop();
            AudioManager.Instance.PlayBGM(bgmSource?.clip, true);
            await Task.Delay(50);

            ui.ShowBattleResult(new BattleOutcome { playerWon = false, stars = 0 });
            await Task.Delay(100);
            bool sfxPlayingOnLose = sfxSource != null && sfxSource.isPlaying;
            bool bgmAfterLose = bgmSource != null && bgmSource.isPlaying;
            if (!sfxPlayingOnLose || bgmAfterLose) issues++;
            sb.AppendLine($"OnLose: sfxPlaying={sfxPlayingOnLose}, bgmPlaying={bgmAfterLose}");

            // Return to MHoi1 -> verify map BGM auto-resumes
            SceneManager.LoadScene("MHoi1");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "MHoi1" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(250);
            bool bgmResumedOnMap = bgmSource != null && bgmSource.isPlaying;
            if (!bgmResumedOnMap) issues++;
            sb.AppendLine($"BackToMap: bgmResumed={bgmResumedOnMap}, clip='{bgmSource?.clip?.name}'");
        }
        finally
        {
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            PlayerPrefs.SetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", prevHighest);
            PlayerPrefs.SetInt("CAMPAIGN_PENDING_UNLOCK_FROM", prevPending);
            PlayerPrefs.Save();
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
            PlayerDataManager.EnsureInstance()?.Load();
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(Path.Combine(outDir, "combat_win_sound_verify.txt"), sb.ToString());
        return $"OK: CombatWinSoundVerify issues={issues}";
    }
}
