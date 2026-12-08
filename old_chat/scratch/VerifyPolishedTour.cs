using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyPolishedTour
{
    public static async Task<string> GoSum()
    {
        SceneManager.LoadScene("sumscreen");
        await WaitScene("sumscreen");
        await Task.Delay(250);
        return "sum_normal";
    }

    public static async Task<string> TriggerSum10()
    {
        var ui = Object.FindFirstObjectByType<SummonSceneUI>();
        if (ui != null) ui.OpenSummonResult(10);
        await Task.Delay(350);
        return "sum_popup";
    }

    public static async Task<string> GoCombat()
    {
        SceneManager.LoadScene("UICombat");
        await WaitScene("UICombat");
        await Task.Delay(250);
        return "combat_normal";
    }

    public static async Task<string> TriggerCombatSkip()
    {
        var ui = Object.FindFirstObjectByType<CombatSceneUI>();
        if (ui != null) ui.OpenResultPopup();
        await Task.Delay(350);
        return "combat_result";
    }

    public static async Task<string> GoHeroXepTran()
    {
        SceneManager.LoadScene("heroscreen");
        await WaitScene("heroscreen");
        await Task.Delay(250);
        var btn = GameObject.Find("Canvas/SafeArea/XepTran")?.GetComponent<UnityEngine.UI.Button>();
        if (btn != null) btn.onClick.Invoke();
        await Task.Delay(150);
        var hs1 = GameObject.Find("Canvas/SafeArea/HeroStorage");
        bool afterXepTran = hs1 != null && hs1.activeSelf;

        var p1 = GameObject.Find("Canvas/SafeArea/TranHinhBox/TranHinhSlot/Slot1/p1")?.GetComponent<UnityEngine.UI.Button>();
        if (p1 != null) p1.onClick.Invoke();
        await Task.Delay(150);
        bool afterPlus = hs1 != null && hs1.activeSelf;

        // Re-click XepTran or hide storage to return to initial state if needed
        return $"afterXepTran_storageActive={afterXepTran}, afterPlus_storageActive={afterPlus}";
    }

    public static async Task<string> GoMHoi1()
    {
        SceneManager.LoadScene("MHoi1");
        await WaitScene("MHoi1");
        await Task.Delay(250);
        return "mhoi1_normal";
    }

    public static async Task<string> TriggerChest()
    {
        var chest = Object.FindFirstObjectByType<StageChestUI>();
        if (chest != null) chest.OpenChestPopup(10);
        await Task.Delay(350);
        return "mhoi1_chest";
    }

    public static async Task<string> GoMainSetting()
    {
        SceneManager.LoadScene("mainscreen");
        await WaitScene("mainscreen");
        await Task.Delay(250);
        var ui = Object.FindFirstObjectByType<MainScreenUI>();
        if (ui != null) ui.OpenSettings();
        await Task.Delay(200);
        return "main_setting";
    }

    public static async Task<string> GoUpdateHero()
    {
        SceneManager.LoadScene("updatehero");
        await WaitScene("updatehero");
        await Task.Delay(250);
        return "updatehero";
    }

    private static async Task WaitScene(string sceneName)
    {
        float w = 0f;
        while (SceneManager.GetActiveScene().name != sceneName && w < 3f)
        {
            await Task.Delay(50);
            w += 0.05f;
        }
    }
}
