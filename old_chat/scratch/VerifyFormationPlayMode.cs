using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyFormationPlayMode
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        bool hadSave = File.Exists(savePath);
        string backupJson = hadSave ? File.ReadAllText(savePath) : null;
        int prevHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", -999);
        int prevPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", -999);

        var sb = new StringBuilder();
        int issues = 0;

        try
        {
            var mgr = PlayerDataManager.EnsureInstance();
            var db = GameDatabase.Instance;
            mgr.Data.level = 1;
            mgr.Data.formationSlots = new string[6];
            mgr.Data.ownedHeroes.Clear();
            for (int i = 0; i < Mathf.Min(12, db.heroes.Count); i++)
            {
                mgr.Data.ownedHeroes.Add(new OwnedHeroData
                {
                    instanceId = $"test_inst_{i}",
                    heroId = db.heroes[i].heroId,
                    level = (i == 0 ? 120 : 1),
                    starLevel = 1
                });
            }
            mgr.Data.formationSlots[0] = "test_inst_0";

            SceneManager.LoadScene("heroscreen", LoadSceneMode.Single);
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "heroscreen" && w < 5f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(250);

            var fm = UnityEngine.Object.FindFirstObjectByType<FormationUI>(FindObjectsInactive.Include);
            fm.OnXepTranOpened();
            await Task.Delay(200);

            // Check Lv.1 locks on Slot2..Slot6
            var slotRoot = GameObject.Find("Canvas/SafeArea/TranHinhBox/TranHinhSlot").transform;
            for (int i = 0; i < 6; i++)
            {
                var lockLbl = slotRoot.Find($"Slot{i + 1}/LockLabel")?.GetComponent<TextMeshProUGUI>();
                bool lockActive = lockLbl != null && lockLbl.gameObject.activeSelf;
                sb.AppendLine($"Lv1 Slot{i + 1}: lockActive={lockActive}, text=\"{(lockActive ? lockLbl.text.Replace("\n", " ") : "-")}\"");
                if (i == 0 && lockActive) issues++;
                if (i > 0 && !lockActive) issues++;
            }

            // Try assigning to locked slot 2 -> must fail
            bool lockedAssign = mgr.AssignFormationSlot(1, "test_inst_1");
            sb.AppendLine($"Lv1 AssignFormationSlot(1)={lockedAssign}");
            if (lockedAssign) issues++;

            // Click locked slot 2 to show toast
            slotRoot.Find("Slot2/p2").GetComponent<Button>().onClick.Invoke();
            await Task.Delay(100);

            // Check HeroStorage clipping & bounds relative to TranHinhBox and Viewport
            var thRt = GameObject.Find("Canvas/SafeArea/TranHinhBox").GetComponent<RectTransform>();
            var hsRt = GameObject.Find("Canvas/SafeArea/HeroStorage").GetComponent<RectTransform>();
            var vpRt = GameObject.Find("Canvas/SafeArea/HeroStorage/Scroll View/Viewport").GetComponent<RectTransform>();
            bool hasRectMask = vpRt.GetComponent<RectMask2D>() != null;
            sb.AppendLine($"Boxes: TranHinh offMin={thRt.offsetMin}, HeroStorage offMin={hsRt.offsetMin}, offMax={hsRt.offsetMax}, RectMask2D={hasRectMask}");
            if (!hasRectMask) issues++;

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "formation_lv1.png"));
            await Task.Delay(150);

            // Test Lv.12 unlocks slots 1, 2, 3 (Lv 1, 5, 10) while 4, 5, 6 stay locked (15, 20, 25)
            mgr.Data.level = 12;
            fm.RefreshAll();
            await Task.Delay(100);
            for (int i = 0; i < 6; i++)
            {
                var lockLbl = slotRoot.Find($"Slot{i + 1}/LockLabel")?.GetComponent<TextMeshProUGUI>();
                bool lockActive = lockLbl != null && lockLbl.gameObject.activeSelf;
                sb.AppendLine($"Lv12 Slot{i + 1}: lockActive={lockActive}");
                if (i <= 2 && lockActive) issues++;
                if (i >= 3 && !lockActive) issues++;
            }

            bool ok2 = mgr.AssignFormationSlot(1, "test_inst_1");
            bool ok3 = mgr.AssignFormationSlot(2, "test_inst_2");
            bool locked4 = mgr.AssignFormationSlot(3, "test_inst_3");
            fm.RefreshAll();
            await Task.Delay(150);
            sb.AppendLine($"Lv12 Assigns: slot2={ok2}, slot3={ok3}, slot4(locked)={locked4}");
            if (!ok2 || !ok3 || locked4) issues++;

            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "formation_lv12.png"));
            await Task.Delay(150);

            sb.AppendLine($"TOTAL_ISSUES={issues}");
            File.WriteAllText(Path.Combine(outDir, "formation_verify.txt"), sb.ToString());
            return $"OK: Formation issues={issues}";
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
