using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifySingleClickAudio
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        int issues = 0;
        var sb = new StringBuilder();

        // 1. loadingscene (NO GlobalTapSound) -> ShouldPlayUiClickInCode == true
        SceneManager.LoadScene("loadingscene");
        float w = 0f;
        while (SceneManager.GetActiveScene().name != "loadingscene" && w < 4f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(250);

        var dummyClip = AssetClipOrLoaded();
        bool loadShouldPlay = AudioManager.ShouldPlayUiClickInCode(dummyClip);
        if (!loadShouldPlay) issues++;
        sb.AppendLine($"loadingscene: GlobalTap={Object.FindFirstObjectByType<GlobalTapSound>() != null}, ShouldPlayUiClickInCode={loadShouldPlay}");

        // 2. mainscreen (HAS TapSoundManager GlobalTapSound) -> PlayUiClick skips code SFX
        SceneManager.LoadScene("mainscreen");
        w = 0f;
        while (SceneManager.GetActiveScene().name != "mainscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(250);

        var amSfx = typeof(AudioManager).GetField("sfxSource", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(AudioManager.Instance) as AudioSource;
        amSfx?.Stop();
        bool mainShouldPlay = AudioManager.ShouldPlayUiClickInCode(dummyClip);
        AudioManager.Instance.PlayUiClick(dummyClip);
        bool amSfxTriggeredOnMain = amSfx != null && amSfx.isPlaying;
        if (mainShouldPlay || amSfxTriggeredOnMain) issues++;
        sb.AppendLine($"mainscreen: GlobalTap={Object.FindFirstObjectByType<GlobalTapSound>() != null}, ShouldPlayInCode={mainShouldPlay}, amSfxTriggered={amSfxTriggeredOnMain}");

        // 3. updatehero (HAS TapSound GlobalTapSound + Button AudioSource listeners)
        SceneManager.LoadScene("updatehero");
        w = 0f;
        while (SceneManager.GetActiveScene().name != "updatehero" && w < 4f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(250);

        var lvBtn = GameObject.Find("LvUp")?.GetComponent<Button>();
        var prevBtn = GameObject.Find("Previous")?.GetComponent<Button>();
        bool lvHasSrc = AudioManager.HasPersistentAudioSourceListener(lvBtn);
        bool prevHasSrc = AudioManager.HasPersistentAudioSourceListener(prevBtn);
        bool updateShouldPlay = AudioManager.ShouldPlayUiClickInCode(dummyClip);
        if (!lvHasSrc || !prevHasSrc || updateShouldPlay) issues++;
        sb.AppendLine($"updatehero: lvHasAudioSource={lvHasSrc}, prevHasAudioSource={prevHasSrc}, ShouldPlayInCode={updateShouldPlay}");

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(Path.Combine(outDir, "audio_dedup_verify.txt"), sb.ToString());
        return $"OK: SingleClickAudioVerify issues={issues}";
    }

    static AudioClip AssetClipOrLoaded()
    {
        var gts = Object.FindFirstObjectByType<GlobalTapSound>();
        if (gts != null && gts.tapSound != null) return gts.tapSound;
        return AudioClip.Create("dummyClick", 1024, 1, 44100, false);
    }
}
