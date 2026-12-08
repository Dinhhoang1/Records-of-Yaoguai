using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyStageAndHeroAudio
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        var sb = new StringBuilder();
        int issues = 0;

        // 1. MHoi1 -> StageChestUI.openChestSound
        SceneManager.LoadScene("MHoi1", LoadSceneMode.Single);
        float w = 0f;
        while (SceneManager.GetActiveScene().name != "MHoi1" && w < 5f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(200);
        var chest = Object.FindFirstObjectByType<StageChestUI>(FindObjectsInactive.Include);
        var chestClip = chest != null ? typeof(StageChestUI).GetField("openChestSound", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(chest) as AudioClip : null;
        sb.AppendLine($"MHoi1 openChestSound: {(chestClip ? $"{chestClip.name} ({chestClip.length:F2}s, {chestClip.loadState})" : "null")}");
        if (chestClip == null || chestClip.name != "shop_buy_sfx") issues++;

        // 2. phubanscreen -> PhuBanManager.unlockSound
        SceneManager.LoadScene("phubanscreen", LoadSceneMode.Single);
        w = 0f;
        while (SceneManager.GetActiveScene().name != "phubanscreen" && w < 5f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(200);
        var pb = Object.FindFirstObjectByType<PhuBanManager>(FindObjectsInactive.Include);
        var pbClip = pb != null ? typeof(PhuBanManager).GetField("unlockSound", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(pb) as AudioClip : null;
        sb.AppendLine($"phubanscreen unlockSound: {(pbClip ? $"{pbClip.name} ({pbClip.length:F2}s, {pbClip.loadState})" : "null")}");
        if (pbClip == null || pbClip.name != "shop_buy_sfx") issues++;

        // 3. updatehero -> AudioSource(UpLVAndBreak)
        SceneManager.LoadScene("updatehero", LoadSceneMode.Single);
        w = 0f;
        while (SceneManager.GetActiveScene().name != "updatehero" && w < 5f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(200);
        var upGo = GameObject.Find("UpLVAndBreak");
        var src = upGo != null ? upGo.GetComponent<AudioSource>() : null;
        var uhClip = src != null ? src.clip : null;
        sb.AppendLine($"updatehero UpLVAndBreak: {(uhClip ? $"{uhClip.name} ({uhClip.length:F2}s, {uhClip.loadState})" : "null")}");
        if (uhClip == null || uhClip.name != "shop_buy_sfx") issues++;

        sb.AppendLine($"ISSUES={issues}");
        return sb.ToString();
    }
}
