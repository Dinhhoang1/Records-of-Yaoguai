using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyBottomTabs
{
    public static async Task<string> TourAllTabs()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(300);

        string s1 = CheckCurrentTab("mainscreen", "mainscreen", "Borderglow");

        if (!await ClickAndWait("bt2", "heroscreen")) return "FAIL: bt2 -> heroscreen";
        string s2 = CheckCurrentTab("heroscreen", "hero", "borderglow2");

        if (!await ClickAndWait("bt3", "phubanscreen")) return "FAIL: bt3 -> phubanscreen";
        string s3 = CheckCurrentTab("phubanscreen", "phuban", "borderglow3");

        if (!await ClickAndWait("bt4", "bagscreen")) return "FAIL: bt4 -> bagscreen";
        string s4 = CheckCurrentTab("bagscreen", "bag", "borderglow4");

        if (!await ClickAndWait("bt5", "sumscreen")) return "FAIL: bt5 -> sumscreen";
        string s5 = CheckCurrentTab("sumscreen", "sum", "borderglow5");

        return $"OK: {s1} | {s2} | {s3} | {s4} | {s5}";
    }

    private static async Task<bool> ClickAndWait(string btName, string expectedScene)
    {
        var btn = GameObject.Find(btName)?.GetComponent<Button>();
        if (btn == null) return false;
        btn.onClick.Invoke();
        float waited = 0f;
        while (SceneManager.GetActiveScene().name != expectedScene && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }
        await Task.Delay(200);
        return SceneManager.GetActiveScene().name == expectedScene;
    }

    private static string CheckCurrentTab(string scene, string iconName, string glowName)
    {
        var iconGo = GameObject.Find(iconName);
        var glowGo = GameObject.Find(glowName);
        float sc = iconGo != null ? iconGo.transform.localScale.x : 0f;
        bool g = glowGo != null && glowGo.activeInHierarchy;
        return $"{scene}(scale={sc:F2},glow={g})";
    }
}
