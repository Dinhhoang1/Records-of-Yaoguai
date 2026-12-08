using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaptureAuditTour
{
    public static async Task<string> GoLoadingEnd()
    {
        SceneManager.LoadScene("loadingscene");
        await WaitScene("loadingscene");
        await Task.Delay(2500);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> GoMain()
    {
        SceneManager.LoadScene("mainscreen");
        await WaitScene("mainscreen");
        await Task.Delay(300);
        var c = Object.FindFirstObjectByType<Canvas>();
        var sa = c != null ? c.transform.Find("SafeArea") : null;
        return $"scene={SceneManager.GetActiveScene().name}, Screen={Screen.width}x{Screen.height}, CanvasScale={(c!=null?c.transform.localScale.ToString():"null")}, SafeAreaScale={(sa!=null?sa.localScale.ToString():"null")}";
    }

    public static async Task<string> OpenMainSetting()
    {
        var ui = Object.FindFirstObjectByType<MainScreenUI>();
        if (ui != null) ui.OpenSettings();
        await Task.Delay(200);
        return "main_setting_open";
    }

    public static async Task<string> GoPhuBan()
    {
        SceneManager.LoadScene("phubanscreen");
        await WaitScene("phubanscreen");
        await Task.Delay(350);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> GoMHoi1()
    {
        SceneManager.LoadScene("MHoi1");
        await WaitScene("MHoi1");
        await Task.Delay(300);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> OpenChestPopup()
    {
        var chest = Object.FindFirstObjectByType<StageChestUI>();
        if (chest != null) chest.OpenChestPopup(10);
        await Task.Delay(350);
        return "chest_open";
    }

    public static async Task<string> GoCombat()
    {
        SceneManager.LoadScene("UICombat");
        await WaitScene("UICombat");
        await Task.Delay(300);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> OpenCombatPause()
    {
        var ui = Object.FindFirstObjectByType<CombatSceneUI>();
        if (ui != null) ui.OpenPause();
        await Task.Delay(200);
        return "combat_pause";
    }

    public static async Task<string> GoUpdateHero()
    {
        SceneManager.LoadScene("updatehero");
        await WaitScene("updatehero");
        await Task.Delay(300);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> GoDaoCu()
    {
        SceneManager.LoadScene("daocuscreen");
        await WaitScene("daocuscreen");
        await Task.Delay(300);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> GoQua()
    {
        SceneManager.LoadScene("quascreen");
        await WaitScene("quascreen");
        await Task.Delay(300);
        return SceneManager.GetActiveScene().name;
    }

    public static async Task<string> OpenHeroXepTran()
    {
        SceneManager.LoadScene("heroscreen");
        await WaitScene("heroscreen");
        await Task.Delay(250);
        var safe = GameObject.Find("SafeArea")?.transform;
        if (safe != null)
        {
            var btn = safe.Find("XepTran")?.GetComponent<UnityEngine.UI.Button>();
            if (btn != null) btn.onClick.Invoke();
        }
        await Task.Delay(250);
        return "hero_xeptran";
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
