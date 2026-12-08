using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyAllBasics
{
    public static async Task<string> RunFullTour()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(300);

        // 1. Sum -> DaoCu -> Qua -> Sum
        if (!await ClickAndWait("bt5", "sumscreen")) return "FAIL: bt5 -> sumscreen";
        if (!await ClickAndWait("daocu", "daocuscreen")) return "FAIL: daocu -> daocuscreen";
        if (!await ClickAndWait("qua", "quascreen")) return "FAIL: qua -> quascreen";
        if (!await ClickAndWait("batyeu", "sumscreen")) return "FAIL: batyeu -> sumscreen";

        // 2. Bag filter tabs
        if (!await ClickAndWait("bt4", "bagscreen")) return "FAIL: bt4 -> bagscreen";
        GameObject.Find("btn chess")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(100);
        int bagTab = Object.FindFirstObjectByType<BagFilterTabUI>()?.ActiveTabIndex ?? -1;

        // 3. Hero -> DoGiam -> Hero
        if (!await ClickAndWait("bt2", "heroscreen")) return "FAIL: bt2 -> heroscreen";
        if (!await ClickAndWait("dogiam", "dogiamscreen")) return "FAIL: dogiam -> dogiamscreen";
        if (!await ClickAndWait("yeuma", "heroscreen")) return "FAIL: yeuma -> heroscreen";

        // 4. Direct check updatehero Btn_Back -> heroscreen
        SceneTransitionManager.LoadScene("updatehero", 0.1f, 0.1f);
        float w = 0f;
        while ((SceneManager.GetActiveScene().name != "updatehero" || SceneTransitionManager.IsTransitioning) && w < 3f)
        {
            await Task.Delay(50);
            w += 0.05f;
        }
        if (!await ClickAndWait("Btn_Back", "heroscreen")) return "FAIL: Btn_Back -> heroscreen";

        // 5. PhuBan -> MHoi1 -> Chest popup
        if (!await ClickAndWait("bt3", "phubanscreen")) return "FAIL: bt3 -> phubanscreen";
        if (!await ClickAndWait("map1", "MHoi1")) return "FAIL: map1 -> MHoi1";

        GameObject.Find("Chest 10 (1)")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(400);
        var popup = GameObject.Find("ChestRewardPopup");
        string chestTitle = GameObject.Find("PopupTitle")?.GetComponent<TextMeshProUGUI>()?.text ?? "null";
        bool chestOpened = popup != null && popup.activeInHierarchy;
        return $"OK_AT_CHEST: bagTab={bagTab}, chestOpened={chestOpened}('{chestTitle}')";
    }

    public static async Task<string> ContinueCombatCheck()
    {
        var popup = GameObject.Find("ChestRewardPopup");
        popup?.transform.Find("Button")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(150);

        if (!await ClickAndWait("Stage1", "UICombat")) return "FAIL: Stage1 -> UICombat";
        GameObject.Find("SpeedButton")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(100);
        float speed2x = Time.timeScale;
        string speedTxt = GameObject.Find("SpeedLabel")?.GetComponent<TextMeshProUGUI>()?.text ?? "?";

        GameObject.Find("PauseButton")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(100);
        float pausedScale = Time.timeScale;
        GameObject.Find("ContinueBtn")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(100);
        float resumedScale = Time.timeScale;

        GameObject.Find("PauseButton")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(100);
        if (!await ClickAndWait("BackToMap", "MHoi1")) return "FAIL: BackToMap -> MHoi1";
        float finalScale = Time.timeScale;

        return $"OK_COMBAT: speed={speed2x}({speedTxt}), pause={pausedScale}->{resumedScale}, finalScale={finalScale}";
    }

    private static async Task<bool> ClickAndWait(string goName, string expectedScene)
    {
        var btn = GameObject.Find(goName)?.GetComponent<Button>();
        if (btn == null) return false;
        btn.onClick.Invoke();
        float waited = 0f;
        while ((SceneManager.GetActiveScene().name != expectedScene || SceneTransitionManager.IsTransitioning) && waited < 4.0f)
        {
            await Task.Delay(50);
            waited += 0.05f;
        }
        await Task.Delay(150);
        return SceneManager.GetActiveScene().name == expectedScene;
    }
}
