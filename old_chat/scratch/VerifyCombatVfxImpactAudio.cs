using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyCombatVfxImpactAudio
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
            await Task.Delay(250);

            var bc = Object.FindFirstObjectByType<BattleController>();
            if (bc == null) return "ERR: BattleController not found";

            var sfxSrc = typeof(BattleController).GetField("combatSfxSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bc) as AudioSource;
            bool sawSilentDuringFlight = false;
            bool sawProjectile = false;
            bool sawImpactAndNormalAudio = false;
            bool sawRageProjectile = false;
            bool sawRageBurst = false;

            int waitMs = 0;
            while (waitMs < 9000 && (!sawSilentDuringFlight || !sawImpactAndNormalAudio || !sawRageProjectile || !sawRageBurst))
            {
                await Task.Delay(35);
                waitMs += 35;

                var layer = GameObject.Find("SafeArea/Battlefield/AttackFXLayer")?.transform;
                if (layer == null) continue;

                var normProj = layer.Find("NormalAttackVFX");
                var normBurst = layer.Find("NormalImpactBurst");
                var rageProj = layer.Find("RageAttackVFX");
                var rageBurst = layer.Find("RageImpactBurst");

                if (normProj != null)
                {
                    if (!sawProjectile)
                    {
                        sawProjectile = true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "combat_attack_projectile.png"));
                    }
                    if (sfxSrc != null && !sfxSrc.isPlaying)
                    {
                        sawSilentDuringFlight = true;
                    }
                }

                if (normBurst != null && sfxSrc != null && sfxSrc.isPlaying && sfxSrc.clip != null && sfxSrc.clip.name == "sfxcombat")
                {
                    if (!sawImpactAndNormalAudio)
                    {
                        sawImpactAndNormalAudio = true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "combat_attack_impact.png"));
                    }
                }

                if (rageProj != null) sawRageProjectile = true;
                if (rageBurst != null) sawRageBurst = true;
            }

            if (!sawProjectile || !sawSilentDuringFlight || !sawImpactAndNormalAudio || !sawRageProjectile || !sawRageBurst)
            {
                issues++;
            }
            sb.AppendLine($"NormalVFX: proj={sawProjectile}, silentWhileFlying={sawSilentDuringFlight}, audioStartedOnImpact={sawImpactAndNormalAudio}");
            sb.AppendLine($"RageVFX: rageProj={sawRageProjectile}, rageBurst={sawRageBurst}");

            GameObject.Find("SkipButton")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(120);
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
        File.WriteAllText(Path.Combine(outDir, "combat_vfx_impact_verify.txt"), sb.ToString());
        return $"OK: CombatVfxImpactVerify issues={issues}";
    }
}
