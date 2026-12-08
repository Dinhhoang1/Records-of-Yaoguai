using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FinalUICheck
{
    public static string RunStaticAudit()
    {
        var sb = new StringBuilder();
        string orig = SceneManager.GetActiveScene().path;
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });

        int totalMissingScripts = 0;
        int totalBrokenEvents = 0;
        int totalNullScrolls = 0;
        int totalIssues = 0;

        sb.AppendLine($"=== FINAL STATIC AUDIT ({guids.Length} scenes) ===");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            int missingScripts = 0, brokenEvents = 0, nullScrolls = 0;
            bool hasEventSystem = false, hasResponsive = false, hasSafeArea = false;
            var activePopups = new List<string>();
            var brokenList = new List<string>();

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null)
                    hasEventSystem = true;
                if (root.GetComponentInChildren<ResponsiveCanvasScaler>(true) != null)
                    hasResponsive = true;
                if (root.GetComponentInChildren<SafeAreaFitter>(true) != null)
                    hasSafeArea = true;

                foreach (Transform tf in root.GetComponentsInChildren<Transform>(true))
                {
                    var comps = tf.GetComponents<Component>();
                    for (int i = 0; i < comps.Length; i++)
                    {
                        if (comps[i] == null)
                        {
                            missingScripts++;
                            brokenList.Add($"MissingScript@{tf.name}");
                        }
                    }

                    var sr = tf.GetComponent<ScrollRect>();
                    if (sr != null && (sr.content == null || sr.viewport == null))
                    {
                        nullScrolls++;
                        brokenList.Add($"NullScroll@{tf.name}");
                    }

                    var btn = tf.GetComponent<Button>();
                    if (btn != null)
                    {
                        for (int p = 0; p < btn.onClick.GetPersistentEventCount(); p++)
                        {
                            if (btn.onClick.GetPersistentTarget(p) == null || string.IsNullOrEmpty(btn.onClick.GetPersistentMethodName(p)))
                            {
                                brokenEvents++;
                                brokenList.Add($"BrokenEvent@{tf.name}");
                            }
                        }
                    }

                    // Check popups that should start closed
                    if (tf.name == "ChestRewardPopup" || tf.name == "PauseUI" || tf.name == "ResultPopup" ||
                        tf.name == "SummonResultPopup" || tf.name == "TranHinhBox" || tf.name == "HeroStorage" ||
                        tf.name == "Close" || tf.name == "setting")
                    {
                        if (tf.gameObject.activeSelf) activePopups.Add(tf.name);
                    }
                }
            }

            if (!hasEventSystem || !hasResponsive || !hasSafeArea || missingScripts > 0 || brokenEvents > 0 || nullScrolls > 0 || activePopups.Count > 0)
            {
                totalIssues++;
            }

            totalMissingScripts += missingScripts;
            totalBrokenEvents += brokenEvents;
            totalNullScrolls += nullScrolls;

            sb.AppendLine($"- {scene.name}: EventSys={hasEventSystem}, Responsive={hasResponsive}, SafeArea={hasSafeArea}, MissingScripts={missingScripts}, BrokenEvents={brokenEvents}, NullScrolls={nullScrolls}, ActivePopups={(activePopups.Count == 0 ? "NONE" : string.Join(",", activePopups))}");
            if (brokenList.Count > 0) sb.AppendLine("  Issues: " + string.Join("; ", brokenList));
        }

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        sb.AppendLine($"TOTAL: missingScripts={totalMissingScripts}, brokenEvents={totalBrokenEvents}, nullScrolls={totalNullScrolls}, sceneIssues={totalIssues}");
        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\final_static_audit.txt";
        File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return $"Static audit done: missingScripts={totalMissingScripts}, brokenEvents={totalBrokenEvents}, nullScrolls={totalNullScrolls}, sceneIssues={totalIssues}";
    }

    public static async Task<string> RunPlayModeE2E()
    {
        var sb = new StringBuilder();
        var failures = new List<string>();

        void Assert(bool cond, string label)
        {
            sb.AppendLine($"[{(cond ? "PASS" : "FAIL")}] {label}");
            if (!cond) failures.Add(label);
        }

        // Reset progress cleanly before test
        CampaignProgress.ResetProgress();

        // 1. loadingscene
        await Load("loadingscene");
        await Task.Delay(2500);
        var vaoBtn = GameObject.Find("Canvas/SafeArea/Vaogaem")?.GetComponent<Button>();
        Assert(vaoBtn != null && vaoBtn.gameObject.activeInHierarchy && vaoBtn.interactable, "loadingscene: Vaogaem ready after load");
        if (vaoBtn != null) vaoBtn.onClick.Invoke();
        await WaitForScene("mainscreen", 3f);
        Assert(SceneManager.GetActiveScene().name == "mainscreen", "loadingscene -> mainscreen transition");
        await Task.Delay(350);

        // 2. mainscreen Settings + BottomTab -> heroscreen
        var mainUi = UnityEngine.Object.FindFirstObjectByType<MainScreenUI>();
        mainUi?.OpenSettings();
        await Task.Delay(100);
        var settingGo = GameObject.Find("Canvas/setting");
        Assert(settingGo != null && settingGo.activeSelf, "mainscreen: Settings opens");
        mainUi?.CloseSettings();
        await Task.Delay(100);
        Assert(settingGo != null && !settingGo.activeSelf, "mainscreen: Settings closes");

        var bt2 = GameObject.Find("Canvas/SafeArea/Button/bt2")?.GetComponent<Button>();
        bt2?.onClick.Invoke();
        await WaitForScene("heroscreen", 3f);
        Assert(SceneManager.GetActiveScene().name == "heroscreen", "mainscreen -> heroscreen tab");
        await Task.Delay(350);

        // 3. heroscreen XepTran -> '+' -> Close
        var xepBtn = GameObject.Find("Canvas/SafeArea/XepTran")?.GetComponent<Button>();
        xepBtn?.onClick.Invoke();
        await Task.Delay(100);
        var box = GameObject.Find("Canvas/SafeArea/TranHinhBox");
        var hs = GameObject.Find("Canvas/SafeArea/HeroStorage");
        var closeBtn = GameObject.Find("Canvas/SafeArea/Close")?.GetComponent<Button>();
        Assert(box != null && box.activeSelf && hs != null && !hs.activeSelf, "heroscreen: XepTran opens box, keeps HeroStorage hidden");
        var p1 = GameObject.Find("Canvas/SafeArea/TranHinhBox/TranHinhSlot/Slot1/p1")?.GetComponent<Button>();
        p1?.onClick.Invoke();
        await Task.Delay(100);
        Assert(hs != null && hs.activeSelf, "heroscreen: clicking '+' reveals HeroStorage");
        closeBtn?.onClick.Invoke();
        await Task.Delay(100);
        Assert(box != null && !box.activeSelf && hs != null && !hs.activeSelf && closeBtn != null && !closeBtn.gameObject.activeSelf, "heroscreen: Close hides box, storage & dim");

        // 4. heroscreen -> dogiamscreen -> Close check
        var dogiamBtn = GameObject.Find("Canvas/SafeArea/dogiam")?.GetComponent<Button>();
        dogiamBtn?.onClick.Invoke();
        await WaitForScene("dogiamscreen", 3f);
        Assert(SceneManager.GetActiveScene().name == "dogiamscreen", "heroscreen -> dogiamscreen subtab");
        await Task.Delay(350);

        // 5. phubanscreen chapter locks -> MHoi1
        var bt3 = GameObject.Find("Canvas/SafeArea/Button/bt3")?.GetComponent<Button>();
        bt3?.onClick.Invoke();
        await WaitForScene("phubanscreen", 3f);
        Assert(SceneManager.GetActiveScene().name == "phubanscreen", "dogiamscreen -> phubanscreen tab");
        await Task.Delay(350);

        var ch1Btn = GameObject.Find("Canvas/SafeArea/Map/Scroll View/Viewport/Content/total map/map1")?.GetComponent<Button>();
        var ch2Btn = GameObject.Find("Canvas/SafeArea/Map/Scroll View/Viewport/Content/total map/map1 (1)")?.GetComponent<Button>();
        Assert(ch1Btn != null && ch1Btn.interactable && ch2Btn != null && !ch2Btn.interactable, "phubanscreen: Ch1 unlocked, Ch2 locked");
        ch1Btn?.onClick.Invoke();
        await WaitForScene("MHoi1", 3f);
        Assert(SceneManager.GetActiveScene().name == "MHoi1", "phubanscreen Ch1 -> MHoi1");
        await Task.Delay(350);

        // 6. MHoi1 Chest popup & Stage 1 -> UICombat
        var chest10 = GameObject.Find("Canvas/SafeArea/StarRewardBox/StarRewardBar/ChestGrp/Chest 10")?.GetComponent<Button>();
        chest10?.onClick.Invoke();
        await Task.Delay(250);
        var chestPopup = GameObject.Find("Canvas/SafeArea/ChestRewardPopup");
        Assert(chestPopup != null && chestPopup.activeSelf, "MHoi1: Chest 10 popup opens");
        var chestClose = GameObject.Find("Canvas/SafeArea/ChestRewardPopup/Button")?.GetComponent<Button>();
        chestClose?.onClick.Invoke();
        await Task.Delay(100);
        Assert(chestPopup != null && !chestPopup.activeSelf, "MHoi1: Chest popup closes");

        var stg1 = GameObject.Find("Canvas/SafeArea/Map/Scroll View/Viewport/Content/Stage1")?.GetComponent<Button>();
        stg1?.onClick.Invoke();
        await WaitForScene("UICombat", 3f);
        Assert(SceneManager.GetActiveScene().name == "UICombat", "MHoi1 Stage1 -> UICombat");
        await Task.Delay(350);

        // 7. UICombat Speed, Pause, Skip/Result -> MHoi1
        var stageTitle = GameObject.Find("Canvas/SafeArea/TopHUD/StageNameText")?.GetComponent<TMP_Text>();
        Assert(stageTitle != null && stageTitle.text.Contains("Hồi 1 - Ải 1"), "UICombat: stage title populated");

        var combatUi = UnityEngine.Object.FindFirstObjectByType<CombatSceneUI>();
        var speedBtn = GameObject.Find("Canvas/SafeArea/BottomHUD/SpeedButton")?.GetComponent<Button>();
        speedBtn?.onClick.Invoke();
        await Task.Delay(50);
        Assert(Mathf.Approximately(Time.timeScale, 2f), "UICombat: Speed toggles to 2x");

        var pauseBtn = GameObject.Find("Canvas/SafeArea/TopHUD/PauseButton")?.GetComponent<Button>();
        pauseBtn?.onClick.Invoke();
        await Task.Delay(50);
        var pauseUi = GameObject.Find("Canvas/SafeArea/PauseUI");
        Assert(pauseUi != null && pauseUi.activeSelf && Mathf.Approximately(Time.timeScale, 0f), "UICombat: PauseUI opens & timeScale=0");

        var contBtn = GameObject.Find("Canvas/SafeArea/PauseUI/ContinueBtn")?.GetComponent<Button>();
        contBtn?.onClick.Invoke();
        await Task.Delay(50);
        Assert(pauseUi != null && !pauseUi.activeSelf && Mathf.Approximately(Time.timeScale, 2f), "UICombat: Continue restores timeScale=2x");

        var skipBtn = GameObject.Find("Canvas/SafeArea/BottomHUD/SkipButton")?.GetComponent<Button>();
        skipBtn?.onClick.Invoke();
        await Task.Delay(250);
        var resPopup = GameObject.Find("Canvas/SafeArea/ResultPopup");
        Assert(resPopup != null && resPopup.activeSelf, "UICombat: Skip opens ResultPopup");

        var resCloseBtn = resPopup != null ? resPopup.GetComponent<Button>() : null;
        resCloseBtn?.onClick.Invoke();
        await WaitForScene("MHoi1", 3f);
        Assert(SceneManager.GetActiveScene().name == "MHoi1" && Mathf.Approximately(Time.timeScale, 1f), "UICombat Result -> MHoi1 (timeScale=1)");
        await Task.Delay(350);

        // 8. bagscreen filter tabs
        await Load("bagscreen");
        var bagTabs = UnityEngine.Object.FindFirstObjectByType<BagFilterTabUI>();
        var btnMat = GameObject.Find("Canvas/SafeArea/BagPanel/TopTabs/Btn meter")?.GetComponent<Button>();
        btnMat?.onClick.Invoke();
        await Task.Delay(50);
        Assert(bagTabs != null && bagTabs.ActiveTabIndex == 2, "bagscreen: filter tabs switch cleanly");

        // 9. sumscreen x1 / x10 summon popup & close
        var bt5 = GameObject.Find("Canvas/SafeArea/Button/bt5")?.GetComponent<Button>();
        bt5?.onClick.Invoke();
        await WaitForScene("sumscreen", 3f);
        Assert(SceneManager.GetActiveScene().name == "sumscreen", "bagscreen -> sumscreen tab");
        await Task.Delay(350);

        var sum10 = GameObject.Find("Canvas/SafeArea/SumButton/sumx10")?.GetComponent<Button>();
        sum10?.onClick.Invoke();
        await Task.Delay(250);
        var sumPop = GameObject.Find("Canvas/SafeArea/SummonResultPopup");
        var sumTitle = GameObject.Find("Canvas/SafeArea/SummonResultPopup/Text (TMP)")?.GetComponent<TMP_Text>();
        Assert(sumPop != null && sumPop.activeSelf && sumTitle != null && sumTitle.text.Contains("x10"), "sumscreen: sumx10 opens popup (x10)");
        var sumClose = sumPop != null ? sumPop.GetComponent<Button>() : null;
        sumClose?.onClick.Invoke();
        await Task.Delay(100);
        Assert(sumPop != null && !sumPop.activeSelf, "sumscreen: SummonResultPopup closes on click");

        // 10. updatehero -> Back to heroscreen
        await Load("updatehero");
        var uh = UnityEngine.Object.FindFirstObjectByType<UpdateHeroUI>();
        Assert(uh != null, "updatehero: UpdateHeroUI present");
        var backHero = GameObject.Find("Canvas/SafeArea/TopHUD/Btn_Back")?.GetComponent<Button>();
        backHero?.onClick.Invoke();
        await WaitForScene("heroscreen", 3f);
        Assert(SceneManager.GetActiveScene().name == "heroscreen", "updatehero Back -> heroscreen");

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\final_e2e_report.txt";
        File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return $"E2E finished: failures={failures.Count}. Details: {outPath}";
    }

    private static async Task Load(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
        await WaitForScene(sceneName, 3f);
        await Task.Delay(250);
    }

    private static async Task WaitForScene(string sceneName, float timeoutSec)
    {
        float elapsed = 0f;
        while (SceneManager.GetActiveScene().name != sceneName && elapsed < timeoutSec)
        {
            await Task.Delay(50);
            elapsed += 0.05f;
        }
    }
}
