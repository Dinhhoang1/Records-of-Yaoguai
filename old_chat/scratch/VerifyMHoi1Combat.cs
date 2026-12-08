using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyMHoi1Combat
{
    public static async Task<string> TestFlow()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(300);

        var stage5 = GameObject.Find("5")?.GetComponent<Button>();
        if (stage5 == null) return "ERROR: Stage 5 button not found";

        stage5.onClick.Invoke();

        float waited = 0f;
        while (SceneManager.GetActiveScene().name != "UICombat" && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }
        await Task.Delay(350);

        string combatScene = SceneManager.GetActiveScene().name;
        string stageTitle = GameObject.Find("StageNameText")?.GetComponent<TextMeshProUGUI>()?.text ?? "null";

        // Open PauseUI & click BackToMap
        var pauseBtn = GameObject.Find("PauseButton")?.GetComponent<Button>();
        if (pauseBtn == null) return "ERROR: PauseButton not found";
        pauseBtn.onClick.Invoke();
        await Task.Delay(150);

        var backBtn = GameObject.Find("BackToMap")?.GetComponent<Button>();
        if (backBtn == null) return "ERROR: BackToMap not found";
        backBtn.onClick.Invoke();

        waited = 0f;
        while (SceneManager.GetActiveScene().name != "MHoi1" && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }
        await Task.Delay(250);

        return $"OK: entered={combatScene}, stageTitle='{stageTitle}', returnedTo={SceneManager.GetActiveScene().name}";
    }
}
