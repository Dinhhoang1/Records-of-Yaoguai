using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyCombatSfxPhases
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

            var normalClip = typeof(BattleController).GetField("normalAttackSfx", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bc) as AudioClip;
            var rageClip = typeof(BattleController).GetField("rageSkillSfx", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bc) as AudioClip;
            var sfxSrc = typeof(BattleController).GetField("combatSfxSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bc) as AudioSource;
            if (normalClip == null || normalClip.name != "sfxcombat" || rageClip == null || rageClip.name != "sfxcbrage" || sfxSrc == null) issues++;
            sb.AppendLine($"Clips: normal='{normalClip?.name}', rage='{rageClip?.name}', srcReady={sfxSrc != null}");

            // Poll live battle playback until we observe both sfxcombat AND sfxcbrage + ChargeGlow active
            bool sawNormal = false;
            bool sawRageCharge = false;
            bool sawChargeGlowDuringRage = false;
            bool sawCastGlowCleared = false;
            int waitMs = 0;

            while (waitMs < 9000 && (!sawNormal || !sawRageCharge || !sawCastGlowCleared))
            {
                await Task.Delay(100);
                waitMs += 100;
                if (sfxSrc != null && sfxSrc.isPlaying && sfxSrc.clip != null)
                {
                    if (sfxSrc.clip.name == "sfxcombat") sawNormal = true;
                    if (sfxSrc.clip.name == "sfxcbrage")
                    {
                        sawRageCharge = true;
                        var views = Object.FindObjectsByType<BattleUnitView>(FindObjectsSortMode.None);
                        bool anyGlowActive = false;
                        foreach (var v in views)
                        {
                            var cg = v.transform.Find("ChargeGlow");
                            if (cg != null && cg.gameObject.activeSelf) anyGlowActive = true;
                        }
                        if (anyGlowActive && !sawChargeGlowDuringRage)
                        {
                            sawChargeGlowDuringRage = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "combat_rage_charge.png"));
                        }
                        else if (sawChargeGlowDuringRage && !anyGlowActive)
                        {
                            sawCastGlowCleared = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "combat_rage_cast.png"));
                        }
                    }
                }
            }

            if (!sawNormal || !sawRageCharge || !sawChargeGlowDuringRage || !sawCastGlowCleared) issues++;
            sb.AppendLine($"Playback: normalSfx={sawNormal}, rageSfx={sawRageCharge}, chargeGlowPhase={sawChargeGlowDuringRage}, castClearedGlow={sawCastGlowCleared}");

            // Test Skip clears combat audio cleanly
            GameObject.Find("SkipButton")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(120);
            bool combatAudioStoppedOnSkip = sfxSrc == null || !sfxSrc.isPlaying;
            if (!combatAudioStoppedOnSkip) issues++;
            sb.AppendLine($"SkipCleanup: combatSfxStopped={combatAudioStoppedOnSkip}");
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
        File.WriteAllText(Path.Combine(outDir, "combat_sfx_phases_verify.txt"), sb.ToString());
        return $"OK: CombatSfxPhasesVerify issues={issues}";
    }
}
