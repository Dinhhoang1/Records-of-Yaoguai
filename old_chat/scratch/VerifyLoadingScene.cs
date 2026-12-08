using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyLoadingScene
{
    public static async Task<string> TestFlow()
    {
        if (!Application.isPlaying)
        {
            return "ERROR: Not in Play Mode.";
        }

        // Wait 0.8s so loading is mid-progress
        await Task.Delay(800);
        var loadingImg = GameObject.Find("ProgressFill")?.GetComponent<Image>();
        float midFill = loadingImg != null ? loadingImg.fillAmount : -1f;
        var vaogaemBefore = GameObject.Find("Vaogaem");
        bool activeBefore = vaogaemBefore != null && vaogaemBefore.activeInHierarchy;

        // Wait another 2.0s so loading finishes and Vaogaem appears
        await Task.Delay(2000);
        var enterBtn = GameObject.Find("Vaogaem")?.GetComponent<Button>();
        bool activeAfter = enterBtn != null && enterBtn.gameObject.activeInHierarchy;
        bool hasAudioMgr = AudioManager.Instance != null;

        if (enterBtn == null || !activeAfter)
        {
            return $"FAIL: Vaogaem not active after loading (midFill={midFill:F2}, activeBefore={activeBefore}, activeAfter={activeAfter}, hasAudioMgr={hasAudioMgr})";
        }

        // Click Vaogaem
        enterBtn.onClick.Invoke();

        // Wait up to 3 seconds for mainscreen to load
        float waited = 0f;
        while (SceneManager.GetActiveScene().name != "mainscreen" && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }

        string activeScene = SceneManager.GetActiveScene().name;
        bool audioPersisted = AudioManager.Instance != null;
        return $"OK: midFill={midFill:F2}, activeBefore={activeBefore}, activeAfter={activeAfter}, activeScene={activeScene}, audioPersisted={audioPersisted}";
    }
}
