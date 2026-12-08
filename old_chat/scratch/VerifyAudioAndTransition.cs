using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyAudioAndTransition
{
    public static async Task<string> Check()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(800);

        if (AudioManager.Instance == null) return "FAIL: AudioManager.Instance is null";
        if (SceneTransitionManager.Instance == null) return "FAIL: SceneTransitionManager.Instance is null";

        var bgmSrc = AudioManager.Instance.GetComponent<AudioSource>();
        if (bgmSrc == null || !bgmSrc.isPlaying) return "FAIL: BGM not playing on start";
        float t1 = bgmSrc.time;

        // Switch to heroscreen via bt2
        var bt2 = GameObject.Find("bt2")?.GetComponent<Button>();
        if (bt2 == null) return "FAIL: bt2 not found";
        bt2.onClick.Invoke();

        float waited = 0f;
        while (SceneManager.GetActiveScene().name != "heroscreen" && waited < 3.0f)
        {
            await Task.Delay(50);
            waited += 0.05f;
        }
        await Task.Delay(500);
        float t2 = bgmSrc.time;
        bool playing2 = bgmSrc.isPlaying;

        // Switch to phubanscreen via bt3
        var bt3 = GameObject.Find("bt3")?.GetComponent<Button>();
        if (bt3 == null) return "FAIL: bt3 not found";
        bt3.onClick.Invoke();

        waited = 0f;
        while (SceneManager.GetActiveScene().name != "phubanscreen" && waited < 3.0f)
        {
            await Task.Delay(50);
            waited += 0.05f;
        }
        await Task.Delay(500);
        float t3 = bgmSrc.time;
        bool playing3 = bgmSrc.isPlaying;

        bool continuous = (t2 > t1) && (t3 > t2) && playing2 && playing3;
        return $"OK: continuous={continuous}, bgmTime=({t1:F2}s -> {t2:F2}s -> {t3:F2}s), scene={SceneManager.GetActiveScene().name}";
    }
}
