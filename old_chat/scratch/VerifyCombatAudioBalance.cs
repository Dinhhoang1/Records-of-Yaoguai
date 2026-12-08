using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyCombatAudioBalance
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
            await Task.Delay(300);

            var bc = Object.FindFirstObjectByType<BattleController>();
            if (bc == null) return "ERR: BattleController not found";

            var bgmSrc = typeof(AudioManager).GetField("bgmSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(AudioManager.Instance) as AudioSource;
            var amSfxSrc = typeof(AudioManager).GetField("sfxSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(AudioManager.Instance) as AudioSource;
            var cbSfxSrc = typeof(BattleController).GetField("combatSfxSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bc) as AudioSource;

            bool bgmStayedOnDuringNormal = false;
            bool bgmStayedOnDuringRage = false;
            float observedCombatVol = -1f;
            float observedBgmVol = bgmSrc != null ? bgmSrc.volume : 0f;

            int waitMs = 0;
            while (waitMs < 7500 && (!bgmStayedOnDuringNormal || !bgmStayedOnDuringRage))
            {
                await Task.Delay(50);
                waitMs += 50;
                if (cbSfxSrc != null && cbSfxSrc.isPlaying && cbSfxSrc.clip != null)
                {
                    observedCombatVol = cbSfxSrc.volume;
                    if (cbSfxSrc.clip.name == "sfxcombat" && bgmSrc != null && bgmSrc.isPlaying) bgmStayedOnDuringNormal = true;
                    if (cbSfxSrc.clip.name == "sfxcbrage" && bgmSrc != null && bgmSrc.isPlaying) bgmStayedOnDuringRage = true;
                }
            }

            if (!bgmStayedOnDuringNormal || !bgmStayedOnDuringRage || observedCombatVol > 0.50f || observedBgmVol < 0.30f) issues++;
            sb.AppendLine($"DuringCombat: bgmVol={observedBgmVol:F2}, combatSfxVol={observedCombatVol:F2}, bgmOnNormal={bgmStayedOnDuringNormal}, bgmOnRage={bgmStayedOnDuringRage}");

            // Trigger Win result -> verify MusicCb turns OFF & Win fanfare plays
            GameObject.Find("SkipButton")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(150);

            bool bgmOffAtWin = bgmSrc != null && !bgmSrc.isPlaying;
            bool winSfxPlaying = amSfxSrc != null && amSfxSrc.isPlaying;
            if (!bgmOffAtWin || !winSfxPlaying) issues++;
            sb.AppendLine($"AtWinResult: bgmOff={bgmOffAtWin}, winSfxPlaying={winSfxPlaying}");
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
        File.WriteAllText(Path.Combine(outDir, "combat_audio_balance_verify.txt"), sb.ToString());
        return $"OK: CombatAudioBalanceVerify issues={issues}";
    }
}
